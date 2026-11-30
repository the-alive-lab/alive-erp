using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using AliveErp.Grounding;
using AliveErp.Spaces;
using AliveErp.Web;
using AliveErp.Web.Components;
using AliveErp.Work.Features;
using LanguageExt;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);
var demo = builder.Configuration.GetValue<bool>("demo");
var password = Environment.GetEnvironmentVariable("ALIVE_ERP_OPERATOR_PASSWORD");
var sessionGeneration = Guid.NewGuid().ToString("N");
var dataRoot = Path.GetFullPath(Environment.GetEnvironmentVariable("ALIVE_ERP_DATA_DIR")
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
var dataPath = Path.Combine(dataRoot, demo ? "demo" : "institution");
var webRoot = Path.GetFullPath(builder.Environment.WebRootPath ??
    Path.Combine(builder.Environment.ContentRootPath, "wwwroot"));
var relative = Path.GetRelativePath(webRoot, dataPath);
if (relative == "." || (!Path.IsPathRooted(relative) && relative != ".." &&
    !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
    throw new InvalidOperationException("Operational journal cannot be stored under the web root.");

builder.Services.AddRazorComponents();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorization();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.Cookie.Name = demo ? "AliveErp.DemoOperator" : "AliveErp.Operator";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = false;
        options.Events.OnValidatePrincipal = context =>
        {
            if (string.IsNullOrEmpty(password) || password.Length < 16 ||
                context.Principal?.FindFirstValue("alive_session") != sessionGeneration)
                context.RejectPrincipal();
            return Task.CompletedTask;
        };
    });
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = demo ? "AliveErp.DemoCsrf" : "AliveErp.Csrf";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});
builder.Services.Configure<FormOptions>(options => { options.ValueLengthLimit = 128000; });
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("login", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});
builder.Services.AddSingleton(new DemoMode(demo));
builder.Services.AddSingleton<LocalJournal>(_ => new LocalJournal(dataPath, TimeProvider.System));
builder.Services.AddSingleton<SaveStatement.Algebra>(s => s.GetRequiredService<LocalJournal>());
builder.Services.AddSingleton<ReadPublicJournal.Algebra>(s => s.GetRequiredService<LocalJournal>());
builder.Services.AddSingleton<ReadWorkspaceJournal.Algebra>(s => s.GetRequiredService<LocalJournal>());

var app = builder.Build();
var journal = app.Services.GetRequiredService<LocalJournal>();
if (demo) await DemoSeed.EnsureAsync(journal);

app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'; form-action 'self'; base-uri 'self'";
    await next(context);
});
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapPost("/session/login", async (HttpContext context, IAntiforgery csrf) =>
{
    if (!await ValidForm(context, csrf)) return Results.BadRequest("Invalid form token.");
    var form = await context.Request.ReadFormAsync();
    if (string.IsNullOrEmpty(password) || password.Length < 16)
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    var supplied = form["password"].ToString();
    if (!CryptographicOperations.FixedTimeEquals(
        SHA256.HashData(Encoding.UTF8.GetBytes(password)),
        SHA256.HashData(Encoding.UTF8.GetBytes(supplied))))
        return Results.Unauthorized();
    var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "local-operator"), new Claim("alive_session", sessionGeneration)],
        CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    return Results.Redirect("/workspace");
}).RequireRateLimiting("login");

app.MapPost("/session/logout", async (HttpContext context, IAntiforgery csrf) =>
{
    if (!await ValidForm(context, csrf)) return Results.BadRequest("Invalid form token.");
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
}).RequireAuthorization();

app.MapPost("/workspace/save", async (HttpContext context, IAntiforgery csrf, SaveStatement.Algebra store) =>
{
    if (!await ValidForm(context, csrf)) return Results.BadRequest("Invalid form token.");
    var form = await context.Request.ReadFormAsync();
    if (!StatementForm.TryParse(form, out var submission) || submission is null)
        return Results.BadRequest("Invalid form fields. Check record kind, amount, status and reference.");
    var actor = context.User.Identity?.Name;
    if (string.IsNullOrWhiteSpace(actor)) return Results.Unauthorized();
    var response = await SaveStatement.Get(new(submission.Id, submission.ExpectedRevision,
        submission.Data, submission.Reason, actor)).RunIO(store).RunAsync();
    return response.Result switch
    {
        SaveResult.Accepted => Results.Redirect("/workspace"),
        SaveResult.Rejected rejected => Results.BadRequest(rejected.Message),
        _ => Results.StatusCode(500)
    };
}).RequireAuthorization();

app.MapGet("/api/public/ledger", async (ReadPublicJournal.Algebra store, DemoMode mode) =>
{
    var response = await ReadPublicJournal.Get(new()).RunIO(store).RunAsync();
    return Results.Ok(new { demo = mode.Enabled, snapshot = response.Snapshot });
});
app.MapRazorComponents<App>();
app.Run();

static async Task<bool> ValidForm(HttpContext context, IAntiforgery csrf)
{
    if (!context.Request.HasFormContentType) return false;
    try { await csrf.ValidateRequestAsync(context); return true; }
    catch (AntiforgeryValidationException) { return false; }
}

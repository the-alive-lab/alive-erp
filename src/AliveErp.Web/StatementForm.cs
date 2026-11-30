using System.Globalization;
using AliveErp.Spaces;
using AliveErp.Spaces.Definitions;
using static AliveErp.Spaces.StatementContent;

namespace AliveErp.Web;

// A transport adapter. The Work Feature and Space remain the semantic authorities.
public sealed record Submission(Guid Id, int ExpectedRevision, InstitutionalStatement.Input Data, string Reason);
public sealed record EditorValues(string Title = "", string Detail = "", string Extra = "",
    string Status = "", string Amount = "", string Related = "", string LegalEvidence = "");

public static class StatementForm
{
    public static readonly string[] Kinds = ["identity", "patrimony", "movement", "initiative", "decision", "contribution"];
    public static bool TryParse(IFormCollection form, out Submission? submission)
    {
        submission = null;
        string Field(string key) => form[key].ToString();
        bool ParseEnum<T>(string key, out T value) where T : struct, Enum =>
            Enum.TryParse(Field(key), false, out value) && Enum.IsDefined(value);
        var rawId = Field("id");
        if (!int.TryParse(Field("revision"), NumberStyles.None, CultureInfo.InvariantCulture, out var revision))
            return false;
        Guid id;
        if (rawId.Length == 0 && revision == 0) id = Guid.NewGuid();
        else if (!Guid.TryParse(rawId, out id)) return false;
        if (!ParseEnum<Disclosure>("disclosure", out var disclosure)) return false;
        var title = Field("title");
        var detail = Field("detail");
        var extra = Field("extra");
        long.TryParse(Field("amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var amount);
        Guid.TryParse(Field("related"), out var related);
        StatementContent? content = Field("kind") switch
        {
            "identity" when ParseEnum<ConstitutionStage>("status", out var identityStage) =>
                new Identity(title, identityStage, detail, extra, Field("legalEvidence")),
            "patrimony" when ParseEnum<PatrimonyStage>("status", out var patrimonyStage) =>
                new Patrimony(title, amount, patrimonyStage),
            "movement" when ParseEnum<MovementDirection>("status", out var movementDirection) =>
                new Movement(title, amount, movementDirection),
            "initiative" when ParseEnum<InitiativeStage>("status", out var initiativeStage) =>
                new Initiative(title, detail, extra, initiativeStage),
            "decision" when ParseEnum<DecisionStage>("status", out var decisionStage) =>
                new Decision(related, title, detail, decisionStage),
            "contribution" => new Contribution(related, title, detail, extra),
            _ => LifecycleForm.Parse(form)
        };
        if (content is null) return false;
        submission = new(id, revision, new(content, disclosure, Field("evidence"),
            Field("restrictionReason"), Field("privateNote")), Field("reason"));
        return true;
    }

    public static EditorValues Values(StatementContent? content) => content switch
    {
        Identity x => new(x.Name, x.Purpose, x.Principles, x.Stage.ToString(), LegalEvidence: x.LegalEvidence),
        Patrimony x => new(x.Source, Status: x.Stage.ToString(), Amount: x.AmountClp.ToString(CultureInfo.InvariantCulture)),
        Movement x => new(x.Concept, Status: x.Direction.ToString(), Amount: x.AmountClp.ToString(CultureInfo.InvariantCulture)),
        Initiative x => new(x.Name, x.Purpose, x.Question, x.Stage.ToString()),
        Decision x => new(x.Title, x.Foundation, Status: x.Stage.ToString(), Related: x.InitiativeId.ToString()),
        Contribution x => new(x.Contributor, x.Attribution, x.InstitutionalSupport, Related: x.InitiativeId.ToString()),
        null => new(),
        _ => LifecycleForm.Summary(content)
    };
    public static string Label(string kind) => kind switch
    {
        "identity" => "Identidad institucional", "patrimony" => "Aporte patrimonial",
        "movement" => "Movimiento de caja", "initiative" => "Iniciativa",
        "decision" => "Decisión", "contribution" => "Contribución y mérito", _ => LifecycleForm.Label(kind)
    };
    public static string StatusLabel(string status) => status switch
    {
        "Projected" => "Proyectada", "Constituting" => "En constitución", "Constituted" => "Constituida",
        "Proposed" => "Propuesta", "Received" => "Recibido", "Income" => "Ingreso",
        "Expense" => "Egreso", "Adopted" => "Adoptada", "Active" => "Activa",
        "Completed" => "Completada", "Recorded" => "Registrada",
        "Submitted" => "Presentada", "Accepted" => "Aceptada", "Declined" => "Rechazada",
        "Authorized" => "Autorizado", "Facilitated" => "Facilitado",
        "Intended" => "Intención", "Effective" => "Acto efectivo declarado", "Withdrawn" => "Retirada",
        "Ended" => "Finalizada", "Committed" => "Comprometida", "Available" => "Disponible",
        "TemporarilyRestricted" => "Restricción temporal", "JustifiablyRestricted" => "Restricción justificada",
        "Person" => "Persona", "Organization" => "Organización externa", "Institution" => "Institución de esta instalación",
        _ => status
    };
    public static string[] Statuses(string kind) => kind switch
    {
        "identity" => Enum.GetNames<ConstitutionStage>(), "patrimony" => Enum.GetNames<PatrimonyStage>(),
        "movement" => Enum.GetNames<MovementDirection>(), "initiative" => Enum.GetNames<InitiativeStage>(),
        "decision" => Enum.GetNames<DecisionStage>(), _ => []
    };
    public static string TitleLabel(string kind) => kind switch
    {
        "patrimony" => "Origen del aporte", "movement" => "Concepto del movimiento",
        "contribution" => "Contribuyente (nombre publicable o seudónimo)", _ => "Nombre o título"
    };
    public static string DetailLabel(string kind) => kind switch
    {
        "decision" => "Fundamentos de la decisión", "contribution" => "Atribución del mérito",
        _ => "Propósito"
    };
    public static string ExtraLabel(string kind) => kind switch
    {
        "identity" => "Principios institucionales", "initiative" => "Pregunta epistemológica",
        "contribution" => "Recursos facilitados por la institución", _ => "Información adicional"
    };
}

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using LanguageExt;
using Identity = AliveErp.Spaces.StatementContent.Identity;
using AliveErp.Spaces;
using AliveErp.Spaces.Definitions;
using AliveErp.Work.Features;
using static AliveErp.Spaces.StatementContent;

namespace AliveErp.Grounding;

/// <summary>Single-process local realization. An exclusive file lease prevents a second cooperating writer.</summary>
public sealed class LocalJournal : SaveStatement.Algebra, ReadPublicJournal.Algebra,
    ReadWorkspaceJournal.Algebra, IDisposable
{
    private readonly object gate = new();
    private readonly string path;
    private readonly FileStream lease;
    private List<JournalRevision> history;
    private readonly TimeProvider clock;
    private bool disposed;
    private static readonly JsonSerializerOptions Json = CreateOptions();

    public LocalJournal(string directory, TimeProvider clock)
    {
        this.clock = clock;
        Directory.CreateDirectory(directory);
        path = Path.Combine(directory, "journal.json");
        lease = new FileStream(Path.Combine(directory, "writer.lock"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None);
        try
        {
            history = File.Exists(path)
                ? JsonSerializer.Deserialize<List<JournalRevision>>(File.ReadAllBytes(path), Json)
                    ?? throw new InvalidDataException("Journal cannot be null.")
                : [];
            VerifyHistory(history);
        }
        catch { lease.Dispose(); throw; }
    }

    public IO<IReadOnlyList<JournalRevision>> ReadJournal() => IO.lift((Func<IReadOnlyList<JournalRevision>>)(() =>
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return history.ToArray();
        }
    }));

    public IO<SaveResult> Append(Guid id, int expectedRevision, InstitutionalStatement statement,
        string reason, string recordedBy) => IO.lift(() =>
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            var result = JournalRules.Prepare(history, id, expectedRevision, statement, reason,
                recordedBy, clock.GetUtcNow());
            if (result is not SaveResult.Accepted accepted) return result;
            var next = new List<JournalRevision>(history) { accepted.Revision };
            Persist(next);
            history = next; // memory advances only after the write succeeds
            return result;
        }
    });

    private void Persist(List<JournalRevision> next)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, next, Json);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true); // same directory; no cross-volume move
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static void VerifyHistory(IEnumerable<JournalRevision> entries)
    {
        var prior = new List<JournalRevision>();
        foreach (var entry in entries)
        {
            var valid = InstitutionalStatement.Transform(entry.Data).Match(
                Succ: statement => JournalRules.Prepare(prior, entry.Id, entry.Revision - 1,
                    statement, entry.Reason, entry.RecordedBy, entry.RecordedAt)
                    is SaveResult.Accepted accepted && accepted.Revision == entry,
                Fail: _ => false);
            if (!valid) throw new InvalidDataException("Invalid persisted journal revision.");
            prior.Add(entry);
        }
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(info =>
        {
            if (info.Type != typeof(StatementContent)) return;
            info.PolymorphismOptions = new JsonPolymorphismOptions
            {
                TypeDiscriminatorPropertyName = "$kind",
                DerivedTypes =
                {
                    new JsonDerivedType(typeof(Identity), "identity"),
                    new JsonDerivedType(typeof(Patrimony), "patrimony"),
                    new JsonDerivedType(typeof(Movement), "movement"),
                    new JsonDerivedType(typeof(Initiative), "initiative"),
                    new JsonDerivedType(typeof(Decision), "decision"),
                    new JsonDerivedType(typeof(Contribution), "contribution"),
                    new JsonDerivedType(typeof(Party), "party"),
                    new JsonDerivedType(typeof(Proposal), "proposal"),
                    new JsonDerivedType(typeof(Admission), "admission"),
                    new JsonDerivedType(typeof(Realization), "realization"),
                    new JsonDerivedType(typeof(MeritAttribution), "attribution"),
                    new JsonDerivedType(typeof(Participation), "participation"),
                    new JsonDerivedType(typeof(Allocation), "allocation"),
                    new JsonDerivedType(typeof(RightsClaim), "rights-claim"),
                    new JsonDerivedType(typeof(RightsTransfer), "rights-transfer"),
                    new JsonDerivedType(typeof(License), "license"),
                    new JsonDerivedType(typeof(Stewardship), "stewardship"),
                    new JsonDerivedType(typeof(Publication), "publication"),
                    new JsonDerivedType(typeof(DeliberationRecord), "deliberation"),
                    new JsonDerivedType(typeof(Ratification), "ratification")
                }
            };
        });
        return new JsonSerializerOptions { TypeInfoResolver = resolver, WriteIndented = true };
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            lease.Dispose();
        }
    }
}

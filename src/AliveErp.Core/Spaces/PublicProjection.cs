using static AliveErp.Spaces.StatementContent;
using System.Text.Json;
using AliveErp.Spaces.Deliberation;

namespace AliveErp.Spaces;

// Explicit public contract. Neither the operational Input nor a private note is serialized here.
public sealed record PublicRow(Guid Id, int Revision, DateTimeOffset RecordedAt, string RecordedBy,
    string Kind, string Title, string Detail, string Status, long? AmountClp,
    Guid? RelatedInitiativeId, string Evidence, string Reason)
{
    public Guid[] References { get; init; } = [];
    public DeliberationPublic? Deliberation { get; init; }
}

public sealed record DeliberationPublic(Transcript Transcript, TranscriptReport Report);

public sealed record PublicSnapshot(IReadOnlyList<PublicRow> Current, IReadOnlyList<PublicRow> History,
    decimal ProposedPatrimonyClp, decimal ReceivedPatrimonyClp, decimal PublicCashBalanceClp)
{
    public Holding[] ReportedHoldings { get; init; } = [];
}

public static class PublicProjection
{
    public static PublicSnapshot Create(IReadOnlyList<JournalRevision> history)
    {
        var current = JournalRules.Current(history);
        var publicIds = current.Where(x => x.Data.Disclosure == Disclosure.Public)
            .Select(x => x.Id).ToHashSet();
        // Fixed point: never publish a dependent reference to a hidden record,
        // including transitive dependencies and historically related records.
        bool RelatedVisible(JournalRevision x) =>
            LifecycleRules.References(x.Data.Content).All(r => publicIds.Contains(r.Id));
        bool changed;
        do
        {
            changed = false;
            foreach (var row in current)
                if (publicIds.Contains(row.Id) && !RelatedVisible(row))
                    changed |= publicIds.Remove(row.Id);
        } while (changed);
        var visible = current.Where(x => publicIds.Contains(x.Id)).ToArray();
        bool Visible(JournalRevision x) => publicIds.Contains(x.Id) &&
            x.Data.Disclosure == Disclosure.Public && RelatedVisible(x);
        var patrimony = visible.Select(x => x.Data.Content).OfType<Patrimony>().ToArray();
        decimal proposed = patrimony.Where(x => x.Stage == PatrimonyStage.Proposed).Sum(x => (decimal)x.AmountClp);
        decimal received = patrimony.Where(x => x.Stage == PatrimonyStage.Received).Sum(x => (decimal)x.AmountClp);
        decimal cash = received + visible.Select(x => x.Data.Content).OfType<Movement>()
            .Sum(x => x.Direction == MovementDirection.Income ? (decimal)x.AmountClp : -(decimal)x.AmountClp);
        LifecycleRules.TryHoldings(current, out var holdings, out _);
        var complete = visible.Where(x => x.Data.Content is RightsClaim)
            .Where(x => current.Where(r => r.Data.Content is RightsTransfer t &&
                t.ClaimId == x.Id && t.Stage == TransferStage.Effective).All(r => publicIds.Contains(r.Id)))
            .Select(x => x.Id).ToHashSet();
        return new(visible.Select(Project).ToArray(), history.Where(Visible).Select(Project).ToArray(),
            proposed, received, cash)
        {
            ReportedHoldings = holdings.Where(x => complete.Contains(x.ClaimId) &&
                publicIds.Contains(x.HolderId) && publicIds.Contains(x.RealizationId)).ToArray()
        };
    }

    private static PublicRow Project(JournalRevision x)
    {
        var (title, detail, status, amount, related) = x.Data.Content switch
        {
            Identity a => (a.Name, a.Purpose + "\nPrinciples: " + a.Principles +
                (a.LegalEvidence.Length > 0 ? "\nLegal evidence: " + a.LegalEvidence : ""), a.Stage.ToString(), (long?)null, (Guid?)null),
            Patrimony a => (a.Source, "Patrimonial contribution", a.Stage.ToString(), (long?)a.AmountClp, (Guid?)null),
            Movement a => (a.Concept, "Cash movement", a.Direction.ToString(), (long?)a.AmountClp, (Guid?)null),
            Initiative a => (a.Name, a.Purpose + "\nQuestion: " + a.Question, a.Stage.ToString(), (long?)null, (Guid?)null),
            Decision a => (a.Title, a.Foundation, a.Stage.ToString(), (long?)null, (Guid?)a.InitiativeId),
            Contribution a => (a.Contributor, "Attribution: " + a.Attribution +
                "\nInstitutional support: " + a.InstitutionalSupport, "Recorded", (long?)null, (Guid?)a.InitiativeId),
            _ => LifecycleRules.Describe(x.Data.Content)
        };
        return new(x.Id, x.Revision, x.RecordedAt, x.RecordedBy, x.Data.Content.Kind,
            title, detail, status, amount, related, x.Data.Evidence, x.Reason)
        {
            References = LifecycleRules.References(x.Data.Content).Select(r => r.Id).Distinct().ToArray(),
            Deliberation = x.Data.Content is DeliberationRecord d ? ProjectDeliberation(d) : null
        };
    }
    private static DeliberationPublic ProjectDeliberation(DeliberationRecord d)
    {
        var t = JsonSerializer.Deserialize<Transcript>(d.TranscriptJson, Protocol.Json)!;
        return new(t, Protocol.Evaluate(t));
    }
}

using static AliveErp.Spaces.StatementContent;

namespace AliveErp.Spaces;

// Explicit public contract. Neither the operational Input nor a private note is serialized here.
public sealed record PublicRow(Guid Id, int Revision, DateTimeOffset RecordedAt, string RecordedBy,
    string Kind, string Title, string Detail, string Status, long? AmountClp,
    Guid? RelatedInitiativeId, string Evidence, string Reason);

public sealed record PublicSnapshot(IReadOnlyList<PublicRow> Current, IReadOnlyList<PublicRow> History,
    decimal ProposedPatrimonyClp, decimal ReceivedPatrimonyClp, decimal PublicCashBalanceClp);

public static class PublicProjection
{
    public static PublicSnapshot Create(IReadOnlyList<JournalRevision> history)
    {
        var current = JournalRules.Current(history);
        var publicIds = current.Where(x => x.Data.Disclosure == Disclosure.Public)
            .Select(x => x.Id).ToHashSet();
        // Suppress the entire history of a dependent record when its current
        // relationship is restricted. Also test every historical relationship.
        bool RelatedVisible(JournalRevision x) => x.Data.Content switch
        {
            Decision d => publicIds.Contains(d.InitiativeId),
            Contribution c => publicIds.Contains(c.InitiativeId),
            _ => true
        };
        var visible = current.Where(x => publicIds.Contains(x.Id) && RelatedVisible(x)).ToArray();
        var visibleIds = visible.Select(x => x.Id).ToHashSet();
        bool Visible(JournalRevision x) => visibleIds.Contains(x.Id) &&
            x.Data.Disclosure == Disclosure.Public && RelatedVisible(x);
        var patrimony = visible.Select(x => x.Data.Content).OfType<Patrimony>().ToArray();
        decimal proposed = patrimony.Where(x => x.Stage == PatrimonyStage.Proposed).Sum(x => (decimal)x.AmountClp);
        decimal received = patrimony.Where(x => x.Stage == PatrimonyStage.Received).Sum(x => (decimal)x.AmountClp);
        decimal cash = received + visible.Select(x => x.Data.Content).OfType<Movement>()
            .Sum(x => x.Direction == MovementDirection.Income ? (decimal)x.AmountClp : -(decimal)x.AmountClp);
        return new(visible.Select(Project).ToArray(), history.Where(Visible).Select(Project).ToArray(),
            proposed, received, cash);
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
            _ => throw new InvalidOperationException("Unsupported public projection.")
        };
        return new(x.Id, x.Revision, x.RecordedAt, x.RecordedBy, x.Data.Content.Kind,
            title, detail, status, amount, related, x.Data.Evidence, x.Reason);
    }
}

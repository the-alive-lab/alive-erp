using AliveErp.Spaces.Definitions;
using static AliveErp.Spaces.StatementContent;

namespace AliveErp.Spaces;

// These are persistence/review facts, not legal proof or an event-sourcing protocol.
public sealed record JournalRevision(Guid Id, int Revision, DateTimeOffset RecordedAt,
    string RecordedBy, string Reason, InstitutionalStatement.Input Data);

public abstract record SaveResult
{
    public sealed record Accepted(JournalRevision Revision) : SaveResult;
    public sealed record Rejected(string Message) : SaveResult;
}

public static class JournalRules
{
    public static JournalRevision[] Current(IEnumerable<JournalRevision> history) =>
        history.GroupBy(x => x.Id).Select(g => g.OrderByDescending(x => x.Revision).First()).ToArray();

    public static SaveResult Prepare(IReadOnlyList<JournalRevision> history, Guid id, int expected,
        InstitutionalStatement statement, string reason, string actor, DateTimeOffset now)
    {
        if (id == Guid.Empty || expected < 0 || expected == int.MaxValue)
            return new SaveResult.Rejected("Invalid record identity or revision.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 4000 ||
            string.IsNullOrWhiteSpace(actor) || actor.Length > 200)
            return new SaveResult.Rejected("A reason and recording actor are required.");
        var current = Current(history);
        var prior = current.SingleOrDefault(x => x.Id == id);
        if ((prior?.Revision ?? 0) != expected)
            return new SaveResult.Rejected("Revision conflict. Reload and review the current record.");
        var data = statement.Data;
        if (prior is not null && prior.Data.Content.Kind != data.Content.Kind)
            return new SaveResult.Rejected("A correction cannot change the kind of a record.");
        var identity = current.SingleOrDefault(x => x.Data.Content is Identity);
        if (data.Content is Identity && identity is not null && identity.Id != id)
            return new SaveResult.Rejected("This installation represents one institution.");
        if (data.Content is not Identity && identity is null)
            return new SaveResult.Rejected("Register institutional identity first.");

        var related = data.Content switch
        {
            Decision d => d.InitiativeId,
            Contribution c => c.InitiativeId,
            _ => Guid.Empty
        };
        if (related != Guid.Empty && !current.Any(x => x.Id == related && x.Data.Content is Initiative))
            return new SaveResult.Rejected("The related initiative does not exist.");
        return new SaveResult.Accepted(new JournalRevision(id, expected + 1, now, actor, reason, data));
    }
}

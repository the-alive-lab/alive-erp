using System.Globalization;
using System.Text.Json;
using AliveErp.Spaces.Deliberation;
using AliveErp.Spaces.Definitions;
using static AliveErp.Spaces.StatementContent;

namespace AliveErp.Spaces;

public sealed record RecordReference(Guid Id, string Kind);
public sealed record Holding(Guid ClaimId, Guid RealizationId, Guid HolderId, string Right, string Scope, int BasisPoints);

public static class LifecycleRules
{
    public static bool Valid(StatementContent data) => data switch
    {
        Party x => Text(x.Name, 200) && Enum.IsDefined(x.Type),
        Proposal x => Text(x.Title, 200) && Text(x.Purpose) && Text(x.Question) && Enum.IsDefined(x.Stage),
        Admission x => Text(x.Foundation),
        Realization x => Text(x.Title, 200) && Text(x.OutputReference),
        MeritAttribution x => Text(x.Role, 200) && Text(x.Merit),
        Participation x => Text(x.Role, 200) && Text(x.Relationship),
        Allocation x => Text(x.Resource, 200) && Text(x.Quantity, 200) && Enum.IsDefined(x.Stage),
        RightsClaim x => Text(x.Right, 200) && Text(x.Scope) && Share(x.BasisPoints),
        RightsTransfer x => x.FromId != x.ToId && Share(x.BasisPoints) && Enum.IsDefined(x.Stage) &&
            x.Date != default && Optional(x.Conditions) && Optional(x.Instrument) &&
            (x.Stage == TransferStage.Effective ? Text(x.Instrument) && x.ActOrder is > 0 and <= 10000 :
                x.Instrument.Length == 0 && x.ActOrder == 0),
        License x => Text(x.Name, 200) && Text(x.Scope) && Text(x.Reference),
        Stewardship x => Text(x.Responsibility) && Enum.IsDefined(x.Stage),
        Publication x => Text(x.Knowledge) && Enum.IsDefined(x.Stage) && Optional(x.Location) &&
            Optional(x.Conditions) && Optional(x.ReviewDate, 10) &&
            (x.Stage switch
            {
                PublicationStage.Available => Text(x.Location) && x.ReviewDate.Length == 0,
                PublicationStage.Committed => x.Location.Length == 0 && x.ReviewDate.Length == 0,
                PublicationStage.TemporarilyRestricted => Text(x.Conditions) && x.Location.Length == 0 &&
                    DateOnly.TryParseExact(x.ReviewDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
                PublicationStage.JustifiablyRestricted => Text(x.Conditions) && x.Location.Length == 0 && x.ReviewDate.Length == 0,
                _ => false
            }),
        DeliberationRecord x => Text(x.Title, 200) && DeliberationCase.Transform(new(x.TranscriptJson)).Match(Succ: _ => true, Fail: _ => false),
        Ratification x => Text(x.AlternativeId, 64) && x.Date != default && Text(x.Instrument),
        _ => false
    };

    public static RecordReference[] References(StatementContent data) => data switch
    {
        Decision d => [new(d.InitiativeId, "initiative")],
        Contribution c => [new(c.InitiativeId, "initiative")],
        Proposal x => [new(x.SubmitterId, "party")],
        Admission x => [new(x.ProposalId, "proposal"), new(x.InitiativeId, "initiative")],
        Realization x => [new(x.InitiativeId, "initiative")],
        MeritAttribution x => [new(x.RealizationId, "realization"), new(x.PartyId, "party")],
        Participation x => [new(x.InitiativeId, "initiative"), new(x.ParticipantId, "party")],
        Allocation x => [new(x.InitiativeId, "initiative"), new(x.OwnerId, "party"), new(x.FacilitatorId, "party")],
        RightsClaim x => [new(x.RealizationId, "realization"), new(x.HolderId, "party")],
        RightsTransfer x => [new(x.ClaimId, "rights-claim"), new(x.FromId, "party"), new(x.ToId, "party")],
        License x => [new(x.RealizationId, "realization")],
        Stewardship x => [new(x.RealizationId, "realization"), new(x.StewardId, "party")],
        Publication x => [new(x.RealizationId, "realization")],
        Ratification x => [new(x.DeliberationId, "deliberation")],
        _ => []
    };

    public static string Check(JournalRevision[] current, JournalRevision? prior, JournalRevision next)
    {
        var content = next.Data.Content;
        var rows = current.Where(x => x.Id != next.Id).Append(next).ToArray();
        var byId = rows.ToDictionary(x => x.Id);
        bool IsInstitution(Guid id) => byId[id].Data.Content is Party { Type: PartyKind.Institution };
        var constituted = rows.Any(x => x.Data.Content is Identity { Stage: ConstitutionStage.Constituted });
        foreach (var row in rows)
            foreach (var r in References(row.Data.Content))
                if (r.Id == Guid.Empty || !byId.TryGetValue(r.Id, out var target) || target.Data.Content.Kind != r.Kind)
                    return $"Missing or incompatible {r.Kind} reference: {r.Id}.";
        if (rows.Count(x => x.Data.Content is Party { Type: PartyKind.Institution }) > 1)
            return "Only one party can represent this installation's institution.";
        if (prior?.Data.Content is Party oldParty && content is Party newParty && oldParty.Type != newParty.Type)
            return "A party cannot change its nature; establish the proper party separately.";
        var admissions = rows.Select(x => x.Data.Content).OfType<Admission>().ToArray();
        if (admissions.GroupBy(x => x.InitiativeId).Any(g => g.Count() > 1))
            return "An initiative has at most one originating admission in this model.";
        foreach (var a in admissions)
            if (byId[a.ProposalId].Data.Content is not Proposal { Stage: ProposalStage.Accepted })
                return "Admission requires an accepted proposal.";
        if (prior?.Data.Content is RightsClaim oldClaim && content is RightsClaim newClaim &&
            (oldClaim.RealizationId != newClaim.RealizationId || oldClaim.HolderId != newClaim.HolderId ||
             oldClaim.Right != newClaim.Right || oldClaim.Scope != newClaim.Scope) &&
            rows.Any(x => x.Data.Content is RightsTransfer t && t.ClaimId == next.Id))
            return "Do not redefine a rights claim with recorded transfers; preserve its identity and scope.";
        if (prior?.Data.Content is RightsTransfer oldTransfer && content is RightsTransfer newTransfer &&
            (oldTransfer.ClaimId != newTransfer.ClaimId || oldTransfer.FromId != newTransfer.FromId ||
             oldTransfer.ToId != newTransfer.ToId))
            return "A transfer cannot change its claim or parties.";
        // Intent, licenses and stewardship do not modify the holdings.
        foreach (var row in rows)
        {
            if (row.Data.Content is RightsClaim c && IsInstitution(c.HolderId) && !constituted)
                return "Do not record institutional rights as held before constitution is recorded.";
            if (row.Data.Content is RightsTransfer { Stage: TransferStage.Effective } t &&
                (!constituted && (IsInstitution(t.FromId) || IsInstitution(t.ToId)) ||
                 t.Date > DateOnly.FromDateTime(row.RecordedAt.UtcDateTime)))
                return "An effective transfer requires a recorded institution where applicable and a nonfuture act date.";
            if (row.Data.Content is Allocation { Stage: AllocationStage.Facilitated } allocation &&
                (IsInstitution(allocation.OwnerId) || IsInstitution(allocation.FacilitatorId)) && !constituted)
                return "Conceptual prefundational facilitation cannot become an actual institutional resource.";
            if (row.Data.Content is Ratification ratification)
            {
                if (!constituted || ratification.Date > DateOnly.FromDateTime(row.RecordedAt.UtcDateTime))
                    return "Formal ratification requires recorded constitution and a nonfuture act date.";
                var d = (DeliberationRecord)byId[ratification.DeliberationId].Data.Content;
                var t0 = JsonSerializer.Deserialize<Transcript>(d.TranscriptJson, Protocol.Json)!;
                if (t0.Closing != Closing.CollectiveResult || Protocol.Evaluate(t0).Result != ratification.AlternativeId)
                    return "Ratification must reference an existing collective result, not a simulation.";
            }
        }
        if (rows.Select(x => x.Data.Content).OfType<Ratification>().GroupBy(x => x.DeliberationId).Any(g => g.Count() > 1))
            return "This model permits one ratification record per deliberation.";
        if (prior?.Data.Content is DeliberationRecord old && content is DeliberationRecord updated)
        {
            var before = JsonSerializer.Deserialize<Transcript>(old.TranscriptJson, Protocol.Json)!;
            var after = JsonSerializer.Deserialize<Transcript>(updated.TranscriptJson, Protocol.Json)!;
            if (!Protocol.PreservesHistory(before, after))
                return "A later revision must preserve completed rounds and their original ballots.";
        }
        return TryHoldings(rows, out _, out var error) ? "" : error;
    }

    public static bool TryHoldings(IReadOnlyList<JournalRevision> current, out Holding[] holdings, out string error)
    {
        holdings = [];
        error = "";
        var claims = current.Where(x => x.Data.Content is RightsClaim)
            .Select(x => (x.Id, Claim: (RightsClaim)x.Data.Content)).ToDictionary(x => x.Id, x => x.Claim);
        if (claims.Values.GroupBy(x => (x.RealizationId, x.Right.Trim().ToUpperInvariant(),
            x.Scope.Trim().ToUpperInvariant())).Any(g => g.Sum(x => (long)x.BasisPoints) > 10000))
        { error = "Recorded shares exceed 100% of an identical right and scope."; return false; }
        var balances = claims.ToDictionary(x => x.Key,
            x => new Dictionary<Guid, int> { [x.Value.HolderId] = x.Value.BasisPoints });
        var transfers = current.Where(x => x.Data.Content is RightsTransfer { Stage: TransferStage.Effective })
            .OrderBy(x => ((RightsTransfer)x.Data.Content).Date)
            .ThenBy(x => ((RightsTransfer)x.Data.Content).ActOrder).ThenBy(x => x.Id).ToArray();
        if (transfers.Select(x => (RightsTransfer)x.Data.Content)
            .GroupBy(x => (x.ClaimId, x.Date, x.ActOrder)).Any(g => g.Count() > 1))
        { error = "Effective transfers on a claim require a distinct order within the same act date."; return false; }
        foreach (var row in transfers)
        {
            var t = (RightsTransfer)row.Data.Content;
            if (!balances.TryGetValue(t.ClaimId, out var balance) ||
                balance.GetValueOrDefault(t.FromId) < t.BasisPoints)
            { error = "Effective transfer exceeds the recorded available holding."; return false; }
            balance[t.FromId] -= t.BasisPoints;
            balance[t.ToId] = balance.GetValueOrDefault(t.ToId) + t.BasisPoints;
        }
        holdings = claims.SelectMany(x => balances[x.Key].Where(b => b.Value > 0)
            .Select(b => new Holding(x.Key, x.Value.RealizationId, b.Key, x.Value.Right, x.Value.Scope, b.Value)))
            .OrderBy(x => x.ClaimId).ThenBy(x => x.HolderId).ToArray();
        return true;
    }

    // Explicit allowlist: the public projection does not serialize operational input types.
    public static (string Title, string Detail, string Status, long? Amount, Guid? Initiative) Describe(StatementContent data) =>
        data switch
        {
            Party x => (x.Name, "Party: " + x.Type, "Recorded", null, null),
            Proposal x => (x.Title, $"Purpose: {x.Purpose}\nQuestion: {x.Question}", x.Stage.ToString(), null, null),
            Admission x => ("Initiative admission", x.Foundation, "Recorded", null, x.InitiativeId),
            Realization x => (x.Title, "Output: " + x.OutputReference, "Recorded", null, x.InitiativeId),
            MeritAttribution x => (x.Role, "Merit: " + x.Merit, "Recorded", null, null),
            Participation x => (x.Role, x.Relationship, "Recorded", null, x.InitiativeId),
            Allocation x => (x.Resource, "Quantity: " + x.Quantity + "\nOwner and facilitator recorded separately.", x.Stage.ToString(), null, x.InitiativeId),
            RightsClaim x => (x.Right, $"Scope: {x.Scope}\nInitial recorded share: {x.BasisPoints} basis points (not current ownership).", "Recorded", null, null),
            RightsTransfer x => ("Rights transfer declaration", $"Share: {x.BasisPoints} basis points\nDate: {x.Date:yyyy-MM-dd}\nAct order: {x.ActOrder}\nConditions: {x.Conditions}\nInstrument: {x.Instrument}", x.Stage.ToString(), null, null),
            License x => (x.Name, $"Scope: {x.Scope}\nLicense reference: {x.Reference}", "Recorded", null, null),
            Stewardship x => ("Stewardship", x.Responsibility, x.Stage.ToString(), null, null),
            Publication x => (x.Knowledge, $"Location: {x.Location}\nConditions: {x.Conditions}\nReview date: {x.ReviewDate}", x.Stage.ToString(), null, null),
            DeliberationRecord x => (x.Title, "Experimental collective deliberation; see structured transcript and replay.", "Recorded", null, null),
            Ratification x => ("Formal ratification declaration", $"Alternative: {x.AlternativeId}\nDate: {x.Date:yyyy-MM-dd}\nInstrument: {x.Instrument}", "Recorded", null, null),
            _ => throw new InvalidOperationException("Unsupported lifecycle declaration.")
        };
    private static bool Share(int n) => n is > 0 and <= 10000;
    private static bool Text(string? s, int max = 4000) => !string.IsNullOrWhiteSpace(s) && s.Length <= max;
    private static bool Optional(string? s, int max = 4000) => s is not null && s.Length <= max;
}

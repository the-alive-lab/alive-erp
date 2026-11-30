using System.Text.Json;
using System.Text.Json.Serialization;

namespace AliveErp.Spaces.Deliberation;

public enum Closing { Open, NoAgreement, CollectiveResult }
public enum ObjectionKind { Practical, Ethical, Legal }

// Transport proposals: accepted by DeliberationCase.Transform, never authority or legal evidence by themselves.
public sealed record Participant(string Id, string Name);
public sealed record Alternative(string Id, int Version, string Title, string Rationale, string[] Parents);
public sealed record Score(string AlternativeId, int Value);
public sealed record Ballot(string ParticipantId, bool Abstains, Score[] Scores, string Explanation);
public sealed record Objection(string ParticipantId, string AlternativeId, ObjectionKind Kind,
    string Foundation, bool Resolved, string Resolution);
public sealed record Round(Alternative[] Alternatives, Ballot[] Ballots, Objection[] Objections, string Deliberation);
public sealed record Transcript(string Protocol, string Question, Participant[] Participants,
    Round[] Rounds, Closing Closing, string ClosingReason);

public sealed record Assessment(string Id, int ScoreTotal, int MaximumPoints, int TotalAllocatedPoints,
    int Approvals, int EligiblePeople, int FirstPreferences, int BlockingObjections);
public sealed record Counterfactual(string Excluded, Assessment[] Remaining, int UnassignedPeople);
public sealed record RoundReport(Assessment[] Alternatives, string[] Lowest, Counterfactual[] Simulations,
    string[] Qualified, string Result, int UnassignedPeople, string ScoreLeader, string StarLikeWinner,
    string IrvLikeWinner);
public sealed record TranscriptReport(string Protocol, RoundReport[] Rounds, string Result, Closing Closing);

public static class Protocol
{
    public const string Version = "alive-score-deliberation/0.1";
    public const int MaxScore = 5;
    public const int ApprovalScore = 4;
    public const int MaxRounds = 12;
    public const int MaxPeople = 12;
    public const int MaxAlternatives = 12;
    public static JsonSerializerOptions Json { get; } = CreateJson();
    private static JsonSerializerOptions CreateJson()
    {
        var o = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };
        o.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        o.MakeReadOnly(populateMissingResolver: true);
        return o;
    }

    public static bool TryRead(string? json, out Transcript? transcript, out string error)
    {
        transcript = null;
        if (string.IsNullOrWhiteSpace(json) || json.Length > 128000)
        { error = "Transcript required; maximum 128000 characters."; return false; }
        try { transcript = JsonSerializer.Deserialize<Transcript>(json, Json); }
        catch (JsonException) { error = "Invalid transcript JSON."; return false; }
        error = Validate(transcript);
        return error.Length == 0;
    }

    public static string Validate(Transcript? t)
    {
        if (t is null || t.Protocol != Version || !Text(t.Question, 4000) || !Enum.IsDefined(t.Closing) ||
            !Optional(t.ClosingReason, 4000)) return "Invalid context, protocol version or closing.";
        if (t.Participants is null || t.Participants.Length is < 2 or > MaxPeople ||
            t.Participants.Any(p => p is null || !Key(p.Id) || !Text(p.Name, 200)) ||
            !Unique(t.Participants.Select(p => p.Id))) return "A unique fixed roster of 2–12 participants is required.";
        if (t.Rounds is null || t.Rounds.Length is < 1 or > MaxRounds)
            return "Supply 1–12 rounds.";
        var roster = t.Participants.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        Round? previous = null;
        var knownAlternatives = new HashSet<string>(StringComparer.Ordinal);
        string result = "";
        foreach (var r in t.Rounds)
        {
            if (result.Length != 0) return "A qualified collective result terminates this protocol.";
            if (r is null || r.Alternatives is null || r.Alternatives.Length is < 2 or > MaxAlternatives ||
                r.Alternatives.Any(a => a is null || !Key(a.Id) || a.Version < 1 ||
                    !Text(a.Title, 200) || !Text(a.Rationale, 4000) || a.Parents is null ||
                    a.Parents.Any(x => !Key(x)) || !Unique(a.Parents)) ||
                !Unique(r.Alternatives.Select(a => a.Id)) ||
                !Optional(r.Deliberation, 4000) || (previous is not null && !Text(r.Deliberation, 4000)))
                return "Invalid alternatives or missing inter-round deliberation.";
            foreach (var a in r.Alternatives)
            {
                var old = previous?.Alternatives.SingleOrDefault(x => x.Id == a.Id);
                if (previous is null)
                {
                    if (a.Version != 1 || a.Parents.Length != 0) return "Initial alternatives start at version 1 without parents.";
                }
                else
                {
                    if ((old is null || a.Version != old.Version) &&
                        a.Parents.Any(id => !previous.Alternatives.Any(p => p.Id == id)))
                        return "New lineage parents must come from the preceding round.";
                    if (old is null && (a.Version != 1 || knownAlternatives.Contains(a.Id)))
                        return "New alternatives need a fresh identity and version 1.";
                    if (old is not null)
                    {
                        var same = a.Title == old.Title && a.Rationale == old.Rationale;
                        if (same ? a.Version != old.Version || !a.Parents.SequenceEqual(old.Parents) :
                            a.Version != old.Version + 1 || !a.Parents.Contains(old.Id))
                            return "A changed alternative needs its next version and its previous identity as parent.";
                        // An unchanged alternative retains its previously recorded lineage.
                    }
                }
                knownAlternatives.Add(a.Id);
            }
            var options = r.Alternatives.Select(a => a.Id).ToHashSet(StringComparer.Ordinal);
            if (r.Ballots is null || r.Ballots.Length != roster.Count ||
                r.Ballots.Any(b => b is null || !roster.Contains(b.ParticipantId) ||
                    !Optional(b.Explanation, 4000) || b.Scores is null ||
                    (b.Abstains ? b.Scores.Length != 0 :
                        b.Scores.Length != options.Count || b.Scores.Any(s => s is null ||
                            !options.Contains(s.AlternativeId) || s.Value is < 0 or > MaxScore) ||
                        !Unique(b.Scores.Select(s => s.AlternativeId)))) ||
                !Unique(r.Ballots.Select(b => b.ParticipantId)))
                return "Every roster member must record exactly one complete 0–5 ballot or explicit abstention.";
            if (r.Objections is null || r.Objections.Length > 100 ||
                r.Objections.Any(o => o is null || !roster.Contains(o.ParticipantId) ||
                    !options.Contains(o.AlternativeId) || !Enum.IsDefined(o.Kind) ||
                    !Text(o.Foundation, 4000) || !Optional(o.Resolution, 4000) ||
                    (o.Resolved ? !Text(o.Resolution, 4000) : o.Resolution.Length != 0)) ||
                !Unique(r.Objections.Select(o => o.ParticipantId + ":" + o.AlternativeId + ":" + o.Kind)))
                return "Invalid objection or resolution.";
            // An unresolved ethical/legal objection cannot silently disappear when the same alternative returns.
            if (previous is not null)
                foreach (var old in previous.Objections.Where(o => !o.Resolved && o.Kind is ObjectionKind.Ethical or ObjectionKind.Legal))
                    if (options.Contains(old.AlternativeId) && !r.Objections.Any(o =>
                        o.ParticipantId == old.ParticipantId && o.AlternativeId == old.AlternativeId &&
                        o.Kind == old.Kind && o.Foundation == old.Foundation))
                        return "Carry forward unresolved blocking objections or record their resolution.";
            result = EvaluateRound(r, roster.Count).Result;
            previous = r;
        }
        if (result.Length != 0 && t.Closing != Closing.CollectiveResult ||
            result.Length == 0 && t.Closing == Closing.CollectiveResult)
            return "Closing must reflect the computed collective result.";
        if (t.Closing == Closing.Open && (t.Rounds.Length == MaxRounds || t.ClosingReason.Length != 0))
            return "Close explicitly at the round limit; an open case has no closure reason.";
        if (t.Closing != Closing.Open && !Text(t.ClosingReason, 4000))
            return "A closed case requires a recorded foundation.";
        return "";
    }

    public static TranscriptReport Evaluate(Transcript t)
    {
        var reports = t.Rounds.Select(r => EvaluateRound(r, t.Participants.Length)).ToArray();
        return new(Version, reports, reports[^1].Result, t.Closing);
    }

    public static RoundReport EvaluateRound(Round r, int people)
    {
        var ids = r.Alternatives.Select(a => a.Id).Order(StringComparer.Ordinal).ToArray();
        Assessment[] Assess(string[] options)
        {
            var total = options.Sum(id => r.Ballots.Where(b => !b.Abstains).Sum(b => Value(b, id)));
            return options.Select(id => new Assessment(id,
                r.Ballots.Where(b => !b.Abstains).Sum(b => Value(b, id)),
                people * MaxScore, total,
                r.Ballots.Count(b => !b.Abstains && Value(b, id) >= ApprovalScore), people,
                r.Ballots.Count(b => Top(b, options) == id),
                r.Objections.Count(o => o.AlternativeId == id && !o.Resolved &&
                    o.Kind is ObjectionKind.Ethical or ObjectionKind.Legal))).ToArray();
        }
        var a = Assess(ids);
        var lead = UniqueLeader(a, x => x.ScoreTotal);
        var qualified = a.Where(x => x.Id == lead && x.Approvals * 2 > people &&
            x.BlockingObjections == 0).Select(x => x.Id).ToArray();
        var lowest = a.Where(x => x.ScoreTotal == a.Min(y => y.ScoreTotal)).Select(x => x.Id).ToArray();
        var simulations = qualified.Length != 0 || ids.Length <= 2 ? [] :
            lowest.Select(id =>
            {
                var rest = ids.Where(x => x != id).ToArray();
                return new Counterfactual(id, Assess(rest), r.Ballots.Count(b => Top(b, rest) == ""));
            }).ToArray();
        return new(a, lowest, simulations, qualified, qualified.SingleOrDefault() ?? "",
            r.Ballots.Count(b => Top(b, ids) == ""), lead,
            StarLike(r, a), IrvLike(r, ids, people));
    }

    private static int Value(Ballot ballot, string id) => ballot.Scores.Single(s => s.AlternativeId == id).Value;
    // A tied or zero maximum contributes no unique first preference; never invent a transfer.
    private static string Top(Ballot b, string[] ids)
    {
        if (b.Abstains) return "";
        var max = ids.Max(id => Value(b, id));
        var top = ids.Where(id => Value(b, id) == max).ToArray();
        return max > 0 && top.Length == 1 ? top[0] : "";
    }
    private static string UniqueLeader(Assessment[] a, Func<Assessment, int> value)
    {
        var max = a.Max(value);
        var leaders = a.Where(x => value(x) == max).ToArray();
        return max > 0 && leaders.Length == 1 ? leaders[0].Id : "";
    }
    // Comparison variants, not official implementations: ties at cutoff/finish remain unresolved.
    private static string StarLike(Round r, Assessment[] a)
    {
        var sorted = a.OrderByDescending(x => x.ScoreTotal).ToArray();
        if (sorted.Length > 2 && sorted[1].ScoreTotal == sorted[2].ScoreTotal) return "";
        var x = sorted[0].Id; var y = sorted[1].Id;
        var xv = r.Ballots.Count(b => !b.Abstains && Value(b, x) > Value(b, y));
        var yv = r.Ballots.Count(b => !b.Abstains && Value(b, y) > Value(b, x));
        return xv == yv ? "" : xv > yv ? x : y;
    }
    private static string IrvLike(Round r, string[] ids, int people)
    {
        var remaining = ids;
        while (remaining.Length > 1)
        {
            var counts = remaining.Select(id => (Id: id, Count: r.Ballots.Count(b => Top(b, remaining) == id))).ToArray();
            var winner = counts.SingleOrDefault(x => x.Count * 2 > people);
            if (winner.Id is not null) return winner.Id;
            var low = counts.Where(x => x.Count == counts.Min(y => y.Count)).ToArray();
            if (low.Length != 1) return "";
            remaining = remaining.Where(id => id != low[0].Id).ToArray();
        }
        return r.Ballots.Count(b => Top(b, remaining) == remaining[0]) * 2 > people ? remaining[0] : "";
    }

    public static bool PreservesHistory(Transcript old, Transcript next)
    {
        if (old.Closing != Closing.Open)
            return JsonSerializer.Serialize(old, Json) == JsonSerializer.Serialize(next, Json);
        if (old.Question != next.Question || !old.Participants.SequenceEqual(next.Participants) ||
            next.Rounds.Length < old.Rounds.Length) return false;
        for (var i = 0; i < old.Rounds.Length; i++)
            if (JsonSerializer.Serialize(old.Rounds[i], Json) != JsonSerializer.Serialize(next.Rounds[i], Json))
                return false;
        return true;
    }

    private static bool Text(string? s, int max) => !string.IsNullOrWhiteSpace(s) && s.Length <= max;
    private static bool Optional(string? s, int max) => s is not null && s.Length <= max;
    private static bool Key(string? s) => Text(s, 64) && s!.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
    private static bool Unique(IEnumerable<string> x) => x.Distinct(StringComparer.Ordinal).Count() == x.Count();
}

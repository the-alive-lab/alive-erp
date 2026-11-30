using System.Text.Json;
using AliveErp.Grounding;
using AliveErp.Spaces;
using AliveErp.Spaces.Definitions;
using AliveErp.Work.Features;
using LanguageExt;
using Identity = AliveErp.Spaces.StatementContent.Identity;
using VSlices.Spaces.Laws;
using VSlices.Work.Laws;
using static AliveErp.Spaces.StatementContent;

var dir = Path.Combine(Path.GetTempPath(), "alive-erp-spec-" + Guid.NewGuid());
var identity = Guid.NewGuid();
var patrimony = Guid.NewGuid();
var initiative = Guid.NewGuid();
var decision = Guid.NewGuid();
var contribution = Guid.NewGuid();
var restricted = Guid.NewGuid();
var count = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new Exception("FAIL: " + description);
    Console.WriteLine("PASS: " + description);
    count++;
}
InstitutionalStatement.Input Input(StatementContent content, Disclosure visibility = Disclosure.Public,
    string note = "", string restriction = "") => new(content, visibility, "synthetic evidence", restriction, note);
async Task<SaveResult> Save(LocalJournal journal, Guid id, int revision, InstitutionalStatement.Input input) =>
    (await SaveStatement.Get(new(id, revision, input, "synthetic recording reason", "spec-operator"))
        .RunIO(journal).RunAsync()).Result;
async Task<PublicSnapshot> Public(LocalJournal journal) =>
    (await ReadPublicJournal.Get(new()).RunIO(journal).RunAsync()).Snapshot;

try
{
    var spaceViolations = SpaceModelingLaws.Inspect(typeof(InstitutionalStatement));
    Check(spaceViolations.Count == 0, "Space structural laws: " + string.Join("; ", spaceViolations));
    foreach (var feature in new[] { typeof(SaveStatement), typeof(ReadPublicJournal), typeof(ReadWorkspaceJournal) })
    {
        var violations = FeatureModelingLaws.Inspect(feature);
        Check(violations.Count == 0, feature.Name + " structural laws: " + string.Join("; ", violations));
    }
    using (var journal = new LocalJournal(dir, TimeProvider.System))
    {
        Check(await Save(journal, patrimony, 0, Input(new Patrimony("Proposed", 10000, PatrimonyStage.Proposed)))
            is SaveResult.Rejected, "Cannot register patrimony before identity");
        Check(await Save(journal, identity, 0, Input(new Identity("Synthetic Lab", ConstitutionStage.Constituted,
            "Purpose", "Principles", ""))) is SaveResult.Rejected, "Constituted requires evidence");
        Check(await Save(journal, identity, 0, Input(new Identity("Synthetic Lab", ConstitutionStage.Constituting,
            "Purpose", "Principles", ""))) is SaveResult.Accepted, "Register institutional identity");
        Check(await Save(journal, Guid.NewGuid(), 0, Input(new Identity("Duplicate", ConstitutionStage.Projected,
            "Purpose", "Principles", ""))) is SaveResult.Rejected, "Only one institution");
        Check(await Save(journal, patrimony, 0, Input(new Patrimony("Proposed", -1, PatrimonyStage.Proposed)))
            is SaveResult.Rejected, "Reject negative amount");
        Check(await Save(journal, patrimony, 0, Input(new Patrimony("Proposed", 10000, PatrimonyStage.Proposed)))
            is SaveResult.Accepted, "Register proposed 10000 CLP");
        var p = await Public(journal);
        Check(p.ProposedPatrimonyClp == 10000 && p.ReceivedPatrimonyClp == 0 && p.PublicCashBalanceClp == 0,
            "A proposal is not received cash");
        Check(await Save(journal, decision, 0, Input(new Decision(initiative, "Decision", "Reason", DecisionStage.Proposed)))
            is SaveResult.Rejected, "Reject missing initiative");
        Check(await Save(journal, initiative, 0, Input(new Initiative("Alive ERP (synthetic)", "Purpose", "Question", InitiativeStage.Active)))
            is SaveResult.Accepted, "Register initiative");
        Check(await Save(journal, decision, 0, Input(new Decision(initiative, "Decision", "Reason", DecisionStage.Proposed)))
            is SaveResult.Accepted, "Record decision as proposed");
        Check(await Save(journal, contribution, 0, Input(new Contribution(initiative, "Synthetic contributor", "Author", "Facilitation"),
            note: "PRIVATE_SENTINEL")) is SaveResult.Accepted, "Record attribution separate from support");
        Check(await Save(journal, restricted, 0, Input(new Movement("RESTRICTED_SENTINEL", 500, MovementDirection.Income),
            Disclosure.Restricted)) is SaveResult.Rejected, "Restriction requires justification");
        Check(await Save(journal, restricted, 0, Input(new Movement("RESTRICTED_SENTINEL", 500, MovementDirection.Income),
            Disclosure.Restricted, restriction: "REASON_SENTINEL")) is SaveResult.Accepted, "Restricted movement");
        p = await Public(journal);
        var json = JsonSerializer.Serialize(p);
        Check(!json.Contains("SENTINEL") && p.PublicCashBalanceClp == 0, "Public projection excludes private fields and amounts");
        Check(await Save(journal, patrimony, 1, Input(new Patrimony("Received", 10000, PatrimonyStage.Received)))
            is SaveResult.Accepted, "Record receipt as a new revision");
        Check(await Save(journal, patrimony, 1, Input(new Patrimony("Stale", 15000, PatrimonyStage.Received)))
            is SaveResult.Rejected, "Reject stale correction");
        Check(await Save(journal, patrimony, 2, Input(new Initiative("Wrong kind", "Purpose", "Question", InitiativeStage.Active)))
            is SaveResult.Rejected, "Reject type-changing correction");
        p = await Public(journal);
        Check(p.PublicCashBalanceClp == 10000 && p.ProposedPatrimonyClp == 0 &&
            p.History.Count(x => x.Id == patrimony) == 2, "Receipt and original proposal remain traceable");
        Check(await Save(journal, Guid.NewGuid(), 0, Input(new Movement("Public income", 1000, MovementDirection.Income)))
            is SaveResult.Accepted, "Register public income");
        Check(await Save(journal, Guid.NewGuid(), 0, Input(new Movement("Public expense", 250, MovementDirection.Expense)))
            is SaveResult.Accepted, "Register public expense");
        Check((await Public(journal)).PublicCashBalanceClp == 10750,
            "Cash projection includes received patrimony plus public income minus public expense");
        var otherInitiative = Guid.NewGuid();
        var movedContribution = Guid.NewGuid();
        Check(await Save(journal, otherInitiative, 0, Input(new Initiative("PRIVATE_INITIATIVE", "Purpose", "Question", InitiativeStage.Active),
            Disclosure.Restricted, restriction: "Protection")) is SaveResult.Accepted, "Create restricted initiative");
        Check(await Save(journal, movedContribution, 0, Input(new Contribution(initiative, "MOVED_CONTRIBUTION", "Author", "Support")))
            is SaveResult.Accepted, "Register publicly related contribution");
        Check((await Public(journal)).History.Any(x => x.Id == movedContribution), "Public contribution initially visible");
        Check(await Save(journal, movedContribution, 1, Input(new Contribution(otherInitiative, "MOVED_CONTRIBUTION", "Author", "Support")))
            is SaveResult.Accepted, "Correct contribution to restricted initiative");
        Check(!(await Public(journal)).History.Any(x => x.Id == movedContribution),
            "A currently hidden relationship suppresses the dependent record's entire history");
        Check(await Save(journal, initiative, 1, Input(new Initiative("Private initiative", "Purpose", "Question", InitiativeStage.Active),
            Disclosure.Restricted, restriction: "Protection")) is SaveResult.Accepted, "Restrict previously public initiative");
        p = await Public(journal);
        Check(!p.History.Any(x => x.Id == initiative || x.Id == decision || x.Id == contribution),
            "Restricted initiative and dependent records disappear from public history");
        try { using var second = new LocalJournal(dir, TimeProvider.System); Check(false, "Second writer refused"); }
        catch (IOException) { Check(true, "Second writer refused"); }
    }
    using (var reopened = new LocalJournal(dir, TimeProvider.System))
    {
        var history = (await ReadWorkspaceJournal.Get(new()).RunIO(reopened).RunAsync()).History;
        Check(history.Count(x => x.Id == patrimony) == 2 && history.Any(x => x.Data.PrivateNote == "PRIVATE_SENTINEL"),
            "Restart preserves both revisions and protected operational notes");
        Check((await Public(reopened)).PublicCashBalanceClp == 10750, "Restart preserves public derived balance");
    }
    await ExtendedSpecs.Run(Check);
    MechanismStudy.Run(Check);
    Console.WriteLine($"Passed {count} executable specifications.");
}
finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

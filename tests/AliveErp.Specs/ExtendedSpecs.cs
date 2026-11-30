using System.Text.Json;
using AliveErp.Grounding;
using AliveErp.Spaces;
using AliveErp.Spaces.Definitions;
using AliveErp.Spaces.Deliberation;
using AliveErp.Work.Features;
using LanguageExt;
using VSlices.Spaces.Laws;
using Identity = AliveErp.Spaces.StatementContent.Identity;
using static AliveErp.Spaces.StatementContent;

public static class ExtendedSpecs
{
    public static async Task Run(Action<bool, string> check)
    {
        var laws = SpaceModelingLaws.Inspect(typeof(DeliberationCase));
        check(laws.Count == 0, "DeliberationCase structural laws: " + string.Join("; ", laws));
        var first = Example.FirstRound();
        var report = Protocol.Evaluate(first);
        check(Protocol.Validate(first) == "" && report.Result == "" &&
            report.Rounds[0].Simulations.Length == 3, "Three equal participants, no majority, all tied exclusions simulated");
        check(report.Rounds[0].Simulations.All(s => s.Remaining.Sum(a => a.FirstPreferences) + s.UnassignedPeople == 3),
            "Counterfactuals preserve equal person weight");
        check(first.Rounds[0].Alternatives.Length == 3, "Counterfactual never deletes alternatives");
        var next = Example.Reformulate(first);
        check(Protocol.Validate(next) == "" && Protocol.PreservesHistory(first,next) &&
            Protocol.Evaluate(next).Result == "ab", "Reformulation with explicit lineage converges in second round");
        var rewritten = next with { Rounds = [first.Rounds[0] with { Deliberation = "invented retrospective reason" },next.Rounds[1]] };
        check(!Protocol.PreservesHistory(first,rewritten), "Completed round cannot be rewritten");
        var invalidBallots = first.Rounds[0].Ballots.ToArray();
        invalidBallots[1] = invalidBallots[0];
        check(Protocol.Validate(first with { Rounds = [first.Rounds[0] with { Ballots = invalidBallots }] }) != "",
            "Reject duplicate participant and missing roster ballot");
        check(Protocol.Validate(first with { Rounds = [first.Rounds[0] with { Ballots = [..first.Rounds[0].Ballots.Take(2)] }] }) != "",
            "Missing ballot is not implicit zero or abstention");
        var zero = first.Rounds[0].Ballots.Select(b => b with { Scores = b.Scores.Select(s => s with { Value = 0 }).ToArray() }).ToArray();
        check(Protocol.EvaluateRound(first.Rounds[0] with { Ballots = zero },3).UnassignedPeople == 3 &&
            Protocol.EvaluateRound(first.Rounds[0] with { Ballots = zero },3).Result == "",
            "Zero and tied ballots do not create votes by fiat");
        var abstained = new Ballot("p2",true,[],"Abstention declared");
        var r2 = next.Rounds[1];
        var ballots = new[] {r2.Ballots[0],abstained,r2.Ballots[2] with { Scores = [new("ab",3),new("c",5)] }};
        check(Protocol.EvaluateRound(r2 with { Ballots = ballots },3).Result == "",
            "Abstention remains in denominator and one approval cannot decide");
        var objection = new Objection("p3","ab",ObjectionKind.Ethical,"Synthetic ethical concern",false,"");
        var blocked = next with { Rounds = [first.Rounds[0],r2 with { Objections = [objection] }], Closing = Closing.Open, ClosingReason = "" };
        check(Protocol.Validate(blocked) == "" && Protocol.Evaluate(blocked).Result == "", "Blocking objection prevents result despite score and support");
        var cleared = blocked with { Rounds = [..blocked.Rounds,r2 with { Deliberation = "Consider concern",
            Objections = [objection with { Resolved = true, Resolution = "Synthetic recorded resolution" }] }],
            Closing = Closing.CollectiveResult, ClosingReason = "Reason recorded" };
        check(Protocol.Validate(cleared) == "" && Protocol.Evaluate(cleared).Result == "ab", "Resolution preserves objection and allows later result");
        check(Protocol.Validate(cleared with { Rounds = [..blocked.Rounds,r2 with { Deliberation = "Ignore concern" }] }) != "",
            "Unresolved objection cannot silently vanish for continuing alternative");
        var noAgreement = first with { Closing = Closing.NoAgreement, ClosingReason = "No acceptable alternative" };
        check(Protocol.Validate(noAgreement) == "" && Protocol.Evaluate(noAgreement).Result == "", "Explicit termination without agreement");
        var longCase = first with { Rounds = [first.Rounds[0], ..Enumerable.Repeat(first.Rounds[0] with { Deliberation = "Discussed again" },Protocol.MaxRounds-1)] };
        check(Protocol.Validate(longCase) != "" && Protocol.Validate(longCase with { Closing=Closing.NoAgreement, ClosingReason="Limit reached" }) == "",
            "Round limit requires explicit closure");

        var dir = Path.Combine(Path.GetTempPath(),"alive-erp-extended-" + Guid.NewGuid());
        var institution = Guid.NewGuid(); var identity=Guid.NewGuid(); var author=Guid.NewGuid(); var alternativeAuthor=Guid.NewGuid();
        var thirdParty=Guid.NewGuid(); var initiative=Guid.NewGuid(); var proposal=Guid.NewGuid();
        var realization=Guid.NewGuid(); var second=Guid.NewGuid(); var claim=Guid.NewGuid(); var claim2=Guid.NewGuid();
        var transfer=Guid.NewGuid(); var onward=Guid.NewGuid(); var credit=Guid.NewGuid(); var license=Guid.NewGuid();
        var allocation=Guid.NewGuid(); var delib=Guid.NewGuid(); var ratification=Guid.NewGuid();
        var date = new DateOnly(2025,1,1);
        RightsTransfer intent = new(claim,author,institution,4000,TransferStage.Intended,date,0,"Subject to formalization","");
        RightsTransfer effective = intent with { Stage=TransferStage.Effective,ActOrder=1,Instrument="synthetic instrument" };
        try
        {
            using (var j = new LocalJournal(dir,TimeProvider.System))
            {
                async Task<bool> Save(Guid id, int rev, StatementContent c, Disclosure disclosure=Disclosure.Public) =>
                    (await SaveStatement.Get(new(id,rev,new(c,disclosure,"synthetic evidence",
                        disclosure==Disclosure.Restricted ? "synthetic protection" : "",""),
                        "synthetic reason","spec-operator")).RunIO(j).RunAsync()).Result is SaveResult.Accepted;
                async Task<PublicSnapshot> Public() => (await ReadPublicJournal.Get(new()).RunIO(j).RunAsync()).Snapshot;
                check(await Save(identity,0,new Identity("Synthetic Lab",ConstitutionStage.Constituting,"Purpose","Principles","")), "Prefundational synthetic identity");
                check(await Save(institution,0,new Party("Synthetic Lab",PartyKind.Institution)), "Institutional party reference");
                check(await Save(author,0,new Party("Synthetic founder",PartyKind.Person)) &&
                    await Save(alternativeAuthor,0,new Party("Synthetic other contributor",PartyKind.Person)) &&
                    await Save(thirdParty,0,new Party("Third party resource owner",PartyKind.Organization)), "Independent parties");
                check(await Save(proposal,0,new Proposal(author,"Proposal","Purpose","Question",ProposalStage.Submitted)) &&
                    await Save(initiative,0,new Initiative("Initiative","Purpose","Question",InitiativeStage.Active)), "Proposal and initiative distinct");
                check(!await Save(Guid.NewGuid(),0,new Admission(proposal,initiative,"Reason")), "Unaccepted proposal cannot be admitted");
                check(await Save(proposal,1,new Proposal(author,"Proposal","Purpose","Question",ProposalStage.Accepted)) &&
                    await Save(Guid.NewGuid(),0,new Admission(proposal,initiative,"Independent reason")), "Accepted proposal linked through admission");
                check(await Save(Guid.NewGuid(),0,new Participation(initiative,author,"Researcher","Independent collaborator")), "Participation is distinct from ownership");
                check(await Save(realization,0,new Realization(initiative,"Original","synthetic output")) &&
                    await Save(second,0,new Realization(initiative,"Alternative","synthetic alternative output")), "Multiple realizations under one initiative");
                check(await Save(credit,0,new MeritAttribution(realization,author,"Authorship","Original merit")) &&
                    await Save(Guid.NewGuid(),0,new MeritAttribution(second,alternativeAuthor,"Authorship","Alternative merit")), "Merit attached to each realization");
                check(await Save(claim,0,new RightsClaim(realization,author,"Reproduction","source code",10000)) &&
                    await Save(claim2,0,new RightsClaim(second,alternativeAuthor,"Reproduction","source code",10000)), "Distinct rights holders before support");
                check(!await Save(Guid.NewGuid(),0,new RightsClaim(realization,alternativeAuthor," reproduction ","SOURCE CODE",1)), "Reject overallocated identical scope");
                check(await Save(license,0,new License(realization,"MIT (synthetic)","source code","synthetic license reference")), "Independent existing license");
                check(await Save(Guid.NewGuid(),0,new Stewardship(realization,thirdParty,"Maintain documentation",StewardshipStage.Active)), "Stewardship without ownership");
                check(!await Save(Guid.NewGuid(),0,new Allocation(initiative,thirdParty,institution,"Compute","10 hours",AllocationStage.Facilitated)),
                    "Conceptual prefundational facilitation is not actual despite third-party owner");
                check(await Save(allocation,0,new Allocation(initiative,thirdParty,institution,"Compute","10 hours",AllocationStage.Proposed)), "Proposed third-party resource");
                check(await Save(Guid.NewGuid(),0,new Allocation(initiative,thirdParty,thirdParty,"Alternative support","2 hours",AllocationStage.Facilitated)), "Alternative can receive support without transfer");
                check(await Save(transfer,0,intent) && (await Public()).ReportedHoldings.Single(h=>h.ClaimId==claim).HolderId==author,
                    "Founder intent leaves rights and cash unchanged");
                check(!await Save(transfer,1,effective), "Reject effective transfer to unconstituted institution");
                check(!await Save(Guid.NewGuid(),0,new RightsClaim(realization,institution,"Adaptation","source code",100)), "Reject initial institutional holding before constitution");
                check(await Save(delib,0,new DeliberationRecord("Synthetic deliberation",Example.Serialize(first))), "Persist first deliberation round");
                check(!await Save(ratification,0,new Ratification(delib,"a",date,"synthetic instrument")), "Reject prefundational ratification and simulated result");
                check(await Save(delib,1,new DeliberationRecord("Synthetic deliberation",Example.Serialize(next))), "Append second round through Work");
                var pub=await Public();
                check(pub.Current.Single(x=>x.Id==delib).Deliberation!.Report.Result=="ab" &&
                    pub.History.Count(x=>x.Id==delib)==2 && pub.PublicCashBalanceClp==0, "Replay from public transcript; no cash effect");
                check(!await Save(delib,2,new DeliberationRecord("Synthetic deliberation",Example.Serialize(rewritten))), "Reject rewritten closed transcript");
                check(await Save(identity,1,new Identity("Synthetic Lab",ConstitutionStage.Constituted,"Purpose","Principles","synthetic constitution")), "Separate synthetic constitution assertion");
                check(await Save(allocation,1,new Allocation(initiative,thirdParty,institution,"Compute","10 hours",AllocationStage.Facilitated)), "Facilitated resources after recorded constitution");
                check(await Save(transfer,1,effective), "Record effective partial transfer after constitution");
                var holdings=(await Public()).ReportedHoldings.Where(x=>x.ClaimId==claim).ToArray();
                check(holdings.Any(x=>x.HolderId==author && x.BasisPoints==6000) &&
                    holdings.Any(x=>x.HolderId==institution && x.BasisPoints==4000), "Shared holding derives from effective transfer");
                check((await Public()).Current.Any(x=>x.Id==credit) && (await Public()).Current.Any(x=>x.Id==license),
                    "Transfer preserves original merit and existing license");
                check(!await Save(Guid.NewGuid(),0,new RightsTransfer(claim,author,institution,6001,TransferStage.Effective,date,2,"","synthetic")),
                    "Reject transfer exceeding recorded holding");
                var secondTransfer = new RightsTransfer(claim,institution,alternativeAuthor,1000,TransferStage.Effective,date,2,"","synthetic");
                check(!await Save(onward,0,secondTransfer with { ActOrder=1 }), "Reject duplicate same-day order");
                check(await Save(onward,0,secondTransfer), "Second same-day transfer follows declared order");
                check(!await Save(Guid.NewGuid(),0,new Publication(realization,"Knowledge",PublicationStage.TemporarilyRestricted,"","Reason","")),
                    "Temporary publication restriction requires review date");
                check(await Save(Guid.NewGuid(),0,new Publication(realization,"Knowledge",PublicationStage.TemporarilyRestricted,"","Reason","2027-01-01")),
                    "Temporary restriction documented");
                check(await Save(Guid.NewGuid(),0,new Publication(second,"Alternative knowledge",PublicationStage.Available,"synthetic URI","","")),
                    "Publication independent of rights");
                check(!await Save(ratification,0,new Ratification(delib,"a",date,"synthetic instrument")), "Wrong alternative cannot be ratified");
                check(await Save(ratification,0,new Ratification(delib,"ab",date,"synthetic instrument")), "Separate recorded formal ratification");
                check(await Save(transfer,2,effective,Disclosure.Restricted), "Restriction correction preserves act order and does not invalidate onward transfer");
                pub=await Public();
                check(!pub.ReportedHoldings.Any(x=>x.ClaimId==claim) && pub.ReportedHoldings.Any(x=>x.ClaimId==claim2) &&
                    !pub.History.Any(x=>x.Id==transfer), "Suppress incomplete public holding chain, retain independent realization");
                check(await Save(realization,1,new Realization(initiative,"Original","synthetic output"),Disclosure.Restricted), "Restrict realization");
                pub=await Public();
                check(!pub.Current.Any(x=>x.Id==claim || x.Id==credit || x.Id==onward || x.Id==license) &&
                    !JsonSerializer.Serialize(pub).Contains(claim.ToString()), "Transitive confidentiality of protected realization");
                check(await Save(delib,2,new DeliberationRecord("Synthetic deliberation",Example.Serialize(next)),Disclosure.Restricted),
                    "Restrict deliberation without rewriting history");
                check(!(await Public()).History.Any(x=>x.Id==delib || x.Id==ratification), "Ratification hides with restricted underlying deliberation");
            }
            using(var j = new LocalJournal(dir,TimeProvider.System))
            {
                var journal=(await ReadWorkspaceJournal.Get(new()).RunIO(j).RunAsync()).History;
                check(LifecycleRules.TryHoldings(JournalRules.Current(journal),out var h,out _) &&
                    h.Any(x=>x.ClaimId==claim && x.HolderId==institution && x.BasisPoints==3000) &&
                    h.Any(x=>x.ClaimId==claim && x.HolderId==alternativeAuthor && x.BasisPoints==1000),
                    "Reopen reconstructs holdings after corrections and restriction");
                check(journal.Count(x=>x.Id==delib)==3 && journal.Count(x=>x.Id==transfer)==3, "Reopen preserves extended histories");
            }
        }
        finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
    }
}

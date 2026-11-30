namespace AliveErp.Spaces;

// Input alternatives: these are proposals, not accepted semantic values.
// A statement becomes valid only through InstitutionalStatement.Transform.
public enum ConstitutionStage { Projected, Constituting, Constituted }
public enum PatrimonyStage { Proposed, Received }
public enum DecisionStage { Proposed, Adopted }
public enum InitiativeStage { Proposed, Active, Completed }
public enum MovementDirection { Income, Expense }
public enum Disclosure { Public, Restricted }

public enum PartyKind { Person, Organization, Institution }
public enum ProposalStage { Submitted, Accepted, Declined }
public enum AllocationStage { Proposed, Authorized, Facilitated }
public enum TransferStage { Intended, Effective, Withdrawn }
public enum StewardshipStage { Proposed, Active, Ended }
public enum PublicationStage { Committed, Available, TemporarilyRestricted, JustifiablyRestricted }

public abstract record StatementContent
{
    private StatementContent() { }
    public sealed record Identity(string Name, ConstitutionStage Stage, string Purpose,
        string Principles, string LegalEvidence) : StatementContent;
    public sealed record Patrimony(string Source, long AmountClp, PatrimonyStage Stage)
        : StatementContent;
    public sealed record Movement(string Concept, long AmountClp, MovementDirection Direction)
        : StatementContent;
    public sealed record Initiative(string Name, string Purpose, string Question, InitiativeStage Stage)
        : StatementContent;
    public sealed record Decision(Guid InitiativeId, string Title, string Foundation, DecisionStage Stage)
        : StatementContent;
    public sealed record Contribution(Guid InitiativeId, string Contributor, string Attribution,
        string InstitutionalSupport) : StatementContent;

    // Lifecycle declarations do not perform or certify a legal act.
    public sealed record Party(string Name, PartyKind Type) : StatementContent;
    public sealed record Proposal(Guid SubmitterId, string Title, string Purpose,
        string Question, ProposalStage Stage) : StatementContent;
    public sealed record Admission(Guid ProposalId, Guid InitiativeId, string Foundation) : StatementContent;
    public sealed record Realization(Guid InitiativeId, string Title, string OutputReference) : StatementContent;
    public sealed record MeritAttribution(Guid RealizationId, Guid PartyId, string Role, string Merit) : StatementContent;
    public sealed record Participation(Guid InitiativeId, Guid ParticipantId, string Role, string Relationship) : StatementContent;
    public sealed record Allocation(Guid InitiativeId, Guid OwnerId, Guid FacilitatorId, string Resource, string Quantity,
        AllocationStage Stage) : StatementContent;
    // Basis points describe a recorded share of the precisely identified right and scope.
    public sealed record RightsClaim(Guid RealizationId, Guid HolderId, string Right, string Scope,
        int BasisPoints) : StatementContent;
    public sealed record RightsTransfer(Guid ClaimId, Guid FromId, Guid ToId, int BasisPoints,
        TransferStage Stage, DateOnly Date, int ActOrder, string Conditions, string Instrument) : StatementContent;
    public sealed record License(Guid RealizationId, string Name, string Scope, string Reference) : StatementContent;
    public sealed record Stewardship(Guid RealizationId, Guid StewardId, string Responsibility,
        StewardshipStage Stage) : StatementContent;
    public sealed record Publication(Guid RealizationId, string Knowledge, PublicationStage Stage,
        string Location, string Conditions, string ReviewDate) : StatementContent;
    public sealed record DeliberationRecord(string Title, string TranscriptJson) : StatementContent;
    public sealed record Ratification(Guid DeliberationId, string AlternativeId, DateOnly Date,
        string Instrument) : StatementContent;

    public string Kind => this switch
    {
        Identity => "identity", Patrimony => "patrimony", Movement => "movement",
        Initiative => "initiative", Decision => "decision", Contribution => "contribution",
        Party => "party", Proposal => "proposal", Admission => "admission",
        Realization => "realization", MeritAttribution => "attribution", Participation => "participation", Allocation => "allocation",
        RightsClaim => "rights-claim", RightsTransfer => "rights-transfer", License => "license",
        Stewardship => "stewardship", Publication => "publication",
        DeliberationRecord => "deliberation", Ratification => "ratification",
        _ => throw new InvalidOperationException("Unknown statement content")
    };
}

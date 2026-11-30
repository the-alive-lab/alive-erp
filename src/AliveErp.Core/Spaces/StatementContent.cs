namespace AliveErp.Spaces;

// Input alternatives: these are proposals, not accepted semantic values.
// A statement becomes valid only through InstitutionalStatement.Transform.
public enum ConstitutionStage { Projected, Constituting, Constituted }
public enum PatrimonyStage { Proposed, Received }
public enum DecisionStage { Proposed, Adopted }
public enum InitiativeStage { Proposed, Active, Completed }
public enum MovementDirection { Income, Expense }
public enum Disclosure { Public, Restricted }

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

    public string Kind => this switch
    {
        Identity => "identity", Patrimony => "patrimony", Movement => "movement",
        Initiative => "initiative", Decision => "decision", Contribution => "contribution",
        _ => throw new InvalidOperationException("Unknown statement content")
    };
}

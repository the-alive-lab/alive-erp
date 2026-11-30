using LanguageExt;
using Identity = AliveErp.Spaces.StatementContent.Identity;
using LanguageExt.Common;
using VSlices.Spaces;
using VSlices.Spaces.Traits;
using static AliveErp.Spaces.StatementContent;

namespace AliveErp.Spaces.Definitions;

/// <summary>A validated institutional assertion, not proof of the underlying real-world event.</summary>
public sealed record InstitutionalStatement :
    DiscreteSpace<InstitutionalStatement>,
    Transformable<InstitutionalStatement.Input, InstitutionalStatement>
{
    public sealed record Input(StatementContent Content, Disclosure Disclosure,
        string Evidence, string RestrictionReason, string PrivateNote);
    private InstitutionalStatement(Input data) => Data = data;
    public Input Data { get; }

    public static Fin<InstitutionalStatement> Transform(Input input)
    {
        if (input is null || input.Content is null)
            return Fail("Statement content is required.");
        if (!Enum.IsDefined(input.Disclosure) || !Text(input.Evidence, 4000))
            return Fail("Disclosure and an evidence reference are required.");
        if (!Optional(input.PrivateNote, 4000) || !Optional(input.RestrictionReason, 4000))
            return Fail("Invalid private note or restriction reason.");
        if (input.Disclosure == Disclosure.Restricted && !Text(input.RestrictionReason, 4000))
            return Fail("A restricted statement requires a reason.");
        if (input.Disclosure == Disclosure.Public && input.RestrictionReason.Length != 0)
            return Fail("A public statement cannot have a restriction reason.");

        if (input.Content is DeliberationRecord d)
            return !Text(d.Title, 200) ? Fail("Deliberation title required.") :
                DeliberationCase.Transform(new(d.TranscriptJson)).Match(
                    Succ: accepted => Fin.Succ(new InstitutionalStatement(input with
                    {
                        Content = d with { TranscriptJson = accepted.CanonicalJson }
                    })),
                    Fail: error => Fin.Fail<InstitutionalStatement>(error));

        var valid = input.Content switch
        {
            Identity x => Text(x.Name, 200) && Enum.IsDefined(x.Stage) &&
                Text(x.Purpose, 4000) && Text(x.Principles, 4000) &&
                Optional(x.LegalEvidence, 4000) &&
                (x.Stage != ConstitutionStage.Constituted || Text(x.LegalEvidence, 4000)),
            Patrimony x => Text(x.Source, 200) && x.AmountClp > 0 && Enum.IsDefined(x.Stage),
            Movement x => Text(x.Concept, 200) && x.AmountClp > 0 && Enum.IsDefined(x.Direction),
            Initiative x => Text(x.Name, 200) && Text(x.Purpose, 4000) &&
                Text(x.Question, 4000) && Enum.IsDefined(x.Stage),
            Decision x => x.InitiativeId != Guid.Empty && Text(x.Title, 200) &&
                Text(x.Foundation, 4000) && Enum.IsDefined(x.Stage),
            Contribution x => x.InitiativeId != Guid.Empty && Text(x.Contributor, 200) &&
                Text(x.Attribution, 4000) && Optional(x.InstitutionalSupport, 4000),
            _ => LifecycleRules.Valid(data: input.Content)
        };
        return valid ? Fin.Succ(new InstitutionalStatement(input)) :
            Fail("Invalid or incomplete fields for this statement type.");
    }

    private static bool Text(string? s, int max) => !string.IsNullOrWhiteSpace(s) && s.Length <= max;
    private static bool Optional(string? s, int max) => s is not null && s.Length <= max;
    private static Fin<InstitutionalStatement> Fail(string message) =>
        Fin.Fail<InstitutionalStatement>(Error.New(message));
}

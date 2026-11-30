using LanguageExt;
using LanguageExt.Common;
using System.Text.Json;
using VSlices.Spaces;
using VSlices.Spaces.Traits;
using AliveErp.Spaces.Deliberation;

namespace AliveErp.Spaces.Definitions;

// Canonical immutable representation; parsed arrays are fresh copies, never backing state.
public sealed record DeliberationCase : DiscreteSpace<DeliberationCase>,
    Transformable<DeliberationCase.Input, DeliberationCase>
{
    public sealed record Input(string TranscriptJson);
    private DeliberationCase(string canonicalJson) => CanonicalJson = canonicalJson;
    public string CanonicalJson { get; }
    public Transcript Read() => JsonSerializer.Deserialize<Transcript>(CanonicalJson, Protocol.Json)!;
    public TranscriptReport Evaluate() => Protocol.Evaluate(Read());

    public static Fin<DeliberationCase> Transform(Input input)
    {
        if (input is null) return Fin.Fail<DeliberationCase>(Error.New("Transcript required."));
        if (!Protocol.TryRead(input.TranscriptJson, out var t, out var error) || t is null)
            return Fin.Fail<DeliberationCase>(Error.New(error));
        return Fin.Succ(new DeliberationCase(JsonSerializer.Serialize(t, Protocol.Json)));
    }
}

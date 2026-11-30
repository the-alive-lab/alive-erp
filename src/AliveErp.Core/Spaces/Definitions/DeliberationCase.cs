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

    public static Fin<DeliberationCase> Transform(Input input) =>
        input is not null && Protocol.TryRead(input.TranscriptJson, out var t, out _) && t is not null
            ? Fin.Succ(new DeliberationCase(JsonSerializer.Serialize(t, Protocol.Json)))
            : Fin.Fail<DeliberationCase>(Error.New(input is null ? "Transcript required." :
                Protocol.TryRead(input.TranscriptJson, out _, out var error) ? "Invalid transcript." : error));
}

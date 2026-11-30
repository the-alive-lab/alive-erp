using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using AliveErp.Spaces;
using AliveErp.Spaces.Deliberation;
using static AliveErp.Spaces.StatementContent;

namespace AliveErp.Web;

public sealed record LifecycleField(string Key, string Label, string Control = "text",
    string ReferenceKind = "", string[]? Options = null, bool Required = true);

public static class LifecycleForm
{
    public static readonly string[] Kinds = ["party", "proposal", "admission", "realization",
        "attribution", "participation", "allocation", "rights-claim", "rights-transfer", "license", "stewardship",
        "publication", "deliberation", "ratification"];
    private static readonly JsonSerializerOptions Json = CreateJson();
    private static JsonSerializerOptions CreateJson()
    {
        var o = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        o.Converters.Add(new JsonStringEnumConverter());
        return o;
    }
    public static string Label(string kind) => kind switch
    {
        "party" => "Persona / organización", "proposal" => "Propuesta", "admission" => "Admisión de propuesta",
        "realization" => "Realización", "attribution" => "Atribución de mérito", "participation" => "Participación en iniciativa", "allocation" => "Asignación de recursos",
        "rights-claim" => "Titularidad inicial declarada", "rights-transfer" => "Cesión de derechos",
        "license" => "Licencia", "stewardship" => "Custodia", "publication" => "Publicación de conocimiento",
        "deliberation" => "Deliberación colectiva", "ratification" => "Ratificación formal declarada", _ => kind
    };
    private static LifecycleField Ref(string key, string label, string kind) => new(key, label, "ref", kind);
    private static LifecycleField Choice<T>(string key, string label) where T : struct, Enum =>
        new(key, label, "select", Options: Enum.GetNames<T>());
    private static LifecycleField Area(string key, string label, bool required = true) =>
        new(key, label, "textarea", Required: required);
    public static LifecycleField[] Fields(string kind) => kind switch
    {
        "party" => [new("name", "Nombre publicable o seudónimo"), Choice<PartyKind>("type", "Naturaleza")],
        "proposal" => [Ref("submitterId", "Proponente", "party"), new("title", "Título"),
            Area("purpose", "Propósito"), Area("question", "Pregunta"), Choice<ProposalStage>("stage", "Estado")],
        "admission" => [Ref("proposalId", "Propuesta aceptada", "proposal"),
            Ref("initiativeId", "Iniciativa registrada", "initiative"), Area("foundation", "Fundamento de admisión")],
        "realization" => [Ref("initiativeId", "Iniciativa", "initiative"), new("title", "Título de la realización"),
            Area("outputReference", "Referencia al resultado / artefacto")],
        "attribution" => [Ref("realizationId", "Realización", "realization"), Ref("partyId", "Contribuyente", "party"),
            new("role", "Rol (autoría, revisión, etc.)"), Area("merit", "Contribución efectiva / mérito")],
        "participation" => [Ref("initiativeId", "Iniciativa", "initiative"), Ref("participantId", "Participante", "party"),
            new("role", "Rol"), Area("relationship", "Relación y responsabilidades")],
        "allocation" => [Ref("initiativeId", "Iniciativa", "initiative"), Ref("ownerId", "Titular del recurso", "party"),
            Ref("facilitatorId", "Facilitador", "party"),
            new("resource", "Recurso"), new("quantity", "Cantidad y unidad"), Choice<AllocationStage>("stage", "Estado")],
        "rights-claim" => [Ref("realizationId", "Realización", "realization"), Ref("holderId", "Titular inicial declarado", "party"),
            new("right", "Derecho patrimonial específico"), Area("scope", "Alcance exacto"),
            new("basisPoints", "Participación (10000 = 100%)", "number")],
        "rights-transfer" => [Ref("claimId", "Derecho declarado", "rights-claim"),
            Ref("fromId", "Cedente", "party"), Ref("toId", "Cesionario", "party"),
            new("basisPoints", "Participación (10000 = 100%)", "number"),
            Choice<TransferStage>("stage", "Estado"),
            new("date", "Fecha de declaración o acto", "date"),
            new("actOrder", "Orden del acto en esa fecha (0 para intención o retirada)", "number"),
            Area("conditions", "Condiciones", false), Area("instrument", "Instrumento (solo acto efectivo declarado)", false)],
        "license" => [Ref("realizationId", "Realización", "realization"), new("name", "Licencia"),
            Area("scope", "Alcance"), Area("reference", "Referencia / texto de licencia")],
        "stewardship" => [Ref("realizationId", "Realización", "realization"), Ref("stewardId", "Custodio", "party"),
            Area("responsibility", "Responsabilidad y alcance"), Choice<StewardshipStage>("stage", "Estado")],
        "publication" => [Ref("realizationId", "Realización", "realization"), Area("knowledge", "Conocimiento"),
            Choice<PublicationStage>("stage", "Estado"), Area("location", "Ubicación pública", false),
            Area("conditions", "Condiciones / justificación", false),
            new("reviewDate", "Fecha de revisión (restricción temporal)", "date", Required: false)],
        "deliberation" => [new("title", "Título"),
            new("transcriptJson", "Expediente versionado JSON (protocolo experimental 0.1)", "transcript")],
        "ratification" => [Ref("deliberationId", "Deliberación cerrada", "deliberation"),
            new("alternativeId", "Identificador de alternativa resultante"), new("date", "Fecha del acto", "date"),
            Area("instrument", "Referencia al instrumento formal")],
        _ => []
    };

    public static StatementContent? Parse(IFormCollection form)
    {
        string F(string k) => form[k].ToString();
        Guid Id(string k) => Guid.TryParse(F(k), out var id) ? id : Guid.Empty;
        int Share() => int.TryParse(F("basisPoints"), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0;
        int Order() => int.TryParse(F("actOrder"), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : -1;
        DateOnly Date() => DateOnly.TryParseExact(F("date"), "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var d) ? d : default;
        bool EnumValue<T>(string k, out T x) where T : struct, Enum =>
            Enum.TryParse(F(k), false, out x) && Enum.IsDefined(x);
        return F("kind") switch
        {
            "party" when EnumValue<PartyKind>("type", out var type) => new Party(F("name"), type),
            "proposal" when EnumValue<ProposalStage>("stage", out var stage) =>
                new Proposal(Id("submitterId"), F("title"), F("purpose"), F("question"), stage),
            "admission" => new Admission(Id("proposalId"), Id("initiativeId"), F("foundation")),
            "realization" => new Realization(Id("initiativeId"), F("title"), F("outputReference")),
            "attribution" => new MeritAttribution(Id("realizationId"), Id("partyId"), F("role"), F("merit")),
            "participation" => new Participation(Id("initiativeId"), Id("participantId"), F("role"), F("relationship")),
            "allocation" when EnumValue<AllocationStage>("stage", out var stage) =>
                new Allocation(Id("initiativeId"), Id("ownerId"), Id("facilitatorId"), F("resource"), F("quantity"), stage),
            "rights-claim" => new RightsClaim(Id("realizationId"), Id("holderId"), F("right"), F("scope"), Share()),
            "rights-transfer" when EnumValue<TransferStage>("stage", out var stage) =>
                new RightsTransfer(Id("claimId"), Id("fromId"), Id("toId"), Share(), stage, Date(), Order(), F("conditions"), F("instrument")),
            "license" => new License(Id("realizationId"), F("name"), F("scope"), F("reference")),
            "stewardship" when EnumValue<StewardshipStage>("stage", out var stage) =>
                new Stewardship(Id("realizationId"), Id("stewardId"), F("responsibility"), stage),
            "publication" when EnumValue<PublicationStage>("stage", out var stage) =>
                new Publication(Id("realizationId"), F("knowledge"), stage, F("location"), F("conditions"), F("reviewDate")),
            "deliberation" => new DeliberationRecord(F("title"), F("transcriptJson")),
            "ratification" => new Ratification(Id("deliberationId"), F("alternativeId"), Date(), F("instrument")),
            _ => null
        };
    }

    public static EditorValues Summary(StatementContent content)
    {
        var summary = LifecycleRules.Describe(content);
        return new(summary.Title, summary.Detail, Status: summary.Status);
    }
    public static Dictionary<string, string> Values(StatementContent? content)
    {
        if (content is null) return [];
        var data = JsonSerializer.SerializeToElement(content, content.GetType(), Json);
        return data.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.ToString());
    }
    public static string PrettyTranscript(string value)
    {
        using var doc = JsonDocument.Parse(value);
        return JsonSerializer.Serialize(doc.RootElement, new JsonSerializerOptions { WriteIndented = true });
    }
}

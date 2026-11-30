using AliveErp.Grounding;
using AliveErp.Spaces;
using AliveErp.Work.Features;
using LanguageExt;
using Identity = AliveErp.Spaces.StatementContent.Identity;
using static AliveErp.Spaces.StatementContent;

namespace AliveErp.Web;
public sealed record DemoMode(bool Enabled);
public static class DemoSeed
{
    public static async Task EnsureAsync(LocalJournal store)
    {
        var existing = await ReadWorkspaceJournal.Get(new()).RunIO(store).RunAsync();
        if (existing.History.Count != 0) return;
        var initiative = Guid.NewGuid();
        var rows = new (Guid Id, StatementContent Content)[]
        {
            (Guid.NewGuid(), new Identity("Alive Lab — DEMOSTRACIÓN", ConstitutionStage.Constituting,
                "Hacer del mundo un lugar mejor.", "Apertura, auditabilidad, independencia intelectual y atribución legítima.", "")),
            (Guid.NewGuid(), new Patrimony("Aporte fundacional propuesto (simulado)", 10000, PatrimonyStage.Proposed)),
            (initiative, new Initiative("Alive ERP (demostración)", "Administración institucional abierta.",
                "¿Cómo representar y verificar información institucional sin depender de informes manuales?", InitiativeStage.Active)),
            (Guid.NewGuid(), new Decision(initiative, "Explorar ERP transparente", "Escenario ficticio de decisión.", DecisionStage.Proposed)),
            (Guid.NewGuid(), new Contribution(initiative, "Contribuyente ficticio", "Ejemplo de autoría técnica",
                "Ejemplo de facilitación institucional"))
        };
        foreach (var row in rows)
        {
            var result = await SaveStatement.Get(new(row.Id, 0, new(row.Content, Disclosure.Public,
                "EVIDENCIA SINTÉTICA — no constituye registro institucional", "", ""),
                "Escenario de demostración", "demo-seed")).RunIO(store).RunAsync();
            if (result.Result is not SaveResult.Accepted)
                throw new InvalidOperationException("Demo seed was rejected.");
        }
    }
}

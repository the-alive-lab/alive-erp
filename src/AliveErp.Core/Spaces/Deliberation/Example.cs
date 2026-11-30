using System.Text.Json;
namespace AliveErp.Spaces.Deliberation;

public static class Example
{
    public static Transcript FirstRound()
    {
        Alternative[] options = [
            new("a", 1, "Priorizar A", "Primer enfoque experimental", []),
            new("b", 1, "Priorizar B", "Segundo enfoque experimental", []),
            new("c", 1, "Priorizar C", "Tercer enfoque experimental", [])];
        Participant[] participants = [new("p1", "Persona sintética 1"),
            new("p2", "Persona sintética 2"), new("p3", "Persona sintética 3")];
        return new(Protocol.Version, "Escenario sintético: ¿qué enfoque explorar primero?", participants,
            [new(options, [
                new("p1", false, [new("a",5),new("b",3),new("c",0)], ""),
                new("p2", false, [new("a",0),new("b",5),new("c",3)], ""),
                new("p3", false, [new("a",3),new("b",0),new("c",5)], "")
            ], [], "")], Closing.Open, "");
    }

    public static Transcript Reformulate(Transcript first)
    {
        var round = new Round(
            [new("ab",1,"Combinar A y B","Propuesta nueva tras examinar los contrafactuales",["a","b"]),
             new("c",1,"Priorizar C","Tercer enfoque experimental",[])],
            [new("p1",false,[new("ab",5),new("c",1)],""),
             new("p2",false,[new("ab",4),new("c",3)],""),
             new("p3",false,[new("ab",4),new("c",5)],"Se incorporó la preocupación original")],
            [], "Se examinan los empates de mínima puntuación y se formula una opción combinada.");
        return first with { Rounds = [..first.Rounds, round], Closing = Closing.CollectiveResult,
            ClosingReason = "La alternativa combinada tiene mayor puntuación y respaldo suficiente." };
    }
    public static string Serialize(Transcript t) => JsonSerializer.Serialize(t, Protocol.Json);
}

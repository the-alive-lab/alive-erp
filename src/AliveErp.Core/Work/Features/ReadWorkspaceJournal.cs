using System.Runtime.CompilerServices;
using LanguageExt;
using VSlices.Work;
using AliveErp.Spaces;

namespace AliveErp.Work.Features;

public sealed class ReadWorkspaceJournal : Feature<ReadWorkspaceJournal, ReadWorkspaceJournal.Algebra,
    ReadWorkspaceJournal.Request, ReadWorkspaceJournal.Response>
{
    public interface Algebra { IO<IReadOnlyList<JournalRevision>> ReadJournal(); }
    public sealed record Request();
    public sealed class Response
    {
        private Response(IReadOnlyList<JournalRevision> history) => History = history;
        public IReadOnlyList<JournalRevision> History { get; }
    }
    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    private static extern Response NewResponse(IReadOnlyList<JournalRevision> history);
    public static Eff<Algebra, Response> Get(Request request) =>
        Eff<Algebra, Response>.LiftIO(a => a.ReadJournal().Map(NewResponse));
}

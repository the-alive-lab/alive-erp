using System.Runtime.CompilerServices;
using LanguageExt;
using VSlices.Work;
using AliveErp.Spaces;

namespace AliveErp.Work.Features;

public sealed class ReadPublicJournal : Feature<ReadPublicJournal, ReadPublicJournal.Algebra,
    ReadPublicJournal.Request, ReadPublicJournal.Response>
{
    public interface Algebra { IO<IReadOnlyList<JournalRevision>> ReadJournal(); }
    public sealed record Request();
    public sealed class Response
    {
        private Response(PublicSnapshot snapshot) => Snapshot = snapshot;
        public PublicSnapshot Snapshot { get; }
    }
    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    private static extern Response NewResponse(PublicSnapshot snapshot);
    public static Eff<Algebra, Response> Get(Request request) =>
        Eff<Algebra, Response>.LiftIO(a => a.ReadJournal().Map(PublicProjection.Create).Map(NewResponse));
}

using System.Runtime.CompilerServices;
using LanguageExt;
using AliveErp.Spaces;
using AliveErp.Spaces.Definitions;
using VSlices.Work;

namespace AliveErp.Work.Features;

public sealed class SaveStatement : Feature<SaveStatement, SaveStatement.Algebra,
    SaveStatement.Request, SaveStatement.Response>
{
    public interface Algebra
    {
        // Realize a conditional append atomically with respect to other appends.
        IO<SaveResult> Append(Guid id, int expectedRevision, InstitutionalStatement statement,
            string reason, string recordedBy);
    }

    public sealed record Request(Guid Id, int ExpectedRevision, InstitutionalStatement.Input Input,
        string Reason, string RecordedBy);
    public sealed class Response
    {
        private Response(SaveResult result) => Result = result;
        public SaveResult Result { get; }
    }
    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    private static extern Response NewResponse(SaveResult result);

    public static Eff<Algebra, Response> Get(Request request) =>
        Eff<Algebra, Response>.LiftIO(algebra =>
            InstitutionalStatement.Transform(request.Input).Match(
                Succ: statement => algebra.Append(request.Id, request.ExpectedRevision, statement,
                    request.Reason, request.RecordedBy).Map(NewResponse),
                Fail: error => IO.pure(NewResponse(new SaveResult.Rejected(error.Message)))));
}

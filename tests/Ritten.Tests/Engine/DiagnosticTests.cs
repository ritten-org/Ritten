using Ritten.Engine;
using Wolfe.Toolbox.Results;

namespace Ritten.Tests.Engine;

public class DiagnosticTests
{
    public static TheoryData<Diagnostic, ErrorKind> Kinds => new()
    {
        { Diagnostic.Failure("Wrong."), ErrorKind.Failure },
        { Diagnostic.Invalid("Wrong."), ErrorKind.Invalid },
        { Diagnostic.Unauthenticated("Wrong."), ErrorKind.Unauthenticated },
        { Diagnostic.Forbidden("Wrong."), ErrorKind.Forbidden },
        { Diagnostic.NotFound("Wrong."), ErrorKind.NotFound },
        { Diagnostic.Conflict("Wrong."), ErrorKind.Conflict },
        { Diagnostic.Unavailable("Wrong."), ErrorKind.Unavailable }
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EachFactoryMakesItsOwnKind(Diagnostic diagnostic, ErrorKind kind)
    {
        diagnostic.Kind.ShouldBe(kind);
        diagnostic.Message.ShouldBe("Wrong.");
        diagnostic.Cause.ShouldBeNull();
        diagnostic.Verbatim.ShouldBeNull();
    }

    [Fact]
    public void CarriesTheCauseAndTheContentToCopy()
    {
        var cause = new InvalidOperationException();

        var diagnostic = Diagnostic.Invalid("Wrong.", cause, "copy me");

        diagnostic.Cause.ShouldBeSameAs(cause);
        diagnostic.Verbatim.ShouldBe("copy me");
    }
}

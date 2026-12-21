using Ritten.Contracts;

namespace Ritten.Tests.Contracts;

public class PullRequestArtifactNameTests
{
    [Theory]
    [InlineData("Tests", "Tests")]
    [InlineData("  Test   results ", "Test results")]
    [InlineData("CI / build", "CI build")]
    [InlineData("Ritten · caddy/infrastructure", "Ritten caddy infrastructure")]
    [InlineData("(Coverage)", "Coverage")]
    [InlineData("v1.2_rc-3", "v1.2_rc-3")]
    [InlineData("Café", "Café")]
    public void From_KeepsToTheCharactersEveryDestinationAllows(string value, string expected)
    {
        PullRequestArtifactName.From(value).Value.ShouldBe(expected);
    }

    [Fact]
    public void NormalisingIsIdempotent()
    {
        var name = PullRequestArtifactName.From("CI / build (main)");

        PullRequestArtifactName.From(name.Value).Value.ShouldBe(name.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("/ · /")]
    public void Parse_RefusesAValueWithNothingToNameBy(string value)
    {
        PullRequestArtifactName.Parse(value).Errors.ShouldNotBeNull().ShouldHaveSingleItem().Message.ShouldContain("no letters or numbers");
    }

    [Fact]
    public void Parse_RefusesDigitsAlone_WhichWouldAddressAnArtifactByNumber()
    {
        PullRequestArtifactName.Parse("42").Errors.ShouldNotBeNull().ShouldHaveSingleItem().Message.ShouldContain("letters");
        PullRequestArtifactName.Parse("PR 42").IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void From_ThrowsForANameWrittenWrong()
    {
        Should.Throw<ArgumentException>(() => PullRequestArtifactName.From("!!!"));
    }

    [Fact]
    public void NamesAreTheSameWhateverTheirCase_AndKeepTheirOwnForDisplay()
    {
        var upper = PullRequestArtifactName.From("Test Results");
        var lower = PullRequestArtifactName.From("test results");

        upper.ShouldBe(lower);
        upper.GetHashCode().ShouldBe(lower.GetHashCode());
        upper.Value.ShouldBe("Test Results");
    }

    [Theory]
    [InlineData("Tests", "tests")]
    [InlineData("Test results", "test-results")]
    [InlineData("v1.2_rc", "v1-2-rc")]
    public void Slug_IsTheNameAsAFileStem(string value, string expected)
    {
        PullRequestArtifactName.From(value).Slug.ShouldBe(expected);
    }

    [Theory]
    [InlineData("Ritten", "Ritten - Tests")]
    [InlineData("Ritten · caddy/infrastructure", "Ritten caddy infrastructure - Tests")]
    [InlineData("CI / build", "CI build - Tests")]
    [InlineData("· ·", "Tests")]
    public void Within_PutsTheScopeFirst_NormalisedAsANameIs(string scope, string expected)
    {
        PullRequestArtifactName.From("Tests").WithPrefix(scope).Value.ShouldBe(expected);
    }
}

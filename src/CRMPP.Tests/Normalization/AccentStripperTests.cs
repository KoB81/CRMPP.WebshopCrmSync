using FluentAssertions;
using CRMPP.Services.Normalization;

namespace CRMPP.Tests.Normalization;

public class AccentStripperTests
{
    [Theory]
    [InlineData("Anna Kovács",   "Anna Kovacs")]
    [InlineData("Müller",        "Muller")]
    [InlineData("Ádám",          "Adam")]
    [InlineData("Ő",             "O")]
    [InlineData("József",        "Jozsef")]
    [InlineData("Ångström",      "Angstrom")]
    [InlineData("Plain ASCII",   "Plain ASCII")]   // no accents → unchanged
    [InlineData("",              "")]               // empty → empty
    public void Strip_ShouldRemoveAccents(string input, string expected)
        => AccentStripper.Strip(input).Should().Be(expected);

    [Fact]
    public void Strip_ShouldPreserveCase()
    {
        // Strip does NOT lowercase — that is the caller's responsibility
        AccentStripper.Strip("MÜNCHEN").Should().Be("MUNCHEN");
        AccentStripper.Strip("münchen").Should().Be("munchen");
    }

    [Fact]
    public void Strip_EmptyString_ShouldReturnEmpty()
    {
        // The implementation short-circuits on IsNullOrEmpty
        AccentStripper.Strip(string.Empty).Should().Be(string.Empty);
    }
}

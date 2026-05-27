using FluentAssertions;
using CRMPP.Application.Options;
using CRMPP.Services.Normalization;
using Microsoft.Extensions.Options;

namespace CRMPP.Tests.Normalization;

public class EmailNormalizationServiceTests
{
    private static CustomerNormalizationService CreateService(string phoneCountryCode = "HU")
    {
        var opts = Options.Create(new NormalizationOptions { PhoneCountryCode = phoneCountryCode });
        return new CustomerNormalizationService(opts);
    }

    // ── Gmail: dots in local part are insignificant ────────────────────────────────────────
    [Theory]
    [InlineData("john.doe@gmail.com",       "johndoe@gmail.com")]
    [InlineData("j.o.h.n@gmail.com",        "john@gmail.com")]
    [InlineData("john@gmail.com",           "john@gmail.com")]   // no dots → unchanged
    public void NormalizeEmail_GmailDots_ShouldBeRemoved(string input, string expected)
        => CreateService().NormalizeEmail(input).Should().Be(expected);

    // ── Gmail: + alias is stripped ─────────────────────────────────────────────────────────
    [Theory]
    [InlineData("john.doe+shop@gmail.com",  "johndoe@gmail.com")]
    [InlineData("john+newsletter@gmail.com","john@gmail.com")]
    public void NormalizeEmail_GmailAlias_ShouldBeStripped(string input, string expected)
        => CreateService().NormalizeEmail(input).Should().Be(expected);

    // ── Gmail: googlemail.com is normalized to gmail.com ──────────────────────────────────
    [Theory]
    [InlineData("john.doe@googlemail.com",  "johndoe@gmail.com")]
    [InlineData("john+x@googlemail.com",    "john@gmail.com")]
    public void NormalizeEmail_GoogleMailDomain_ShouldNormalizeToGmail(string input, string expected)
        => CreateService().NormalizeEmail(input).Should().Be(expected);

    // ── Gmail: uppercase is lowercased ────────────────────────────────────────────────────
    [Theory]
    [InlineData("JOHN.DOE@GMAIL.COM",       "johndoe@gmail.com")]
    [InlineData("John.Doe@Gmail.com",       "johndoe@gmail.com")]
    public void NormalizeEmail_Gmail_ShouldBeLowercased(string input, string expected)
        => CreateService().NormalizeEmail(input).Should().Be(expected);

    // ── Non-Gmail: only trim + lowercase, no dot/alias changes ───────────────────────────
    [Theory]
    [InlineData("jane.doe@company.com",     "jane.doe@company.com")]
    [InlineData("jane+work@company.com",    "jane+work@company.com")]
    [InlineData("JANE@COMPANY.COM",         "jane@company.com")]
    [InlineData("  jane@company.com  ",     "jane@company.com")]
    public void NormalizeEmail_NonGmail_ShouldOnlyTrimAndLowercase(string input, string expected)
        => CreateService().NormalizeEmail(input).Should().Be(expected);

    // ── Edge cases ─────────────────────────────────────────────────────────────────────────
    [Theory]
    [InlineData("",        "")]
    [InlineData("   ",     "")]
    [InlineData("invalid", "invalid")]     // no @ → returned trimmed/lowercased
    public void NormalizeEmail_EdgeCases_ShouldReturnSafely(string input, string expected)
        => CreateService().NormalizeEmail(input).Should().Be(expected);
}

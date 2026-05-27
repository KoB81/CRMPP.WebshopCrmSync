using FluentAssertions;
using CRMPP.Application.Options;
using CRMPP.Services.Normalization;
using Microsoft.Extensions.Options;

namespace CRMPP.Tests.Normalization;

public class PhoneNormalizationServiceTests
{
    private static CustomerNormalizationService CreateService(string countryCode = "HU")
    {
        var opts = Options.Create(new NormalizationOptions { PhoneCountryCode = countryCode });
        return new CustomerNormalizationService(opts);
    }

    // ── Hungarian local format: 06 prefix → +36 ──────────────────────────────────────────
    [Theory]
    [InlineData("06201234567",     "+36201234567")]
    [InlineData("06 20 123 4567",  "+36201234567")]
    [InlineData("06-20-123-4567",  "+36201234567")]
    [InlineData("(06) 20 1234567", "+36201234567")]
    public void NormalizePhone_HU_LocalFormat_ShouldConvertTo36(string input, string expected)
        => CreateService("HU").NormalizePhone(input).Should().Be(expected);

    // ── Hungarian international long format: 0036 → +36 ──────────────────────────────────
    [Theory]
    [InlineData("0036201234567",  "+36201234567")]
    [InlineData("0036 20 1234567", "+36201234567")]
    public void NormalizePhone_HU_DoubleZeroFormat_ShouldConvertTo36(string input, string expected)
        => CreateService("HU").NormalizePhone(input).Should().Be(expected);

    // ── Already correct international format ──────────────────────────────────────────────
    [Theory]
    [InlineData("+36201234567",  "+36201234567")]
    [InlineData("+36 20 123 4567", "+36201234567")]
    public void NormalizePhone_HU_AlreadyInternational_ShouldBeKeptOrStripped(string input, string expected)
        => CreateService("HU").NormalizePhone(input).Should().Be(expected);

    // ── Non-HU numbers pass through with generic stripping ────────────────────────────────
    [Theory]
    [InlineData("+447911123456", "+447911123456")]
    [InlineData("+12025550100",  "+12025550100")]
    public void NormalizePhone_HU_NonHungarianNumbers_ShouldPassThrough(string input, string expected)
        => CreateService("HU").NormalizePhone(input).Should().Be(expected);

    // ── Too short → null ──────────────────────────────────────────────────────────────────
    [Theory]
    [InlineData("123")]
    [InlineData("06 12")]
    [InlineData("abcdef")]
    public void NormalizePhone_TooShort_ShouldReturnNull(string input)
        => CreateService("HU").NormalizePhone(input).Should().BeNull();

    // ── Null / empty → null ───────────────────────────────────────────────────────────────
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizePhone_NullOrEmpty_ShouldReturnNull(string? input)
        => CreateService("HU").NormalizePhone(input).Should().BeNull();

    // ── Non-HU country code uses fallback normalizer ──────────────────────────────────────
    [Fact]
    public void NormalizePhone_NonHUMode_ShouldUseFallback()
    {
        var svc = CreateService("DE");
        svc.NormalizePhone("+49301234567").Should().Be("+49301234567");
        svc.NormalizePhone("12345").Should().BeNull(); // too short
    }
}

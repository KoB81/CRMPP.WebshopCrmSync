using FluentAssertions;
using CRMPP.Services.Matching;

namespace CRMPP.Tests.Matching;

public class CustomerMatchingScorerTests
{
    // ── External ID match — highest priority ─────────────────────────────────────────────
    [Fact]
    public void Score_ExternalIdMatch_Returns1_00()
    {
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  null,
            candidateNormalizedEmail: null,
            incomingExternalId:       "webshop-123",
            candidateExternalId:      "webshop-123",
            incomingNormalizedPhone:  null,
            candidateNormalizedPhone: null,
            incomingComparisonName:   null,
            candidateComparisonName:  null,
            incomingPostalCode:       null,
            candidatePostalCode:      null);

        score.Should().Be(1.00m);
        signal.Should().Be("external_id");
    }

    [Fact]
    public void Score_ExternalIdMatch_WinsOverEmail()
    {
        // Even when email also matches, external_id wins (priority chain)
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  "john@gmail.com",
            candidateNormalizedEmail: "john@gmail.com",
            incomingExternalId:       "ws-99",
            candidateExternalId:      "ws-99",
            incomingNormalizedPhone:  null,
            candidateNormalizedPhone: null,
            incomingComparisonName:   null,
            candidateComparisonName:  null,
            incomingPostalCode:       null,
            candidatePostalCode:      null);

        score.Should().Be(1.00m);
        signal.Should().Be("external_id");
    }

    // ── Email match ───────────────────────────────────────────────────────────────────────
    [Fact]
    public void Score_EmailMatch_Returns0_95()
    {
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  "johndoe@gmail.com",
            candidateNormalizedEmail: "johndoe@gmail.com",
            incomingExternalId:       null,
            candidateExternalId:      null,
            incomingNormalizedPhone:  null,
            candidateNormalizedPhone: null,
            incomingComparisonName:   null,
            candidateComparisonName:  null,
            incomingPostalCode:       null,
            candidatePostalCode:      null);

        score.Should().Be(0.95m);
        signal.Should().Be("email");
    }

    // ── Phone + name match ────────────────────────────────────────────────────────────────
    [Fact]
    public void Score_PhoneAndName_Returns0_90()
    {
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  "a@example.com",
            candidateNormalizedEmail: "b@example.com",  // email doesn't match
            incomingExternalId:       null,
            candidateExternalId:      null,
            incomingNormalizedPhone:  "+36201234567",
            candidateNormalizedPhone: "+36201234567",
            incomingComparisonName:   "john doe",
            candidateComparisonName:  "john doe",
            incomingPostalCode:       null,
            candidatePostalCode:      null);

        score.Should().Be(0.90m);
        signal.Should().Be("phone_name");
    }

    [Fact]
    public void Score_PhoneAndName_PartialNameContainment_Returns0_90()
    {
        // "john doe" contains "john" → NameSimilar returns true
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  null,
            candidateNormalizedEmail: null,
            incomingExternalId:       null,
            candidateExternalId:      null,
            incomingNormalizedPhone:  "+36201234567",
            candidateNormalizedPhone: "+36201234567",
            incomingComparisonName:   "john doe",
            candidateComparisonName:  "john",
            incomingPostalCode:       null,
            candidatePostalCode:      null);

        score.Should().Be(0.90m);
        signal.Should().Be("phone_name");
    }

    // ── Phone only ────────────────────────────────────────────────────────────────────────
    [Fact]
    public void Score_PhoneOnly_Returns0_75()
    {
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  "a@example.com",
            candidateNormalizedEmail: "b@example.com",
            incomingExternalId:       null,
            candidateExternalId:      null,
            incomingNormalizedPhone:  "+36201234567",
            candidateNormalizedPhone: "+36201234567",
            incomingComparisonName:   "john doe",
            candidateComparisonName:  "jane smith",   // name doesn't match
            incomingPostalCode:       null,
            candidatePostalCode:      null);

        score.Should().Be(0.75m);
        signal.Should().Be("phone");
    }

    [Fact]
    public void Score_PhoneOnly_WhenNoName_Returns0_75()
    {
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  null,
            candidateNormalizedEmail: null,
            incomingExternalId:       null,
            candidateExternalId:      null,
            incomingNormalizedPhone:  "+36201234567",
            candidateNormalizedPhone: "+36201234567",
            incomingComparisonName:   null,
            candidateComparisonName:  null,
            incomingPostalCode:       null,
            candidatePostalCode:      null);

        score.Should().Be(0.75m);
        signal.Should().Be("phone");
    }

    // ── Name + postal code ────────────────────────────────────────────────────────────────
    [Fact]
    public void Score_NameAndPostal_Returns0_65()
    {
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  "a@example.com",
            candidateNormalizedEmail: "b@example.com",
            incomingExternalId:       null,
            candidateExternalId:      null,
            incomingNormalizedPhone:  "+36201234567",
            candidateNormalizedPhone: "+36309999999",   // phone doesn't match
            incomingComparisonName:   "john doe",
            candidateComparisonName:  "john doe",
            incomingPostalCode:       "1051",
            candidatePostalCode:      "1051");

        score.Should().Be(0.65m);
        signal.Should().Be("name_postal");
    }

    // ── No match ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public void Score_NoSignalsMatch_Returns0_00()
    {
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  "a@example.com",
            candidateNormalizedEmail: "b@example.com",
            incomingExternalId:       "ws-1",
            candidateExternalId:      "ws-2",
            incomingNormalizedPhone:  "+36201111111",
            candidateNormalizedPhone: "+36202222222",
            incomingComparisonName:   "john doe",
            candidateComparisonName:  "jane smith",
            incomingPostalCode:       "1051",
            candidatePostalCode:      "2000");

        score.Should().Be(0.00m);
        signal.Should().Be("none");
    }

    [Fact]
    public void Score_AllNulls_Returns0_00()
    {
        var (score, signal) = CustomerMatchingScorer.Score(
            null, null, null, null, null, null, null, null, null, null);

        score.Should().Be(0.00m);
        signal.Should().Be("none");
    }

    // ── Priority chain: email wins over phone+name ───────────────────────────────────────
    [Fact]
    public void Score_EmailAndPhoneAndName_EmailWins()
    {
        var (score, signal) = CustomerMatchingScorer.Score(
            incomingNormalizedEmail:  "match@example.com",
            candidateNormalizedEmail: "match@example.com",
            incomingExternalId:       null,
            candidateExternalId:      null,
            incomingNormalizedPhone:  "+36201234567",
            candidateNormalizedPhone: "+36201234567",
            incomingComparisonName:   "john doe",
            candidateComparisonName:  "john doe",
            incomingPostalCode:       null,
            candidatePostalCode:      null);

        // Email match (0.95) should win over phone+name (0.90)
        score.Should().Be(0.95m);
        signal.Should().Be("email");
    }

    // ── Empty string guards ───────────────────────────────────────────────────────────────
    [Fact]
    public void Score_EmptyStringPhone_TreatedAsMissing()
    {
        // ExactMatch requires non-empty, so "" shouldn't match anything
        var (score, _) = CustomerMatchingScorer.Score(
            null, null, null, null,
            "", "",      // both empty strings
            null, null, null, null);

        score.Should().Be(0.00m);
    }
}

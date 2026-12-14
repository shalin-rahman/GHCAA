using FluentAssertions;
using GHCAA.Domain;
using static GHCAA.Domain.Enums;

namespace GHCAA.Tests.Services;

[TestFixture]
public sealed class MembershipRulesTests
{
    [Category("FR-39")]
    [Category("FR-36")]
    [TestCase(MembershipType.Founding, true)]
    [TestCase(MembershipType.Executive, true)]
    [TestCase(MembershipType.General, true)]
    [TestCase(MembershipType.Associate, false)]
    [TestCase(MembershipType.Honorary, false)]
    [TestCase(MembershipType.Advisory, false)]
    [TestCase(MembershipType.Guest, false)]
    public void IsVotingMember_EachType(MembershipType type, bool expected)
    {
        MembershipRules.IsVotingMember(type).Should().Be(expected);
    }

    // A new enum value must be placed on one side of the rule on purpose.
    [Test]
    public void IsVotingMember_EveryEnumValueHasATestCase()
    {
        Enum.GetValues<MembershipType>().Should().HaveCount(7);
    }
}

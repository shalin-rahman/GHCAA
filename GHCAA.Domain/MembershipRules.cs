namespace GHCAA.Domain
{
    public static class MembershipRules
    {
        // The voter roll freeze and the amendment vote both ask this, so they cannot disagree.
        public static bool IsVotingMember(Enums.MembershipType type) => Constants.Membership.VotingTypes.Contains(type);
    }
}

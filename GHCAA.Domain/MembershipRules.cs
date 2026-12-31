using System.Linq.Expressions;
using GHCAA.Domain.Models;

namespace GHCAA.Domain
{
    public static class MembershipRules
    {
        // The voter roll freeze and the amendment vote both ask this, so they cannot disagree.
        public static bool IsVotingMember(Enums.MembershipType type) => Constants.Membership.VotingTypes.Contains(type);

        public static readonly Expression<Func<Member, bool>> ActiveVotingMember =
            m => !m.IsArchived && m.Status == Enums.MembershipStatus.Active && Constants.Membership.VotingTypes.Contains(m.MembershipType);

        // A member with one of these is in arrears. The roll freeze, the amendment vote and the
        // admin member list all use it.
        public static Expression<Func<MembershipDue, bool>> OverdueAt(DateTime now) => d => !d.IsPaid && d.DueDate <= now;

        // Status changes that can come from arrears, or that end a membership, need a written reason.
        public static bool StatusChangeNeedsReason(Enums.MembershipStatus from, Enums.MembershipStatus to) =>
            from != to && (NeedsReason(from) || NeedsReason(to));

        private static bool NeedsReason(Enums.MembershipStatus status) =>
            status is Enums.MembershipStatus.InactivePayment or Enums.MembershipStatus.Terminated;
    }
}

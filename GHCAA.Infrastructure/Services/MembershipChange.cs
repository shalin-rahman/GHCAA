using GHCAA.Domain;
using GHCAA.Domain.Models;

namespace GHCAA.Infrastructure.Services
{
    internal static class MembershipChange
    {
        public static MembershipHistory OfStatus(int memberId, Enums.MembershipStatus from, Enums.MembershipStatus to, int? adminId, string reason) => new()
        {
            MemberId = memberId,
            ChangedFrom = from.ToString(),
            ChangedTo = to.ToString(),
            ChangedByAdminId = adminId,
            Reason = reason,
            ChangedAt = DateTime.UtcNow
        };
    }
}

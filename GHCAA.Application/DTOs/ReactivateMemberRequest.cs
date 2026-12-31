using System.ComponentModel.DataAnnotations;
using GHCAA.Domain;

namespace GHCAA.Application.DTOs
{
    public class ReactivateMemberRequest
    {
        [Required, StringLength(Constants.Membership.MaxChangeReasonLength, MinimumLength = 3)]
        public string Reason { get; set; } = null!;
    }
}

using System.ComponentModel.DataAnnotations;
using static GHCAA.Domain.Enums;

namespace GHCAA.Application.DTOs
{
    public class OpenAmendmentRequest
    {
        [Required, StringLength(50, MinimumLength = 1)]
        public string Version { get; set; } = null!;

        [Required]
        public string Content { get; set; } = null!;

        [Required, StringLength(1000, MinimumLength = 3)]
        public string ChangeSummary { get; set; } = null!;

        [Required, EnumDataType(typeof(AmendmentRoute))]
        public AmendmentRoute? Route { get; set; }

        [Required]
        public DateTime? CirculatedOn { get; set; }

        [Required]
        public DateTime? VotingOpensOn { get; set; }

        [Required]
        public DateTime? VotingClosesOn { get; set; }
    }

    public record AmendmentProposalDto(int Id, string Version, string Content, string ChangeSummary, AmendmentRoute? Route,
        DateTime? CirculatedOn, DateTime? VotingOpensOn, DateTime? VotingClosesOn);

    // TwoThirdsMet is a count, not a decision: the general meeting adopts an amendment (FR-37).
    public record AmendmentTallyDto(int ProposalId, int VotesFor, int VotesAgainst, int EligibleVoters, bool TwoThirdsMet, bool VotingClosed);

    public record QuorumDto(int PeriodId, int ElectedMembers, int AdvisoryExcluded, int Required);

    public enum AmendmentVoteOutcome { Recorded, NotFound, NotOpen, NotEligible, InArrears, AlreadyVoted }
}

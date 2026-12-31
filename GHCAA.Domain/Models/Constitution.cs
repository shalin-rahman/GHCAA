namespace GHCAA.Domain.Models
{
    public class Constitution
    {
        public int Id { get; set; }
        public string Version { get; set; } = null!;
        public string Content { get; set; } = null!; // Full text
        public string? PdfUrl { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime? SupersededDate { get; set; }
        public bool IsActive { get; set; }
        public string ChangeSummary { get; set; } = null!;

        // FR-35. Set only on a version opened as an amendment proposal; null on published versions.
        public Enums.AmendmentRoute? ProposalRoute { get; set; }
        public DateTime? CirculatedOn { get; set; }
        public DateTime? VotingOpensOn { get; set; }
        public DateTime? VotingClosesOn { get; set; }

        public ICollection<AmendmentVote> Votes { get; set; } = new List<AmendmentVote>();
    }

    public class AmendmentVote
    {
        public int Id { get; set; }
        public int ConstitutionId { get; set; }
        public int MemberId { get; set; }
        public bool IsFor { get; set; }
        public string? Comments { get; set; }
        public DateTime VotedAt { get; set; } = DateTime.UtcNow;

        // FR-36: why the member could vote, as judged at that moment. Null on votes cast before this was recorded.
        public string? EligibilityBasis { get; set; }

        public Constitution? Constitution { get; set; }
        public Member? Member { get; set; }
    }
}

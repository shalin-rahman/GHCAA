using System.ComponentModel.DataAnnotations;

namespace GHCAA.Domain.Models
{
    // 100.4. One member of a queued batch. The worker moves Pending to Sending before it sends,
    // so a second worker pass or a restart never sends the same row again.
    public class MailBatchRecipient
    {
        public int Id { get; set; }

        public int MailBatchId { get; set; }

        public MailBatch MailBatch { get; set; } = null!;

        public int MemberId { get; set; }

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = Constants.MailBatches.Pending;

        [MaxLength(500)]
        public string? LastError { get; set; }

        public DateTime? SentAt { get; set; }
    }
}

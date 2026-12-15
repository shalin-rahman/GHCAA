using System.ComponentModel.DataAnnotations;
using static GHCAA.Domain.Enums;

namespace GHCAA.Domain.Models
{
    // 100.4. One queued batch email. Subject and Body are the template text at queue time, still
    // with placeholders; the worker fills them per member, so a later template edit does not
    // change a batch already queued.
    public class MailBatch
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string TemplateCode { get; set; } = null!;

        [Required]
        [MaxLength(500)]
        public string Subject { get; set; } = null!;

        [Required]
        public string Body { get; set; } = null!;

        public MessageChannel Channel { get; set; } = MessageChannel.Email;

        public string? CustomVarsJson { get; set; }

        [Required]
        [MaxLength(500)]
        public string Audience { get; set; } = null!;

        public int? CreatedByUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = Constants.MailBatches.Queued;

        // Members left out at queue time because they turned this mail off. They get no row.
        public int SkippedCount { get; set; }

        public DateTime? CompletedAt { get; set; }

        public ICollection<MailBatchRecipient> Recipients { get; set; } = new List<MailBatchRecipient>();
    }
}

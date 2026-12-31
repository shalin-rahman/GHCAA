using System.ComponentModel.DataAnnotations;
using static GHCAA.Domain.Enums;

namespace GHCAA.Domain.Models
{
    public class FinancialRecord
    {
        public int Id { get; set; }

        [Required]
        public int Year { get; set; }

        [Required]
        public FinancialRecordType RecordType { get; set; }

        [Required]
        public FinancialCategory FinancialCategory { get; set; }

        [Required]
        public DateTime Date { get; set; }

        [Required]
        public decimal Amount { get; set; }

        [Required]
        [MaxLength(500)]
        public string Description { get; set; } = null!;

        [MaxLength(100)]
        public string? Reference { get; set; } // e.g., Voucher #, Bank Ref

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int CreatedByAdminId { get; set; }

        // Set when the row was posted for a verified member payment. One row per payment.
        public int? PaymentHistoryId { get; set; }

        // Set on a compensating entry: the row it cancels. One reversal per row.
        public int? ReversesRecordId { get; set; }

        // A row is never edited or deleted, only reversed. These columns keep the marks left by the
        // edit and delete routes that existed before, so old rows stay readable.
        public DateTime? UpdatedAt { get; set; }
        public int? UpdatedByAdminId { get; set; }
        public bool IsArchived { get; set; }
        public DateTime? DeletedAt { get; set; }
        public int? DeletedByAdminId { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;
using GHCAA.Domain;
using GHCAA.Domain.Models;

namespace GHCAA.Application.DTOs
{
    public class LedgerSummaryDto
    {
        public int Year { get; set; }
        public decimal TotalIncome { get; set; }
        public decimal TotalExpense { get; set; }
        public decimal NetBalance { get; set; }
        public IEnumerable<LedgerCategorySummaryDto> Details { get; set; } = new List<LedgerCategorySummaryDto>();
    }

    public class LedgerCategorySummaryDto
    {
        public string Type { get; set; } = null!;
        public string FinancialCategory { get; set; } = null!;
        public decimal Total { get; set; }
    }

    public class ReverseLedgerRecordDto
    {
        [Required(ErrorMessage = "A reason is required.")]
        [MinLength(Constants.PaymentReview.MinReasonLength, ErrorMessage = "The reason must be at least 3 characters.")]
        [MaxLength(Constants.LedgerReversal.MaxReasonLength, ErrorMessage = "The reason must not exceed 400 characters.")]
        public string Reason { get; set; } = null!;
    }

    public enum LedgerReversalOutcome { Done, NotFound, AlreadyReversed, IsReversal, IsPayment }

    public class LedgerReversalResult
    {
        public LedgerReversalOutcome Outcome { get; set; }
        public FinancialRecord? Record { get; set; }
    }
}

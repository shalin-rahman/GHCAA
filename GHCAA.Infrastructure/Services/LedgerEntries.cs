using GHCAA.Domain;
using GHCAA.Domain.Models;

namespace GHCAA.Infrastructure.Services
{
    internal static class LedgerEntries
    {
        private const int DescriptionMax = 500;

        // adminId is 0 when the gateway callback, not a person, completed the payment.
        public static FinancialRecord ForPayment(PaymentHistory payment, int adminId) => new()
        {
            Year = payment.PaidAt.Year,
            RecordType = Enums.FinancialRecordType.Income,
            FinancialCategory = payment.FinancialCategory,
            Date = DateTime.SpecifyKind(payment.PaidAt, DateTimeKind.Utc),
            Amount = payment.Amount,
            Description = "Verified member payment",
            Reference = $"PAYMENT-{payment.Id}",
            CreatedAt = DateTime.UtcNow,
            CreatedByAdminId = adminId,
            PaymentHistoryId = payment.Id
        };

        // Same year, type and category with the opposite amount, so every total that included the
        // original nets to zero.
        public static FinancialRecord Reversal(FinancialRecord original, string reason, int adminId)
        {
            var now = DateTime.UtcNow;
            var description = $"Reversal of entry {original.Id}: {reason.Trim()}";
            return new FinancialRecord
            {
                Year = original.Year,
                RecordType = original.RecordType,
                FinancialCategory = original.FinancialCategory,
                Date = now,
                Amount = -original.Amount,
                Description = description.Length > DescriptionMax ? description[..DescriptionMax] : description,
                Reference = original.Reference,
                CreatedAt = now,
                CreatedByAdminId = adminId,
                ReversesRecordId = original.Id
            };
        }
    }
}

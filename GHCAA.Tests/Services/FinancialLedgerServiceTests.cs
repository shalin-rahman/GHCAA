using FluentAssertions;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Services;

namespace GHCAA.Tests.Services;

[TestFixture]
public class FinancialLedgerServiceTests : TestBase
{
    private FinancialLedgerService _service = null!;

    [SetUp]
    public async Task Setup()
    {
        _service = new FinancialLedgerService(_context);

        // GetSummaryAsync now also reads PaymentHistories (46.5); clear the seed fixture's rows so
        // income totals are deterministic instead of drifting with whatever demo data ships.
        _context.MembershipDues.RemoveRange(_context.MembershipDues);
        _context.FinancialRecords.RemoveRange(_context.FinancialRecords);
        _context.PaymentHistories.RemoveRange(_context.PaymentHistories);
        await _context.SaveChangesAsync();
    }

    [Test]
    public async Task GetSummaryAsync_ShouldCalculateCorrectTotals()
    {
        _context.FinancialRecords.AddRange(new List<FinancialRecord>
        {
            new FinancialRecord { Year = 2024, RecordType = Enums.FinancialRecordType.Income, Amount = 1000, FinancialCategory = Enums.FinancialCategory.Donation, Date = DateTime.UtcNow, Description = "D1" },
            new FinancialRecord { Year = 2024, RecordType = Enums.FinancialRecordType.Income, Amount = 500, FinancialCategory = Enums.FinancialCategory.MembershipFee, Date = DateTime.UtcNow, Description = "D2" },
            new FinancialRecord { Year = 2024, RecordType = Enums.FinancialRecordType.Expense, Amount = 300, FinancialCategory = Enums.FinancialCategory.Utilities, Date = DateTime.UtcNow, Description = "E1" },
            new FinancialRecord { Year = 2023, RecordType = Enums.FinancialRecordType.Income, Amount = 2000, FinancialCategory = Enums.FinancialCategory.Donation, Date = DateTime.UtcNow, Description = "Old" }
        });
        await _context.SaveChangesAsync();

        var result = await _service.GetSummaryAsync(2024);

        result.TotalIncome.Should().Be(1500);
        result.TotalExpense.Should().Be(300);
        result.NetBalance.Should().Be(1200);
    }

    [Test]
    public async Task GetSummaryAsync_IncludesCompletedMemberPayments_NotJustLedgerRecords()
    {
        // Payments settled before verification wrote a ledger row have only a PaymentHistory row,
        // and they must still count.
        _context.FinancialRecords.Add(new FinancialRecord
        {
            Year = 2024,
            RecordType = Enums.FinancialRecordType.Income,
            Amount = 500,
            FinancialCategory = Enums.FinancialCategory.Donation,
            Date = new DateTime(2024, 3, 1),
            Description = "Grant"
        });
        _context.PaymentHistories.AddRange(
            new PaymentHistory { TransactionId = "TXN-1", Amount = 1000, PaidAt = new DateTime(2024, 1, 15), Status = Enums.PaymentStatus.Completed, FinancialCategory = Enums.FinancialCategory.MembershipFee },
            new PaymentHistory { TransactionId = "TXN-2", Amount = 200, PaidAt = new DateTime(2024, 6, 1), Status = Enums.PaymentStatus.Completed, FinancialCategory = Enums.FinancialCategory.Event },
            new PaymentHistory { TransactionId = "TXN-3", Amount = 999, PaidAt = new DateTime(2024, 2, 1), Status = Enums.PaymentStatus.Pending, FinancialCategory = Enums.FinancialCategory.MembershipFee },
            new PaymentHistory { TransactionId = "TXN-4", Amount = 999, PaidAt = new DateTime(2023, 12, 1), Status = Enums.PaymentStatus.Completed, FinancialCategory = Enums.FinancialCategory.MembershipFee }
        );
        await _context.SaveChangesAsync();

        var result = await _service.GetSummaryAsync(2024);

        // 500 (ledger grant) + 1000 (completed membership fee) + 200 (completed event fee).
        // The Pending and prior-year payments must not count.
        result.TotalIncome.Should().Be(1700);
        result.Details.Should().Contain(d => d.Type == "Income (Payment History)" && d.FinancialCategory == "MembershipFee" && d.Total == 1000);
        result.Details.Should().Contain(d => d.Type == "Income (Payment History)" && d.FinancialCategory == "Event" && d.Total == 200);
    }

    [Category("FR-25")]
    [Test]
    public async Task GetSummaryAsync_CountsAPaymentOnce_WhenALedgerRowLinksIt()
    {
        var payment = new PaymentHistory { TransactionId = "TXN-L", Amount = 1000, PaidAt = new DateTime(2024, 1, 15), Status = Enums.PaymentStatus.Completed, FinancialCategory = Enums.FinancialCategory.MembershipFee };
        _context.PaymentHistories.Add(payment);
        await _context.SaveChangesAsync();
        _context.FinancialRecords.Add(new FinancialRecord { Year = 2024, RecordType = Enums.FinancialRecordType.Income, Amount = 1000, FinancialCategory = Enums.FinancialCategory.MembershipFee, Date = payment.PaidAt, Description = "Verified", PaymentHistoryId = payment.Id });
        await _context.SaveChangesAsync();

        (await _service.GetSummaryAsync(2024)).TotalIncome.Should().Be(1000);
    }
}

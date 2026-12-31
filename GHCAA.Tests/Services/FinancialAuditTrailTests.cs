using FluentAssertions;
using GHCAA.Application.DTOs;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace GHCAA.Tests.Services;

/// <summary>
/// The ledger is append-only. A wrong entry is cancelled by a second entry that names the first,
/// so the original row and its author stay as they were written.
/// </summary>
[TestFixture]
public class FinancialAuditTrailTests : TestBase
{
    private const int ActingAdminId = 42;

    private FinancialLedgerService NewLedgerService() => new(_context);

    private async Task<FinancialRecord> SeedRecordAsync(decimal amount = 500m)
    {
        var record = new FinancialRecord
        {
            Year = 2026,
            RecordType = Enums.FinancialRecordType.Income,
            FinancialCategory = Enums.FinancialCategory.Donation,
            Date = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            Amount = amount,
            Description = "Original description",
            Reference = "VCH-1",
            CreatedByAdminId = 7
        };
        await _context.FinancialRecords.AddAsync(record);
        await _context.SaveChangesAsync();
        return record;
    }

    [Category("FR-25")]
    [Category("FR-43")]
    [Category("DC-14")]
    [Test]
    public async Task Reverse_AddsOppositeEntry_AndLeavesTheOriginalUntouched()
    {
        var record = await SeedRecordAsync();

        var result = await NewLedgerService().ReverseRecordAsync(record.Id, "Entered twice", ActingAdminId);
        _context.ChangeTracker.Clear();

        result.Outcome.Should().Be(LedgerReversalOutcome.Done);
        var rows = await _context.FinancialRecords.Where(r => r.Id == record.Id || r.ReversesRecordId == record.Id).ToListAsync();
        rows.Should().HaveCount(2);
        var original = rows.Single(r => r.Id == record.Id);
        original.Amount.Should().Be(500m);
        original.Description.Should().Be("Original description");
        original.CreatedByAdminId.Should().Be(7);
        original.UpdatedAt.Should().BeNull();
        var reversal = rows.Single(r => r.ReversesRecordId == record.Id);
        reversal.Amount.Should().Be(-500m);
        reversal.Year.Should().Be(record.Year);
        reversal.RecordType.Should().Be(record.RecordType);
        reversal.FinancialCategory.Should().Be(record.FinancialCategory);
        reversal.CreatedByAdminId.Should().Be(ActingAdminId);
        reversal.Description.Should().Contain("Entered twice").And.Contain(record.Id.ToString());
    }

    [Category("FR-25")]
    [Category("FR-44")]
    [Category("DC-14")]
    [Test]
    public async Task Reverse_BringsTheYearTotalBackToWhatItWas()
    {
        var service = NewLedgerService();
        var before = (await service.GetSummaryAsync(2026)).NetBalance;
        var record = await SeedRecordAsync();

        await service.ReverseRecordAsync(record.Id, "Wrong year", ActingAdminId);

        (await service.GetSummaryAsync(2026)).NetBalance.Should().Be(before);
    }

    [Category("FR-25")]
    [Category("DC-14")]
    [Test]
    public async Task Reverse_Twice_IsRefused()
    {
        var record = await SeedRecordAsync();
        var service = NewLedgerService();
        await service.ReverseRecordAsync(record.Id, "Entered twice", ActingAdminId);

        var second = await service.ReverseRecordAsync(record.Id, "Again", ActingAdminId);

        second.Outcome.Should().Be(LedgerReversalOutcome.AlreadyReversed);
        (await _context.FinancialRecords.CountAsync(r => r.ReversesRecordId == record.Id)).Should().Be(1);
    }

    [Category("FR-25")]
    [Category("DC-14")]
    [Test]
    public async Task Reverse_OfAReversal_IsRefused()
    {
        var record = await SeedRecordAsync();
        var service = NewLedgerService();
        var first = await service.ReverseRecordAsync(record.Id, "Entered twice", ActingAdminId);

        var second = await service.ReverseRecordAsync(first.Record!.Id, "Undo", ActingAdminId);

        second.Outcome.Should().Be(LedgerReversalOutcome.IsReversal);
    }

    [Category("FR-25")]
    [Test]
    public async Task Reverse_OfAPaymentEntry_IsRefused()
    {
        var record = await SeedRecordAsync();
        var payment = new PaymentHistory
        {
            Amount = 500m,
            TransactionId = "TRX-REVERSE-1",
            PaidAt = DateTime.UtcNow,
            Status = Enums.PaymentStatus.Completed,
            FinancialCategory = Enums.FinancialCategory.Donation
        };
        _context.PaymentHistories.Add(payment);
        await _context.SaveChangesAsync();
        record.PaymentHistoryId = payment.Id;
        await _context.SaveChangesAsync();

        var result = await NewLedgerService().ReverseRecordAsync(record.Id, "Wrong amount", ActingAdminId);

        result.Outcome.Should().Be(LedgerReversalOutcome.IsPayment);
        (await _context.FinancialRecords.AnyAsync(r => r.ReversesRecordId == record.Id)).Should().BeFalse();
    }

    [Category("FR-25")]
    [Test]
    public async Task Reverse_OfAPledgeReceipt_PutsThePledgeBackToUnpaid()
    {
        var record = await SeedRecordAsync();
        var pledge = new CampaignPledge
        {
            Campaign = new Campaign { Title = "Library", Slug = "library", Story = "Books", TargetAmount = 1000m, StartsOn = DateTime.UtcNow },
            DonorName = "Donor",
            Amount = 500m,
            AmountReceived = 500m,
            Status = Enums.PledgeStatus.Paid,
            FinancialRecordId = record.Id
        };
        _context.CampaignPledges.Add(pledge);
        await _context.SaveChangesAsync();

        await NewLedgerService().ReverseRecordAsync(record.Id, "Cheque returned", ActingAdminId);

        var saved = await _context.CampaignPledges.AsNoTracking().SingleAsync(p => p.Id == pledge.Id);
        saved.AmountReceived.Should().Be(0);
        saved.Status.Should().Be(Enums.PledgeStatus.Pledged);
        saved.FinancialRecordId.Should().BeNull();
    }

    [Category("FR-25")]
    [Test]
    public async Task Reverse_OfAScholarshipPayment_LetsTheAwardBePaidAgain()
    {
        var record = await SeedRecordAsync();
        var award = new ScholarshipAward
        {
            ScholarshipApplication = new ScholarshipApplication
            {
                ScholarshipCall = new ScholarshipCall
                {
                    ScholarshipFund = new ScholarshipFund { Name = "Fund", Description = "Fund" },
                    AcademicYear = "2026",
                    EligibilityCriteria = "Need"
                },
                ApplicantName = "A",
                ApplicantEmail = "a@example.com",
                ApplicantPhone = "01700000000",
                InstitutionName = "GHC",
                Class = "11",
                GuardianName = "G",
                NeedStatement = "N",
                MeritStatement = "M",
                ReferenceCode = "SCH-1"
            },
            Amount = 500m,
            AwardedOn = DateTime.UtcNow,
            DisbursementStatus = Enums.DisbursementStatus.Paid,
            FinancialRecordId = record.Id
        };
        _context.ScholarshipAwards.Add(award);
        await _context.SaveChangesAsync();

        await NewLedgerService().ReverseRecordAsync(record.Id, "Wrong account", ActingAdminId);

        var saved = await _context.ScholarshipAwards.AsNoTracking().SingleAsync(a => a.Id == award.Id);
        saved.DisbursementStatus.Should().Be(Enums.DisbursementStatus.Approved);
        saved.FinancialRecordId.Should().BeNull();
    }

    [Test]
    public async Task Reverse_UnknownId_ReportsNotFound()
    {
        (await NewLedgerService().ReverseRecordAsync(999999, "Any", ActingAdminId))
            .Outcome.Should().Be(LedgerReversalOutcome.NotFound);
    }

    [Category("FR-25")]
    [Category("DC-14")]
    [Test]
    public async Task AddRecord_IgnoresLinksSentByTheClient()
    {
        var saved = await NewLedgerService().AddRecordAsync(new FinancialRecord
        {
            Year = 2026,
            RecordType = Enums.FinancialRecordType.Income,
            FinancialCategory = Enums.FinancialCategory.Donation,
            Date = DateTime.UtcNow,
            Amount = 10m,
            Description = "Manual",
            PaymentHistoryId = 12345,
            ReversesRecordId = 12345
        });

        saved.PaymentHistoryId.Should().BeNull();
        saved.ReversesRecordId.Should().BeNull();
    }
}

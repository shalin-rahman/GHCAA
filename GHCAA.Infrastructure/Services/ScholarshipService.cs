using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GHCAA.Infrastructure.Services;

public sealed class ScholarshipService : IScholarshipService
{
    private const string AlreadyReviewer = "This member is already a scholarship reviewer.";
    private readonly ApplicationDbContext _db;
    private readonly IActivityService _activity;
    public ScholarshipService(ApplicationDbContext db, IActivityService activity)
    {
        _db = db;
        _activity = activity;
    }

    public async Task<IEnumerable<ScholarshipFundDto>> GetPublicFundsAsync(CancellationToken cancellationToken = default)
        => (await _db.ScholarshipFunds.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync(cancellationToken)).Select(MapFund);

    public async Task<IEnumerable<ScholarshipCallDto>> GetPublicCallsAsync(CancellationToken cancellationToken = default)
        => (await _db.ScholarshipCalls.Where(x => x.IsActive && x.ScholarshipFund!.IsActive)
            .OrderByDescending(x => x.OpensOn).ToListAsync(cancellationToken)).Select(MapCall);

    public async Task<ScholarshipApplicationDto> SubmitApplicationAsync(int callId, CreateScholarshipApplicationDto dto, CancellationToken cancellationToken = default)
    {
        var call = await _db.ScholarshipCalls.FirstOrDefaultAsync(x => x.Id == callId && x.IsActive && x.ScholarshipFund!.IsActive, cancellationToken)
            ?? throw new KeyNotFoundException("Scholarship call not found.");
        var now = DateTime.UtcNow;
        if (now < call.OpensOn || now > call.ClosesOn)
            throw new InvalidOperationException("This scholarship call is not accepting applications.");
        var application = new ScholarshipApplication
        {
            ScholarshipCallId = callId,
            ApplicantName = dto.ApplicantName.Trim(),
            ApplicantEmail = dto.ApplicantEmail.Trim(),
            ApplicantPhone = dto.ApplicantPhone.Trim(),
            InstitutionName = dto.InstitutionName.Trim(),
            Class = dto.Class.Trim(),
            GuardianName = dto.GuardianName.Trim(),
            HouseholdIncome = dto.HouseholdIncome,
            NeedStatement = dto.NeedStatement.Trim(),
            MeritStatement = dto.MeritStatement.Trim(),
            Status = Enums.ScholarshipApplicationStatus.Submitted,
            SubmittedAt = now,
            ReferenceCode = await CreateReferenceCodeAsync(cancellationToken)
        };
        _db.ScholarshipApplications.Add(application);
        await _db.SaveChangesAsync(cancellationToken);
        return MapApplication(application);
    }

    public async Task<ScholarshipStatusDto?> GetPublicStatusAsync(string referenceCode, string email, CancellationToken cancellationToken = default)
    {
        var application = await _db.ScholarshipApplications.Include(x => x.ScholarshipCall).Include(x => x.Award)
            .FirstOrDefaultAsync(x => x.ReferenceCode == referenceCode && x.ApplicantEmail == email, cancellationToken);
        if (application == null || application.ScholarshipCall == null) return null;
        return new ScholarshipStatusDto
        {
            ReferenceCode = application.ReferenceCode,
            Status = application.Status,
            AcademicYear = application.ScholarshipCall.AcademicYear,
            SubmittedAt = application.SubmittedAt,
            AwardAmount = application.Award?.Amount,
            DisbursementStatus = application.Award?.DisbursementStatus
        };
    }

    public async Task<IEnumerable<ScholarshipReviewDto>> GetReviewQueueAsync(CancellationToken cancellationToken = default)
    {
        var apps = await _db.ScholarshipApplications.Include(x => x.Reviews)
            .Where(x => x.Status == Enums.ScholarshipApplicationStatus.Submitted || x.Status == Enums.ScholarshipApplicationStatus.UnderReview || x.Status == Enums.ScholarshipApplicationStatus.Shortlisted)
            .OrderBy(x => x.SubmittedAt).ToListAsync(cancellationToken);
        return apps.Select(MapReview);
    }

    public async Task<ScholarshipReviewDto?> GetApplicationForReviewAsync(int applicationId, CancellationToken cancellationToken = default)
    {
        var app = await _db.ScholarshipApplications.Include(x => x.Reviews).FirstOrDefaultAsync(x => x.Id == applicationId, cancellationToken);
        return app == null ? null : MapReview(app);
    }

    public async Task<ScholarshipReviewDto?> SubmitReviewAsync(int applicationId, int reviewerMemberId, SubmitScholarshipReviewDto dto, CancellationToken cancellationToken = default)
    {
        var app = await _db.ScholarshipApplications.Include(x => x.Reviews).FirstOrDefaultAsync(x => x.Id == applicationId, cancellationToken);
        if (app == null) return null;
        var review = app.Reviews.FirstOrDefault(x => x.ReviewerMemberId == reviewerMemberId);
        if (review == null)
        {
            review = new ScholarshipReview { ScholarshipApplicationId = applicationId, ReviewerMemberId = reviewerMemberId };
            _db.ScholarshipReviews.Add(review);
        }
        review.NeedScore = dto.NeedScore; review.MeritScore = dto.MeritScore; review.Comments = dto.Comments; review.ReviewedAt = DateTime.UtcNow;
        if (app.Status == Enums.ScholarshipApplicationStatus.Submitted) app.Status = Enums.ScholarshipApplicationStatus.UnderReview;
        await _db.SaveChangesAsync(cancellationToken);
        return MapReview(app);
    }

    public async Task<bool> IsReviewerAsync(int memberId, CancellationToken cancellationToken = default) =>
        await _db.ScholarshipReviewers.AnyAsync(x => x.MemberId == memberId && x.RemovedAt == null
            && !x.Member!.IsArchived && x.Member.Status == Enums.MembershipStatus.Active, cancellationToken);

    public async Task<IEnumerable<ScholarshipReviewerDto>> GetReviewersAsync(CancellationToken cancellationToken = default) =>
        // An archived reviewer must still be listed, or an admin could not remove them.
        await _db.ScholarshipReviewers.IgnoreQueryFilters().AsNoTracking().Where(x => x.RemovedAt == null)
            .OrderBy(x => x.Member!.FullName).ThenBy(x => x.MemberId)
            .Select(x => new ScholarshipReviewerDto
            {
                MemberId = x.MemberId,
                FullName = x.Member!.FullName,
                MembershipNumber = x.Member.MembershipNumber,
                AppointedAt = x.AppointedAt,
                CanReview = !x.Member.IsArchived && x.Member.Status == Enums.MembershipStatus.Active
            }).ToListAsync(cancellationToken);

    public async Task<ScholarshipReviewerDto> AppointReviewerAsync(int memberId, int adminId, CancellationToken cancellationToken = default)
    {
        var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(x => x.Id == memberId, cancellationToken) ?? throw new KeyNotFoundException("Member not found.");
        if (member.Status != Enums.MembershipStatus.Active) throw new InvalidOperationException("Only an active member can be appointed as a reviewer.");
        if (await _db.ScholarshipReviewers.AnyAsync(x => x.MemberId == memberId && x.RemovedAt == null, cancellationToken)) throw new InvalidOperationException(AlreadyReviewer);

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var reviewer = new ScholarshipReviewer { MemberId = memberId, AppointedByUserId = adminId };
        _db.ScholarshipReviewers.Add(reviewer);
        try { await _db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            // Another admin appointed the same member first.
            _db.Entry(reviewer).State = EntityState.Detached;
            throw new InvalidOperationException(AlreadyReviewer);
        }
        await _activity.LogActivityAsync(memberId, Constants.Scholarships.AuditTypes.ReviewerAppointed, "Appointed as a scholarship reviewer.", adminId, cancellationToken: cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ScholarshipReviewerDto { MemberId = memberId, FullName = member.FullName, MembershipNumber = member.MembershipNumber, AppointedAt = reviewer.AppointedAt, CanReview = true };
    }

    public async Task RemoveReviewerAsync(int memberId, int adminId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var removed = await _db.ScholarshipReviewers.Where(x => x.MemberId == memberId && x.RemovedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.RemovedAt, DateTime.UtcNow).SetProperty(x => x.RemovedByUserId, adminId), cancellationToken);
        if (removed == 0) throw new KeyNotFoundException("This member is not a scholarship reviewer.");
        await _activity.LogActivityAsync(memberId, Constants.Scholarships.AuditTypes.ReviewerRemoved, "Removed as a scholarship reviewer.", adminId, cancellationToken: cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<ScholarshipFundDto> CreateFundAsync(CreateScholarshipFundDto dto, CancellationToken cancellationToken = default)
    {
        var fund = new ScholarshipFund { Name = dto.Name.Trim(), Description = dto.Description.Trim(), NamedAfter = dto.NamedAfter?.Trim(), TargetAmount = dto.TargetAmount, IsActive = dto.IsActive };
        _db.ScholarshipFunds.Add(fund); await _db.SaveChangesAsync(cancellationToken); return MapFund(fund);
    }

    public async Task<ScholarshipCallDto> CreateCallAsync(CreateScholarshipCallDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.ClosesOn <= dto.OpensOn) throw new InvalidRequestException("Closing date must be after opening date.");
        if (!await _db.ScholarshipFunds.AnyAsync(x => x.Id == dto.ScholarshipFundId && x.IsActive, cancellationToken)) throw new KeyNotFoundException("Scholarship fund not found.");
        var call = new ScholarshipCall { ScholarshipFundId = dto.ScholarshipFundId, AcademicYear = dto.AcademicYear.Trim(), OpensOn = DateTime.SpecifyKind(dto.OpensOn, DateTimeKind.Utc), ClosesOn = DateTime.SpecifyKind(dto.ClosesOn, DateTimeKind.Utc), SlotCount = dto.SlotCount, AwardAmount = dto.AwardAmount, EligibilityCriteria = dto.EligibilityCriteria.Trim(), IsActive = dto.IsActive };
        _db.ScholarshipCalls.Add(call); await _db.SaveChangesAsync(cancellationToken); return MapCall(call);
    }

    public async Task<IEnumerable<ScholarshipApplicationDto>> GetApplicationsForAdminAsync(CancellationToken cancellationToken = default)
        => (await _db.ScholarshipApplications.OrderByDescending(x => x.SubmittedAt).ToListAsync(cancellationToken)).Select(MapApplication);

    public async Task<ScholarshipAwardDto> CreateAwardAsync(CreateScholarshipAwardDto dto, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var app = await _db.ScholarshipApplications.FirstOrDefaultAsync(x => x.Id == dto.ScholarshipApplicationId, cancellationToken) ?? throw new KeyNotFoundException("Application not found.");
        var award = await _db.ScholarshipAwards.FirstOrDefaultAsync(x => x.ScholarshipApplicationId == app.Id, cancellationToken);
        if (award == null) { award = new ScholarshipAward { ScholarshipApplicationId = app.Id, Amount = dto.Amount, AwardedOn = DateTime.UtcNow, DisbursementStatus = Enums.DisbursementStatus.Approved }; _db.ScholarshipAwards.Add(award); }
        else if (award.Amount != dto.Amount)
        {
            if (!await ClaimUnpaidAwardAsync(award.Id, cancellationToken))
                throw new InvalidOperationException("The amount cannot change once an award is paid or cancelled.");
            award.Amount = dto.Amount;
        }
        app.Status = Enums.ScholarshipApplicationStatus.Awarded;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return MapAward(award, app.ReferenceCode);
    }

    public async Task<bool> DisburseAwardAsync(int awardId, int adminId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var claimed = await ClaimUnpaidAwardAsync(awardId, cancellationToken);
        var award = await _db.ScholarshipAwards.Include(x => x.ScholarshipApplication).FirstOrDefaultAsync(x => x.Id == awardId, cancellationToken);
        if (award == null || award.ScholarshipApplication == null) return false;
        if (!claimed) return award.DisbursementStatus != Enums.DisbursementStatus.Cancelled;
        var now = DateTime.UtcNow;
        var record = new FinancialRecord
        {
            Year = now.Year,
            RecordType = Enums.FinancialRecordType.Expense,
            FinancialCategory = Enums.FinancialCategory.Grant,
            Date = now,
            Amount = award.Amount,
            Description = $"Scholarship grant - {award.ScholarshipApplication.ReferenceCode}",
            Reference = award.ScholarshipApplication.ReferenceCode,
            CreatedAt = now,
            CreatedByAdminId = adminId
        };
        _db.FinancialRecords.Add(record);
        award.FinancialRecord = record; award.DisbursementStatus = Enums.DisbursementStatus.Paid;
        await _db.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken);
        return true;
    }

    // The update changes nothing. It locks the row until the transaction ends, so a second
    // disbursement or an amount change waits here and then finds the award already settled.
    private async Task<bool> ClaimUnpaidAwardAsync(int awardId, CancellationToken cancellationToken)
        => await _db.ScholarshipAwards
            .Where(x => x.Id == awardId && x.FinancialRecordId == null
                && x.DisbursementStatus != Enums.DisbursementStatus.Paid && x.DisbursementStatus != Enums.DisbursementStatus.Cancelled)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.DisbursementStatus, x => x.DisbursementStatus), cancellationToken) == 1;

    private async Task<string> CreateReferenceCodeAsync(CancellationToken ct)
    {
        for (var i = 0; i < 5; i++)
        {
            var code = $"SCH-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            if (!await _db.ScholarshipApplications.AnyAsync(x => x.ReferenceCode == code, ct)) return code;
        }
        throw new InvalidOperationException("Could not create a unique application reference.");
    }
    private static ScholarshipFundDto MapFund(ScholarshipFund x) => new() { Id = x.Id, Name = x.Name, Description = x.Description, NamedAfter = x.NamedAfter, TargetAmount = x.TargetAmount, IsActive = x.IsActive };
    private static ScholarshipCallDto MapCall(ScholarshipCall x) => new() { Id = x.Id, ScholarshipFundId = x.ScholarshipFundId, AcademicYear = x.AcademicYear, OpensOn = x.OpensOn, ClosesOn = x.ClosesOn, SlotCount = x.SlotCount, AwardAmount = x.AwardAmount, EligibilityCriteria = x.EligibilityCriteria, IsActive = x.IsActive };
    private static ScholarshipApplicationDto MapApplication(ScholarshipApplication x) => new() { Id = x.Id, ScholarshipCallId = x.ScholarshipCallId, ApplicantName = x.ApplicantName, ApplicantEmail = x.ApplicantEmail, ApplicantPhone = x.ApplicantPhone, InstitutionName = x.InstitutionName, Class = x.Class, GuardianName = x.GuardianName, HouseholdIncome = x.HouseholdIncome, NeedStatement = x.NeedStatement, MeritStatement = x.MeritStatement, Status = x.Status, SubmittedAt = x.SubmittedAt, ReferenceCode = x.ReferenceCode };
    private static ScholarshipReviewDto MapReview(ScholarshipApplication x) { var r = x.Reviews.OrderByDescending(y => y.ReviewedAt).FirstOrDefault(); return new() { Id = r?.Id ?? 0, ScholarshipApplicationId = x.Id, ReferenceCode = x.ReferenceCode, NeedScore = r?.NeedScore ?? 0, MeritScore = r?.MeritScore ?? 0, Comments = r?.Comments, ReviewedAt = r?.ReviewedAt }; }
    private static ScholarshipAwardDto MapAward(ScholarshipAward x, string reference) => new() { Id = x.Id, ScholarshipApplicationId = x.ScholarshipApplicationId, ReferenceCode = reference, Amount = x.Amount, AwardedOn = x.AwardedOn, DisbursementStatus = x.DisbursementStatus, FinancialRecordId = x.FinancialRecordId };
}

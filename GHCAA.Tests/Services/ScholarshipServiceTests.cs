using FluentAssertions;
using GHCAA.Application.DTOs;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace GHCAA.Tests.Services;

[TestFixture]
public class ScholarshipServiceTests : TestBase
{
    private ScholarshipService NewService() => new(_context, NewActivity());

    private async Task<ScholarshipCall> SeedOpenCallAsync()
    {
        var fund = new ScholarshipFund
        {
            Name = "Student Aid Fund",
            Description = "Support for students.",
            TargetAmount = 10000m
        };
        _context.ScholarshipFunds.Add(fund);
        await _context.SaveChangesAsync();

        var call = new ScholarshipCall
        {
            ScholarshipFundId = fund.Id,
            AcademicYear = "2026",
            OpensOn = DateTime.UtcNow.AddDays(-1),
            ClosesOn = DateTime.UtcNow.AddDays(1),
            SlotCount = 2,
            AwardAmount = 5000m,
            EligibilityCriteria = "Open to eligible students."
        };
        _context.ScholarshipCalls.Add(call);
        await _context.SaveChangesAsync();
        return call;
    }

    [Test]
    public async Task SubmitApplicationAsync_DoesNotCreateMemberOrUser()
    {
        var call = await SeedOpenCallAsync();
        var membersBefore = await _context.Members.CountAsync();
        var usersBefore = await _context.Users.CountAsync();

        var result = await NewService().SubmitApplicationAsync(call.Id, new CreateScholarshipApplicationDto
        {
            ApplicantName = "Student Applicant",
            ApplicantEmail = "student@example.com",
            ApplicantPhone = "01700000000",
            InstitutionName = "Govt. College",
            Class = "Class 10",
            GuardianName = "Guardian",
            HouseholdIncome = 25000m,
            NeedStatement = "Needs support.",
            MeritStatement = "Strong academic record."
        });

        result.ReferenceCode.Should().StartWith("SCH-");
        result.Status.Should().Be(Enums.ScholarshipApplicationStatus.Submitted);
        (await _context.Members.CountAsync()).Should().Be(membersBefore);
        (await _context.Users.CountAsync()).Should().Be(usersBefore);
    }

    [Test]
    public async Task ReviewQueueAsync_DoesNotExposeApplicantIdentity()
    {
        var call = await SeedOpenCallAsync();
        var application = new ScholarshipApplication
        {
            ScholarshipCallId = call.Id,
            ApplicantName = "Private Student",
            ApplicantEmail = "private@example.com",
            ApplicantPhone = "01700000001",
            InstitutionName = "Private Institution",
            Class = "Class 9",
            GuardianName = "Private Guardian",
            HouseholdIncome = 30000m,
            NeedStatement = "Need statement.",
            MeritStatement = "Merit statement.",
            ReferenceCode = "SCH-TEST-001"
        };
        _context.ScholarshipApplications.Add(application);
        await _context.SaveChangesAsync();

        var review = (await NewService().GetReviewQueueAsync()).Single();

        review.ReferenceCode.Should().Be(application.ReferenceCode);
        review.Should().NotBeNull();
        review.GetType().GetProperty(nameof(ScholarshipApplication.ApplicantName)).Should().BeNull();
    }

    [Test]
    public async Task SubmitApplicationAsync_RejectsApplicationOutsideCallWindow()
    {
        var call = await SeedOpenCallAsync();
        call.OpensOn = DateTime.UtcNow.AddDays(2);
        call.ClosesOn = DateTime.UtcNow.AddDays(3);
        await _context.SaveChangesAsync();

        var action = () => NewService().SubmitApplicationAsync(call.Id, new CreateScholarshipApplicationDto
        {
            ApplicantName = "Late Applicant",
            ApplicantEmail = "late@example.com",
            ApplicantPhone = "01700000003",
            InstitutionName = "Govt. College",
            Class = "Class 8",
            GuardianName = "Guardian",
            HouseholdIncome = 20000m,
            NeedStatement = "Need statement.",
            MeritStatement = "Merit statement."
        });

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("This scholarship call is not accepting applications.");
    }

    [Test]
    public async Task DisburseAwardAsync_IsIdempotent_AndWritesOneGrantRecord()
    {
        var call = await SeedOpenCallAsync();
        var application = new ScholarshipApplication
        {
            ScholarshipCallId = call.Id,
            ApplicantName = "Awarded Student",
            ApplicantEmail = "awarded@example.com",
            ApplicantPhone = "01700000002",
            InstitutionName = "Govt. College",
            Class = "Class 10",
            GuardianName = "Guardian",
            HouseholdIncome = 25000m,
            NeedStatement = "Need statement.",
            MeritStatement = "Merit statement.",
            ReferenceCode = "SCH-TEST-002",
            Status = Enums.ScholarshipApplicationStatus.Awarded
        };
        _context.ScholarshipApplications.Add(application);
        await _context.SaveChangesAsync();
        var award = new ScholarshipAward
        {
            ScholarshipApplicationId = application.Id,
            Amount = 5000m,
            DisbursementStatus = Enums.DisbursementStatus.Approved
        };
        _context.ScholarshipAwards.Add(award);
        await _context.SaveChangesAsync();

        var service = NewService();
        (await service.DisburseAwardAsync(award.Id, 1)).Should().BeTrue();
        (await service.DisburseAwardAsync(award.Id, 1)).Should().BeTrue();

        var grants = await _context.FinancialRecords
            .Where(x => x.FinancialCategory == Enums.FinancialCategory.Grant)
            .ToListAsync();
        grants.Should().ContainSingle();
        grants[0].RecordType.Should().Be(Enums.FinancialRecordType.Expense);
        grants[0].Reference.Should().Be(application.ReferenceCode);
    }

    private async Task<ScholarshipAward> SeedAwardAsync(Enums.DisbursementStatus status)
    {
        var call = await SeedOpenCallAsync();
        var award = new ScholarshipAward
        {
            ScholarshipApplication = new ScholarshipApplication
            {
                ScholarshipCallId = call.Id,
                ApplicantName = "Awarded Student",
                ApplicantEmail = "awarded@example.com",
                ApplicantPhone = "01700000002",
                InstitutionName = "Govt. College",
                Class = "Class 10",
                GuardianName = "Guardian",
                NeedStatement = "Need statement.",
                MeritStatement = "Merit statement.",
                ReferenceCode = "SCH-TEST-003"
            },
            Amount = 5000m,
            DisbursementStatus = status
        };
        _context.ScholarshipAwards.Add(award);
        await _context.SaveChangesAsync();
        return award;
    }

    [Test]
    public async Task DisburseAwardAsync_WritesNothing_WhenAnotherRequestPaidFirst()
    {
        var award = await SeedAwardAsync(Enums.DisbursementStatus.Approved);
        // Written past the tracker, so the award still looks unpaid to this context.
        await _context.ScholarshipAwards.Where(x => x.Id == award.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.DisbursementStatus, Enums.DisbursementStatus.Paid));

        (await NewService().DisburseAwardAsync(award.Id, 1)).Should().BeTrue();

        (await _context.FinancialRecords.AnyAsync(x => x.FinancialCategory == Enums.FinancialCategory.Grant)).Should().BeFalse();
    }

    [Test]
    public async Task DisburseAwardAsync_RefusesACancelledAward()
    {
        var award = await SeedAwardAsync(Enums.DisbursementStatus.Cancelled);

        (await NewService().DisburseAwardAsync(award.Id, 1)).Should().BeFalse();
    }

    [TestCase(Enums.DisbursementStatus.Pending)]
    [TestCase(Enums.DisbursementStatus.Approved)]
    public async Task CreateAwardAsync_ChangesTheAmount_UntilTheAwardIsPaid(Enums.DisbursementStatus status)
    {
        var award = await SeedAwardAsync(status);

        var result = await NewService().CreateAwardAsync(new CreateScholarshipAwardDto { ScholarshipApplicationId = award.ScholarshipApplicationId, Amount = 7000m });

        result.Amount.Should().Be(7000m);
        (await _context.ScholarshipAwards.AsNoTracking().SingleAsync(x => x.Id == award.Id)).Amount.Should().Be(7000m);
    }

    [TestCase(Enums.DisbursementStatus.Paid)]
    [TestCase(Enums.DisbursementStatus.Cancelled)]
    public async Task CreateAwardAsync_RefusesANewAmount_OnceTheAwardIsSettled(Enums.DisbursementStatus status)
    {
        var award = await SeedAwardAsync(status);

        await FluentActions.Awaiting(() => NewService().CreateAwardAsync(new CreateScholarshipAwardDto { ScholarshipApplicationId = award.ScholarshipApplicationId, Amount = 7000m }))
            .Should().ThrowAsync<InvalidOperationException>();

        (await _context.ScholarshipAwards.AsNoTracking().SingleAsync(x => x.Id == award.Id)).Amount.Should().Be(5000m);
    }

    [Test]
    public async Task CreateCallAsync_ClosingBeforeOpening_IsRejectedAsBadRequest()
    {
        var call = await SeedOpenCallAsync();
        var dto = new CreateScholarshipCallDto
        {
            ScholarshipFundId = call.ScholarshipFundId,
            AcademicYear = "2027",
            OpensOn = DateTime.UtcNow.AddDays(10),
            ClosesOn = DateTime.UtcNow.AddDays(5),
            SlotCount = 1,
            AwardAmount = 1000m,
            EligibilityCriteria = "Open."
        };

        await FluentActions.Awaiting(() => NewService().CreateCallAsync(dto))
            .Should().ThrowAsync<InvalidRequestException>();
    }

    private async Task<(Member Member, int AdminId)> SeedMemberAndAdminAsync()
    {
        var member = await CreateAndSaveTestMemberAsync();
        return (member, (await CreateAndSaveTestUserAsync(member.Id, "scholarship.admin")).Id);
    }

    private Task<List<ActivityLog>> ReviewerLogsAsync() => _context.ActivityLogs.AsNoTracking()
        .Where(x => x.ActivityType == Constants.Scholarships.AuditTypes.ReviewerAppointed || x.ActivityType == Constants.Scholarships.AuditTypes.ReviewerRemoved)
        .OrderBy(x => x.Id).ToListAsync();

    [Test, Category("FR-059")]
    public async Task Reviewer_AppointedThenRemoved_LosesAccess()
    {
        var (member, adminId) = await SeedMemberAndAdminAsync();
        var service = NewService();
        (await service.IsReviewerAsync(member.Id)).Should().BeFalse();

        await service.AppointReviewerAsync(member.Id, adminId);
        (await service.IsReviewerAsync(member.Id)).Should().BeTrue();

        await service.RemoveReviewerAsync(member.Id, adminId);
        (await service.IsReviewerAsync(member.Id)).Should().BeFalse();
        (await service.GetReviewersAsync()).Should().BeEmpty();

        var row = await _context.ScholarshipReviewers.AsNoTracking().SingleAsync();
        row.AppointedByUserId.Should().Be(adminId);
        row.RemovedByUserId.Should().Be(adminId);
        row.RemovedAt.Should().NotBeNull();
        var logs = await ReviewerLogsAsync();
        logs.Select(x => x.ActivityType).Should().Equal(Constants.Scholarships.AuditTypes.ReviewerAppointed, Constants.Scholarships.AuditTypes.ReviewerRemoved);
        logs.Should().OnlyContain(x => x.MemberId == member.Id && x.ActorId == adminId);
    }

    [Test]
    public async Task RemoveReviewer_KeepsReviewsGiven()
    {
        var award = await SeedAwardAsync(Enums.DisbursementStatus.Approved);
        var (member, adminId) = await SeedMemberAndAdminAsync();
        var service = NewService();
        await service.AppointReviewerAsync(member.Id, adminId);
        await service.SubmitReviewAsync(award.ScholarshipApplicationId, member.Id, new SubmitScholarshipReviewDto { NeedScore = 80, MeritScore = 70 });

        await service.RemoveReviewerAsync(member.Id, adminId);

        var review = await _context.ScholarshipReviews.AsNoTracking().SingleAsync();
        review.ReviewerMemberId.Should().Be(member.Id);
        review.NeedScore.Should().Be(80);
    }

    [Test]
    public async Task AppointReviewer_AfterRemoval_StartsANewRow()
    {
        var (member, adminId) = await SeedMemberAndAdminAsync();
        var service = NewService();
        await service.AppointReviewerAsync(member.Id, adminId);
        await service.RemoveReviewerAsync(member.Id, adminId);

        await service.AppointReviewerAsync(member.Id, adminId);

        (await service.IsReviewerAsync(member.Id)).Should().BeTrue();
        (await _context.ScholarshipReviewers.CountAsync()).Should().Be(2);
    }

    [Test]
    public async Task AppointReviewer_Twice_IsRefusedAndLogsOnce()
    {
        var (member, adminId) = await SeedMemberAndAdminAsync();
        var service = NewService();
        await service.AppointReviewerAsync(member.Id, adminId);

        await FluentActions.Awaiting(() => service.AppointReviewerAsync(member.Id, adminId)).Should().ThrowAsync<InvalidOperationException>();

        (await _context.ScholarshipReviewers.CountAsync()).Should().Be(1);
        (await ReviewerLogsAsync()).Should().ContainSingle();
        _context.ChangeTracker.Entries<ScholarshipReviewer>().Should().NotContain(x => x.State == EntityState.Added);
    }

    [Test]
    public async Task AppointReviewer_UnknownMember_IsNotFound()
    {
        await FluentActions.Awaiting(() => NewService().AppointReviewerAsync(999999, 1)).Should().ThrowAsync<KeyNotFoundException>();
    }

    [Test]
    public async Task AppointReviewer_MemberNotActive_IsRefused()
    {
        var (member, adminId) = await SeedMemberAndAdminAsync();
        member.Status = Enums.MembershipStatus.InactivePayment;
        await _context.SaveChangesAsync();

        await FluentActions.Awaiting(() => NewService().AppointReviewerAsync(member.Id, adminId)).Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task RemoveReviewer_NotAReviewer_IsNotFoundAndLogsNothing()
    {
        var (member, adminId) = await SeedMemberAndAdminAsync();

        await FluentActions.Awaiting(() => NewService().RemoveReviewerAsync(member.Id, adminId)).Should().ThrowAsync<KeyNotFoundException>();

        (await ReviewerLogsAsync()).Should().BeEmpty();
    }

    [TestCase(true, Enums.MembershipStatus.Active)]
    [TestCase(false, Enums.MembershipStatus.InactivePayment)]
    public async Task Reviewer_WhoIsNoLongerAnActiveMember_LosesAccessButCanBeRemoved(bool archived, Enums.MembershipStatus status)
    {
        var (member, adminId) = await SeedMemberAndAdminAsync();
        var service = NewService();
        await service.AppointReviewerAsync(member.Id, adminId);
        member.IsArchived = archived;
        member.Status = status;
        await _context.SaveChangesAsync();
        DetachAll();

        (await service.IsReviewerAsync(member.Id)).Should().BeFalse();
        var listed = (await service.GetReviewersAsync()).Should().ContainSingle().Subject;
        listed.FullName.Should().Be(member.FullName);
        listed.CanReview.Should().BeFalse();
        await service.RemoveReviewerAsync(member.Id, adminId);
        (await service.GetReviewersAsync()).Should().BeEmpty();
    }
}

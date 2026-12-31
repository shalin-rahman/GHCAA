using FluentAssertions;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Options;
using GHCAA.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace GHCAA.Tests.Services;

[TestFixture]
public class FinancialServiceTests : TestBase
{
    private FinancialService _service = null!;
    private Mock<ICommunicationService> _communicationMock = null!;
    private Mock<INotificationService> _notificationMock = null!;
    private Mock<IActivityService> _activityMock = null!;

    [SetUp]
    public async Task Setup()
    {
        _communicationMock = new Mock<ICommunicationService>();
        _notificationMock = new Mock<INotificationService>();

        var storageMock = new Mock<IFileStorageService>();
        var realTimeMock = new Mock<IRealTimeService>();
        var loggerMock = new Mock<ILogger<FinancialService>>();
        var generalSettings = Options.Create(new GeneralSettingsOptions());
        var userMock = new Mock<IUserService>();
        _activityMock = new Mock<IActivityService>();
        var gamificationMock = new Mock<IGamificationService>();
        var orgConfigMock = new Mock<IOrgConfigService>();

        _service = new FinancialService(
            _context,
            _communicationMock.Object,
            _notificationMock.Object,
            storageMock.Object,
            realTimeMock.Object,
            loggerMock.Object,
            generalSettings,
            userMock.Object,
            _activityMock.Object,
            gamificationMock.Object,
            orgConfigMock.Object,
            new Mock<IServiceProvider>().Object);

        if (!await _context.MembershipFeeConfigs.AnyAsync())
        {
            _context.MembershipFeeConfigs.Add(new MembershipFeeConfig { MembershipType = Enums.MembershipType.General, Amount = 1000, EffectiveDate = new DateTime(2023, 1, 1), Description = "Base Fee" });
            await _context.SaveChangesAsync();
        }
    }

    // Full-detail active member (Status + AcademicHistory) shared by the tests below that touch
    // membership-fee/dues logic, as opposed to CreateMinimalMemberAsync used for FK-only cases.
    private async Task<Member> CreateActiveMemberWithHistoryAsync(string fullName, string email, string nid)
    {
        var member = new Member
        {
            FullName = fullName,
            Email = email,
            NID = nid,
            MobileNo = nid,
            Status = Enums.MembershipStatus.Active,
            FatherName = "F",
            MotherName = "M",
            PresentAddress = "A",
            PermanentAddress = "A",
            EmergencyContactName = "E",
            EmergencyContactRelation = "R",
            EmergencyContactPhone = "0",
            AcademicHistory = new List<AcademicRecord> { new AcademicRecord { InstitutionName = "Govt. Haraganga College", Degree = "HSC", Subject = "Science", PassingYear = 2005, IsOrgProfile = true } }
        };
        _context.Members.Add(member);
        await _context.SaveChangesAsync();
        return member;
    }

    [Category("FR-21")]
    [Category("FR-22")]
    [Category("DC-14")]
    [Test]
    public async Task RecordPaymentAsync_ShouldAddPaymentAndReturnDto()
    {
        var member = await CreateActiveMemberWithHistoryAsync("Payer", "fsp@e.com", "FSP1");

        var dto = new CreatePaymentHistoryDto { MemberId = member.Id, Amount = 500, TransactionId = "TRX-FSP-100", PaidAt = DateTime.UtcNow, Notes = "Test Payment" };
        var result = await _service.RecordPaymentAsync(dto);

        result.Should().NotBeNull();
        result.TransactionId.Should().Be("TRX-FSP-100");
        result.Amount.Should().Be(500);

        var dbPayment = await _context.PaymentHistories.FirstOrDefaultAsync(p => p.TransactionId == "TRX-FSP-100");
        dbPayment.Should().NotBeNull();
        dbPayment!.MemberId.Should().Be(member.Id);

        // 82.21: the in-app notification routes through PAYMENT_RECEIVED, the same template
        // code SendIndividualEmailAsync just used above for the email side.
        _notificationMock.Verify(x => x.CreateNotificationFromTemplateAsync(
            member.Id, Constants.TemplateCodes.PaymentReceived, Enums.NotificationType.GeneralSystem,
            It.IsAny<string>(), It.IsAny<string>(),
            It.Is<Dictionary<string, string>?>(v => v != null && v["Amount"] == "500.00" && v["TrxID"] == "TRX-FSP-100"),
            It.IsAny<string?>(), It.IsAny<System.Threading.CancellationToken>()), Times.Once);
    }

    // 82.32: a guest event payment (AllowNonMembers) reaches this with no MemberId at all.
    // GatewaysController used to pass `memberId ?? 0`, which threw a foreign-key DbUpdateException
    // because Member Id 0 does not exist. This pins that a null MemberId is recorded, not defaulted,
    // and that recording one does not attempt member-scoped notification/receipt-storage side
    // effects that would themselves throw for a member that does not exist.
    [Category("FR-22")]
    [Test]
    public async Task RecordPaymentAsync_WithNullMemberId_RecordsGuestPaymentWithoutThrowing()
    {
        var dto = new CreatePaymentHistoryDto { MemberId = null, Amount = 200, TransactionId = "TRX-GUEST-1", PaidAt = DateTime.UtcNow, Notes = "Guest event fee" };

        var act = async () => await _service.RecordPaymentAsync(dto);
        await act.Should().NotThrowAsync();

        var dbPayment = await _context.PaymentHistories.FirstOrDefaultAsync(p => p.TransactionId == "TRX-GUEST-1");
        dbPayment.Should().NotBeNull();
        dbPayment!.MemberId.Should().BeNull();

        _notificationMock.Verify(x => x.CreateNotificationAsync(
            It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Enums.NotificationType>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdatePaymentStatusAsync_Completed_NotifiesThroughPaymentStatusUpdatedTemplate()
    {
        var member = await CreateActiveMemberWithHistoryAsync("Payer2", "fsp2@e.com", "FSP2");
        var payment = new PaymentHistory { MemberId = member.Id, Amount = 500, TransactionId = "FSM-T300", Status = Enums.PaymentStatus.Pending, PaidAt = DateTime.UtcNow };
        _context.PaymentHistories.Add(payment);
        await _context.SaveChangesAsync();

        await _service.UpdatePaymentStatusAsync(payment.Id, Enums.PaymentStatus.Completed);

        // 82.21: this routes through PAYMENT_STATUS_UPDATED so an admin-edited template
        // changes the in-app text too, not just an untouched literal string.
        _notificationMock.Verify(x => x.CreateNotificationFromTemplateAsync(
            member.Id, Constants.TemplateCodes.PaymentStatusUpdated, Enums.NotificationType.GeneralSystem,
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, string>?>(), It.IsAny<string?>(),
            It.IsAny<System.Threading.CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GetMemberPaymentHistoryAsync_ShouldReturnDtoList()
    {
        var member = await CreateActiveMemberWithHistoryAsync("History User", "fsh@e.com", "FSH1");

        _context.PaymentHistories.Add(new PaymentHistory { MemberId = member.Id, TransactionId = "FSH-T1", Amount = 100, PaidAt = DateTime.UtcNow.AddDays(-1), Status = Enums.PaymentStatus.Completed });
        _context.PaymentHistories.Add(new PaymentHistory { MemberId = member.Id, TransactionId = "FSH-T2", Amount = 200, PaidAt = DateTime.UtcNow, Status = Enums.PaymentStatus.Pending });
        await _context.SaveChangesAsync();

        var result = await _service.GetMemberPaymentHistoryAsync(member.Id);

        result.Should().HaveCount(2);
        result.First().TransactionId.Should().Be("FSH-T2"); // Ordered by Date Descending
    }

    [Category("FR-20")]
    [Test]
    public async Task GenerateAnnualDuesAsync_ShouldCreateDuesForActiveMembers()
    {
        var member = await CreateActiveMemberWithHistoryAsync("Active User", "fsg@e.com", "FSG1");

        await _service.GenerateAnnualDuesAsync(2024);

        var due = await _context.MembershipDues.FirstOrDefaultAsync(d => d.MemberId == member.Id);
        due.Should().NotBeNull();
        due!.Amount.Should().Be(1000);
        due.Year.Should().Be(2024);
    }

    // 98.15. Existing dues are now read once for the year. A member billed this year is skipped,
    // and a due from another year does not stop a new one.
    [Category("FR-20")]
    [Test]
    public async Task GenerateAnnualDuesAsync_SkipsMembersAlreadyBilledThatYearOnly()
    {
        var billed = await CreateActiveMemberWithHistoryAsync("Billed User", "fsb@e.com", "FSB1");
        var lastYear = await CreateActiveMemberWithHistoryAsync("Last Year User", "fsl@e.com", "FSL1");
        _context.MembershipDues.Add(new MembershipDue { MemberId = billed.Id, Year = 2024, Amount = 700, DueDate = DateTime.UtcNow });
        _context.MembershipDues.Add(new MembershipDue { MemberId = lastYear.Id, Year = 2023, Amount = 700, DueDate = DateTime.UtcNow });
        await _context.SaveChangesAsync();

        await _service.GenerateAnnualDuesAsync(2024);

        var dues2024 = await _context.MembershipDues.AsNoTracking().Where(d => d.Year == 2024).ToListAsync();
        dues2024.Where(d => d.MemberId == billed.Id).Should().ContainSingle().Which.Amount.Should().Be(700);
        dues2024.Where(d => d.MemberId == lastYear.Id).Should().ContainSingle().Which.Amount.Should().Be(1000);
    }

    [Test]
    public async Task MarkDueAsPaidAsync_ShouldUpdateStatus()
    {
        var member = await CreateActiveMemberWithHistoryAsync("M", "fsm@e.com", "FSM1");

        var due = new MembershipDue { MemberId = member.Id, Year = 2025, Amount = 1000, DueDate = DateTime.UtcNow, IsPaid = false };
        _context.MembershipDues.Add(due);
        var payment = new PaymentHistory { MemberId = member.Id, Amount = 1000, TransactionId = "FSM-T123", Status = Enums.PaymentStatus.Completed, PaidAt = DateTime.UtcNow };
        _context.PaymentHistories.Add(payment);
        await _context.SaveChangesAsync();

        var result = await _service.MarkDueAsPaidAsync(due.Id, payment.Id);

        result.Should().BeTrue();
        var updated = await _context.MembershipDues.FindAsync(due.Id);
        updated!.IsPaid.Should().BeTrue();
        updated.PaymentHistoryId.Should().Be(payment.Id);
    }

    [Test]
    public async Task AddMembershipFeeConfig_ShouldCreateNewConfig()
    {
        var dto = new CreateMembershipFeeConfigDto { MembershipType = "General", Amount = 1500, EffectiveDate = DateTime.UtcNow.AddDays(1), Description = "New Fee" };
        var result = await _service.AddMembershipFeeConfigAsync(dto, 1);

        result.Should().NotBeNull();
        result.Amount.Should().Be(1500);

        var dbConfig = await _context.MembershipFeeConfigs.FindAsync(result.Id);
        dbConfig.Should().NotBeNull();
        dbConfig!.MembershipType.Should().Be(Enums.MembershipType.General);
    }

    [Test]
    public async Task GetApplicableMembershipFeeAsync_ShouldReturnCorrectFee()
    {
        // Seed adds General=1000 for effective 2023-01-01; add a 2025 future fee
        _context.MembershipFeeConfigs.Add(new MembershipFeeConfig { MembershipType = Enums.MembershipType.General, Amount = 2000, EffectiveDate = new DateTime(2025, 1, 1), Description = "Future Fee" });
        await _context.SaveChangesAsync();

        var fee2024 = await _service.GetApplicableMembershipFeeAsync(Enums.MembershipType.General, 2024);
        var fee2025 = await _service.GetApplicableMembershipFeeAsync(Enums.MembershipType.General, 2025);

        fee2024.Should().Be(1000);
        fee2025.Should().Be(2000);
    }

    // Minimal member for tests that only need a valid MemberId FK, not membership status/history.
    private async Task<Member> CreateMinimalMemberAsync(string suffix)
    {
        var member = new Member { FullName = suffix, Email = $"{suffix.ToLowerInvariant()}@e.com", NID = suffix, MobileNo = suffix, FatherName = "F", MotherName = "M", PresentAddress = "A", PermanentAddress = "P", EmergencyContactName = "E", EmergencyContactRelation = "R", EmergencyContactPhone = "0" };
        _context.Members.Add(member);
        await _context.SaveChangesAsync();
        return member;
    }

    [Test]
    public async Task GetSavedPaymentMethodsAsync_ShouldReturnSavedMethods()
    {
        var member = await CreateMinimalMemberAsync("U1");

        _context.SavedPaymentMethods.Add(new SavedPaymentMethod { MemberId = member.Id, Method = "BKash", AccountNumber = "01711", DisplayName = "My BKash", LastUsedAt = DateTime.UtcNow });
        await _context.SaveChangesAsync();

        var result = await _service.GetSavedPaymentMethodsAsync(member.Id);

        result.Should().HaveCount(1);
        result.First().Method.Should().Be("BKash");
    }

    [Test]
    public async Task AddSavedPaymentMethodAsync_ShouldCreateMethod()
    {
        var member = await CreateMinimalMemberAsync("U2");

        var dto = new CreateSavedPaymentMethodDto { Method = "Nagad", AccountNumber = "01811", DisplayName = "Nagad Personal" };
        var result = await _service.AddSavedPaymentMethodAsync(member.Id, dto);

        result.Should().NotBeNull();
        result.Method.Should().Be("Nagad");

        var dbMethod = await _context.SavedPaymentMethods.FirstOrDefaultAsync(m => m.MemberId == member.Id);
        dbMethod.Should().NotBeNull();
    }

    [Test]
    public async Task DeleteSavedPaymentMethodAsync_ShouldRemoveMethodIfOwner()
    {
        var member = await CreateMinimalMemberAsync("U3");

        var method = new SavedPaymentMethod { MemberId = member.Id, Method = "Rocket", AccountNumber = "01911", DisplayName = "Rocket", LastUsedAt = DateTime.UtcNow };
        _context.SavedPaymentMethods.Add(method);
        await _context.SaveChangesAsync();

        var result = await _service.DeleteSavedPaymentMethodAsync(member.Id, method.Id);

        result.Should().BeTrue();
        var exists = await _context.SavedPaymentMethods.AnyAsync(m => m.Id == method.Id);
        exists.Should().BeFalse();
    }

    [Test]
    public async Task GetMembershipFeeConfigsAsync_ShouldReturnAllConfigs()
    {
        // Setup ensures at least 1 config exists.
        var configs = await _service.GetMembershipFeeConfigsAsync();
        configs.Should().NotBeEmpty();
    }

    [Test]
    public async Task UpdateMembershipFeeConfigAsync_ShouldModifyExistingConfig()
    {
        var current = await _context.MembershipFeeConfigs.FirstAsync();
        var dto = new UpdateMembershipFeeConfigDto { Id = current.Id, Amount = 9999, EffectiveDate = current.EffectiveDate, Description = "Updated" };

        var result = await _service.UpdateMembershipFeeConfigAsync(dto, 1);

        result.Amount.Should().Be(9999);
        var updated = await _context.MembershipFeeConfigs.FindAsync(current.Id);
        updated!.Amount.Should().Be(9999);
    }

    // 62.56g: Category + MembershipType + EffectiveDate is the fee row's key.
    [Test]
    [Category("FR-42")]
    public async Task AddMembershipFeeConfig_Throws_WhenSameKeyExists()
    {
        var date = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await _service.AddMembershipFeeConfigAsync(new CreateMembershipFeeConfigDto { MembershipType = "General", Amount = 1500, EffectiveDate = date }, 1);

        var act = () => _service.AddMembershipFeeConfigAsync(new CreateMembershipFeeConfigDto { MembershipType = "General", Amount = 1800, EffectiveDate = date }, 1);

        await act.Should().ThrowAsync<DuplicateKeyException>().WithMessage("*General*2030-01-01*");
    }

    [Test]
    [Category("FR-42")]
    public async Task AddMembershipFeeConfig_AllowsSameDate_ForAnotherMembershipType()
    {
        var date = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await _service.AddMembershipFeeConfigAsync(new CreateMembershipFeeConfigDto { MembershipType = "General", Amount = 1500, EffectiveDate = date }, 1);

        var result = await _service.AddMembershipFeeConfigAsync(new CreateMembershipFeeConfigDto { MembershipType = "Associate", Amount = 800, EffectiveDate = date }, 1);

        result.Id.Should().BeGreaterThan(0);
    }

    [Test]
    [Category("FR-42")]
    public async Task UpdateMembershipFeeConfigAsync_Throws_WhenMovedOntoAnotherRowsKey()
    {
        var taken = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await _service.AddMembershipFeeConfigAsync(new CreateMembershipFeeConfigDto { MembershipType = "General", Amount = 1500, EffectiveDate = taken }, 1);
        var other = await _service.AddMembershipFeeConfigAsync(new CreateMembershipFeeConfigDto { MembershipType = "General", Amount = 1600, EffectiveDate = taken.AddYears(1) }, 1);

        var act = () => _service.UpdateMembershipFeeConfigAsync(new UpdateMembershipFeeConfigDto { Id = other.Id, Amount = 1600, EffectiveDate = taken }, 1);

        await act.Should().ThrowAsync<DuplicateKeyException>();
    }

    [Test]
    [Category("FR-42")]
    public async Task UpdateMembershipFeeConfigAsync_KeepingItsOwnKey_Succeeds()
    {
        var date = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var row = await _service.AddMembershipFeeConfigAsync(new CreateMembershipFeeConfigDto { MembershipType = "General", Amount = 1500, EffectiveDate = date }, 1);

        var result = await _service.UpdateMembershipFeeConfigAsync(new UpdateMembershipFeeConfigDto { Id = row.Id, Amount = 1750, EffectiveDate = date }, 1);

        result.Amount.Should().Be(1750);
    }

    [Test]
    public async Task RecordMembershipChangeAsync_ShouldCreateHistoryRecord()
    {
        var member = await CreateAndSaveTestMemberAsync("CHG", "chg@e.com", "CHG1", "CHG1");
        await _service.RecordMembershipChangeAsync(member.Id, "General", "Life", 1, "Upgrade");

        var history = await _context.MembershipHistories.Where(h => h.MemberId == member.Id).ToListAsync();
        history.Should().HaveCount(1);
        history[0].ChangedFrom.Should().Be("General");
        history[0].ChangedTo.Should().Be("Life");
    }

    [Category("FR-25")]
    [Category("FR-44")]
    [Category("DC-14")]
    [Test]
    public async Task DeletePaymentAsync_ShouldRemovePaymentAndLogActivity()
    {
        var member = await CreateMinimalMemberAsync("DelPay1");
        var p = new PaymentHistory { MemberId = member.Id, TransactionId = "DEL-T1", Amount = 100, Status = Enums.PaymentStatus.Completed, PaidAt = DateTime.UtcNow };
        _context.PaymentHistories.Add(p);
        await _context.SaveChangesAsync();

        var result = await _service.DeletePaymentAsync(p.Id, adminId: 1);

        result.Should().BeTrue();

        // 82.32: since 82.16, "delete" is soft — PaymentHistoryConfiguration's query filter hides
        // the row, it does not remove it. The plain AnyAsync() this used to assert with would pass
        // identically if DeletePaymentAsync stamped nothing at all, since the filter alone accounts
        // for the false. IgnoreQueryFilters() checks what the row actually holds.
        var stillThere = await _context.PaymentHistories.IgnoreQueryFilters().FirstOrDefaultAsync(ph => ph.Id == p.Id);
        stillThere.Should().NotBeNull("a payment must never be physically removed");
        stillThere!.IsArchived.Should().BeTrue();
        stillThere.DeletedByAdminId.Should().Be(1);
    }

    // 80.13: extracted from FinancialsController/GatewaysController so neither touches
    // ApplicationDbContext directly.
    [Test]
    public async Task GetPaymentOwnerMemberIdAsync_ReturnsMemberId_WhenPaymentExists()
    {
        var member = await CreateMinimalMemberAsync("Owner1");
        var payment = new PaymentHistory { MemberId = member.Id, Amount = 100, TransactionId = "T1", PaidAt = DateTime.UtcNow };
        _context.PaymentHistories.Add(payment);
        await _context.SaveChangesAsync();

        var result = await _service.GetPaymentOwnerMemberIdAsync(payment.Id);

        result.Should().Be(member.Id);
    }

    [Test]
    public async Task GetPaymentOwnerMemberIdAsync_ReturnsNull_WhenPaymentDoesNotExist()
    {
        var result = await _service.GetPaymentOwnerMemberIdAsync(-1);

        result.Should().BeNull();
    }

    [Test]
    public async Task GetMemberIdForUserAsync_ReturnsMemberId_WhenUserExists()
    {
        var member = await CreateMinimalMemberAsync("UserLink1");
        var user = new User { Username = "u", PasswordHash = "h", SecurityStamp = "s", CreatedAt = DateTime.UtcNow, MemberId = member.Id };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var result = await _service.GetMemberIdForUserAsync(user.Id);

        result.Should().Be(member.Id);
    }

    [Test]
    public async Task IsGatewayPaymentAlreadyProcessedAsync_ReturnsTrue_OnlyWhenCompletedWithMatchingGatewayId()
    {
        var member = await CreateMinimalMemberAsync("GwCheck1");
        var payment = new PaymentHistory { MemberId = member.Id, Amount = 100, TransactionId = "T2", PaidAt = DateTime.UtcNow, GatewayPaymentId = "gw-1", Status = Enums.PaymentStatus.Completed };
        _context.PaymentHistories.Add(payment);
        await _context.SaveChangesAsync();

        (await _service.IsGatewayPaymentAlreadyProcessedAsync("gw-1")).Should().BeTrue();
        (await _service.IsGatewayPaymentAlreadyProcessedAsync("gw-unknown")).Should().BeFalse();
    }

    [Test]
    public async Task GetPaymentSnapshotByTransactionIdAsync_ReturnsMappedDto()
    {
        var member = await CreateMinimalMemberAsync("Snap1");
        var payment = new PaymentHistory { MemberId = member.Id, Amount = 250, TransactionId = "T3", PaidAt = DateTime.UtcNow, Notes = "n" };
        _context.PaymentHistories.Add(payment);
        await _context.SaveChangesAsync();

        var dto = await _service.GetPaymentSnapshotByTransactionIdAsync("T3");

        dto.Should().NotBeNull();
        dto!.Id.Should().Be(payment.Id);
        dto.MemberId.Should().Be(member.Id);
        dto.Amount.Should().Be(250);
        dto.Notes.Should().Be("n");
    }

    [Test]
    public async Task StampGatewayPaymentIdAsync_PersistsGatewayPaymentId()
    {
        var member = await CreateMinimalMemberAsync("StampGw1");
        var payment = new PaymentHistory { MemberId = member.Id, Amount = 100, TransactionId = "T4", PaidAt = DateTime.UtcNow };
        _context.PaymentHistories.Add(payment);
        await _context.SaveChangesAsync();

        await _service.StampGatewayPaymentIdAsync(payment.Id, "gw-stamped");

        var updated = await _context.PaymentHistories.FindAsync(payment.Id);
        updated!.GatewayPaymentId.Should().Be("gw-stamped");
    }

    private async Task<PaymentHistory> AddPaymentAsync(int memberId, string trx, decimal amount, Enums.PaymentStatus status, DateTime paidAt, Enums.FinancialCategory category = Enums.FinancialCategory.MembershipFee)
    {
        var payment = new PaymentHistory { MemberId = memberId, TransactionId = trx, Amount = amount, Status = status, PaidAt = paidAt, FinancialCategory = category, Notes = "member note" };
        _context.PaymentHistories.Add(payment);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
        return payment;
    }

    private async Task<MembershipDue> AddDueAsync(int memberId, int year, decimal amount)
    {
        var due = new MembershipDue { MemberId = memberId, Year = year, Amount = amount, DueDate = new DateTime(year, 12, 31) };
        _context.MembershipDues.Add(due);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
        return due;
    }

    [Category("FR-21")]
    [Category("FR-23")]
    [Test]
    public async Task Verify_PendingPayment_MarksDuePaid()
    {
        var member = await CreateMinimalMemberAsync("VR1");
        var due = await AddDueAsync(member.Id, 2026, 1000);
        await AddDueAsync(member.Id, 2025, 800);
        var payment = await AddPaymentAsync(member.Id, "TRX-VR1", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow.AddDays(-1));

        var result = await _service.VerifyPaymentAsync(payment.Id, 42);

        result.Outcome.Should().Be(PaymentReviewOutcome.Done);
        result.DueId.Should().Be(due.Id);
        _context.ChangeTracker.Clear();
        var saved = await _context.PaymentHistories.SingleAsync(p => p.Id == payment.Id);
        saved.Status.Should().Be(Enums.PaymentStatus.Completed);
        saved.UpdatedByAdminId.Should().Be(42);
        var savedDue = await _context.MembershipDues.SingleAsync(d => d.Id == due.Id);
        savedDue.IsPaid.Should().BeTrue();
        savedDue.PaymentDate.Should().NotBeNull();
        savedDue.PaymentHistoryId.Should().Be(payment.Id);
        (await _context.MembershipDues.CountAsync(d => d.MemberId == member.Id && d.IsPaid)).Should().Be(1);
    }

    [Category("FR-23")]
    [Test]
    public async Task Verify_TwoDuesOfSameAmount_LeavesDuesAlone()
    {
        var member = await CreateMinimalMemberAsync("VR2");
        await AddDueAsync(member.Id, 2025, 1000);
        await AddDueAsync(member.Id, 2026, 1000);
        var payment = await AddPaymentAsync(member.Id, "TRX-VR2", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);

        var result = await _service.VerifyPaymentAsync(payment.Id, 42);

        result.Outcome.Should().Be(PaymentReviewOutcome.Done);
        result.DueId.Should().BeNull();
        (await _context.MembershipDues.AnyAsync(d => d.MemberId == member.Id && d.IsPaid)).Should().BeFalse();
    }

    [Category("FR-23")]
    [Test]
    public async Task Verify_SecondPaymentForSameDue_LeavesFirstLinkAlone()
    {
        var member = await CreateMinimalMemberAsync("VR4");
        var due = await AddDueAsync(member.Id, 2026, 1000);
        var first = await AddPaymentAsync(member.Id, "TRX-VR4A", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow.AddDays(-2));
        var second = await AddPaymentAsync(member.Id, "TRX-VR4B", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow.AddDays(-1));

        (await _service.VerifyPaymentAsync(first.Id, 42)).DueId.Should().Be(due.Id);
        var result = await _service.VerifyPaymentAsync(second.Id, 42);

        result.Outcome.Should().Be(PaymentReviewOutcome.Done);
        result.DueId.Should().BeNull();
        _context.ChangeTracker.Clear();
        (await _context.MembershipDues.SingleAsync(d => d.Id == due.Id)).PaymentHistoryId.Should().Be(first.Id);
    }

    [Category("FR-23")]
    [Test]
    public async Task Verify_EventPayment_DoesNotTouchDues()
    {
        var member = await CreateMinimalMemberAsync("VR3");
        await AddDueAsync(member.Id, 2026, 500);
        var payment = await AddPaymentAsync(member.Id, "TRX-VR3", 500, Enums.PaymentStatus.Pending, DateTime.UtcNow, Enums.FinancialCategory.Event);

        var result = await _service.VerifyPaymentAsync(payment.Id, 42);

        result.DueId.Should().BeNull();
        (await _context.MembershipDues.AnyAsync(d => d.MemberId == member.Id && d.IsPaid)).Should().BeFalse();
    }

    [Category("FR-21")]
    [Category("FR-23")]
    [Test]
    public async Task Reject_StoresReasonAndSetsFailed()
    {
        var member = await CreateMinimalMemberAsync("RJ1");
        var due = await AddDueAsync(member.Id, 2026, 1000);
        var payment = await AddPaymentAsync(member.Id, "TRX-RJ1", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);

        var result = await _service.RejectPaymentAsync(payment.Id, 42, "  TrxID not found in bKash statement  ");

        result.Outcome.Should().Be(PaymentReviewOutcome.Done);
        _context.ChangeTracker.Clear();
        var saved = await _context.PaymentHistories.SingleAsync(p => p.Id == payment.Id);
        saved.Status.Should().Be(Enums.PaymentStatus.Failed);
        saved.Notes.Should().Be("member note");
        saved.RejectionReason.Should().Be("TrxID not found in bKash statement");
        saved.UpdatedByAdminId.Should().Be(42);
        (await _context.MembershipDues.SingleAsync(d => d.Id == due.Id)).IsPaid.Should().BeFalse();
        _activityMock.Verify(x => x.LogActivityAsync(member.Id, Constants.PaymentReview.RejectedAuditType, It.IsAny<string>(), 42,
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.Is<string?>(m => m!.Contains("\"OldStatus\":\"Pending\"") && m.Contains("\"NewStatus\":\"Failed\"")),
            It.IsAny<CancellationToken>(), It.IsAny<DateTime?>()), Times.Once);
        _notificationMock.Verify(x => x.CreateNotificationFromTemplateAsync(member.Id, Constants.TemplateCodes.PaymentStatusUpdated,
            It.IsAny<Enums.NotificationType>(), It.IsAny<string>(), It.IsAny<string>(),
            It.Is<Dictionary<string, string>>(v => v["Status"] == "Failed" && v["Reason"] == "TrxID not found in bKash statement"),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Category("FR-23")]
    [TestCase("")]
    [TestCase("  ")]
    [TestCase(" a\t\n ")]
    [TestCase("ab")]
    public async Task Reject_TooShortReason_ReturnsInvalidReasonAndChangesNothing(string reason)
    {
        var member = await CreateMinimalMemberAsync("RJ2" + reason.Length);
        var payment = await AddPaymentAsync(member.Id, "TRX-RJ2-" + reason.Length, 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);

        var result = await _service.RejectPaymentAsync(payment.Id, 42, reason);

        result.Outcome.Should().Be(PaymentReviewOutcome.InvalidReason);
        (await _context.PaymentHistories.SingleAsync(p => p.Id == payment.Id)).Status.Should().Be(Enums.PaymentStatus.Pending);
    }

    [Category("FR-23")]
    [Test]
    public async Task Verify_SettledPayment_ReturnsSettled()
    {
        var member = await CreateMinimalMemberAsync("ST1");
        var due = await AddDueAsync(member.Id, 2026, 1000);
        var payment = await AddPaymentAsync(member.Id, "TRX-ST1", 1000, Enums.PaymentStatus.Failed, DateTime.UtcNow);

        var result = await _service.VerifyPaymentAsync(payment.Id, 42);

        result.Outcome.Should().Be(PaymentReviewOutcome.Settled);
        (await _context.PaymentHistories.SingleAsync(p => p.Id == payment.Id)).Status.Should().Be(Enums.PaymentStatus.Failed);
        (await _context.MembershipDues.SingleAsync(d => d.Id == due.Id)).IsPaid.Should().BeFalse();
        _notificationMock.VerifyNoOtherCalls();
    }

    [Category("FR-23")]
    [Test]
    public async Task Reject_SettledPayment_ReturnsSettled()
    {
        var member = await CreateMinimalMemberAsync("ST2");
        var payment = await AddPaymentAsync(member.Id, "TRX-ST2", 1000, Enums.PaymentStatus.Completed, DateTime.UtcNow);

        var result = await _service.RejectPaymentAsync(payment.Id, 42, "Duplicate entry");

        result.Outcome.Should().Be(PaymentReviewOutcome.Settled);
        var saved = await _context.PaymentHistories.SingleAsync(p => p.Id == payment.Id);
        saved.Status.Should().Be(Enums.PaymentStatus.Completed);
        saved.Notes.Should().Be("member note");
        saved.RejectionReason.Should().BeNull();
    }

    [Category("FR-21")]
    [Test]
    public async Task MemberHistory_ReturnsRejectionReasonApartFromNotes()
    {
        var member = await CreateMinimalMemberAsync("RJ3");
        var rejected = await AddPaymentAsync(member.Id, "TRX-RJ3", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);
        await AddPaymentAsync(member.Id, "TRX-RJ3-GW", 500, Enums.PaymentStatus.Failed, DateTime.UtcNow.AddDays(-1));
        await _service.RejectPaymentAsync(rejected.Id, 42, "Bank says | not received");
        _context.ChangeTracker.Clear();

        var history = (await _service.GetMemberPaymentHistoryAsync(member.Id)).ToList();

        var row = history.Single(h => h.TransactionId == "TRX-RJ3");
        row.Notes.Should().Be("member note");
        row.RejectionReason.Should().Be("Bank says | not received");
        history.Single(h => h.TransactionId == "TRX-RJ3-GW").RejectionReason.Should().BeNull();
    }

    [Test]
    public async Task Verify_UnknownPayment_ReturnsNotFound()
    {
        var result = await _service.VerifyPaymentAsync(987654, 42);

        result.Outcome.Should().Be(PaymentReviewOutcome.NotFound);
    }

    [Category("FR-23")]
    [Test]
    public async Task GetPending_ReturnsOnlyPending_OldestFirst()
    {
        var member = await CreateMinimalMemberAsync("PD1");
        var due = await AddDueAsync(member.Id, 2026, 1000);
        var newer = await AddPaymentAsync(member.Id, "TRX-PD-NEW", 1000, Enums.PaymentStatus.Pending, new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc));
        var older = await AddPaymentAsync(member.Id, "TRX-PD-OLD", 700, Enums.PaymentStatus.Pending, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
        await AddPaymentAsync(member.Id, "TRX-PD-DONE", 1000, Enums.PaymentStatus.Completed, new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc));
        await AddPaymentAsync(member.Id, "TRX-PD-FAIL", 1000, Enums.PaymentStatus.Failed, new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc));

        var result = await _service.GetPendingPaymentsAsync();

        var mine = result.Where(r => r.MemberId == member.Id).ToList();
        mine.Select(r => r.TransactionReference).Should().Equal("TRX-PD-OLD", "TRX-PD-NEW");
        mine[0].Id.Should().Be(older.Id);
        mine[0].DueId.Should().BeNull();
        mine[0].SubmittedAt.Should().Be(older.PaidAt);
        mine[1].Id.Should().Be(newer.Id);
        mine[1].DueId.Should().Be(due.Id);
        mine[1].MemberName.Should().Be("PD1");
        mine[1].MemberArchived.Should().BeFalse();
        mine[1].Amount.Should().Be(1000);
    }

    [Category("FR-23")]
    [Test]
    public async Task PendingPayments_NameArchivedMember()
    {
        var member = await CreateMinimalMemberAsync("AR1");
        var payment = await AddPaymentAsync(member.Id, "TRX-AR1", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);
        await _context.Members.Where(m => m.Id == member.Id).ExecuteUpdateAsync(s => s.SetProperty(m => m.IsArchived, true));

        var result = await _service.GetPendingPaymentsAsync();

        var row = result.Single(r => r.Id == payment.Id);
        row.MemberName.Should().Be("AR1");
        row.MemberArchived.Should().BeTrue();
    }

    [Category("FR-23")]
    [Test]
    public async Task PendingPayments_GuestAndActiveRowsBesideArchived()
    {
        var archived = await CreateMinimalMemberAsync("AR2");
        var active = await CreateMinimalMemberAsync("AC2");
        var archivedPay = await AddPaymentAsync(archived.Id, "TRX-AR2", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);
        var activePay = await AddPaymentAsync(active.Id, "TRX-AC2", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);
        var guest = new PaymentHistory { MemberId = null, TransactionId = "TRX-GU2", Amount = 500, Status = Enums.PaymentStatus.Pending, PaidAt = DateTime.UtcNow, FinancialCategory = Enums.FinancialCategory.Donation };
        _context.PaymentHistories.Add(guest);
        await _context.SaveChangesAsync();
        await _context.Members.Where(m => m.Id == archived.Id).ExecuteUpdateAsync(s => s.SetProperty(m => m.IsArchived, true));

        var result = await _service.GetPendingPaymentsAsync();

        result.Single(r => r.Id == archivedPay.Id).MemberArchived.Should().BeTrue();
        var activeRow = result.Single(r => r.Id == activePay.Id);
        activeRow.MemberName.Should().Be("AC2");
        activeRow.MemberArchived.Should().BeFalse();
        var guestRow = result.Single(r => r.Id == guest.Id);
        guestRow.MemberName.Should().BeNull();
        guestRow.MemberArchived.Should().BeFalse();
    }

    [Category("FR-23")]
    [Test]
    public async Task Verify_NotifiesMember()
    {
        var member = await CreateMinimalMemberAsync("NT1");
        var payment = await AddPaymentAsync(member.Id, "TRX-NT1", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);

        await _service.VerifyPaymentAsync(payment.Id, 42);

        _notificationMock.Verify(x => x.CreateNotificationFromTemplateAsync(member.Id, Constants.TemplateCodes.PaymentStatusUpdated,
            It.IsAny<Enums.NotificationType>(), It.IsAny<string>(), It.IsAny<string>(),
            It.Is<Dictionary<string, string>>(v => v["Status"] == "Completed" && v["TrxID"] == "TRX-NT1"),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
        _activityMock.Verify(x => x.LogActivityAsync(member.Id, Constants.PaymentReview.VerifiedAuditType, It.IsAny<string>(), 42,
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<CancellationToken>(), It.IsAny<DateTime?>()), Times.Once);
    }

    [Test]
    public async Task Verify_NotificationThrows_StillReturnsDone()
    {
        var member = await CreateMinimalMemberAsync("NT2");
        var payment = await AddPaymentAsync(member.Id, "TRX-NT2", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);
        _notificationMock.Setup(x => x.CreateNotificationFromTemplateAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<Enums.NotificationType>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("smtp down"));

        var result = await _service.VerifyPaymentAsync(payment.Id, 42);

        result.Outcome.Should().Be(PaymentReviewOutcome.Done);
        (await _context.PaymentHistories.SingleAsync(p => p.Id == payment.Id)).Status.Should().Be(Enums.PaymentStatus.Completed);
    }

    [Category("FR-25")]
    [Category("DC-14")]
    [Test]
    public async Task Verify_PostsOneLinkedLedgerRow_EvenWhenRepeated()
    {
        var member = await CreateMinimalMemberAsync("LG1");
        await AddDueAsync(member.Id, 2026, 1000);
        var payment = await AddPaymentAsync(member.Id, "TRX-LG1", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);

        await _service.VerifyPaymentAsync(payment.Id, 42);
        await _service.VerifyPaymentAsync(payment.Id, 42);

        var row = await _context.FinancialRecords.SingleAsync(r => r.PaymentHistoryId == payment.Id);
        row.Amount.Should().Be(1000);
        row.RecordType.Should().Be(Enums.FinancialRecordType.Income);
        row.CreatedByAdminId.Should().Be(42);
    }

    [Category("FR-23")]
    [Test]
    public async Task Verify_AmountThatMatchesNoOpenDue_IsRefused_AndChangesNothing()
    {
        var member = await CreateMinimalMemberAsync("LG2");
        await AddDueAsync(member.Id, 2025, 1000);
        await AddDueAsync(member.Id, 2026, 1000);
        var payment = await AddPaymentAsync(member.Id, "TRX-LG2", 2000, Enums.PaymentStatus.Pending, DateTime.UtcNow);

        var result = await _service.VerifyPaymentAsync(payment.Id, 42);

        result.Outcome.Should().Be(PaymentReviewOutcome.AmountMismatch);
        _context.ChangeTracker.Clear();
        (await _context.PaymentHistories.SingleAsync(p => p.Id == payment.Id)).Status.Should().Be(Enums.PaymentStatus.Pending);
        (await _context.MembershipDues.AnyAsync(d => d.MemberId == member.Id && d.IsPaid)).Should().BeFalse();
        (await _context.FinancialRecords.AnyAsync(r => r.PaymentHistoryId == payment.Id)).Should().BeFalse();
    }

    [Category("FR-23")]
    [Test]
    public async Task Verify_MemberWithNoOpenDue_IsAllowed()
    {
        var member = await CreateMinimalMemberAsync("LG3");
        var payment = await AddPaymentAsync(member.Id, "TRX-LG3", 750, Enums.PaymentStatus.Pending, DateTime.UtcNow);

        (await _service.VerifyPaymentAsync(payment.Id, 42)).Outcome.Should().Be(PaymentReviewOutcome.Done);
    }

    [Category("FR-25")]
    [Category("DC-14")]
    [Test]
    public async Task GatewayCompletion_PostsOneLedgerRow_AndAFailureNone()
    {
        var member = await CreateMinimalMemberAsync("LG4");
        var paid = await AddPaymentAsync(member.Id, "TRX-LG4", 300, Enums.PaymentStatus.Pending, DateTime.UtcNow, Enums.FinancialCategory.Donation);
        var failed = await AddPaymentAsync(member.Id, "TRX-LG5", 300, Enums.PaymentStatus.Pending, DateTime.UtcNow, Enums.FinancialCategory.Donation);

        await _service.UpdatePaymentStatusAsync(paid.Id, Enums.PaymentStatus.Completed);
        await _service.UpdatePaymentStatusAsync(paid.Id, Enums.PaymentStatus.Completed);
        await _service.UpdatePaymentStatusAsync(failed.Id, Enums.PaymentStatus.Failed);

        (await _context.FinancialRecords.CountAsync(r => r.PaymentHistoryId == paid.Id)).Should().Be(1);
        (await _context.FinancialRecords.AnyAsync(r => r.PaymentHistoryId == failed.Id)).Should().BeFalse();
    }

    [Category("FR-25")]
    [Category("DC-14")]
    [Test]
    public async Task DeletePayment_KeepsItsLedgerRow_AndPostsAReversal()
    {
        var member = await CreateMinimalMemberAsync("LG6");
        var payment = await AddPaymentAsync(member.Id, "TRX-LG6", 400, Enums.PaymentStatus.Pending, DateTime.UtcNow);
        await _service.VerifyPaymentAsync(payment.Id, 42);
        var original = await _context.FinancialRecords.AsNoTracking().SingleAsync(r => r.PaymentHistoryId == payment.Id);

        await _service.DeletePaymentAsync(payment.Id, adminId: 7);

        (await _context.FinancialRecords.AnyAsync(r => r.Id == original.Id && r.Amount == 400)).Should().BeTrue();
        var reversal = await _context.FinancialRecords.SingleAsync(r => r.ReversesRecordId == original.Id);
        reversal.Amount.Should().Be(-400);
        reversal.CreatedByAdminId.Should().Be(7);
    }

    [Category("FR-19")]
    [Test]
    public async Task RaiseFirstDue_UsesTheConfiguredRate_AndGivesThirtyDaysAfterALateApproval()
    {
        var early = await CreateMinimalMemberAsync("FD1");
        var late = await CreateMinimalMemberAsync("FD2");

        await _service.RaiseFirstDueAsync(early.Id, Enums.MembershipType.General, new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc));
        await _service.RaiseFirstDueAsync(late.Id, Enums.MembershipType.General, new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc));

        var rate = await _service.GetApplicableFeeAsync(Enums.FinancialCategory.MembershipFee, Enums.MembershipType.General, new DateTime(2026, 1, 10));
        var first = await _context.MembershipDues.SingleAsync(d => d.MemberId == early.Id);
        first.Amount.Should().Be(rate).And.BeGreaterThan(0);
        first.Year.Should().Be(2026);
        first.IsPaid.Should().BeFalse();
        first.DueDate.Date.Should().Be(new DateTime(2026, 3, 31));
        (await _context.MembershipDues.SingleAsync(d => d.MemberId == late.Id)).DueDate.Date.Should().Be(new DateTime(2026, 10, 1));
    }

    [Category("FR-19")]
    [Test]
    public async Task RaiseFirstDue_AddsNothing_WhenTheYearIsAlreadyRaisedOrNoRateIsSet()
    {
        var raised = await CreateMinimalMemberAsync("FD3");
        await AddDueAsync(raised.Id, 2026, 1000);
        var noRate = await CreateMinimalMemberAsync("FD4");

        await _service.RaiseFirstDueAsync(raised.Id, Enums.MembershipType.General, new DateTime(2026, 5, 1));
        await _service.RaiseFirstDueAsync(noRate.Id, Enums.MembershipType.General, new DateTime(1990, 5, 1));

        (await _context.MembershipDues.CountAsync(d => d.MemberId == raised.Id)).Should().Be(1);
        (await _context.MembershipDues.AnyAsync(d => d.MemberId == noRate.Id)).Should().BeFalse();
    }

    [Category("FR-19")]
    [Test]
    public async Task RaiseFirstDue_IsMarkedPaid_WhenTheSubscriptionWasPaidBeforeApproval()
    {
        var member = await CreateMinimalMemberAsync("FD5");
        var approved = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var rate = await _service.GetApplicableFeeAsync(Enums.FinancialCategory.MembershipFee, Enums.MembershipType.General, approved);
        var payment = await AddPaymentAsync(member.Id, "TRX-FD5", rate, Enums.PaymentStatus.Completed, approved.AddDays(-2));

        await _service.RaiseFirstDueAsync(member.Id, Enums.MembershipType.General, approved);

        var due = await _context.MembershipDues.SingleAsync(d => d.MemberId == member.Id);
        due.IsPaid.Should().BeTrue();
        due.PaymentHistoryId.Should().Be(payment.Id);
    }

    [Category("FR-19")]
    [Test]
    public async Task RaiseFirstDue_TakesTheSmallestEarlierPaymentThatCoversIt()
    {
        var member = await CreateMinimalMemberAsync("FD6");
        var approved = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var rate = await _service.GetApplicableFeeAsync(Enums.FinancialCategory.MembershipFee, Enums.MembershipType.General, approved);
        await AddPaymentAsync(member.Id, "TRX-FD6A", rate - 1, Enums.PaymentStatus.Completed, approved.AddDays(-4));
        await AddPaymentAsync(member.Id, "TRX-FD6B", rate + 500, Enums.PaymentStatus.Completed, approved.AddDays(-3));
        var closest = await AddPaymentAsync(member.Id, "TRX-FD6C", rate + 50, Enums.PaymentStatus.Completed, approved.AddDays(-2));

        await _service.RaiseFirstDueAsync(member.Id, Enums.MembershipType.General, approved);

        var due = await _context.MembershipDues.SingleAsync(d => d.MemberId == member.Id);
        due.IsPaid.Should().BeTrue();
        due.PaymentHistoryId.Should().Be(closest.Id);
    }

    [Category("FR-19")]
    [Test]
    public async Task RaiseFirstDue_StaysOpen_WhenTheEarlierPaymentIsTooSmall()
    {
        var member = await CreateMinimalMemberAsync("FD7");
        var approved = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var rate = await _service.GetApplicableFeeAsync(Enums.FinancialCategory.MembershipFee, Enums.MembershipType.General, approved);
        await AddPaymentAsync(member.Id, "TRX-FD7", rate - 1, Enums.PaymentStatus.Completed, approved.AddDays(-2));

        await _service.RaiseFirstDueAsync(member.Id, Enums.MembershipType.General, approved);

        (await _context.MembershipDues.SingleAsync(d => d.MemberId == member.Id)).IsPaid.Should().BeFalse();
    }

    [Category("FR-23")]
    [Test]
    public async Task GatewayCompletion_MarksTheMatchingDuePaid()
    {
        var member = await CreateMinimalMemberAsync("LG7");
        var due = await AddDueAsync(member.Id, 2026, 1000);
        var payment = await AddPaymentAsync(member.Id, "TRX-LG7", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow);

        await _service.UpdatePaymentStatusAsync(payment.Id, Enums.PaymentStatus.Completed);

        var saved = await _context.MembershipDues.AsNoTracking().SingleAsync(d => d.Id == due.Id);
        saved.IsPaid.Should().BeTrue();
        saved.PaymentHistoryId.Should().Be(payment.Id);
    }

    [Category("FR-23")]
    [TestCase(Enums.PaymentStatus.Failed, Enums.FinancialCategory.MembershipFee)]
    [TestCase(Enums.PaymentStatus.Completed, Enums.FinancialCategory.Donation)]
    public async Task GatewayUpdate_LeavesTheDueOpen_WhenNoFeeWasPaid(Enums.PaymentStatus status, Enums.FinancialCategory category)
    {
        var member = await CreateMinimalMemberAsync("LG8");
        var due = await AddDueAsync(member.Id, 2026, 1000);
        var payment = await AddPaymentAsync(member.Id, "TRX-LG8", 1000, Enums.PaymentStatus.Pending, DateTime.UtcNow, category);

        await _service.UpdatePaymentStatusAsync(payment.Id, status);

        (await _context.MembershipDues.AsNoTracking().SingleAsync(d => d.Id == due.Id)).IsPaid.Should().BeFalse();
    }
}

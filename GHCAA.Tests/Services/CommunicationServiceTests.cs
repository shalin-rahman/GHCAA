using FluentAssertions;
using GHCAA.Application.Interfaces;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using static GHCAA.Domain.Enums;

namespace GHCAA.Tests.Services;

[TestFixture]
public class CommunicationServiceTests : TestBase
{
    private Mock<IEmailService> _mockEmail = null!;
    private Mock<ISmsService> _mockSms = null!;
    private Mock<ILogger<CommunicationService>> _mockLogger = null!;
    private Mock<IOrgConfigService> _mockOrgConfig = null!;
    private CommunicationService _service = null!;

    private GHCAA.Application.DTOs.OrgConfigDto _mockConfig = null!;

    [SetUp]
    public void Setup()
    {
        _mockEmail = new Mock<IEmailService>();
        _mockSms = new Mock<ISmsService>();
        _mockLogger = new Mock<ILogger<CommunicationService>>();
        _mockOrgConfig = new Mock<IOrgConfigService>();

        _mockConfig = new GHCAA.Application.DTOs.OrgConfigDto
        {
            Branding = new GHCAA.Application.DTOs.BrandingDto { FullName = "GHC Alumni Association", ShortName = "GHCAA" },
            Contact = new GHCAA.Application.DTOs.ContactDto { SupportEmail = "support@ghcaa.org", PortalBaseUrl = "https://ghcaa.example/portal" }
        };
        _mockOrgConfig.Setup(x => x.GetConfigAsync()).ReturnsAsync(_mockConfig);

        var preferences = new MailPreferenceService(_context, new EphemeralDataProtectionProvider());
        _service = new CommunicationService(_context, _mockEmail.Object, _mockSms.Object, _mockLogger.Object, _mockOrgConfig.Object, preferences);
    }

    internal static Member YearMember(string name, string email, string nid, int year) => new()
    {
        FullName = name,
        Email = email,
        NID = nid,
        MobileNo = "0" + nid,
        FatherName = "F",
        MotherName = "M",
        PresentAddress = "A",
        PermanentAddress = "A",
        EmergencyContactName = "E",
        EmergencyContactRelation = "R",
        EmergencyContactPhone = "0",
        AcademicHistory = new List<AcademicRecord> { new AcademicRecord { IsOrgProfile = true, PassingYear = year, InstitutionName = "GHC", Degree = "HSC", Subject = "Science" } }
    };

    // Queues a batch and runs one worker pass, which is what the API does across two steps.
    private async Task<GHCAA.Application.DTOs.BatchQueuedDto> QueueAndSendAsync(int year, string templateCode)
    {
        var queued = await _service.QueueBatchEmailAsync(new List<int> { year }, templateCode, null, null);
        queued.Should().NotBeNull();
        await _service.ProcessPendingBatchRecipientsAsync(100);
        return queued!;
    }

    [Category("FR-29")]
    [Test]
    public async Task PreviewBatch_ReturnsRecipientAndOptedOutCounts()
    {
        var year = 1945;
        var optedOut = YearMember("OptedOut", "out3@e.com", "36", year);
        optedOut.NotifyRelevantUpdates = false;
        var archived = YearMember("Archived", "arch3@e.com", "37", year);
        archived.IsArchived = true;
        _context.Members.AddRange(YearMember("Keeps", "keeps3@e.com", "38", year), optedOut, archived);
        _context.EmailTemplates.Add(new EmailTemplate { Code = "BATCH_PREVIEW", Subject = "S", Body = "B", Description = "Preview" });
        await _context.SaveChangesAsync();

        var preview = await _service.PreviewBatchAsync(new List<int> { year }, "BATCH_PREVIEW");

        preview!.Recipients.Should().Be(1);
        preview.OptedOut.Should().Be(1);
        _mockEmail.Verify(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        (await _context.MailBatches.CountAsync()).Should().Be(0);
    }

    [Category("FR-29")]
    [Test]
    public async Task PreviewAndQueue_UnknownTemplate_ReturnNull()
    {
        (await _service.PreviewBatchAsync(new List<int> { 1946 }, "NO_SUCH_TEMPLATE")).Should().BeNull();
        (await _service.QueueBatchEmailAsync(new List<int> { 1946 }, "NO_SUCH_TEMPLATE", null, null)).Should().BeNull();
        (await _context.MailBatches.CountAsync()).Should().Be(0);
    }

    [Category("FR-29")]
    [Test]
    public async Task QueueBatch_NoEligibleMembers_IsCompletedAtOnce()
    {
        _context.EmailTemplates.Add(new EmailTemplate { Code = "BATCH_EMPTY", Subject = "S", Body = "B", Description = "Empty" });
        await _context.SaveChangesAsync();

        var queued = await _service.QueueBatchEmailAsync(new List<int> { 1947 }, "BATCH_EMPTY", null, null);
        var status = await _service.GetBatchStatusAsync(queued!.BatchId);

        status!.Status.Should().Be(GHCAA.Domain.Constants.MailBatches.Completed);
        status.Recipients.Should().Be(0);
        status.CompletedAt.Should().NotBeNull();
    }

    [Category("FR-29")]
    [Test]
    public async Task QueueBatch_KeepsTemplateTextAndCustomVarsAtQueueTime()
    {
        var year = 1948;
        _context.Members.Add(YearMember("Snap", "snap@e.com", "39", year));
        var template = new EmailTemplate { Code = "BATCH_SNAP", Subject = "Old {{Topic}}", Body = "Old body", Description = "Snapshot" };
        _context.EmailTemplates.Add(template);
        await _context.SaveChangesAsync();

        await _service.QueueBatchEmailAsync(new List<int> { year }, "BATCH_SNAP", new Dictionary<string, string> { ["Topic"] = "Picnic" }, null);
        template.Subject = "New";
        template.Body = "New body";
        await _context.SaveChangesAsync();
        await _service.ProcessPendingBatchRecipientsAsync(100);

        _mockEmail.Verify(x => x.SendEmailAsync("snap@e.com", "Old Picnic", It.Is<string>(b => b.Contains("Old body")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Category("FR-29")]
    [Test]
    public async Task SendBatch_SkipsOptedOutMember()
    {
        var year = 1943;
        var keeps = YearMember("Keeps", "keeps@e.com", "31", year);
        var optedOut = YearMember("OptedOut", "out@e.com", "32", year);
        optedOut.NotifyRelevantUpdates = false;
        _context.Members.AddRange(keeps, optedOut);
        _context.EmailTemplates.Add(new EmailTemplate { Code = "BATCH_NEWS", Subject = "News", Body = "Body", Description = "Batch news" });
        await _context.SaveChangesAsync();

        var queued = await QueueAndSendAsync(year, "BATCH_NEWS");

        queued.Skipped.Should().Be(1);
        queued.Recipients.Should().Be(1);
        _mockEmail.Verify(x => x.SendEmailAsync("keeps@e.com", "News",
            It.Is<string>(b => b.Contains("/unsubscribe?token=")), It.IsAny<CancellationToken>()), Times.Once);
        _mockEmail.Verify(x => x.SendEmailAsync("out@e.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Category("FR-29")]
    [Test]
    public async Task SendBatchCustom_SkipsOptedOutMember()
    {
        var year = 1944;
        var optedOut = YearMember("OptedOut", "out2@e.com", "33", year);
        optedOut.NotifyRelevantUpdates = false;
        _context.Members.AddRange(YearMember("Keeps", "keeps2@e.com", "34", year), optedOut);
        await _context.SaveChangesAsync();

        var skipped = await _service.SendBatchCustomEmailAsync(new List<int> { year }, "Subject", "Body");

        skipped.Should().Be(1);
        _mockEmail.Verify(x => x.SendEmailAsync("keeps2@e.com", "Subject", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockEmail.Verify(x => x.SendEmailAsync("out2@e.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Category("FR-29")]
    [Test]
    public async Task SendOtp_SentWithEveryFlagOff()
    {
        var member = YearMember("NoMail", "nomail@e.com", "35", 2001);
        member.NotifyEventCreation = false;
        member.NotifyParticipationApproval = false;
        member.NotifyRegistrationUpdate = false;
        member.NotifyRelevantUpdates = false;
        member.NotifyCommitteeChanges = false;
        _context.Members.Add(member);
        if (!await _context.EmailTemplates.AnyAsync(t => t.Code == GHCAA.Domain.Constants.TemplateCodes.Otp))
            _context.EmailTemplates.Add(new EmailTemplate { Code = GHCAA.Domain.Constants.TemplateCodes.Otp, Subject = "Code", Body = "Your code", Description = "OTP" });
        await _context.SaveChangesAsync();

        var sent = await _service.SendEmailByCodeAsync(member.Email!, GHCAA.Domain.Constants.TemplateCodes.Otp, member: member);

        sent.Should().BeTrue();
        _mockEmail.Verify(x => x.SendEmailAsync("nomail@e.com", It.IsAny<string>(),
            It.Is<string>(b => !b.Contains("/unsubscribe?token=")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task SendIndividualEmailAsync_ShouldReplacePlaceholders()
    {
        // Arrange
        var member = new Member
        {
            FullName = "John Doe",
            Email = "john@example.com",
            NID = "123",
            MobileNo = "01",
            FatherName = "F",
            MotherName = "M",
            PresentAddress = "A",
            PermanentAddress = "A",
            EmergencyContactName = "E",
            EmergencyContactRelation = "R",
            EmergencyContactPhone = "0"
        };
        _context.Members.Add(member);
        await _context.SaveChangesAsync();

        var template = new EmailTemplate
        {
            Code = "TEST_CODE",
            Subject = "Hi {{FullName}}",
            Body = "Welcome to batch {{PassingYear}}!",
            Description = "Test individual email"
        };
        _context.EmailTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        await _service.SendIndividualEmailAsync(member.Id, "TEST_CODE");

        // Assert
        _mockEmail.Verify(x => x.SendEmailAsync(
            "john@example.com",
            "Hi John Doe",
            It.Is<string>(b => b.Contains("Welcome to batch")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Category("FR-29")]
    [Test]
    public async Task SendBatchEmailAsync_ShouldSendMultipleEmails()
    {
        // Arrange
        var year = 1942;
        var members = new List<Member>
        {
            new Member { FullName = "A", Email = "a@e.com", NID = "1", MobileNo = "0", FatherName = "F", MotherName = "M", PresentAddress = "A", PermanentAddress = "A", EmergencyContactName = "E", EmergencyContactRelation = "R", EmergencyContactPhone = "0", AcademicHistory = new List<AcademicRecord> { new AcademicRecord { IsOrgProfile = true, PassingYear = year, InstitutionName = "GHC", Degree = "HSC", Subject = "Science" } } },
            new Member { FullName = "B", Email = "b@e.com", NID = "2", MobileNo = "01", FatherName = "F", MotherName = "M", PresentAddress = "A", PermanentAddress = "A", EmergencyContactName = "E", EmergencyContactRelation = "R", EmergencyContactPhone = "0", AcademicHistory = new List<AcademicRecord> { new AcademicRecord { IsOrgProfile = true, PassingYear = year, InstitutionName = "GHC", Degree = "HSC", Subject = "Science" } } }
        };
        _context.Members.AddRange(members);
        _context.EmailTemplates.Add(new EmailTemplate { Code = "BATCH", Subject = "S", Body = "B", Description = "Batch test template" });
        await _context.SaveChangesAsync();

        // Act
        await QueueAndSendAsync(year, "BATCH");

        // Assert — body will have footer appended, so use Contains match
        _mockEmail.Verify(x => x.SendEmailAsync(It.IsAny<string>(), "S", It.Is<string>(b => b.Contains("B")), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Category("FR-29")]
    [Test]
    public async Task SendBatchCustomEmailAsync_ShouldSendToCorrectYear()
    {
        // Arrange
        var year = 1942;
        var members = new List<Member>
        {
            new Member { FullName = "2005-A", Email = "2005a@e.com", NID = "1", MobileNo = "0", FatherName = "F", MotherName = "M", PresentAddress = "A", PermanentAddress = "A", EmergencyContactName = "E", EmergencyContactRelation = "R", EmergencyContactPhone = "0", AcademicHistory = new List<AcademicRecord> { new AcademicRecord { IsOrgProfile = true, PassingYear = year, InstitutionName = "GHC", Degree = "HSC", Subject = "Science" } } },
            new Member { FullName = "2010-B", Email = "2010b@e.com", NID = "2", MobileNo = "01", FatherName = "F", MotherName = "M", PresentAddress = "A", PermanentAddress = "A", EmergencyContactName = "E", EmergencyContactRelation = "R", EmergencyContactPhone = "0", AcademicHistory = new List<AcademicRecord> { new AcademicRecord { IsOrgProfile = true, PassingYear = 2010, InstitutionName = "GHC", Degree = "HSC", Subject = "Science" } } }
        };
        _context.Members.AddRange(members);
        await _context.SaveChangesAsync();

        // Act
        await _service.SendBatchCustomEmailAsync(new List<int> { year }, "Manual Subject", "Manual Body");

        // Assert
        _mockEmail.Verify(x => x.SendEmailAsync("2005a@e.com", "Manual Subject", It.Is<string>(b => b.Contains("Manual Body")), It.IsAny<CancellationToken>()), Times.Once);
        _mockEmail.Verify(x => x.SendEmailAsync("2010b@e.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Category("FR-29")]
    [Test]
    public async Task SendTypeCustomEmailAsync_ShouldSendToCorrectMembershipType()
    {
        // Arrange
        var members = new List<Member>
        {
            new Member { FullName = "Exec", Email = "exec@e.com", MembershipType = MembershipType.Executive, NID = "1", MobileNo = "0", FatherName = "F", MotherName = "M", PresentAddress = "A", PermanentAddress = "A", EmergencyContactName = "E", EmergencyContactRelation = "R", EmergencyContactPhone = "0" },
            new Member { FullName = "General", Email = "general@e.com", MembershipType = MembershipType.General, NID = "2", MobileNo = "01", FatherName = "F", MotherName = "M", PresentAddress = "A", PermanentAddress = "A", EmergencyContactName = "E", EmergencyContactRelation = "R", EmergencyContactPhone = "0" }
        };
        _context.Members.AddRange(members);
        await _context.SaveChangesAsync();

        // Act
        await _service.SendTypeCustomEmailAsync(new List<string> { "Executive" }, "Type Subject", "Type Body");

        // Assert
        _mockEmail.Verify(x => x.SendEmailAsync("exec@e.com", "Type Subject", It.Is<string>(b => b.Contains("Type Body")), It.IsAny<CancellationToken>()), Times.Once);
        _mockEmail.Verify(x => x.SendEmailAsync("general@e.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task SendEmailByCodeAsync_ShouldSubstituteOrgLevelVariables()
    {
        // Org variables must resolve on the SendEmailByCodeAsync path (used by SendIndividualEmailAsync),
        // not just the fuller SendTemplatedEmailAsync path — both now share BuildTemplateVariables.
        var member = new Member
        {
            FullName = "Org Var Tester",
            Email = "orgvar@e.com",
            NID = "1",
            MobileNo = "0",
            FatherName = "F",
            MotherName = "M",
            PresentAddress = "A",
            PermanentAddress = "A",
            EmergencyContactName = "E",
            EmergencyContactRelation = "R",
            EmergencyContactPhone = "0"
        };
        _context.Members.Add(member);
        _context.EmailTemplates.Add(new EmailTemplate
        {
            Code = "ORG_VARS",
            Subject = "Welcome to {{OrgName}}",
            Body = "Contact us: {{SupportEmail}} or visit {{PortalUrl}} ({{CurrentYear}})",
            Description = "Org var test"
        });
        await _context.SaveChangesAsync();

        await _service.SendIndividualEmailAsync(member.Id, "ORG_VARS");

        _mockEmail.Verify(x => x.SendEmailAsync(
            "orgvar@e.com",
            $"Welcome to {_mockConfig.Branding.FullName}",
            It.Is<string>(b => b.Contains(_mockConfig.Contact.SupportEmail) && b.Contains(_mockConfig.Contact.PortalBaseUrl) && b.Contains(DateTime.UtcNow.Year.ToString())),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task SendIndividualEmailAsync_ShouldDispatchSmsTemplateToMemberMobileAndLogChannel()
    {
        var member = new Member
        {
            FullName = "SMS Recipient",
            Email = "sms@example.com",
            MobileNo = "01700000000",
            NID = "sms-nid",
            FatherName = "F",
            MotherName = "M",
            PresentAddress = "A",
            PermanentAddress = "A",
            EmergencyContactName = "E",
            EmergencyContactRelation = "R",
            EmergencyContactPhone = "0"
        };
        _context.Members.Add(member);
        _context.EmailTemplates.Add(new EmailTemplate
        {
            Code = "SMS_TEMPLATE",
            Channel = MessageChannel.Sms,
            Subject = "Ignored for SMS",
            Body = "Hello {{FullName}}",
            Description = "SMS test template"
        });
        await _context.SaveChangesAsync();
        _mockSms.Setup(x => x.SendSmsAsync("01700000000", "Hello SMS Recipient", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _service.SendIndividualEmailAsync(member.Id, "SMS_TEMPLATE");

        _mockSms.Verify(x => x.SendSmsAsync("01700000000", "Hello SMS Recipient", It.IsAny<CancellationToken>()), Times.Once);
        _mockEmail.Verify(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        var log = await _context.EmailLogs.SingleAsync();
        log.Channel.Should().Be(nameof(MessageChannel.Sms));
        log.RecipientMemberId.Should().Be(member.Id);
        log.Status.Should().Be("Sent");
    }

    [Test]
    public async Task SendTemplatedEmailAsync_ShouldHtmlEncodeMemberSuppliedValues()
    {
        // A member with markup in FullName must not have it injected raw into the email HTML.
        var year = 1999;
        var member = new Member
        {
            FullName = "<script>alert(1)</script>",
            Email = "xss@e.com",
            NID = "1",
            MobileNo = "0",
            FatherName = "F",
            MotherName = "M",
            PresentAddress = "A",
            PermanentAddress = "A",
            EmergencyContactName = "E",
            EmergencyContactRelation = "R",
            EmergencyContactPhone = "0",
            AcademicHistory = new List<AcademicRecord> { new AcademicRecord { IsOrgProfile = true, PassingYear = year, InstitutionName = "GHC", Degree = "HSC", Subject = "Science" } }
        };
        _context.Members.Add(member);
        _context.EmailTemplates.Add(new EmailTemplate { Code = "XSS_TEST", Subject = "S", Body = "Hello {{FullName}}", Description = "XSS test" });
        await _context.SaveChangesAsync();

        await QueueAndSendAsync(year, "XSS_TEST");

        _mockEmail.Verify(x => x.SendEmailAsync(
            "xss@e.com",
            "S",
            It.Is<string>(b => !b.Contains("<script>") && b.Contains("&lt;script&gt;")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task SmsChannelTemplate_ShouldRoundTripThroughCreateUpdateGet()
    {
        // Abstraction check: an Sms-channel template must persist and read back correctly even
        // though no send path is wired for it yet.
        var created = await _service.CreateTemplateAsync(new EmailTemplate
        {
            Code = "SMS_TEST",
            Channel = MessageChannel.Sms,
            Subject = "",
            Body = "Your OTP is {{OtpCode}}",
            Description = "SMS OTP test"
        });

        created.Channel.Should().Be(MessageChannel.Sms);

        created.Body = "Your OTP code is {{OtpCode}}";
        var updated = await _service.UpdateTemplateAsync(created);
        updated.Channel.Should().Be(MessageChannel.Sms);
        updated.Body.Should().Be("Your OTP code is {{OtpCode}}");

        var fetched = await _service.GetTemplateByCodeAsync("SMS_TEST");
        fetched.Should().NotBeNull();
        fetched!.Channel.Should().Be(MessageChannel.Sms);
    }

    // ── ResolveTemplateTextAsync — 82.21 in-app notification text sourcing ────

    [Test]
    public async Task ResolveTemplateTextAsync_WhenTemplateExists_FillsMemberAndCustomVars()
    {
        var member = new Member
        {
            FullName = "Jane Roe",
            Email = "jane@example.com",
            NID = "456",
            MobileNo = "02",
            FatherName = "F",
            MotherName = "M",
            PresentAddress = "A",
            PermanentAddress = "A",
            EmergencyContactName = "E",
            EmergencyContactRelation = "R",
            EmergencyContactPhone = "0"
        };
        _context.Members.Add(member);
        _context.EmailTemplates.Add(new EmailTemplate
        {
            Code = "RESOLVE_TEST",
            Subject = "Hi {{FullName}}",
            Body = "Your amount is {{Amount}}",
            Description = "Resolve test"
        });
        await _context.SaveChangesAsync();

        var result = await _service.ResolveTemplateTextAsync(
            "RESOLVE_TEST", member.Id, new Dictionary<string, string> { { "Amount", "250.00" } });

        result.Should().NotBeNull();
        result!.Value.Subject.Should().Be("Hi Jane Roe");
        result.Value.Body.Should().Be("Your amount is 250.00");
    }

    [Test]
    public async Task ResolveTemplateTextAsync_WhenTemplateMissing_ReturnsNull()
    {
        var result = await _service.ResolveTemplateTextAsync("NO_SUCH_TEMPLATE_CODE");

        result.Should().BeNull();
    }

    [Test]
    public async Task GetMemberLogsAsync_ReturnsOnlyMemberRowsWithPagingAndRedactsSuccessfulErrors()
    {
        _context.EmailLogs.AddRange(
            new EmailLog
            {
                RecipientEmail = "member@example.com",
                RecipientMemberId = 7,
                Subject = "Targeted",
                Body = "Body",
                Channel = "Email",
                Status = "Sent",
                DeliveryScope = "Targeted",
                SentDate = DateTime.UtcNow.AddMinutes(-1)
            },
            new EmailLog
            {
                RecipientEmail = "other@example.com",
                RecipientMemberId = 8,
                Subject = "Other",
                Body = "Other",
                Channel = "Email",
                Status = "Sent",
                DeliveryScope = "Broadcast"
            });
        await _context.SaveChangesAsync();

        var result = await _service.GetMemberLogsAsync(7, 1, 25);

        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle();
        result.Items[0].DeliveryScope.Should().Be("Targeted");
        result.Items[0].ErrorMessage.Should().BeNull();
    }
}

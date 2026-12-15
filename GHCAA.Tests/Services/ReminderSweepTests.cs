using FluentAssertions;
using GHCAA.API.Services;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using GHCAA.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using static GHCAA.Domain.Enums;

namespace GHCAA.Tests.Services
{
    // Runs the sweep over the real CommunicationService on SQLite, so the opt-out and send-failure paths are the real ones.
    [TestFixture]
    public class ReminderSweepTests : TestBase
    {
        private static readonly DateTime Now = new(2030, 3, 10, 9, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Today = Now.Date;

        private Mock<IEmailService> _mockEmail = null!;
        private int _dueLead;
        private int _eventLead;

        [SetUp]
        public void Setup()
        {
            _mockEmail = new Mock<IEmailService>();
            _dueLead = 14;
            _eventLead = 2;
        }

        private ReminderSweep NewSweep()
        {
            var orgConfig = new Mock<IOrgConfigService>();
            orgConfig.Setup(x => x.GetConfigAsync()).ReturnsAsync(() => new OrgConfigDto
            {
                Branding = new BrandingDto { FullName = "GHC Alumni Association", ShortName = "GHCAA" },
                Contact = new ContactDto { SupportEmail = "support@ghcaa.org", PortalBaseUrl = "https://ghcaa.example/portal" },
                Workflow = new WorkflowDto { DueReminderLeadDays = _dueLead, EventReminderLeadDays = _eventLead }
            });
            var preferences = new MailPreferenceService(_context, new EphemeralDataProtectionProvider());
            var comm = new CommunicationService(_context, _mockEmail.Object, new Mock<ISmsService>().Object,
                new Mock<ILogger<CommunicationService>>().Object, orgConfig.Object, preferences);
            var provider = new ServiceCollection()
                .AddSingleton(_context) // An instance registration, so disposing the scope leaves the test context open.
                .AddScoped<ICommunicationService>(_ => comm)
                .AddScoped<IMailPreferenceService>(_ => preferences)
                .AddScoped(_ => orgConfig.Object)
                .BuildServiceProvider();
            return new ReminderSweep(provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<ReminderSweep>.Instance);
        }

        private async Task<MembershipDue> AddDueAsync(string email, string nid, DateTime dueDate, bool paid = false, Action<Member>? tweak = null)
        {
            var member = CommunicationServiceTests.YearMember("Due " + nid, email, nid, 1990);
            tweak?.Invoke(member);
            _context.Members.Add(member);
            await _context.SaveChangesAsync();
            var due = new MembershipDue { MemberId = member.Id, Year = dueDate.Year, Amount = 500, DueDate = dueDate, IsPaid = paid };
            _context.MembershipDues.Add(due);
            await _context.SaveChangesAsync();
            return due;
        }

        private async Task<EventRegistration> AddRegistrationAsync(string email, string nid, DateTime start,
            EventRegistrationStatus status = EventRegistrationStatus.Approved, Action<Member>? tweak = null)
        {
            var member = CommunicationServiceTests.YearMember("Guest " + nid, email, nid, 1991);
            tweak?.Invoke(member);
            _context.Members.Add(member);
            var evt = new AlumniEvent
            {
                Title = "Reunion " + nid,
                Description = "D",
                Location = "Main hall",
                StartDate = start,
                EndDate = start.AddHours(4),
                Status = EventStatus.Published
            };
            _context.AlumniEvents.Add(evt);
            await _context.SaveChangesAsync();
            var reg = new EventRegistration { EventId = evt.Id, MemberId = member.Id, Status = status };
            _context.EventRegistrations.Add(reg);
            await _context.SaveChangesAsync();
            return reg;
        }

        private void VerifySent(string email, Times times) =>
            _mockEmail.Verify(x => x.SendEmailAsync(email, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), times);

        private async Task<DateTime?> DueMarkAsync(int id) =>
            (await _context.MembershipDues.AsNoTracking().SingleAsync(d => d.Id == id)).ReminderSentAt;

        [Test]
        public async Task Due_DayBeforeWindow_NoMail()
        {
            var due = await AddDueAsync("early@e.com", "501", Today.AddDays(_dueLead + 1));

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            VerifySent("early@e.com", Times.Never());
            (await DueMarkAsync(due.Id)).Should().BeNull();
        }

        [Test]
        public async Task Due_FirstDayOfWindow_OneMail()
        {
            var due = await AddDueAsync("first@e.com", "502", Today.AddDays(_dueLead));

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            VerifySent("first@e.com", Times.Once());
            (await DueMarkAsync(due.Id)).Should().Be(Now);
        }

        [Test]
        public async Task Due_LastDayOfWindow_OneMail()
        {
            var due = await AddDueAsync("last@e.com", "503", Today);

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            VerifySent("last@e.com", Times.Once());
            (await DueMarkAsync(due.Id)).Should().NotBeNull();
        }

        [Test]
        public async Task Due_Paid_NoMail()
        {
            await AddDueAsync("paid@e.com", "504", Today.AddDays(3), paid: true);

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            VerifySent("paid@e.com", Times.Never());
        }

        [Test]
        public async Task SecondRun_SendsNothing()
        {
            await AddDueAsync("twice@e.com", "505", Today.AddDays(3));
            await AddRegistrationAsync("twiceevt@e.com", "506", Now.AddDays(1));
            var sweep = NewSweep();

            await sweep.RunOnceAsync(Now, CancellationToken.None);
            await sweep.RunOnceAsync(Now.AddHours(24), CancellationToken.None);

            VerifySent("twice@e.com", Times.Once());
            VerifySent("twiceevt@e.com", Times.Once());
        }

        [Test]
        public async Task LeadZero_SendsNothing()
        {
            _dueLead = 0;
            _eventLead = 0;
            await AddDueAsync("zero@e.com", "507", Today);
            await AddRegistrationAsync("zeroevt@e.com", "508", Now.AddHours(2));

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            _mockEmail.Verify(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never());
        }

        [Test]
        public async Task Event_ApprovedInsideWindow_OneMail()
        {
            var reg = await AddRegistrationAsync("evt@e.com", "509", Today.AddDays(_eventLead).AddHours(18));

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            _mockEmail.Verify(x => x.SendEmailAsync("evt@e.com", It.IsAny<string>(),
                It.Is<string>(b => b.Contains("Reunion 509") && b.Contains("12-03-2030") && b.Contains("Main hall")),
                It.IsAny<CancellationToken>()), Times.Once());
            (await _context.EventRegistrations.AsNoTracking().SingleAsync(r => r.Id == reg.Id)).ReminderSentAt.Should().Be(Now);
        }

        [Test]
        public async Task Event_PendingOrCancelled_NoMail()
        {
            await AddRegistrationAsync("pending@e.com", "510", Now.AddDays(1), EventRegistrationStatus.Pending);
            await AddRegistrationAsync("cancelled@e.com", "511", Now.AddDays(1), EventRegistrationStatus.Cancelled);

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            VerifySent("pending@e.com", Times.Never());
            VerifySent("cancelled@e.com", Times.Never());
        }

        [Test]
        public async Task FailedSend_LeavesMarkEmpty()
        {
            var due = await AddDueAsync("fail@e.com", "512", Today.AddDays(2));
            _mockEmail.Setup(x => x.SendEmailAsync("fail@e.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("mailbox full"));

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            (await DueMarkAsync(due.Id)).Should().BeNull();
        }

        [Test]
        public async Task Event_FailedSend_LeavesMarkEmpty()
        {
            var reg = await AddRegistrationAsync("evtfail@e.com", "515", Today.AddDays(1));
            _mockEmail.Setup(x => x.SendEmailAsync("evtfail@e.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("mailbox full"));

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            (await _context.EventRegistrations.AsNoTracking().SingleAsync(r => r.Id == reg.Id)).ReminderSentAt.Should().BeNull();
        }

        // The first due's row vanishes mid-send, so its save fails; the second due must still get its mark.
        [Test]
        public async Task FailedSave_DoesNotBlockLaterItems()
        {
            var first = await AddDueAsync("gone@e.com", "516", Today.AddDays(1));
            var second = await AddDueAsync("next@e.com", "517", Today.AddDays(1));
            _mockEmail.Setup(x => x.SendEmailAsync("gone@e.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback(() => _context.Database.ExecuteSqlRaw("DELETE FROM \"MembershipDues\" WHERE \"Id\" = {0}", first.Id))
                .Returns(Task.CompletedTask);

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            (await DueMarkAsync(second.Id)).Should().Be(Now);
        }

        [Test]
        public async Task Event_MemberOptedOut_NoMail()
        {
            var reg = await AddRegistrationAsync("evtout@e.com", "513", Now.AddDays(1), tweak: m => m.NotifyRegistrationUpdate = false);

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            VerifySent("evtout@e.com", Times.Never());
            (await _context.EventRegistrations.AsNoTracking().SingleAsync(r => r.Id == reg.Id)).ReminderSentAt.Should().BeNull();
        }

        // FEE_REMINDER maps to membership-status mail, which no member preference turns off.
        [Test]
        public async Task Due_MemberOptedOut_StillSent()
        {
            await AddDueAsync("dueout@e.com", "514", Today.AddDays(5), tweak: m =>
            {
                m.NotifyRegistrationUpdate = false;
                m.NotifyRelevantUpdates = false;
                m.NotifyEventCreation = false;
                m.NotifyParticipationApproval = false;
                m.NotifyCommitteeChanges = false;
            });

            await NewSweep().RunOnceAsync(Now, CancellationToken.None);

            VerifySent("dueout@e.com", Times.Once());
        }
    }
}

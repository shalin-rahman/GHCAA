using FluentAssertions;
using GHCAA.API.Services;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace GHCAA.Tests.Services
{
    // Runs the real worker over the real service on SQLite, so a test covers claim, send and recovery together.
    [TestFixture]
    [Category("NFR-R5")]
    public class MailBatchWorkerTests : TestBase
    {
        private Mock<IEmailService> _mockEmail = null!;
        private CommunicationService _service = null!;

        [SetUp]
        public void Setup()
        {
            _mockEmail = new Mock<IEmailService>();
            var orgConfig = new Mock<IOrgConfigService>();
            orgConfig.Setup(x => x.GetConfigAsync()).ReturnsAsync(new OrgConfigDto
            {
                Branding = new BrandingDto { FullName = "GHC Alumni Association", ShortName = "GHCAA" },
                Contact = new ContactDto { SupportEmail = "support@ghcaa.org", PortalBaseUrl = "https://ghcaa.example/portal" }
            });
            var preferences = new MailPreferenceService(_context, new EphemeralDataProtectionProvider());
            _service = new CommunicationService(_context, _mockEmail.Object, new Mock<ISmsService>().Object,
                new Mock<ILogger<CommunicationService>>().Object, orgConfig.Object, preferences);
        }

        private MailBatchWorker NewWorker(ICommunicationService comm)
        {
            var provider = new ServiceCollection().AddScoped(_ => comm).BuildServiceProvider();
            return new MailBatchWorker(provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<MailBatchWorker>.Instance);
        }

        private async Task<BatchQueuedDto> QueueAsync(int year, string code, params (string Name, string Email, string Nid)[] members)
        {
            foreach (var m in members)
                _context.Members.Add(CommunicationServiceTests.YearMember(m.Name, m.Email, m.Nid, year));
            _context.EmailTemplates.Add(new EmailTemplate { Code = code, Subject = "S", Body = "B", Description = code });
            await _context.SaveChangesAsync();
            var queued = await _service.QueueBatchEmailAsync(new List<int> { year }, code, null, null);
            queued.Should().NotBeNull();
            return queued!;
        }

        private void VerifySent(string email, Times times) =>
            _mockEmail.Verify(x => x.SendEmailAsync(email, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), times);

        [Test]
        public async Task Worker_FailedRecipient_OthersStillSent()
        {
            var queued = await QueueAsync(1931, "REL_FAIL", ("Bad", "bad@e.com", "41"), ("Good", "good@e.com", "42"));
            _mockEmail.Setup(x => x.SendEmailAsync("bad@e.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("mailbox full"));

            await NewWorker(_service).DrainAsync(CancellationToken.None);

            VerifySent("good@e.com", Times.Once());
            var status = await _service.GetBatchStatusAsync(queued.BatchId);
            status!.Sent.Should().Be(1);
            status.Failed.Should().Be(1);
            status.Status.Should().Be(Constants.MailBatches.Completed);
            var failed = await _context.MailBatchRecipients.AsNoTracking()
                .SingleAsync(r => r.MailBatchId == queued.BatchId && r.Status == Constants.MailBatches.Failed);
            failed.LastError.Should().Contain("mailbox full");
        }

        [Test]
        public async Task Worker_Retry_SendsNoDuplicate()
        {
            await QueueAsync(1932, "REL_DUP", ("One", "one@e.com", "43"), ("Two", "two@e.com", "44"));
            var worker = NewWorker(_service);

            await worker.DrainAsync(CancellationToken.None);
            await worker.DrainAsync(CancellationToken.None);

            VerifySent("one@e.com", Times.Once());
            VerifySent("two@e.com", Times.Once());
        }

        // A row left in Sending may already have gone out, so recovery fails it rather than resending.
        [Test]
        public async Task Worker_RestartMidBatch_ResumesPending()
        {
            var queued = await QueueAsync(1933, "REL_RESTART", ("Mid", "mid@e.com", "45"), ("Rest", "rest@e.com", "46"));
            var midId = (await _context.Members.SingleAsync(m => m.Email == "mid@e.com")).Id;
            var midRow = await _context.MailBatchRecipients.SingleAsync(r => r.MailBatchId == queued.BatchId && r.MemberId == midId);
            midRow.Status = Constants.MailBatches.Sending;
            await _context.SaveChangesAsync();
            var worker = NewWorker(_service);

            await worker.RecoverAsync(CancellationToken.None);
            await worker.DrainAsync(CancellationToken.None);

            VerifySent("mid@e.com", Times.Never());
            VerifySent("rest@e.com", Times.Once());
            var status = await _service.GetBatchStatusAsync(queued.BatchId);
            status!.Failed.Should().Be(1);
            status.Sent.Should().Be(1);
            status.Status.Should().Be(Constants.MailBatches.Completed);
        }

        [Test]
        public async Task Drain_KeepsTakingChunksUntilOneIsShort()
        {
            var comm = new Mock<ICommunicationService>();
            comm.SetupSequence(c => c.ProcessPendingBatchRecipientsAsync(Constants.MailBatches.ChunkSize, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Constants.MailBatches.ChunkSize)
                .ReturnsAsync(3);

            await NewWorker(comm.Object).DrainAsync(CancellationToken.None);

            comm.Verify(c => c.ProcessPendingBatchRecipientsAsync(Constants.MailBatches.ChunkSize, It.IsAny<CancellationToken>()), Times.Exactly(2));
        }

        [Test]
        public async Task Drain_AFailedPass_DoesNotThrow()
        {
            var comm = new Mock<ICommunicationService>();
            comm.Setup(c => c.ProcessPendingBatchRecipientsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("database down"));

            var act = () => NewWorker(comm.Object).DrainAsync(CancellationToken.None);

            await act.Should().NotThrowAsync();
        }

        [Test]
        public async Task Start_RecoversInterruptedRowsBeforeSending()
        {
            var order = new List<string>();
            var drained = new TaskCompletionSource();
            var comm = new Mock<ICommunicationService>();
            comm.Setup(c => c.RecoverInterruptedBatchRecipientsAsync(It.IsAny<CancellationToken>()))
                .Callback(() => order.Add("recover"))
                .ReturnsAsync(1);
            comm.Setup(c => c.ProcessPendingBatchRecipientsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Callback(() => { order.Add("send"); drained.TrySetResult(); })
                .ReturnsAsync(0);
            var worker = NewWorker(comm.Object);

            await worker.StartAsync(CancellationToken.None);
            var finished = await Task.WhenAny(drained.Task, Task.Delay(TimeSpan.FromSeconds(10)));
            await worker.StopAsync(CancellationToken.None);

            finished.Should().BeSameAs(drained.Task);
            order.Take(2).Should().Equal("recover", "send");
        }
    }
}

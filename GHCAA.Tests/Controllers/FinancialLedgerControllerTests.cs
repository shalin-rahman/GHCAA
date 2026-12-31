using GHCAA.API.Controllers;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;

namespace GHCAA.Tests.Controllers
{
    [TestFixture]
    public class FinancialLedgerControllerTests
    {
        private Mock<IFinancialLedgerService> _ledgerServiceMock;
        private FinancialLedgerController _controller;

        [SetUp]
        public void Setup()
        {
            _ledgerServiceMock = new Mock<IFinancialLedgerService>();
            _controller = new FinancialLedgerController(_ledgerServiceMock.Object);

            var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[] {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Admin")
            }, "TestAuthentication"));

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };
        }

        [Test]
        public async Task GetRecords_ReturnsOk()
        {
            var fakeResult = new { TotalItems = 0, Items = new List<FinancialRecord>() };
            _ledgerServiceMock.Setup(x => x.GetRecordsAsync(1, 10, null, null, null, false, It.IsAny<CancellationToken>()))
                              .ReturnsAsync(fakeResult);

            var result = await _controller.GetRecords(1, 10, null, null, null, false, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task GetSummary_ReturnsOk()
        {
            var fakeSummary = new LedgerSummaryDto { Year = 2024 };
            _ledgerServiceMock.Setup(x => x.GetSummaryAsync(2024, It.IsAny<CancellationToken>()))
                              .ReturnsAsync(fakeSummary);

            var result = await _controller.GetSummary(2024, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task AddRecord_ReturnsCreatedAtAction()
        {
            var record = new FinancialRecord { Description = "Test", Amount = 100, Year = 2024 };
            _ledgerServiceMock.Setup(x => x.AddRecordAsync(It.IsAny<FinancialRecord>(), It.IsAny<CancellationToken>()))
                              .ReturnsAsync(record);

            var result = await _controller.AddRecord(record, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        }

        [Category("FR-25")]
        [TestCase(LedgerReversalOutcome.Done, 200)]
        [TestCase(LedgerReversalOutcome.NotFound, 404)]
        [TestCase(LedgerReversalOutcome.IsReversal, 409)]
        [TestCase(LedgerReversalOutcome.IsPayment, 409)]
        [TestCase(LedgerReversalOutcome.AlreadyReversed, 409)]
        public async Task ReverseRecord_MapsEachOutcome(LedgerReversalOutcome outcome, int status)
        {
            _ledgerServiceMock.Setup(x => x.ReverseRecordAsync(1, "Entered twice", 1, It.IsAny<CancellationToken>()))
                              .ReturnsAsync(new LedgerReversalResult { Outcome = outcome, Record = new FinancialRecord { Id = 2 } });

            var result = await _controller.ReverseRecord(1, new ReverseLedgerRecordDto { Reason = "Entered twice" }, CancellationToken.None);

            var actual = result is ObjectResult obj ? obj.StatusCode : ((StatusCodeResult)result).StatusCode;
            Assert.That(actual, Is.EqualTo(status));
        }

        [Test]
        public async Task ExportCsv_ReturnsFile()
        {
            var bytes = new byte[] { 1, 2, 3 };
            _ledgerServiceMock.Setup(x => x.ExportRecordsAsync(2024, It.IsAny<CancellationToken>()))
                              .ReturnsAsync(bytes);

            var result = await _controller.ExportCsv(2024, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<FileContentResult>());
        }
    }
}

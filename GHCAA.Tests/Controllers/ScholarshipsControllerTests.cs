using System.Reflection;
using GHCAA.API.Controllers;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace GHCAA.Tests.Controllers
{
    [TestFixture]
    public class ScholarshipsControllerTests : ControllerTestBase
    {
        private Mock<IScholarshipService> _service = null!;
        private ScholarshipsController _controller = null!;

        [SetUp]
        public void Setup()
        {
            _service = new Mock<IScholarshipService>();
            _controller = new ScholarshipsController(_service.Object);
            SetMemberContext(_controller, 100);
        }

        [Test]
        public async Task Apply_ReturnsOk()
        {
            var dto = new CreateScholarshipApplicationDto();
            _service.Setup(s => s.SubmitApplicationAsync(4, dto, It.IsAny<CancellationToken>())).ReturnsAsync(new ScholarshipApplicationDto());

            var result = await _controller.Apply(4, dto, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task Apply_UnknownCall_Returns404()
        {
            _service.Setup(s => s.SubmitApplicationAsync(4, It.IsAny<CreateScholarshipApplicationDto>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new KeyNotFoundException("Call not found."));

            var result = await _controller.Apply(4, new CreateScholarshipApplicationDto(), CancellationToken.None);

            Assert.That((result as ObjectResult)?.StatusCode, Is.EqualTo(404));
        }

        [Test]
        public async Task Apply_ClosedCall_Returns400()
        {
            _service.Setup(s => s.SubmitApplicationAsync(4, It.IsAny<CreateScholarshipApplicationDto>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Call is closed."));

            var result = await _controller.Apply(4, new CreateScholarshipApplicationDto(), CancellationToken.None);

            Assert.That((result as ObjectResult)?.StatusCode, Is.EqualTo(400));
        }

        [Test]
        public async Task Status_WrongEmail_ReturnsNotFound()
        {
            _service.Setup(s => s.GetPublicStatusAsync("SCH-1", "x@y.z", It.IsAny<CancellationToken>())).ReturnsAsync((ScholarshipStatusDto?)null);

            var result = await _controller.Status("SCH-1", "x@y.z", CancellationToken.None);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task SubmitReview_WithoutMemberClaim_ReturnsUnauthorized()
        {
            SetUserContext(_controller, memberId: null, role: "Admin", userId: 1);

            var result = await _controller.SubmitReview(2, new SubmitScholarshipReviewDto(), CancellationToken.None);

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
        }

        [Test]
        public async Task Disburse_UnknownAward_ReturnsNotFound()
        {
            SetUserContext(_controller, memberId: null, role: "Admin", userId: 5);
            _service.Setup(s => s.DisburseAwardAsync(8, 5, It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var result = await _controller.Disburse(8, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task CreateAward_AmountChangeOnASettledAward_Returns409()
        {
            _service.Setup(s => s.CreateAwardAsync(It.IsAny<CreateScholarshipAwardDto>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("settled"));

            var result = await _controller.CreateAward(new CreateScholarshipAwardDto(), CancellationToken.None);

            Assert.That((result as ObjectResult)?.StatusCode, Is.EqualTo(409));
        }

        private async Task<IActionResult[]> CallReviewRoutesAsync() =>
        [
            await _controller.ReviewQueue(CancellationToken.None),
            await _controller.ReviewApplication(2, CancellationToken.None),
            await _controller.SubmitReview(2, new SubmitScholarshipReviewDto(), CancellationToken.None)
        ];

        private void SetupReviewAnswers()
        {
            _service.Setup(s => s.GetApplicationForReviewAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(new ScholarshipReviewDto());
            _service.Setup(s => s.SubmitReviewAsync(2, 100, It.IsAny<SubmitScholarshipReviewDto>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ScholarshipReviewDto());
        }

        [Test, Category("FR-059")]
        public async Task ReviewRoutes_PlainMember_Return403()
        {
            SetupReviewAnswers();

            var results = await CallReviewRoutesAsync();

            Assert.That(results, Is.All.InstanceOf<ForbidResult>());
            _service.Verify(s => s.GetReviewQueueAsync(It.IsAny<CancellationToken>()), Times.Never);
            _service.Verify(s => s.SubmitReviewAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<SubmitScholarshipReviewDto>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test, Category("FR-059")]
        public async Task ReviewRoutes_AppointedReviewer_AreAllowed()
        {
            SetupReviewAnswers();
            _service.Setup(s => s.IsReviewerAsync(100, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Assert.That(await CallReviewRoutesAsync(), Is.All.InstanceOf<OkObjectResult>());

            // Removed between two requests on the same sign-in.
            _service.Setup(s => s.IsReviewerAsync(100, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            Assert.That(await CallReviewRoutesAsync(), Is.All.InstanceOf<ForbidResult>());
        }

        [TestCase(Constants.Roles.Admin)]
        [TestCase(Constants.Roles.SuperAdmin)]
        [Category("FR-059")]
        public async Task ReviewRoutes_Admin_AreAllowed(string role)
        {
            SetupReviewAnswers();
            SetUserContext(_controller, memberId: 100, role: role, userId: 1);

            Assert.That(await CallReviewRoutesAsync(), Is.All.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task ReviewRoutes_AdminWithoutMemberRecord_CanReadButNotScore()
        {
            SetupReviewAnswers();
            SetUserContext(_controller, memberId: null, role: Constants.Roles.Admin, userId: 1);

            var results = await CallReviewRoutesAsync();

            Assert.That(results[0], Is.InstanceOf<OkObjectResult>());
            Assert.That(results[1], Is.InstanceOf<OkObjectResult>());
            Assert.That(results[2], Is.InstanceOf<UnauthorizedResult>());
        }

        [TestCase(typeof(KeyNotFoundException), 404)]
        [TestCase(typeof(InvalidOperationException), 409)]
        public async Task AppointReviewer_Refusals_MapToTheirStatus(Type error, int status)
        {
            SetUserContext(_controller, memberId: null, role: Constants.Roles.Admin, userId: 5);
            _service.Setup(s => s.AppointReviewerAsync(7, 5, It.IsAny<CancellationToken>())).ThrowsAsync((Exception)Activator.CreateInstance(error, "refused")!);

            var result = await _controller.AppointReviewer(new AppointScholarshipReviewerDto { MemberId = 7 }, CancellationToken.None);

            Assert.That((result as ObjectResult)?.StatusCode, Is.EqualTo(status));
        }

        [Test]
        public async Task RemoveReviewer_PassesTheSignedInAdmin()
        {
            SetUserContext(_controller, memberId: null, role: Constants.Roles.Admin, userId: 5);

            var result = await _controller.RemoveReviewer(7, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<NoContentResult>());
            _service.Verify(s => s.RemoveReviewerAsync(7, 5, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task RemoveReviewer_NotAReviewer_Returns404()
        {
            SetUserContext(_controller, memberId: null, role: Constants.Roles.Admin, userId: 5);
            _service.Setup(s => s.RemoveReviewerAsync(7, 5, It.IsAny<CancellationToken>())).ThrowsAsync(new KeyNotFoundException("none"));

            var result = await _controller.RemoveReviewer(7, CancellationToken.None);

            Assert.That((result as ObjectResult)?.StatusCode, Is.EqualTo(404));
        }

        [TestCase(nameof(ScholarshipsController.AdminApplications))]
        [TestCase(nameof(ScholarshipsController.CreateFund))]
        [TestCase(nameof(ScholarshipsController.CreateCall))]
        [TestCase(nameof(ScholarshipsController.CreateAward))]
        [TestCase(nameof(ScholarshipsController.Disburse))]
        [TestCase(nameof(ScholarshipsController.Reviewers))]
        [TestCase(nameof(ScholarshipsController.AppointReviewer))]
        [TestCase(nameof(ScholarshipsController.RemoveReviewer))]
        public void AdminActions_RequireAdminOnlyPolicy(string action)
        {
            var attr = typeof(ScholarshipsController).GetMethod(action)!.GetCustomAttribute<AuthorizeAttribute>();

            Assert.That(attr?.Policy, Is.EqualTo(Constants.Policies.AdminOnly));
        }

        [TestCase(nameof(ScholarshipsController.ReviewQueue))]
        [TestCase(nameof(ScholarshipsController.ReviewApplication))]
        [TestCase(nameof(ScholarshipsController.SubmitReview))]
        public void ReviewActions_RequireMemberOnlyPolicy(string action)
        {
            var attr = typeof(ScholarshipsController).GetMethod(action)!.GetCustomAttribute<AuthorizeAttribute>();

            Assert.That(attr?.Policy, Is.EqualTo(Constants.Policies.MemberOnly));
        }
    }
}

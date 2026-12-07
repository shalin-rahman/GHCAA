using GHCAA.API.Controllers;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GHCAA.Domain;
using Moq;

namespace GHCAA.Tests.Controllers
{
    [TestFixture]
    public class EventsControllerTests : ControllerTestBase
    {
        private Mock<IEventService> _eventServiceMock;
        private Mock<IFileValidationService> _fileValidationServiceMock;
        private EventsController _controller;

        [SetUp]
        public void Setup()
        {
            _eventServiceMock = new Mock<IEventService>();
            _fileValidationServiceMock = new Mock<IFileValidationService>();
            _fileValidationServiceMock.Setup(x => x.Validate(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<FileCategory>(), It.IsAny<long>()))
                                       .Returns(FileValidationResult.Ok());
            _controller = new EventsController(_eventServiceMock.Object, _fileValidationServiceMock.Object);

            SetUserContext(_controller, 10, "Admin", 1); // Admin 1, Member 10
            // Optional: if tests need MemberId 10, we can use SetMemberContext(_controller, 10);
            // Looking at RegisterForEvent test, it uses 10.
        }

        [Test]
        public async Task GetActiveEvents_ReturnsOk()
        {
            _eventServiceMock.Setup(x => x.GetActiveEventsAsync(It.IsAny<CancellationToken>()))
                             .ReturnsAsync(new List<EventDto>());

            var result = await _controller.GetActiveEvents(null, null, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            Assert.That(((OkObjectResult)result).Value, Is.InstanceOf<IEnumerable<EventDto>>());
        }

        [Category("NFR-P1")]
        [Test]
        public async Task GetActiveEvents_WithPage_ReturnsPagedResult_WithDefaultPageSize()
        {
            _eventServiceMock.Setup(x => x.GetActiveEventsPageAsync(2, Constants.Paging.DefaultPageSize, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(new PagedResult<EventDto> { Page = 2 });

            var result = await _controller.GetActiveEvents(2, null, CancellationToken.None);

            Assert.That(((OkObjectResult)result).Value, Is.InstanceOf<PagedResult<EventDto>>());
            _eventServiceMock.Verify(x => x.GetActiveEventsAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task GetEventById_ReturnsOk_IfFound()
        {
            _eventServiceMock.Setup(x => x.GetEventByIdAsync(1, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(new EventDto { Id = 1 });

            var result = await _controller.GetEventById(1, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Category("FR-14")]
        [Test]
        public async Task RegisterForEventForm_ReturnsOk()
        {
            var dto = new RegisterForEventDto { EventId = 1, PaymentReference = "123" };
            _eventServiceMock.Setup(x => x.RegisterForEventAsync(dto, 10, It.IsAny<UploadedFileDto>(), It.IsAny<CancellationToken>()))
                             .ReturnsAsync(new EventRegistration { Id = 1 });

            var result = await _controller.RegisterForEventForm(dto, null, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Category("FR-14")]
        [Test]
        public async Task RegisterForEventJson_ReturnsOk()
        {
            var dto = new RegisterForEventDto { EventId = 1, PaymentReference = "123" };
            _eventServiceMock.Setup(x => x.RegisterForEventAsync(dto, 10, null, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(new EventRegistration { Id = 1 });

            var result = await _controller.RegisterForEventJson(dto, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task RegisterForEventJson_NoMemberAndNotGuest_Returns401Problem()
        {
            SetUserContext(_controller, null, "Member");
            var dto = new RegisterForEventDto { EventId = 1, PaymentReference = "123" };

            var result = await _controller.RegisterForEventJson(dto, CancellationToken.None);

            var obj = result as ObjectResult;
            Assert.That(obj, Is.Not.Null);
            Assert.That(obj!.StatusCode, Is.EqualTo(401));
            Assert.That(((ProblemDetails)obj.Value!).Detail, Is.EqualTo("A member account is required for this registration."));
            _eventServiceMock.Verify(x => x.RegisterForEventAsync(It.IsAny<RegisterForEventDto>(), It.IsAny<int>(), It.IsAny<UploadedFileDto>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        // 84.102: each refusal the service raises reaches the client as a 409 with its message,
        // not as a bare 500 from ExceptionMiddleware.
        [Category("FR-14")]
        [TestCase("You are already registered for this event.")]
        [TestCase("This event is for members only.")]
        [TestCase("Registration for this event is closed.")]
        [TestCase("This event has already ended.")]
        [TestCase("This event has reached its participant limit.")]
        public async Task RegisterForEventJson_ServiceRefuses_Returns409WithTheReason(string reason)
        {
            var dto = new RegisterForEventDto { EventId = 1, PaymentReference = "123" };
            _eventServiceMock.Setup(x => x.RegisterForEventAsync(dto, 10, null, It.IsAny<CancellationToken>()))
                             .ThrowsAsync(new RequestConflictException(reason));

            var result = await _controller.RegisterForEventJson(dto, CancellationToken.None);

            var obj = result as ObjectResult;
            Assert.That(obj!.StatusCode, Is.EqualTo(409));
            Assert.That(((ProblemDetails)obj.Value!).Detail, Is.EqualTo(reason));
        }

        [Category("FR-14")]
        [Test]
        public async Task RegisterForEventJson_UnknownEvent_Returns404()
        {
            var dto = new RegisterForEventDto { EventId = 999, PaymentReference = "123" };
            _eventServiceMock.Setup(x => x.RegisterForEventAsync(dto, 10, null, It.IsAny<CancellationToken>()))
                             .ThrowsAsync(new KeyNotFoundException("Event not found"));

            var result = await _controller.RegisterForEventJson(dto, CancellationToken.None);

            Assert.That((result as ObjectResult)!.StatusCode, Is.EqualTo(404));
        }

        // Only the refusals above are mapped. Any other fault still reaches ExceptionMiddleware.
        [Test]
        public void RegisterForEventJson_OtherInvalidOperation_IsRethrown()
        {
            var dto = new RegisterForEventDto { EventId = 1, PaymentReference = "123" };
            _eventServiceMock.Setup(x => x.RegisterForEventAsync(dto, 10, null, It.IsAny<CancellationToken>()))
                             .ThrowsAsync(new InvalidOperationException("The instance is already being tracked."));

            Assert.ThrowsAsync<InvalidOperationException>(() => _controller.RegisterForEventJson(dto, CancellationToken.None));
        }

        [Test]
        public async Task GetMyRegistrations_ReturnsOk()
        {
            _eventServiceMock.Setup(x => x.GetRegistrationsByMemberAsync(10, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(new List<EventRegistration>());

            var result = await _controller.GetMyRegistrations(CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task GetMyRegistrations_SuperAdmin_ReturnsEmptyList()
        {
            SetUserContext(_controller, null, "SuperAdmin");
            var result = await _controller.GetMyRegistrations(CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            var okResult = result as OkObjectResult;
            Assert.That(okResult!.Value, Is.Empty);
        }

        [Test]
        public async Task GetAllEventsForAdmin_ReturnsOk()
        {
            _eventServiceMock.Setup(x => x.GetAllEventsForAdminAsync(It.IsAny<CancellationToken>()))
                             .ReturnsAsync(new List<EventDto>());

            var result = await _controller.GetAllEventsForAdmin(CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Category("FR-13")]
        [Test]
        public async Task CreateEvent_ReturnsCreatedAtAction()
        {
            var dto = new CreateEventDto { Title = "Event" };
            _eventServiceMock.Setup(x => x.CreateEventAsync(dto, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(new AlumniEvent { Id = 5 });

            var result = await _controller.CreateEvent(dto, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
        }

        [Category("FR-13")]
        [Test]
        public async Task UpdateEvent_ReturnsOk()
        {
            var dto = new UpdateEventDto { Title = "Edit" };
            _eventServiceMock.Setup(x => x.UpdateEventAsync(It.IsAny<UpdateEventDto>(), It.IsAny<CancellationToken>()))
                             .ReturnsAsync(new AlumniEvent { Id = 1 });

            var result = await _controller.UpdateEvent(1, dto, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Category("FR-13")]
        [Test]
        public async Task DeleteEvent_ReturnsOk_OnSuccess()
        {
            _eventServiceMock.Setup(x => x.DeleteEventAsync(1, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(true);

            var result = await _controller.DeleteEvent(1, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkResult>());
        }

        [Test]
        public async Task ApproveRegistration_ReturnsOk_OnSuccess()
        {
            var dto = new ApproveRegistrationDto { RegistrationId = 1, Approve = true };
            _eventServiceMock.Setup(x => x.ApproveRegistrationAsync(1, 1, true, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(true);

            var result = await _controller.ApproveRegistration(dto, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkResult>());
        }

        [Test]
        public async Task UploadEventLogo_ReturnsOk()
        {
            var logo = new Mock<IFormFile>();
            logo.Setup(x => x.Length).Returns(100);
            logo.Setup(x => x.FileName).Returns("logo.png");
            logo.Setup(x => x.ContentType).Returns("image/png");
            _eventServiceMock.Setup(x => x.UpdateEventLogoAsync(1, It.IsAny<UploadedFileDto>(), It.IsAny<CancellationToken>()))
                             .ReturnsAsync("/uploads/logo.png");

            var result = await _controller.UploadEventLogo(1, logo.Object, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
        }

        [Category("FR-15")]
        [Test]
        public async Task Cancel_Own_Returns204()
        {
            _eventServiceMock.Setup(x => x.CancelRegistrationAsync(5, 10, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(CancelRegistrationResult.Cancelled);

            var result = await _controller.CancelRegistration(5, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<NoContentResult>());
        }

        [Category("FR-15")]
        [Test]
        public async Task Cancel_NotOwner_Returns403()
        {
            _eventServiceMock.Setup(x => x.CancelRegistrationAsync(5, 10, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(CancelRegistrationResult.Forbidden);

            var result = await _controller.CancelRegistration(5, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<ForbidResult>());
        }

        [Category("FR-15")]
        [Test]
        public async Task Cancel_Twice_Returns409()
        {
            _eventServiceMock.Setup(x => x.CancelRegistrationAsync(5, 10, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(CancelRegistrationResult.Conflict);

            var result = await _controller.CancelRegistration(5, CancellationToken.None);
            Assert.That((result as ObjectResult)?.StatusCode, Is.EqualTo(StatusCodes.Status409Conflict));
        }

        [Category("FR-15")]
        [Test]
        public async Task Cancel_Unknown_Returns404()
        {
            _eventServiceMock.Setup(x => x.CancelRegistrationAsync(5, 10, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(CancelRegistrationResult.NotFound);

            var result = await _controller.CancelRegistration(5, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        [Category("FR-15")]
        [Test]
        public async Task Cancel_NoMemberClaim_Returns403()
        {
            SetUserContext(_controller, null, "Admin", 1);

            var result = await _controller.CancelRegistration(5, CancellationToken.None);
            Assert.That(result, Is.InstanceOf<ForbidResult>());
            _eventServiceMock.Verify(x => x.CancelRegistrationAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}

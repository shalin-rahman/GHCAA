using GHCAA.API.Extensions;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace GHCAA.API.Controllers
{
    [ApiController]
    [Route("api/events")]
    public class EventsController : ControllerBase
    {
        private readonly IEventService _eventService;
        private readonly IFileValidationService _fileValidationService;

        public EventsController(IEventService eventService, IFileValidationService fileValidationService)
        {
            _eventService = eventService;
            _fileValidationService = fileValidationService;
        }

        // --- PUBLIC / MEMBER ENDPOINTS ---

        [AllowAnonymous]
        [OutputCache(PolicyName = Constants.OutputCachePolicies.PublicContent)]
        [HttpGet]
        public async Task<IActionResult> GetActiveEvents([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
        {
            // 98.17: a client that sends page gets a PagedResult. Without it the plain list stays, for older app builds.
            if (page.HasValue)
                return Ok(await _eventService.GetActiveEventsPageAsync(page.Value, pageSize ?? Constants.Paging.DefaultPageSize, cancellationToken));

            var events = await _eventService.GetActiveEventsAsync(cancellationToken);
            return Ok(events);
        }

        [HttpGet("{id}/participants")]
        [AllowAnonymous]
        [OutputCache(PolicyName = Constants.OutputCachePolicies.PublicContent)]
        public async Task<IActionResult> GetPublicParticipants(int id, CancellationToken cancellationToken)
        {
            var participants = await _eventService.GetPublicParticipantsAsync(id, cancellationToken);
            return Ok(participants);
        }

        [AllowAnonymous]
        [OutputCache(PolicyName = Constants.OutputCachePolicies.PublicContent)]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetEventById(int id, CancellationToken cancellationToken)
        {
            var ev = await _eventService.GetEventByIdAsync(id, cancellationToken);
            return ev == null ? NotFound() : Ok(ev);
        }

        [HttpPost("register")]
        [AllowAnonymous]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> RegisterForEventForm([FromForm] RegisterForEventDto dto, IFormFile? receipt, CancellationToken cancellationToken)
        {
            return await ProcessRegistration(dto, receipt, cancellationToken);
        }

        [HttpPost("register")]
        [AllowAnonymous]
        [Consumes("application/json")]
        public async Task<IActionResult> RegisterForEventJson([FromBody] RegisterForEventDto dto, CancellationToken cancellationToken)
        {
            return await ProcessRegistration(dto, null, cancellationToken);
        }

        private async Task<IActionResult> ProcessRegistration(RegisterForEventDto dto, IFormFile? receipt, CancellationToken cancellationToken)
        {
            int? memberId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                var memberIdClaim = this.CurrentMemberIdRaw();
                if (!string.IsNullOrEmpty(memberIdClaim) && int.TryParse(memberIdClaim, out var mid))
                {
                    memberId = mid;
                }
            }

            // If unauthenticated, check if non-member registration is requested
            bool isGuestFullfilled = dto.IsNonMember || (!string.IsNullOrEmpty(dto.GuestEmail) && !string.IsNullOrEmpty(dto.GuestName));

            if (!memberId.HasValue && !isGuestFullfilled)
            {
                return Problem(detail: "A member account is required for this registration.", statusCode: StatusCodes.Status401Unauthorized);
            }

            UploadedFileDto? receiptDto = null;
            if (receipt != null)
            {
                var receiptValidation = _fileValidationService.ValidateFormFile(receipt, FileCategory.Document, 10 * 1024 * 1024);
                if (!receiptValidation.IsValid) return Problem(detail: receiptValidation.ErrorMessage, statusCode: StatusCodes.Status400BadRequest);

                var ms = new MemoryStream();
                await receipt.CopyToAsync(ms, cancellationToken);
                ms.Position = 0;
                receiptDto = new UploadedFileDto
                {
                    Content = ms,
                    FileName = receipt.FileName,
                    ContentType = receipt.ContentType,
                    Length = receipt.Length
                };
            }

            try
            {
                var result = await _eventService.RegisterForEventAsync(dto, memberId, receiptDto, cancellationToken);
                return Ok(result);
            }
            catch (KeyNotFoundException)
            {
                return Problem(detail: "Event not found.", statusCode: StatusCodes.Status404NotFound);
            }
            catch (RequestConflictException ex)
            {
                // 84.102: already registered, members only, closed, ended or full. These used to
                // reach ExceptionMiddleware as a bare 500, so the clients showed a generic message.
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }

        [HttpGet("my-registrations")]
        [Authorize]
        public async Task<IActionResult> GetMyRegistrations(CancellationToken cancellationToken)
        {
            var memberIdClaim = this.CurrentMemberIdRaw();
            if (string.IsNullOrEmpty(memberIdClaim) || !int.TryParse(memberIdClaim, out var memberId))
            {
                if (User.IsInRole(Constants.Roles.SuperAdmin))
                    return Ok(new List<object>());

                return Problem(detail: "User is not associated with a member account.", statusCode: StatusCodes.Status400BadRequest);
            }

            var registrations = await _eventService.GetRegistrationsByMemberAsync(memberId, cancellationToken);
            return Ok(registrations);
        }

        [HttpGet("registration/{id}")]
        [Authorize]
        public async Task<IActionResult> GetRegistrationForInvitation(int id, CancellationToken cancellationToken)
        {
            var registration = await _eventService.GetRegistrationByIdAsync(id, cancellationToken);
            if (registration == null) return NotFound();

            bool isAdmin = User.IsInRole(Constants.Roles.Admin);
            var memberIdClaim = this.CurrentMemberIdRaw();

            if (!isAdmin)
            {
                if (string.IsNullOrEmpty(memberIdClaim) || !int.TryParse(memberIdClaim, out var memberId) || registration.MemberId != memberId)
                {
                    return Forbid();
                }

                if (registration.Status != GHCAA.Domain.Enums.EventRegistrationStatus.Approved)
                {
                    return Problem(detail: "Invitation is only available for approved registrations.", statusCode: StatusCodes.Status400BadRequest);
                }
            }

            return Ok(registration);
        }

        // 84.80. A member cancels their own registration; the next waitlisted one moves up.
        [HttpPost("registrations/{id:int}/cancel")]
        [Authorize]
        public async Task<IActionResult> CancelRegistration(int id, CancellationToken cancellationToken)
        {
            var memberIdClaim = this.CurrentMemberIdRaw();
            if (string.IsNullOrEmpty(memberIdClaim) || !int.TryParse(memberIdClaim, out var memberId))
                return Forbid();

            var result = await _eventService.CancelRegistrationAsync(id, memberId, cancellationToken);
            return result switch
            {
                CancelRegistrationResult.Cancelled => NoContent(),
                CancelRegistrationResult.NotFound => NotFound(),
                CancelRegistrationResult.Forbidden => Forbid(),
                _ => Problem(detail: "This registration is already cancelled or rejected.", statusCode: StatusCodes.Status409Conflict)
            };
        }

        // --- ADMIN ENDPOINTS ---

        [HttpGet("admin/all")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> GetAllEventsForAdmin(CancellationToken cancellationToken)
        {
            var events = await _eventService.GetAllEventsForAdminAsync(cancellationToken);
            return Ok(events);
        }

        [HttpPost("admin")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> CreateEvent([FromBody] CreateEventDto dto, CancellationToken cancellationToken)
        {
            var result = await _eventService.CreateEventAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetEventById), new { id = result.Id }, result);
        }

        [HttpPut("admin/{id}")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> UpdateEvent(int id, [FromBody] UpdateEventDto dto, CancellationToken cancellationToken)
        {
            dto.Id = id;
            var result = await _eventService.UpdateEventAsync(dto, cancellationToken);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpDelete("admin/{id}")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> DeleteEvent(int id, CancellationToken cancellationToken)
        {
            var success = await _eventService.DeleteEventAsync(id, cancellationToken);
            return success ? Ok() : NotFound();
        }

        [HttpPost("admin/{id}/logo")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> UploadEventLogo(int id, IFormFile logo, CancellationToken cancellationToken)
        {
            var logoValidation = _fileValidationService.ValidateFormFile(logo, FileCategory.Image, 5 * 1024 * 1024);
            if (!logoValidation.IsValid) return Problem(detail: logoValidation.ErrorMessage, statusCode: StatusCodes.Status400BadRequest);

            using var ms = new MemoryStream();
            await logo.CopyToAsync(ms, cancellationToken);
            ms.Position = 0;

            var uploadedFile = new UploadedFileDto
            {
                Content = ms,
                FileName = logo.FileName,
                ContentType = logo.ContentType,
                Length = logo.Length
            };

            var logoUrl = await _eventService.UpdateEventLogoAsync(id, uploadedFile, cancellationToken);
            return Ok(new { ImageUrl = logoUrl });
        }

        [HttpGet("admin/registrations")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> GetAllRegistrations(int page = 1, int pageSize = 10, int? eventId = null, string? status = null, string? search = null, CancellationToken cancellationToken = default)
        {
            var registrations = await _eventService.GetAllRegistrationsForAdminAsync(page, pageSize, eventId, status, search, cancellationToken);
            return Ok(registrations);
        }

        [HttpPost("admin/approve-registration")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> ApproveRegistration([FromBody] ApproveRegistrationDto dto, CancellationToken cancellationToken)
        {
            var adminIdClaim = this.CurrentUserIdRaw();
            if (!int.TryParse(adminIdClaim, out var adminUserId))
            {
                return Unauthorized();
            }

            var success = await _eventService.ApproveRegistrationAsync(dto.RegistrationId, adminUserId, dto.Approve, cancellationToken);
            return success ? Ok() : NotFound();
        }

        [HttpPost("admin/registrations/{id}/send-invitation")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> SendInvitation(int id, CancellationToken cancellationToken)
        {
            var success = await _eventService.SendInvitationEmailAsync(id, cancellationToken);
            return success ? Ok() : Problem(detail: "Failed to send invitation or registration not approved.", statusCode: StatusCodes.Status400BadRequest);
        }

        [HttpPost("admin/checkin/qr")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> QRCodeCheckIn([FromBody] QrCheckInDto dto, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(dto.TicketCode)) return Problem(statusCode: StatusCodes.Status400BadRequest);
            var success = await _eventService.CheckInByTicketCodeAsync(dto.TicketCode, cancellationToken);
            return success ? Ok(new { Message = "Check-in successful." }) : Problem(detail: "Ticket code invalid, already used, or not found.", statusCode: StatusCodes.Status404NotFound);
        }

        // --- Operations (Tasks & Budget) ---

        [HttpGet("admin/{eventId}/tasks")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> GetEventTasks(int eventId, CancellationToken cancellationToken)
        {
            var tasks = await _eventService.GetEventTasksAsync(eventId, cancellationToken);
            return Ok(tasks);
        }

        [HttpPost("admin/tasks")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> CreateTask([FromBody] CreateEventTaskDto dto, CancellationToken cancellationToken)
        {
            var task = await _eventService.CreateEventTaskAsync(dto, cancellationToken);
            return Ok(task);
        }

        [HttpPost("admin/tasks/{id}/toggle")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> ToggleTask(int id, CancellationToken cancellationToken)
        {
            var success = await _eventService.ToggleTaskStatusAsync(id, cancellationToken);
            return success ? Ok() : NotFound();
        }

        [HttpDelete("admin/tasks/{id}")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> DeleteTask(int id, CancellationToken cancellationToken)
        {
            var success = await _eventService.DeleteTaskAsync(id, cancellationToken);
            return success ? Ok() : NotFound();
        }

        [HttpGet("admin/{eventId}/budget")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> GetEventBudget(int eventId, CancellationToken cancellationToken)
        {
            var budget = await _eventService.GetEventBudgetAsync(eventId, cancellationToken);
            return budget == null ? NotFound() : Ok(budget);
        }

        [HttpPost("admin/budget")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> UpdateBudget([FromBody] UpdateEventBudgetDto dto, CancellationToken cancellationToken)
        {
            var success = await _eventService.UpdateEventBudgetAsync(dto, cancellationToken);
            return success ? Ok() : Problem(statusCode: StatusCodes.Status400BadRequest);
        }

        [HttpPost("admin/expenses")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> AddExpense([FromBody] AddEventExpenseDto dto, CancellationToken cancellationToken)
        {
            var expense = await _eventService.AddEventExpenseAsync(dto, cancellationToken);
            return Ok(expense);
        }

        [HttpDelete("admin/expenses/{id}")]
        [Authorize(Policy = Constants.Policies.AdminOnly)]
        public async Task<IActionResult> DeleteExpense(int id, CancellationToken cancellationToken)
        {
            var success = await _eventService.DeleteExpenseAsync(id, cancellationToken);
            return success ? Ok() : NotFound();
        }
    }

    public class QrCheckInDto
    {
        public string TicketCode { get; set; } = null!;
    }
}

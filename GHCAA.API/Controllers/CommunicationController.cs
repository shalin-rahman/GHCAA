using GHCAA.API.Extensions;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GHCAA.API.Controllers
{
    [ApiController]
    [Route("api/admin/comm")]
    [Authorize(Policy = Constants.Policies.AdminOnly)]
    public class CommunicationController : ControllerBase
    {
        private readonly ICommunicationService _commService;
        private readonly INotificationService _notificationService;

        public CommunicationController(ICommunicationService commService, INotificationService notificationService)
        {
            _commService = commService;
            _notificationService = notificationService;
        }

        [HttpGet("templates")]
        public async Task<IActionResult> GetTemplates(CancellationToken cancellationToken)
        {
            var templates = await _commService.GetAllTemplatesAsync(cancellationToken);
            return Ok(templates);
        }

        [HttpGet("logs")]
        public async Task<IActionResult> GetLogs([FromQuery] int count = 100, CancellationToken cancellationToken = default)
        {
            var logs = await _commService.GetRecentLogsAsync(count, cancellationToken);
            return Ok(logs);
        }

        [HttpGet("member/{memberId:int}")]
        public async Task<IActionResult> GetMemberLogs(int memberId, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
        {
            var logs = await _commService.GetAdminMemberLogsAsync(memberId, page, pageSize, cancellationToken);
            return Ok(logs);
        }

        [HttpPut("templates/{id}")]
        public async Task<IActionResult> UpdateTemplate(int id, [FromBody] EmailTemplate template, CancellationToken cancellationToken)
        {
            template.Id = id;
            var result = await _commService.UpdateTemplateAsync(template, cancellationToken);
            return Ok(result);
        }

        [HttpPost("templates")]
        public async Task<IActionResult> CreateTemplate([FromBody] EmailTemplate template, CancellationToken cancellationToken)
        {
            var result = await _commService.CreateTemplateAsync(template, cancellationToken);
            return Ok(result);
        }

        [HttpDelete("templates/{id}")]
        public async Task<IActionResult> DeleteTemplate(int id, CancellationToken cancellationToken)
        {
            await _commService.DeleteTemplateAsync(id, cancellationToken);
            return NoContent();
        }

        [HttpPost("send-batch/preview")]
        public async Task<IActionResult> PreviewBatch([FromBody] BulkEmailDto dto, CancellationToken cancellationToken)
        {
            var years = BatchYears(dto);
            if (years == null) return Problem(detail: "At least one PassingYear is required", statusCode: StatusCodes.Status400BadRequest);

            var preview = await _commService.PreviewBatchAsync(years, dto.TemplateCode, cancellationToken);
            if (preview == null) return Problem(detail: "Template not found", statusCode: StatusCodes.Status400BadRequest);
            return Ok(preview);
        }

        // 100.4. The send is queued and returns at once; GET batches/{id} reports progress.
        [HttpPost("send-batch")]
        public async Task<IActionResult> SendBatch([FromBody] BulkEmailDto dto, CancellationToken cancellationToken)
        {
            var years = BatchYears(dto);
            if (years == null) return Problem(detail: "At least one PassingYear is required", statusCode: StatusCodes.Status400BadRequest);

            int? createdBy = int.TryParse(this.CurrentUserIdRaw(), out var userId) ? userId : null;
            var queued = await _commService.QueueBatchEmailAsync(years, dto.TemplateCode, dto.CustomVars, createdBy, cancellationToken);
            if (queued == null) return Problem(detail: "Template not found", statusCode: StatusCodes.Status400BadRequest);

            return Accepted(new
            {
                queued.BatchId,
                queued.Recipients,
                Message = $"Emails queued for batches: {string.Join(", ", years)}",
                queued.Skipped
            });
        }

        [HttpGet("batches/{id:int}")]
        public async Task<IActionResult> GetBatch(int id, CancellationToken cancellationToken)
        {
            var status = await _commService.GetBatchStatusAsync(id, cancellationToken);
            return status == null ? NotFound() : Ok(status);
        }

        private static List<int>? BatchYears(BulkEmailDto dto)
        {
            var years = dto.PassingYears ?? (dto.PassingYear.HasValue ? new List<int> { dto.PassingYear.Value } : null);
            return years == null || years.Count == 0 ? null : years;
        }

        [HttpPost("send-type")]
        public async Task<IActionResult> SendType([FromBody] BulkEmailDto dto, CancellationToken cancellationToken)
        {
            var types = dto.MembershipTypes ?? (!string.IsNullOrEmpty(dto.MembershipType) ? new List<string> { dto.MembershipType } : null);
            if (types == null || !types.Any()) return Problem(detail: "At least one MembershipType is required", statusCode: StatusCodes.Status400BadRequest);

            var skipped = await _commService.SendTypeEmailAsync(types, dto.TemplateCode, dto.CustomVars, cancellationToken);
            return Ok(new { Message = $"Emails sent for types: {string.Join(", ", types)}", Skipped = skipped });
        }

        [HttpPost("send-custom")]
        public async Task<IActionResult> SendCustom([FromBody] CustomEmailDto dto, CancellationToken cancellationToken)
        {
            bool sendEmail = dto.Channel == "email" || dto.Channel == "both";
            bool sendPush = dto.Channel == "push" || dto.Channel == "both";
            var skipped = 0;

            if (dto.TargetMethod == "batch")
            {
                var years = dto.TargetValues?.Select(int.Parse).ToList() ?? (string.IsNullOrEmpty(dto.TargetValue) ? null : new List<int> { int.Parse(dto.TargetValue) });
                if (years == null) return Problem(detail: "Target batch values required", statusCode: StatusCodes.Status400BadRequest);

                if (sendEmail) skipped = await _commService.SendBatchCustomEmailAsync(years, dto.Subject ?? "Broadcast Update", dto.Body ?? "", cancellationToken);
                if (sendPush) await _notificationService.BroadcastNotificationAsync(dto.Subject ?? "Broadcast Update", dto.Body ?? "", Enums.NotificationType.GeneralSystem, "/portal/notifications", cancellationToken);
            }
            else if (dto.TargetMethod == "type")
            {
                var types = dto.TargetValues ?? (string.IsNullOrEmpty(dto.TargetValue) ? null : new List<string> { dto.TargetValue });
                if (types == null) return Problem(detail: "Target membership type values required", statusCode: StatusCodes.Status400BadRequest);

                if (sendEmail) skipped = await _commService.SendTypeCustomEmailAsync(types, dto.Subject ?? "Broadcast Update", dto.Body ?? "", cancellationToken);
                if (sendPush) await _notificationService.BroadcastNotificationAsync(dto.Subject ?? "Broadcast Update", dto.Body ?? "", Enums.NotificationType.GeneralSystem, "/portal/notifications", cancellationToken);
            }
            else
            {
                if (sendEmail) skipped = await _commService.SendCustomEmailAsync(dto.Emails, dto.TemplateCode, dto.Subject, dto.Body, null, cancellationToken);
            }

            return Ok(new { Message = "Communications sent via " + dto.Channel, Skipped = skipped });
        }
    }
}

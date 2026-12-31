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
    [Route("api/ledger")]
    [Authorize(Policy = Constants.Policies.SuperAdminOnly)] // Strict role parity: Sync with frontend superAdminGuard
    public class FinancialLedgerController : ControllerBase
    {
        private readonly IFinancialLedgerService _ledgerService;

        public FinancialLedgerController(IFinancialLedgerService ledgerService)
        {
            _ledgerService = ledgerService;
        }

        [HttpGet]
        public async Task<IActionResult> GetRecords(int page = 1, int pageSize = 10, [FromQuery] int? year = null, [FromQuery] string? search = null, [FromQuery] Domain.Enums.FinancialRecordType? type = null, [FromQuery] bool includeDeleted = false, CancellationToken cancellationToken = default)
        {
            var records = await _ledgerService.GetRecordsAsync(page, pageSize, year, search, type, includeDeleted, cancellationToken);
            return Ok(records);
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary([FromQuery] int year, CancellationToken cancellationToken)
        {
            var summary = await _ledgerService.GetSummaryAsync(year, cancellationToken);
            return Ok(summary);
        }

        [HttpPost]
        [GHCAA.API.Filters.RequireStepUp]
        public async Task<IActionResult> AddRecord([FromBody] FinancialRecord record, CancellationToken cancellationToken)
        {
            // 82.32: was silently falling through with whatever CreatedByAdminId the client
            // posted in the body when the claim failed to parse, so a forged attribution on
            // creation went uncaught. Every other write path in this controller already refuses
            // rather than proceeds in that situation.
            if (!int.TryParse(this.CurrentUserIdRaw(), out var adminId))
                return Unauthorized();
            record.CreatedByAdminId = adminId;

            var result = await _ledgerService.AddRecordAsync(record, cancellationToken);
            return CreatedAtAction(nameof(GetRecords), new { year = result.Year }, result);
        }

        // The ledger is append-only: a wrong entry is cancelled by a second entry, never edited or deleted.
        [HttpPost("{id:int}/reverse")]
        [GHCAA.API.Filters.RequireStepUp]
        public async Task<IActionResult> ReverseRecord(int id, [FromBody] ReverseLedgerRecordDto dto, CancellationToken cancellationToken)
        {
            if (!int.TryParse(this.CurrentUserIdRaw(), out var adminId))
                return Unauthorized();

            var result = await _ledgerService.ReverseRecordAsync(id, dto.Reason, adminId, cancellationToken);
            return result.Outcome switch
            {
                LedgerReversalOutcome.Done => Ok(result.Record),
                LedgerReversalOutcome.NotFound => NotFound(),
                LedgerReversalOutcome.IsReversal => Problem(detail: "A reversal entry cannot be reversed. Add a new entry instead.", statusCode: StatusCodes.Status409Conflict),
                LedgerReversalOutcome.IsPayment => Problem(detail: "This entry belongs to a member payment. Delete the payment instead, and its entry is reversed with it.", statusCode: StatusCodes.Status409Conflict),
                _ => Problem(detail: "This entry has already been reversed.", statusCode: StatusCodes.Status409Conflict)
            };
        }

        [HttpGet("export/csv")]
        public async Task<IActionResult> ExportCsv([FromQuery] int? year, CancellationToken cancellationToken)
        {
            var bytes = await _ledgerService.ExportRecordsAsync(year, cancellationToken);
            return File(bytes, "text/csv", $"Ledger_{year ?? DateTime.Now.Year}.csv");
        }
    }
}

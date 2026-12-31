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
    [Route("api/governance")]
    [Authorize]
    public class GovernanceController : ControllerBase
    {
        private readonly IGovernanceService _governanceService;

        public GovernanceController(IGovernanceService governanceService)
        {
            _governanceService = governanceService;
        }

        [HttpGet("ec/current")]
        [HttpGet("current")]
        [AllowAnonymous]
        [OutputCache(PolicyName = Constants.OutputCachePolicies.PublicReference)]
        public async Task<IActionResult> GetCurrentEC(CancellationToken cancellationToken)
        {
            var period = await _governanceService.GetActivePeriodAsync(cancellationToken);
            if (period == null) return Problem(detail: "No active EC period found.", statusCode: StatusCodes.Status404NotFound);

            var members = await _governanceService.GetCommitteeMembersAsync(period.Id, cancellationToken);
            return Ok(new { Period = period, Members = members });
        }

        // 95.2: active committee positions in display order, for pickers and labels.
        [HttpGet("positions")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPositions(CancellationToken cancellationToken)
            => Ok(await _governanceService.GetPositionsAsync(false, cancellationToken));

        [HttpGet("ec/history")]
        [AllowAnonymous]
        [OutputCache(PolicyName = Constants.OutputCachePolicies.PublicReference)]
        public async Task<IActionResult> GetECHistory(CancellationToken cancellationToken)
        {
            var periods = await _governanceService.GetAllPeriodsAsync(cancellationToken);
            return Ok(periods);
        }

        [HttpGet("constitution")]
        [AllowAnonymous]
        [OutputCache(PolicyName = Constants.OutputCachePolicies.PublicReference)]
        public async Task<IActionResult> GetCurrentConstitution(CancellationToken cancellationToken)
        {
            var constitution = await _governanceService.GetActiveConstitutionAsync(cancellationToken);
            return constitution == null ? NotFound() : Ok(constitution);
        }

        [HttpGet("constitution/history")]
        [AllowAnonymous]
        [OutputCache(PolicyName = Constants.OutputCachePolicies.PublicReference)]
        public async Task<IActionResult> GetConstitutionHistory(CancellationToken cancellationToken)
        {
            var history = await _governanceService.GetConstitutionHistoryAsync(cancellationToken);
            return Ok(history);
        }

        [HttpGet("amendments")]
        public async Task<IActionResult> GetAmendments(CancellationToken cancellationToken)
            => Ok(await _governanceService.GetAmendmentsAsync(cancellationToken));

        [HttpPost("constitution/{id:int}/vote")]
        public async Task<IActionResult> VoteOnAmendment(int id, [FromBody] bool isFor, [FromQuery] string? comments, CancellationToken cancellationToken)
        {
            var memberIdClaim = this.CurrentMemberIdRaw();
            if (string.IsNullOrEmpty(memberIdClaim) || !int.TryParse(memberIdClaim, out var memberId))
                return Unauthorized();

            var outcome = await _governanceService.VoteOnConstitutionAsync(id, memberId, isFor, comments, cancellationToken);
            return outcome switch
            {
                AmendmentVoteOutcome.Recorded => Ok(new { Message = "Vote recorded." }),
                AmendmentVoteOutcome.NotFound => NotFound(),
                AmendmentVoteOutcome.NotOpen => Problem(detail: "Voting on this amendment is not open.", statusCode: StatusCodes.Status409Conflict),
                AmendmentVoteOutcome.AlreadyVoted => Problem(detail: "You have already voted on this amendment.", statusCode: StatusCodes.Status409Conflict),
                AmendmentVoteOutcome.InArrears => Problem(detail: "Pay your overdue membership dues first, then vote.", statusCode: StatusCodes.Status403Forbidden),
                _ => Problem(detail: "Only active Founding, Executive and General members can vote on an amendment.", statusCode: StatusCodes.Status403Forbidden)
            };
        }
    }
}

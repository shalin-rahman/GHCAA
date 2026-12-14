using GHCAA.API.Extensions;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GHCAA.API.Controllers
{
    // 100.3. Reached from the link in an email footer, so neither route needs a sign-in.
    [ApiController]
    [Route("api/unsubscribe")]
    public sealed class UnsubscribeController : ControllerBase
    {
        private readonly IMailPreferenceService _preferences;

        public UnsubscribeController(IMailPreferenceService preferences)
        {
            _preferences = preferences;
        }

        // A missing or empty token gets the same coded 400 as a changed one, not a validation error.
        [HttpGet, AllowAnonymous]
        [EnableRateLimiting(Constants.RateLimitPolicies.Unsubscribe)]
        public async Task<IActionResult> Unsubscribe([FromQuery] string? token, CancellationToken cancellationToken)
        {
            var result = await _preferences.SetSubscribedAsync(token ?? string.Empty, false, cancellationToken);
            return result == null ? InvalidToken() : Ok(result);
        }

        [HttpPost("undo"), AllowAnonymous]
        [EnableRateLimiting(Constants.RateLimitPolicies.Unsubscribe)]
        public async Task<IActionResult> Undo([FromBody] UnsubscribeUndoRequest? request, CancellationToken cancellationToken)
        {
            var result = await _preferences.SetSubscribedAsync(request?.Token ?? string.Empty, true, cancellationToken);
            return result == null ? InvalidToken() : Ok(result);
        }

        private ObjectResult InvalidToken() =>
            this.ProblemWithCode(Constants.ErrorCodes.UnsubscribeTokenInvalid, "This link is not valid.", StatusCodes.Status400BadRequest);
    }

    public sealed class UnsubscribeUndoRequest
    {
        public string? Token { get; set; }
    }
}

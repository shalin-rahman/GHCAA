using FluentAssertions;
using GHCAA.API.Controllers;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GHCAA.Tests.Controllers;

// Uses the real MailPreferenceService so the token round trip and the saved flag are both checked.
[TestFixture]
[Category("FR-12")]
public class UnsubscribeControllerTests : TestBase
{
    private MailPreferenceService _preferences = null!;
    private UnsubscribeController _controller = null!;

    [SetUp]
    public void Setup()
    {
        _preferences = new MailPreferenceService(_context, new EphemeralDataProtectionProvider());
        _controller = new UnsubscribeController(_preferences);
    }

    private async Task<bool> FlagAsync(int memberId)
    {
        DetachAll();
        var member = await _context.Members.FindAsync(memberId);
        return member!.NotifyEventCreation;
    }

    private static string? CodeOf(IActionResult result) =>
        ((result as ObjectResult)?.Value as ProblemDetails)?.Extensions["code"]?.ToString();

    [Test]
    public async Task Unsubscribe_ValidToken_TurnsKindOff()
    {
        var member = await CreateAndSaveTestMemberAsync();
        var token = _preferences.CreateUnsubscribeToken(member.Id, Constants.MailKinds.EventCreation);

        var result = await _controller.Unsubscribe(token, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().Be(new UnsubscribeResult(Constants.MailKinds.EventCreation, false));
        (await FlagAsync(member.Id)).Should().BeFalse();
    }

    [Test]
    public async Task Unsubscribe_ChangedToken_Returns400()
    {
        var member = await CreateAndSaveTestMemberAsync();
        var token = _preferences.CreateUnsubscribeToken(member.Id, Constants.MailKinds.EventCreation);
        var changed = token[..^2] + (token[^2] == 'A' ? "BB" : "AA");

        var result = await _controller.Unsubscribe(changed, CancellationToken.None);

        (result as ObjectResult)!.StatusCode.Should().Be(400);
        CodeOf(result).Should().Be(Constants.ErrorCodes.UnsubscribeTokenInvalid);
        (await FlagAsync(member.Id)).Should().BeTrue();
    }

    [Test]
    public async Task Unsubscribe_UnknownToken_ReturnsSame400()
    {
        var result = await _controller.Unsubscribe("never-issued", CancellationToken.None);

        (result as ObjectResult)!.StatusCode.Should().Be(400);
        CodeOf(result).Should().Be(Constants.ErrorCodes.UnsubscribeTokenInvalid);
    }

    [Test]
    public async Task Unsubscribe_ReusedToken_StaysOff()
    {
        var member = await CreateAndSaveTestMemberAsync();
        var token = _preferences.CreateUnsubscribeToken(member.Id, Constants.MailKinds.EventCreation);

        await _controller.Unsubscribe(token, CancellationToken.None);
        var second = await _controller.Unsubscribe(token, CancellationToken.None);

        second.Should().BeOfType<OkObjectResult>();
        (await FlagAsync(member.Id)).Should().BeFalse();
    }

    [Test]
    public async Task Undo_TurnsKindBackOn()
    {
        var member = await CreateAndSaveTestMemberAsync();
        var token = _preferences.CreateUnsubscribeToken(member.Id, Constants.MailKinds.EventCreation);
        await _controller.Unsubscribe(token, CancellationToken.None);

        var result = await _controller.Undo(new UnsubscribeUndoRequest { Token = token }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().Be(new UnsubscribeResult(Constants.MailKinds.EventCreation, true));
        (await FlagAsync(member.Id)).Should().BeTrue();
    }

    [Test]
    public async Task Undo_ChangedToken_Returns400()
    {
        var result = await _controller.Undo(new UnsubscribeUndoRequest { Token = "never-issued" }, CancellationToken.None);

        CodeOf(result).Should().Be(Constants.ErrorCodes.UnsubscribeTokenInvalid);
    }

    [Test]
    public async Task MissingToken_ReturnsCoded400()
    {
        var get = await _controller.Unsubscribe(null, CancellationToken.None);
        var undoNoBody = await _controller.Undo(null, CancellationToken.None);
        var undoNoToken = await _controller.Undo(new UnsubscribeUndoRequest(), CancellationToken.None);

        foreach (var result in new[] { get, undoNoBody, undoNoToken })
        {
            (result as ObjectResult)!.StatusCode.Should().Be(400);
            CodeOf(result).Should().Be(Constants.ErrorCodes.UnsubscribeTokenInvalid);
        }
    }

    [TestCase(nameof(UnsubscribeController.Unsubscribe))]
    [TestCase(nameof(UnsubscribeController.Undo))]
    public void Unsubscribe_HasRateLimitPolicy(string action)
    {
        var method = typeof(UnsubscribeController).GetMethod(action)!;

        method.GetCustomAttributes(typeof(EnableRateLimitingAttribute), false)
            .Cast<EnableRateLimitingAttribute>().Single().PolicyName
            .Should().Be(Constants.RateLimitPolicies.Unsubscribe);
        method.GetCustomAttributes(typeof(AllowAnonymousAttribute), false).Should().ContainSingle();
    }
}

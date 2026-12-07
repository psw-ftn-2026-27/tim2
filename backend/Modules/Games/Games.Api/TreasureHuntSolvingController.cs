using Games.Application.Questions;
using Games.Application.TreasureHuntSolving;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/treasure-hunts")]
[Authorize(Roles = "explorer")]
public sealed class TreasureHuntSolvingController : ControllerBase
{
    private readonly TreasureHuntSolvingService _solvingService;
    private readonly TreasureHuntSolvingQueries _solvingQueries;

    public TreasureHuntSolvingController(TreasureHuntSolvingService solvingService, TreasureHuntSolvingQueries solvingQueries)
    {
        _solvingService = solvingService;
        _solvingQueries = solvingQueries;
    }

    [HttpPost("{id:guid}/start")]
    public async Task<ActionResult> Start(Guid id)
    {
        await _solvingService.StartAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/answers")]
    public async Task<ActionResult> Answer(Guid id, AnswerQuizDto dto)
    {
        await _solvingService.AnswerAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/quiz-retry")]
    public async Task<ActionResult> RetryQuiz(Guid id)
    {
        await _solvingService.RetryQuizAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/location-challenge-activation")]
    public async Task<ActionResult> ActivateLocationChallenge(Guid id)
    {
        await _solvingService.ActivateLocationChallengeAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/checks")]
    public async Task<ActionResult> Check(Guid id)
    {
        await _solvingService.CheckAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/abandon")]
    public async Task<ActionResult> Abandon(Guid id)
    {
        await _solvingService.AbandonAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpGet("{id:guid}/progress")]
    public async Task<ActionResult<TreasureHuntProgressDto>> GetProgress(Guid id)
    {
        return await _solvingQueries.GetProgressAsync(id, User.GetUserId());
    }
}

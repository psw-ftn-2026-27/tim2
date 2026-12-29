using Games.Application.TraitorTaskSolving;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

// A player's two tasks are on two different quizzes, so the quiz ID names the task.
[ApiController]
[Route("api/games/traitor-games")]
[Authorize(Roles = "explorer")]
public sealed class TraitorTaskSolvingController : ControllerBase
{
    private readonly TraitorTaskSolvingService _solvingService;
    private readonly TraitorTaskSolvingQueries _solvingQueries;

    public TraitorTaskSolvingController(TraitorTaskSolvingService solvingService, TraitorTaskSolvingQueries solvingQueries)
    {
        _solvingService = solvingService;
        _solvingQueries = solvingQueries;
    }

    [HttpGet("{id:guid}/tasks/{quizId:guid}/question")]
    public async Task<ActionResult<TraitorTaskQuestionDto>> OpenTask(Guid id, Guid quizId)
    {
        return await _solvingQueries.OpenTaskAsync(id, quizId, User.GetUserId());
    }

    [HttpPost("{id:guid}/tasks/{quizId:guid}/answers")]
    public async Task<ActionResult> AnswerTask(Guid id, Guid quizId, AnswerTraitorTaskDto dto)
    {
        await _solvingService.AnswerTaskAsync(id, quizId, User.GetUserId(), dto);
        return NoContent();
    }
}

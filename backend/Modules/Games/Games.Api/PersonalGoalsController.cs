using Games.Application.PersonalGoals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/personal-goals")]
[Authorize(Roles = "explorer")]
public sealed class PersonalGoalsController : ControllerBase
{
    private readonly PersonalGoalsService _goalsService;
    private readonly PersonalGoalsQueries _goalsQueries;

    public PersonalGoalsController(PersonalGoalsService goalsService, PersonalGoalsQueries goalsQueries)
    {
        _goalsService = goalsService;
        _goalsQueries = goalsQueries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreatePersonalGoalDto dto)
    {
        return await _goalsService.CreateAsync(User.GetUserId(), dto);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, UpdatePersonalGoalDto dto)
    {
        await _goalsService.UpdateAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _goalsService.DeleteAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpGet("active")]
    public async Task<ActionResult<ActivePersonalGoalsDto>> GetActive()
    {
        return await _goalsQueries.GetActiveAsync(User.GetUserId());
    }

    [HttpGet("history")]
    public async Task<ActionResult<PersonalGoalHistoryDto>> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _goalsQueries.GetHistoryAsync(User.GetUserId(), page, pageSize);
    }
}

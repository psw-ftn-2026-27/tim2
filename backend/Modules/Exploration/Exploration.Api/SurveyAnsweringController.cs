using Exploration.Application.SurveyAnswering;
using Exploration.Application.SurveyAnswers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/surveys")]
[Authorize(Roles = "explorer")]
public sealed class SurveyAnsweringController : ControllerBase
{
    private readonly SurveyAnsweringService _answeringService;
    private readonly SurveyAnsweringQueries _answeringQueries;

    public SurveyAnsweringController(
        SurveyAnsweringService answeringService,
        SurveyAnsweringQueries answeringQueries)
    {
        _answeringService = answeringService;
        _answeringQueries = answeringQueries;
    }

    [HttpGet("published")]
    public async Task<ActionResult<PageResult<PublishedSurveyDto>>> GetPublished(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _answeringQueries.GetPublishedAsync(User.GetUserId(), page, pageSize);
    }

    [HttpGet("{id:guid}/answers/mine")]
    public async Task<ActionResult<SurveyAnswerDto?>> GetMine(Guid id)
    {
        return await _answeringQueries.GetMineAsync(User.GetUserId(), id);
    }

    [HttpPut("{id:guid}/answers/mine")]
    public async Task<ActionResult> Save(Guid id, SurveyAnswerDto dto)
    {
        await _answeringService.SaveAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}/answers/mine")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _answeringService.DeleteAsync(User.GetUserId(), id);
        return NoContent();
    }
}

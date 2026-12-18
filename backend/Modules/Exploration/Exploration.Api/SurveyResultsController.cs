using Exploration.Application.SurveyResults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/surveys")]
[Authorize(Roles = "explorer")]
public sealed class SurveyResultsController : ControllerBase
{
    private readonly SurveyResultsQueries _resultsQueries;

    public SurveyResultsController(SurveyResultsQueries resultsQueries)
    {
        _resultsQueries = resultsQueries;
    }

    [HttpGet("{id:guid}/results")]
    public async Task<ActionResult<SurveyResultsDto>> Get(Guid id)
    {
        return await _resultsQueries.GetAsync(User.GetUserId(), id);
    }
}

using Exploration.Application.SurveyManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/surveys")]
[Authorize(Roles = "explorer")]
public sealed class SurveyManagementController : ControllerBase
{
    private readonly SurveyManagementService _managementService;
    private readonly SurveyManagementQueries _managementQueries;

    public SurveyManagementController(
        SurveyManagementService managementService,
        SurveyManagementQueries managementQueries)
    {
        _managementService = managementService;
        _managementQueries = managementQueries;
    }

    [HttpPost]
    public async Task<ActionResult<SurveyDto>> Create(CreateSurveyDto dto)
    {
        return await _managementService.CreateAsync(User.GetUserId(), dto);
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult> Publish(Guid id)
    {
        await _managementService.PublishAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    public async Task<ActionResult> Close(Guid id)
    {
        await _managementService.CloseAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _managementService.DeleteAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<SurveyDto>>> GetMine()
    {
        return await _managementQueries.GetByAuthorAsync(User.GetUserId());
    }
}

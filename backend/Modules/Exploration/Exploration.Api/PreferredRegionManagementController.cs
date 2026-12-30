using Exploration.Application.PreferredRegionManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Exploration.Api;

[ApiController]
[Route("api/exploration/preferred-regions")]
[Authorize(Roles = "explorer")]
public sealed class PreferredRegionManagementController : ControllerBase
{
    private readonly PreferredRegionManagementService _managementService;
    private readonly PreferredRegionManagementQueries _managementQueries;

    public PreferredRegionManagementController(
        PreferredRegionManagementService managementService,
        PreferredRegionManagementQueries managementQueries)
    {
        _managementService = managementService;
        _managementQueries = managementQueries;
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<PreferredRegionDto>>> GetMine()
    {
        return await _managementQueries.GetMineAsync(User.GetUserId());
    }

    [HttpGet("{id:guid}/tours")]
    public async Task<ActionResult<PageResult<TourInRegionDto>>> GetTours(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _managementQueries.GetToursInRegionAsync(User.GetUserId(), id, page, pageSize);
    }

    [HttpPost]
    public async Task<ActionResult> Add(PreferredRegionDataDto dto)
    {
        await _managementService.AddRegionAsync(User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Change(Guid id, PreferredRegionDataDto dto)
    {
        await _managementService.ChangeRegionAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _managementService.DeleteRegionAsync(User.GetUserId(), id);
        return NoContent();
    }
}

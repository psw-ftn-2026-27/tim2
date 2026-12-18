using Games.Application.TreasureHuntManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/treasure-hunts")]
[Authorize(Roles = "administrator")]
public sealed class TreasureHuntManagementController : ControllerBase
{
    private readonly TreasureHuntManagementService _managementService;
    private readonly TreasureHuntManagementQueries _managementQueries;

    public TreasureHuntManagementController(
        TreasureHuntManagementService managementService,
        TreasureHuntManagementQueries managementQueries)
    {
        _managementService = managementService;
        _managementQueries = managementQueries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateTreasureHuntDto dto)
    {
        return await _managementService.CreateAsync(dto);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, UpdateTreasureHuntDto dto)
    {
        await _managementService.UpdateAsync(id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _managementService.DeleteAsync(id);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<TreasureHuntSummaryDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _managementQueries.GetAllAsync(page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TreasureHuntDto>> GetById(Guid id)
    {
        return await _managementQueries.GetByIdAsync(id);
    }
}

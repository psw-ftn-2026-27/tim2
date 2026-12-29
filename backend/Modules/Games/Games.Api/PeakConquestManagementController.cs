using Games.Application.PeakConquestManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/peak-conquests")]
[Authorize(Roles = "administrator")]
public sealed class PeakConquestManagementController : ControllerBase
{
    private readonly PeakConquestManagementService _managementService;
    private readonly PeakConquestManagementQueries _managementQueries;

    public PeakConquestManagementController(
        PeakConquestManagementService managementService,
        PeakConquestManagementQueries managementQueries)
    {
        _managementService = managementService;
        _managementQueries = managementQueries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreatePeakConquestDto dto)
    {
        return await _managementService.CreateAsync(dto);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, UpdatePeakConquestDto dto)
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
    public async Task<ActionResult<PageResult<PeakConquestSummaryDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _managementQueries.GetAllAsync(page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PeakConquestDto>> GetById(Guid id)
    {
        return await _managementQueries.GetByIdAsync(id);
    }
}

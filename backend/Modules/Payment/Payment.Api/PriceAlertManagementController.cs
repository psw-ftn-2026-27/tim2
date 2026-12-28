using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.PriceAlertManagement;
using Shared.Api;
using Shared.Domain;

namespace Payment.Api;

[ApiController]
[Route("api/payment/price-alerts")]
[Authorize(Roles = "explorer")]
public sealed class PriceAlertManagementController : ControllerBase
{
    private readonly PriceAlertManagementService _alertService;
    private readonly PriceAlertManagementQueries _alertQueries;

    public PriceAlertManagementController(PriceAlertManagementService alertService, PriceAlertManagementQueries alertQueries)
    {
        _alertService = alertService;
        _alertQueries = alertQueries;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create([FromBody] CreatePriceAlertDto dto)
    {
        return await _alertService.CreateAlertAsync(User.GetUserId(), dto);
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<PriceAlertDto>>> GetMyAlerts([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _alertQueries.GetMyAlertsAsync(User.GetUserId(), page, pageSize);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdatePriceAlertDto dto)
    {
        await _alertService.UpdateAlertAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _alertService.DeleteAlertAsync(User.GetUserId(), id);
        return NoContent();
    }
}

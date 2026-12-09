using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.NotificationSettings;
using Shared.Api;

namespace Notifications.Api;

[ApiController]
[Route("api/notifications/settings")]
[Authorize]
public sealed class NotificationSettingsController : ControllerBase
{
    private readonly NotificationSettingsService _settingsService;
    private readonly NotificationSettingsQueries _settingsQueries;

    public NotificationSettingsController(NotificationSettingsService settingsService, NotificationSettingsQueries settingsQueries)
    {
        _settingsService = settingsService;
        _settingsQueries = settingsQueries;
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<NotificationTypeSettingDto>>> GetMine()
    {
        return await _settingsQueries.GetMineAsync(User.GetUserId());
    }

    [HttpPost("mine/{type}/turn-off")]
    public async Task<ActionResult> TurnOff([FromRoute] NotificationTypeDto dto)
    {
        await _settingsService.TurnOffAsync(dto.Type, User.GetUserId());
        return NoContent();
    }

    [HttpPost("mine/{type}/turn-on")]
    public async Task<ActionResult> TurnOn([FromRoute] NotificationTypeDto dto)
    {
        await _settingsService.TurnOnAsync(dto.Type, User.GetUserId());
        return NoContent();
    }
}

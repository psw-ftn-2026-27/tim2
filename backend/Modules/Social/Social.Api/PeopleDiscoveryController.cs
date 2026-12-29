using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;
using Social.Application.PeopleDiscovery;

namespace Social.Api;

[ApiController]
[Route("api/social/people")]
[Authorize]
public sealed class PeopleDiscoveryController : ControllerBase
{
    private readonly PeopleDiscoveryQueries _discoveryQueries;

    public PeopleDiscoveryController(PeopleDiscoveryQueries discoveryQueries)
    {
        _discoveryQueries = discoveryQueries;
    }

    [HttpGet("search")]
    public async Task<ActionResult<PageResult<FoundUserDto>>> Search(
        [FromQuery] string? name,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await _discoveryQueries.SearchAsync(User.GetUserId(), name, page, pageSize);
    }

    [HttpGet("suggestions")]
    public async Task<ActionResult<List<FoundUserDto>>> GetSuggestions()
    {
        return await _discoveryQueries.GetSuggestionsAsync(User.GetUserId());
    }
}

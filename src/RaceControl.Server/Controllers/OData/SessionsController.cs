using AutoMapper;
using AutoMapper.AspNet.OData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.EntityFrameworkCore;
using RaceControl.Data.Dtos;
using RaceControl.Database;

namespace RaceControl.Server.Controllers.OData;

public class SessionsController(
    ILogger<EventsController> logger,
    RaceControlContext raceControlContext,
    IMapper mapper) : ODataController
{
    /// <summary>
    /// Query settings to be applied on requests for this controller
    /// </summary>
    private static readonly QuerySettings QuerySettings = new()
    {
        ODataSettings = new ODataSettings
        {
            PageSize = 100,
            TimeZone = TimeZoneInfo.Utc,

        }
    };

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SessionDto>>> Get(ODataQueryOptions<SessionDto> options)
    {
        logger.LogInformation("[OData] Requesting registered sessions");

        var query = await raceControlContext.Sessions
            .OrderBy(s => s.StartTime)
            .GetQueryAsync(mapper, options, QuerySettings);

        return Ok(query);
    }

    [HttpGet]
    public async Task<ActionResult<SessionDto>> Get(ODataQueryOptions<SessionDto> options, [FromRoute] int key)
    {
        logger.LogInformation("[OData] Requesting registered session with id {key}", key);

        var query = await raceControlContext.Sessions
            .Where(c => c.Id == key)
            .OrderBy(c => c.StartTime)
            .GetQueryAsync(mapper, options, QuerySettings);

        var session = await query.SingleOrDefaultAsync();
        return session is null ? NotFound() : Ok(session);
    }
}
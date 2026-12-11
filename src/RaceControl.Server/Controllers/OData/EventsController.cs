using AutoMapper;
using AutoMapper.AspNet.OData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using RaceControl.Data.Dtos;
using RaceControl.Database;

namespace RaceControl.Server.Controllers.OData;

public class EventsController(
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
            TimeZone = TimeZoneInfo.Utc
        }
    };

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventDto>>> Get(ODataQueryOptions<EventDto> options)
    {
        logger.LogInformation("[OData] Requesting registered events");

        var query = await raceControlContext.Events
            .OrderBy(c => c.StartTime)
            .GetQueryAsync(mapper, options, QuerySettings);

        return Ok(query);
    }

    [HttpGet]
    public async Task<ActionResult<EventDto>> Get(ODataQueryOptions<EventDto> options, [FromRoute] int key)
    {
        logger.LogInformation("[OData] Requesting registered event with id {key}", key);

        var query = await raceControlContext.Events
            .Where(c => c.Id == key)
            .GetQueryAsync(mapper, options, QuerySettings);

        var @event = query.SingleOrDefault();
        return @event is null ? NotFound() : Ok(@event);
    }
}
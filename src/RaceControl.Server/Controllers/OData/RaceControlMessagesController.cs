using AutoMapper;
using AutoMapper.AspNet.OData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using RaceControl.Data.Dtos;
using RaceControl.Database;

namespace RaceControl.Server.Controllers.OData;

public class RaceControlMessagesController(
    ILogger<RaceControlMessagesController> logger,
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
    public async Task<ActionResult<IEnumerable<RaceControlMessageDto>>> Get(ODataQueryOptions<RaceControlMessageDto> options)
    {
        logger.LogInformation("[OData] Requesting registered race control messages");

        var query = await raceControlContext.RacesControlMessages
            .OrderBy(c => c.Date)
            .GetQueryAsync(mapper, options, QuerySettings);

        return Ok(query);
    }

    [HttpGet]
    public async Task<ActionResult<RaceControlMessageDto>> Get(ODataQueryOptions<RaceControlMessageDto> options, [FromRoute] int key)
    {
        logger.LogInformation("[OData] Requesting registered race control message with id {key}", key);

        var query = await raceControlContext.RacesControlMessages
            .Where(c => c.Id == key)
            .GetQueryAsync(mapper, options, QuerySettings);

        var raceControlMessage = query.SingleOrDefault();
        return raceControlMessage is null ? NotFound() : Ok(raceControlMessage);
    }
}
using AutoMapper;
using AutoMapper.AspNet.OData;
using AutoMapper.QueryableExtensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.EntityFrameworkCore;
using RaceControl.Data.Dtos;
using RaceControl.Database;

namespace RaceControl.Server.Controllers.OData;

public class RaceControlMessagesController(
    ILogger<RaceControlMessagesController> logger,
    RaceControlContext raceControlContext,
    IMapper mapper) : ODataController
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RaceControlMessageDto>>> Get(ODataQueryOptions<RaceControlMessageDto> options)
    {
        logger.LogInformation("[OData] Requesting registered race control messages");

        var query = await raceControlContext.RacesControlMessages
            .GetQueryAsync(mapper, options);

        return Ok(query);
    }

    [HttpGet]
    public async Task<ActionResult<RaceControlMessageDto>> Get(ODataQueryOptions<RaceControlMessageDto> options, [FromRoute] int key)
    {
        logger.LogInformation("[OData] Requesting registered race control message with id {key}", key);

        var query = await raceControlContext.RacesControlMessages
            .Where(c => c.Id == key)
            .GetQueryAsync(mapper, options);

        return Ok(query);
    }
}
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

public class SessionsController(
    ILogger<EventsController> logger,
    RaceControlContext raceControlContext,
    IMapper mapper) : ODataController
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SessionDto>>> Get(ODataQueryOptions<SessionDto> options)
    {
        logger.LogInformation("[OData] Requesting registered sessions");

        var query = await raceControlContext.Sessions
            .GetQueryAsync(mapper, options);

        return Ok(query);
    }

    [HttpGet]
    public async Task<ActionResult<SessionDto>> Get(ODataQueryOptions<SessionDto> options, [FromRoute] int key)
    {
        logger.LogInformation("[OData] Requesting registered session with id {key}", key);

        var query = await raceControlContext.Sessions
            .Where(c => c.Id == key)
            .GetQueryAsync(mapper, options);

        return Ok(query);
    }
}
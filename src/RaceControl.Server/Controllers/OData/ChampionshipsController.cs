using System.Text.RegularExpressions;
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

public partial class ChampionshipsController(
    ILogger<ChampionshipsController> logger,
    RaceControlContext raceControlContext,
    IMapper mapper) : ODataController
{
    [GeneratedRegex(@"[^\w\.@-]", RegexOptions.IgnoreCase, "en-US")]
    private static partial Regex SanitizeInputRegex();

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ChampionshipDto>>> Get(ODataQueryOptions<ChampionshipDto> options)
    {
        logger.LogInformation("[OData] Requesting registered championships");

        var query = await raceControlContext.Championships
            .GetQueryAsync(mapper, options);

        return Ok(query);
    }

    [HttpGet]
    public async Task<ActionResult<ChampionshipDto>> Get(ODataQueryOptions<ChampionshipDto> options, [FromRoute] string key)
    {
        key = SanitizeInputRegex().Replace(key, string.Empty);
        logger.LogInformation("[OData] Requesting registered championship with id {key}", key);

        var query = await raceControlContext.Championships
            .Where(c => c.Id == key)
            .GetQueryAsync(mapper, options);

        return Ok(query);
    }
}
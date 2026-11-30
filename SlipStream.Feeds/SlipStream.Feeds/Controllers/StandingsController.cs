using MediatR;
using Microsoft.AspNetCore.Mvc;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.GetConstructorsStandings;
using SlipStream.Feeds.Core.GetDriverStandings;

namespace SlipStream.Feeds.Controllers;

[ApiController]
[Route("v1/seasons/")]
public class StandingsController : ControllerBase
{
    private readonly IMediator _mediator;

    public StandingsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{season}/standings/drivers")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<DriverTableResponse>>> GetDriverStandings(int season)
    {
        var response = await _mediator.Send(new GetDriverStandingsQuery()
        {
            Season = season
        });
        return Ok(response);
    }
    
    [HttpGet("{season}/standings/constructor")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<DriverTableResponse>>> GetConstructorStandings(int season)
    {
        var response = await _mediator.Send(new GetConstructorStandingsQuery()
        {
            Season = season
        });
        return Ok(response);
    }
}
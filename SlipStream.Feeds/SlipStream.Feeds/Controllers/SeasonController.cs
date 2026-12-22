using MediatR;
using Microsoft.AspNetCore.Mvc;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.GetLastEvent;
using SlipStream.Feeds.Core.GetNextEvent;
using SlipStream.Feeds.Core.GetSeasonEvent;
using SlipStream.Feeds.Core.GetSeasonEvents;

namespace SlipStream.Feeds.Controllers;

[ApiController]
[Route("v1/")]
public class SeasonController : ControllerBase
{
    private readonly IMediator _mediator;

    public SeasonController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("seasons/{year}/events")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EventDto>>> GetEvents(int year, CancellationToken cancellationToken)
    {
        var response = await _mediator.Send(new GetSeasonEventsQuery { Year = year }, cancellationToken);
        return Ok(response);
    }

    [HttpGet("seasons/{year}/events/{round}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> GetEventByRound(int year, int round, CancellationToken cancellationToken)
    {
        var response = await _mediator.Send(new GetSeasonEventQuery { Year = year, Round = round }, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpGet("events/next")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> GetNextEvent(CancellationToken cancellationToken)
    {
        var response = await _mediator.Send(new GetNextEventQuery(), cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpGet("events/last")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> GetLastEvent(CancellationToken cancellationToken)
    {
        var response = await _mediator.Send(new GetLastEventQuery(), cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
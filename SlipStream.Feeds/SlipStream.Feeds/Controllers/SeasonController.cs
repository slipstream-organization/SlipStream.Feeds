using Microsoft.AspNetCore.Mvc;

namespace SlipStream.Feeds.Controllers;

[ApiController]
[Route("v1/")]
public class SeasonController: ControllerBase
{
    [HttpGet("seasons/{year}/events")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<>> GetEvents(int year)
    {
        
    }
    
    [HttpGet("seasons/{year}/events/{round}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<>> GetEventsByRound(int year, int round)
    {
        
    }
    
    [HttpGet("events/next")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<>> GetNextEvent()
    {
        
    }
    
    [HttpGet("events/last")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<>> GetLastEvent()
    {
        
    }
}
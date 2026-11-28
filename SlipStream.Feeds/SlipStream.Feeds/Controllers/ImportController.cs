using MediatR;
using Microsoft.AspNetCore.Mvc;
using SlipStream.Feeds.Core.ImportStandings;

namespace SlipStream.Feeds.Controllers;

[ApiController]
[Route("v1/importData")]
public class ImportController : ControllerBase
{
    private readonly IMediator _mediator;

    public ImportController(IMediator mediator)
    {
        _mediator = mediator;
    }
    
    [HttpGet("{season}")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> ImportData(int season)
    {
        var command = new ImportStandingsCommand()
        {
            Season = season
        };

        await _mediator.Send(command);
        return Created();
    }
}
using MediatR;
using Microsoft.Extensions.Logging;
using SlipStream.Feeds.Core.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;

namespace SlipStream.Feeds.Core.GetSeasonEvent;

public class GetSeasonEventQuery : IRequest<EventDto?>
{
    public int Year { get; set; }
    public int Round { get; set; }
}

public class GetSeasonEventQueryHandler : IRequestHandler<GetSeasonEventQuery, EventDto?>
{
    private readonly IRaceRepository _raceRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GetSeasonEventQueryHandler> _logger;

    public GetSeasonEventQueryHandler(
        IRaceRepository raceRepository,
        TimeProvider timeProvider,
        ILogger<GetSeasonEventQueryHandler> logger)
    {
        _raceRepository = raceRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<EventDto?> Handle(GetSeasonEventQuery request, CancellationToken cancellationToken)
    {
        if (request.Round <= 0)
        {
            return null;
        }

        var race = await _raceRepository.GetSeasonEvent(request.Year, request.Round, cancellationToken);
        if (race is null)
        {
            return null;
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        return EventMapper.ToDto(race, nowUtc, _logger);
    }
}

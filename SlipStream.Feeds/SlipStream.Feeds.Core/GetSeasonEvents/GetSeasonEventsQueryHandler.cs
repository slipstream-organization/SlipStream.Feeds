using MediatR;
using Microsoft.Extensions.Logging;
using SlipStream.Feeds.Core.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;

namespace SlipStream.Feeds.Core.GetSeasonEvents;

public class GetSeasonEventsQuery : IRequest<List<EventDto>>
{
    public int Year { get; set; }
}

public class GetSeasonEventsQueryHandler : IRequestHandler<GetSeasonEventsQuery, List<EventDto>>
{
    private readonly IRaceRepository _raceRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GetSeasonEventsQueryHandler> _logger;

    public GetSeasonEventsQueryHandler(
        IRaceRepository raceRepository,
        TimeProvider timeProvider,
        ILogger<GetSeasonEventsQueryHandler> logger)
    {
        _raceRepository = raceRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<List<EventDto>> Handle(GetSeasonEventsQuery request, CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var races = await _raceRepository.GetSeasonEvents(request.Year, cancellationToken);

        return races.Select(r => EventMapper.ToDto(r, nowUtc, _logger)).ToList();
    }
}

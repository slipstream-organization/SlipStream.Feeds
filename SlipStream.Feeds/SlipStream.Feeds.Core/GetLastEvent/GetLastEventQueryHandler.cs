using MediatR;
using Microsoft.Extensions.Logging;
using SlipStream.Feeds.Core.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;

namespace SlipStream.Feeds.Core.GetLastEvent;

public class GetLastEventQuery : IRequest<EventDto?>
{
}

public class GetLastEventQueryHandler : IRequestHandler<GetLastEventQuery, EventDto?>
{
    private const int Candidates = 3;

    private readonly IRaceRepository _raceRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GetLastEventQueryHandler> _logger;

    public GetLastEventQueryHandler(
        IRaceRepository raceRepository,
        TimeProvider timeProvider,
        ILogger<GetLastEventQueryHandler> logger)
    {
        _raceRepository = raceRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<EventDto?> Handle(GetLastEventQuery request, CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var toDate = DateOnly.FromDateTime(nowUtc);
        var candidates = await _raceRepository.GetEventsStartingUntil(toDate, Candidates, cancellationToken);

        var last = candidates.FirstOrDefault(r =>
            EventStatusCalculator.GetRaceStatus(r, nowUtc) == EventStatusCalculator.Completed);

        return last is null ? null : EventMapper.ToDto(last, nowUtc, _logger);
    }
}

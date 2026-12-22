using MediatR;
using Microsoft.Extensions.Logging;
using SlipStream.Feeds.Core.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;

namespace SlipStream.Feeds.Core.GetNextEvent;

public class GetNextEventQuery : IRequest<EventDto?>
{
}

public class GetNextEventQueryHandler : IRequestHandler<GetNextEventQuery, EventDto?>
{
    private const int Candidates = 3;

    private readonly IRaceRepository _raceRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GetNextEventQueryHandler> _logger;

    public GetNextEventQueryHandler(
        IRaceRepository raceRepository,
        TimeProvider timeProvider,
        ILogger<GetNextEventQueryHandler> logger)
    {
        _raceRepository = raceRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<EventDto?> Handle(GetNextEventQuery request, CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var fromDate = DateOnly.FromDateTime(nowUtc).AddDays(-1);
        var candidates = await _raceRepository.GetEventsEndingFrom(fromDate, Candidates, cancellationToken);

        var next = candidates.FirstOrDefault(r =>
            EventStatusCalculator.GetRaceStatus(r, nowUtc) != EventStatusCalculator.Completed);

        return next is null ? null : EventMapper.ToDto(next, nowUtc, _logger);
    }
}

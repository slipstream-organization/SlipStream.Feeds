using MediatR;
using SlipStream.Common;
using SlipStream.Feeds.Core.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;

namespace SlipStream.Feeds.Core.GetCurrentSeason;

public class GetCurrentSeasonQuery : IRequest<CurrentSeasonResponse>
{
}

public class GetCurrentSeasonQueryHandler : IRequestHandler<GetCurrentSeasonQuery, CurrentSeasonResponse>
{
    private const string TieBreak = "wins";

    private readonly ISeasonRepository _seasonRepository;
    private readonly IRaceRepository _raceRepository;
    private readonly TimeProvider _timeProvider;

    public GetCurrentSeasonQueryHandler(
        ISeasonRepository seasonRepository,
        IRaceRepository raceRepository,
        TimeProvider timeProvider)
    {
        _seasonRepository = seasonRepository;
        _raceRepository = raceRepository;
        _timeProvider = timeProvider;
    }

    public async Task<CurrentSeasonResponse> Handle(GetCurrentSeasonQuery request, CancellationToken cancellationToken)
    {
        var season = await _seasonRepository.GetLatest(cancellationToken);
        if (season is null)
        {
            throw new NotFoundException("Season is not imported yet");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var events = await _raceRepository.GetSeasonEvents(season.Year, cancellationToken);

        var roundsCompleted = 0;
        foreach (var race in events)
        {
            if (!race.IsTesting && EventStatusCalculator.GetRaceStatus(race, nowUtc) == EventStatusCalculator.Completed)
            {
                roundsCompleted++;
            }
        }

        return new CurrentSeasonResponse
        {
            Year = season.Year,
            Rounds = season.Rounds,
            RoundsCompleted = roundsCompleted,
            PointsSystem = new PointsSystemDto
            {
                Race = season.RacePoints,
                Sprint = season.SprintPoints
            },
            TieBreak = TieBreak
        };
    }
}

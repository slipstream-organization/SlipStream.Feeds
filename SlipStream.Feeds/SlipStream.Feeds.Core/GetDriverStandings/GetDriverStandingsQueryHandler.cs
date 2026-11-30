using MediatR;
using SlipStream.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.GetDriverStandings;

public class GetDriverStandingsQuery : IRequest<DriverTableResponse>
{
    public int Season { get; set; }
}

public class GetDriverStandingsQueryHandler : IRequestHandler<GetDriverStandingsQuery, DriverTableResponse>
{
    private readonly IDriverRepository _driverRepository;
    private readonly IStandingRepository _standingRepository;
    private readonly ITeamRepository _teamRepository;

    public GetDriverStandingsQueryHandler(IDriverRepository driverRepository, IStandingRepository standingRepository, ITeamRepository teamRepository)
    {
        _driverRepository = driverRepository;
        _standingRepository = standingRepository;
        _teamRepository = teamRepository;
    }
    public async Task<DriverTableResponse> Handle(GetDriverStandingsQuery request, CancellationToken cancellationToken)
    {
        List<Driver> drivers = await _driverRepository.GetAllAsync(cancellationToken);
        List<DriverStanding> standings = await _standingRepository.GetDriveStandingAsync(request.Season, cancellationToken);
        List<Team> teams = await _teamRepository.GetTeamsAsync(cancellationToken);
        
        if (standings.Count == 0)
        {
            throw new NotFoundException($"Cant find data for season {request.Season}");
        }
        
        var asOfRound = standings.Max(s => s.Round);

        var table = new List<DriverTableDto>();

        foreach (var standing in standings.Where(s => s.Round == asOfRound).OrderBy(s => s.Position))
        {
            var driver = drivers.First(d => d.Id == standing.DriverId);
            var team = teams.FirstOrDefault(t => t.Id == driver.TeamId);

            table.Add(new DriverTableDto()
            {
                Color = "red",
                HeadshotUrl = "photo",
                Id = driver.Code,
                Name = $"{driver.Name} {driver.Surname}",
                Podiums = standing.Podiums,
                Points = standing.Points,
                Position = standing.Position,
                TeamId = driver.TeamId,
                TeamName = team?.Name,
                Wins = standing.Wins
            });
        }

        return new DriverTableResponse
        {
            Season = request.Season,
            AsOfRound = asOfRound,
            Table = table,
            History = BuildHistory(standings, drivers)
        };
    }

    private HistoryDto BuildHistory(List<DriverStanding> standings, List<Driver> drivers)
    {
        var roundNumbers = standings
            .Select(s => s.Round)
            .Distinct()
            .OrderBy(r => r)
            .ToList();

        var rounds = new List<RoundDto>();

        foreach (var round in roundNumbers)
        {
            rounds.Add(new RoundDto() { Round = round, Label = $"R{round}" });
        }

        var series = new Dictionary<string, GraphDto>();

        foreach (var driver in drivers)
        {
            var driverStandings = standings.Where(s => s.DriverId == driver.Id).ToList();

            if (driverStandings.Count == 0)
            {
                continue;
            }

            var points = new List<double?>();
            var positions = new List<int?>();

            foreach (var round in roundNumbers)
            {
                var row = driverStandings.FirstOrDefault(s => s.Round == round);

                points.Add(row?.Points);
                positions.Add(row?.Position);
            }

            series[driver.Code] = new GraphDto()
            {
                Points = points,
                Positions = positions
            };
        }

        return new HistoryDto()
        {
            Rounds = rounds,
            Series = series
        };
    }
}
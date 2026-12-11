using MediatR;
using SlipStream.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.DTOs.Team;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.GetConstructorsStandings;

public class GetConstructorStandingsQuery : IRequest<TeamTableResponse>
{
    public int Season { get; set; }
}

public class GetConstructorStandingsQueryHandler : IRequestHandler<GetConstructorStandingsQuery, TeamTableResponse>
{
    private readonly ITeamRepository _teamRepository;
    private readonly IStandingRepository _standingRepository;
    private readonly IRaceRepository _raceRepository;

    public GetConstructorStandingsQueryHandler(ITeamRepository teamRepository, IStandingRepository standingRepository, IRaceRepository raceRepository)
    {
        _teamRepository = teamRepository;
        _standingRepository = standingRepository;
        _raceRepository = raceRepository;
    }
    public async Task<TeamTableResponse> Handle(GetConstructorStandingsQuery request, CancellationToken cancellationToken)
    {
        var teams = await _teamRepository.GetTeamsAsync(cancellationToken);
        var races = await _raceRepository.GetRaces(cancellationToken);
        var teamStandings = await _standingRepository.GetConstructorStandingAsync(request.Season, cancellationToken);

        var lastRound = teamStandings.Max(s => s.Round);

        var table = new List<TeamTableDto>();

        foreach (var standing in teamStandings.Where(ts => ts.Round == lastRound).OrderBy(s => s.Position))
        {
            table.Add(new TeamTableDto
            {
                Position = standing.Position,
                Id = standing.TeamId,
                Name = teams.FirstOrDefault(t => t.Id == standing.TeamId)?.Name,
                Color = "red",
                Podiums = standing.Podiums,
                Points = standing.Points,
                Wins = standing.Wins
            });
        }

        return new TeamTableResponse
        {
            Season = request.Season,
            AsOfRound = lastRound,
            Table = table.DistinctBy(t => t.Id).ToList(),
            History = BuildHistory(teamStandings, teams, races)
        };
    }

    private HistoryDto BuildHistory(List<ConstructorStanding> constructorStandings, List<Team> teams, List<Race> races)
    {
        var roundsNumber = constructorStandings
            .Select(s => s.Round)
            .Distinct()
            .OrderBy(r => r)
            .ToList();

        var rounds = new List<RoundDto>();

        foreach (var round in roundsNumber)
        {
            rounds.Add(new RoundDto()
            {
                Label = $"{races[round-1].Label}",
                Round = round
            });
        }

        var series = new Dictionary<string, GraphDto>();

        foreach (var team in teams)
        {
            var teamStanding = constructorStandings
                .Where(c => c.TeamId == team.Id)
                .ToList();
            if (teamStanding.Count is 0)
            {
                continue;
            }

            var points = new List<double?>();
            var positions = new List<int?>();

            foreach (var round in roundsNumber)
            {
                var row = teamStanding.FirstOrDefault(s => s.Round == round);
                
                points.Add(row?.Points);
                positions.Add(row?.Position);
            }

            series[team.Id] = new GraphDto()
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
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.DTOs.Race;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;
using SlipStream.Feeds.Infrastructure.Options;

namespace SlipStream.Feeds.Infrastructure.Clients;

public class JolpicaClient : IJolpicaClient
{
    private readonly HttpClient _client;
    public static readonly Dictionary<string, SessionKind> _sessions = new()
    {
        ["FirstPractice"] = SessionKind.FP1,
        ["SecondPractice"] = SessionKind.FP2,
        ["ThirdPractice"] = SessionKind.FP3,
        ["SprintQualifying"] = SessionKind.SQ,
        ["Sprint"] = SessionKind.SPRINT,
        ["Qualifying"] = SessionKind.QUALI
    };

    public JolpicaClient(IOptions<JolpicaOptions> options, HttpClient client)
    {
        _client = client;
        _client.BaseAddress = new Uri(options.Value.BaseUrl);
    }
    
    public async Task<List<Team>> GetTeams(int season, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"{season}/constructors.json", cancellationToken);

        var constructors = json
            .GetProperty("MRData")
            .GetProperty("ConstructorTable")
            .GetProperty("Constructors");

        var teams = new List<Team>();

        foreach (var item in constructors.EnumerateArray())
        {
            var name = item.GetProperty("name").GetString()!;
            var id = item.GetProperty("constructorId").GetString()!;

            teams.Add(new Team()
            {
                Id = id,
                Name = name
            });
        }

        return teams;
    }

    public async Task<List<Driver>> GetDrivers(int season, string teamId, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>(
            $"{season}/constructors/{teamId}/drivers.json", cancellationToken);

        var driversRaw = json
            .GetProperty("MRData")
            .GetProperty("DriverTable")
            .GetProperty("Drivers");

        var drivers = new List<Driver>();

        foreach (var item in driversRaw.EnumerateArray())
        {
            if (!item.TryGetProperty("permanentNumber", out var number))
            {
                continue;
            }
            
            drivers.Add(new Driver
            {
                Id = item.GetProperty("driverId").GetString()!,
                Name = item.GetProperty("givenName").GetString()!,
                Surname = item.GetProperty("familyName").GetString()!,
                Code = item.GetProperty("code").GetString()!,
                Number = int.Parse(number.ToString()),
                BirthDate = DateOnly.Parse(item.GetProperty("dateOfBirth").GetString()!),
                TeamId = teamId
            });
        }

        return drivers;
    }

    public async Task<List<DriverStanding>> GetDriverStandings(int season, int round, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"{season}/{round}/driverStandings.json", cancellationToken);

        var standingsRaw = json
            .GetProperty("MRData")
            .GetProperty("StandingsTable")
            .GetProperty("StandingsLists");

        if (standingsRaw.GetArrayLength() is 0)
        {
            return new List<DriverStanding>();
        }
        
        var driverStandingsRaw = standingsRaw[0]
            .GetProperty("DriverStandings");

        var driverStandings = new List<DriverStanding>();

        foreach (var driverStanding in driverStandingsRaw.EnumerateArray())
        {
            var position = int.Parse(driverStanding.GetProperty("position").GetString()!);
            var points = int.Parse(driverStanding.GetProperty("points").GetString()!);
            var wins = int.Parse(driverStanding.GetProperty("wins").GetString()!);
            var team = driverStanding
                .GetProperty("Driver");
            
            driverStandings.Add(new DriverStanding()
            {
                Id = Guid.NewGuid(),
                Position = position,
                Season = season,
                Round = round,
                Points = points,
                Wins = wins,
                DriverId = team.GetProperty("driverId").GetString()!
            });
        }

        return driverStandings;
    }

    public async Task<List<ConstructorStanding>> GetConstructorStandings(int season, int round, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"{season}/{round}/constructorStandings.json", cancellationToken);

        var standingsRaw = json
            .GetProperty("MRData")
            .GetProperty("StandingsTable")
            .GetProperty("StandingsLists");
        
        if (standingsRaw.GetArrayLength() is 0)
        {
            return new List<ConstructorStanding>();
        }
        
        var constructorStandingsRaw = standingsRaw[0]
            .GetProperty("ConstructorStandings");

        var constructorStandings = new List<ConstructorStanding>();

        foreach (var standing in constructorStandingsRaw.EnumerateArray())
        {
            var position = int.Parse(standing.GetProperty("position").GetString()!);
            var points = int.Parse(standing.GetProperty("points").GetString()!);
            var wins = int.Parse(standing.GetProperty("wins").GetString()!);
            var team = standing
                .GetProperty("Constructor");
            
            constructorStandings.Add(new ConstructorStanding()
            {
                Id = Guid.NewGuid(),
                Position = position,
                Season = season,
                Round = round,
                Points = points,
                Wins = wins,
                TeamId = team.GetProperty("constructorId").GetString()!
            });
        }

        return constructorStandings;
    }

    public async Task<List<DriversOnPositionResponse>> GetDriverOnPosition(int season, int position, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"{season}/results/{position}.json?limit=100");

        var resultsRaw = json
            .GetProperty("MRData")
            .GetProperty("RaceTable")
            .GetProperty("Races");

        var results = new List<DriversOnPositionResponse>();
        
        foreach (var result in resultsRaw.EnumerateArray())
        {
            var round = int.Parse(result.GetProperty("round").GetString()!);
            var trackName = result
                .GetProperty("Circuit")
                .GetProperty("circuitName")
                .GetString()!;
            
            var driver = result
                .GetProperty("Results")[0]
                .GetProperty("Driver")
                .GetProperty("driverId")
                .GetString()!;
            
            var team = result
                .GetProperty("Results")[0]
                .GetProperty("Constructor")
                .GetProperty("constructorId")
                .GetString()!;
            
            results.Add(new DriversOnPositionResponse
            {
                Season = season,
                Position = position,
                TrackName = trackName,
                Round = round,
                DriverId = driver,
                TeamId = team
            });
        }

        return results;
    }

    public async Task<List<RaceDto>> GetRacesOfSeason(int season, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"{season}.json", cancellationToken);

        var racesRaw = json
            .GetProperty("MRData")
            .GetProperty("RaceTable")
            .GetProperty("Races");

        var races = new List<RaceDto>();

        foreach (var race in racesRaw.EnumerateArray())
        {
            var circuit = race.GetProperty("Circuit");
            var location = circuit.GetProperty("Location");

            var sessions = new List<SessionDto>();

            foreach (var key in _sessions)
            {
                if (!race.TryGetProperty(key.Key, out var session))
                {
                    continue;
                }
                
                sessions.Add(new SessionDto
                {
                    Kind = key.Value,
                    StartAtUtc = ParseUtc(session)
                });
            }

            sessions.Add(new SessionDto
            {
                Kind = SessionKind.RACE,
                StartAtUtc = ParseUtc(race)
            });

            races.Add(new RaceDto
            {
                Round = int.Parse(race.GetProperty("round").GetString()!),
                RaceName = race.GetProperty("raceName").GetString()!,
                Circuit = new Circuit
                {
                    CircuitId = circuit.GetProperty("circuitId").GetString()!,
                    CircuitName = circuit.GetProperty("circuitName").GetString()!,
                    Country = location.GetProperty("country").GetString()!,
                    City = location.GetProperty("locality").GetString()!,
                },
                Sessions = sessions
            });
        }

        return races;
    }

    public async Task<int> GetLastRound(int season, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"{season}/driverStandings.json", cancellationToken);

        var lists = json
            .GetProperty("MRData")
            .GetProperty("StandingsTable")
            .GetProperty("StandingsLists");

        if (lists.GetArrayLength() == 0)
            return 0;

        return int.Parse(lists[0].GetProperty("round").GetString()!);
    }
    
    private static DateTime ParseUtc(JsonElement element)
    {
        var date = element.GetProperty("date").GetString()!;

        var time = element.TryGetProperty("time", out var timeRaw)
            ? timeRaw.GetString()!
            : "00:00:00Z";

        return DateTimeOffset.Parse($"{date}T{time}", CultureInfo.InvariantCulture).UtcDateTime;
    }
}
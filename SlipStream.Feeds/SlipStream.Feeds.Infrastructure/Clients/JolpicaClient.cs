using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SlipStream.Feeds.Core.Common;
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
    private readonly TimeSpan _delay;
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
        _delay = TimeSpan.FromMilliseconds(options.Value.DelayBetweenRequestsMs);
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

    public async Task<List<RaceResult>> GetRaceResults(int season, int round, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"{season}/{round}/results.json?limit=100", cancellationToken);
        return ParseRaceResults(json, "Results");
    }

    public async Task<List<RaceResult>> GetSprintResults(int season, int round, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"{season}/{round}/sprint.json?limit=100", cancellationToken);
        return ParseRaceResults(json, "SprintResults");
    }

    public async Task<List<QualifyingResult>> GetQualifyingResults(int season, int round, CancellationToken cancellationToken)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>($"{season}/{round}/qualifying.json?limit=100", cancellationToken);

        var racesRaw = json
            .GetProperty("MRData")
            .GetProperty("RaceTable")
            .GetProperty("Races");

        var results = new List<QualifyingResult>();

        if (racesRaw.GetArrayLength() is 0)
        {
            return results;
        }

        foreach (var result in racesRaw[0].GetProperty("QualifyingResults").EnumerateArray())
        {
            results.Add(new QualifyingResult
            {
                Position = int.Parse(result.GetProperty("position").GetString()!),
                DriverId = result.GetProperty("Driver").GetProperty("driverId").GetString()!,
                TeamId = result.GetProperty("Constructor").GetProperty("constructorId").GetString()!,
                Q1 = ReadLapTime(result, "Q1"),
                Q2 = ReadLapTime(result, "Q2"),
                Q3 = ReadLapTime(result, "Q3")
            });
        }

        return results;
    }

    public async Task<LapsPageDto> GetLaps(int season, int round, int offset, CancellationToken cancellationToken)
    {
        if (offset > 0)
        {
            await Task.Delay(_delay, cancellationToken);
        }

        var json = await _client.GetFromJsonAsync<JsonElement>(
            $"{season}/{round}/laps.json?limit=100&offset={offset}", cancellationToken);

        var data = json.GetProperty("MRData");
        var page = new LapsPageDto
        {
            Total = int.Parse(data.GetProperty("total").GetString()!, CultureInfo.InvariantCulture)
        };

        var racesRaw = data
            .GetProperty("RaceTable")
            .GetProperty("Races");

        if (racesRaw.GetArrayLength() is 0)
        {
            return page;
        }

        foreach (var lap in racesRaw[0].GetProperty("Laps").EnumerateArray())
        {
            var number = int.Parse(lap.GetProperty("number").GetString()!, CultureInfo.InvariantCulture);

            foreach (var timing in lap.GetProperty("Timings").EnumerateArray())
            {
                page.Timings.Add(new LapTimingDto
                {
                    Lap = number,
                    DriverId = timing.GetProperty("driverId").GetString()!,
                    Position = ReadInt(timing, "position"),
                    Time = ReadSeconds(timing, "time")
                });
            }
        }

        return page;
    }

    private static int? ReadInt(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            return null;
        }

        return int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    private static double? ReadSeconds(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value) || string.IsNullOrWhiteSpace(value.GetString()))
        {
            return null;
        }

        var parts = value.GetString()!.Split(':');
        var minutes = 0;

        if (parts.Length > 2
            || (parts.Length == 2 && !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out minutes))
            || !double.TryParse(parts[^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
        {
            return null;
        }

        return Math.Round(minutes * 60 + seconds, 3);
    }

    private static List<RaceResult> ParseRaceResults(JsonElement json, string resultsProperty)
    {
        var racesRaw = json
            .GetProperty("MRData")
            .GetProperty("RaceTable")
            .GetProperty("Races");

        var results = new List<RaceResult>();

        if (racesRaw.GetArrayLength() is 0)
        {
            return results;
        }

        var resultsRaw = racesRaw[0].GetProperty(resultsProperty);

        var winnerLaps = 0;
        foreach (var result in resultsRaw.EnumerateArray())
        {
            winnerLaps = Math.Max(winnerLaps, int.Parse(result.GetProperty("laps").GetString()!));
        }

        foreach (var result in resultsRaw.EnumerateArray())
        {
            var positionText = result.GetProperty("positionText").GetString()!;
            var status = ResultStatusParser.Parse(positionText);
            var laps = int.Parse(result.GetProperty("laps").GetString()!);

            var fastestLap = result.TryGetProperty("FastestLap", out var fastestLapRaw)
                             && fastestLapRaw.TryGetProperty("rank", out var rank)
                             && rank.GetString() == "1";

            results.Add(new RaceResult
            {
                DriverId = result.GetProperty("Driver").GetProperty("driverId").GetString()!,
                TeamId = result.GetProperty("Constructor").GetProperty("constructorId").GetString()!,
                Position = int.TryParse(positionText, out var position) ? position : null,
                Grid = int.Parse(result.GetProperty("grid").GetString()!),
                Laps = laps,
                Time = ResultTime(result, status, winnerLaps - laps),
                Status = status,
                Points = decimal.Parse(result.GetProperty("points").GetString()!, CultureInfo.InvariantCulture),
                FastestLap = fastestLap
            });
        }

        return results;
    }

    private static string ResultTime(JsonElement result, Status status, int lapsBehind)
    {
        switch (status)
        {
            case Status.Dnf:
                return "DNF";
            case Status.Dsq:
                return "DSQ";
            case Status.Dns:
                return "DNS";
        }

        if (result.TryGetProperty("Time", out var timeRaw)
            && timeRaw.TryGetProperty("time", out var time)
            && !string.IsNullOrWhiteSpace(time.GetString()))
        {
            return time.GetString()!;
        }

        if (lapsBehind <= 0)
        {
            return result.GetProperty("status").GetString()!;
        }

        return lapsBehind == 1 ? "+1 Lap" : $"+{lapsBehind} Laps";
    }

    private static string? ReadLapTime(JsonElement result, string property)
    {
        if (!result.TryGetProperty(property, out var value))
        {
            return null;
        }

        var lapTime = value.GetString();
        return string.IsNullOrWhiteSpace(lapTime) ? null : lapTime;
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
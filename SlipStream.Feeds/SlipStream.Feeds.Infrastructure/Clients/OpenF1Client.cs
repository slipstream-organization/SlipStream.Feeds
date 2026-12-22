using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.DTOs.Race;
using SlipStream.Feeds.Infrastructure.Options;

namespace SlipStream.Feeds.Infrastructure.Clients;

public class OpenF1Client : IOpenF1Client
{
    private readonly HttpClient _client;
    private readonly TimeSpan _delay;

    public OpenF1Client(IOptions<OpenF1Options> options, HttpClient client)
    {
        _client = client;
        _client.BaseAddress = new Uri(options.Value.BaseUrl);
        _delay = TimeSpan.FromMilliseconds(options.Value.DelayBetweenRequestsMs);
    }
    
    public async Task<List<OpenF1MeetingDto>> GetMeetings(int year, CancellationToken cancellationToken)
    {
        var meetings = await _client.GetFromJsonAsync<List<OpenF1MeetingDto>>(
            $"meetings?year={year}", 
            new JsonSerializerOptions(){PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower}, 
            cancellationToken);

        return meetings ?? new List<OpenF1MeetingDto>();
    }

    public async Task<List<OpenF1SessionDto>> GetSessions(int year, CancellationToken cancellationToken)
    {
        var sessions = await _client.GetFromJsonAsync<List<OpenF1SessionDto>>(
            $"sessions?year={year}", 
            new JsonSerializerOptions(){PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower}, 
            cancellationToken);

        return sessions ?? new List<OpenF1SessionDto>();
    }

    public async Task<List<DriverOpenF1Dto>> GetDrivers(int sessionKey, CancellationToken cancellationToken)
    {
        var drivers = await _client.GetFromJsonAsync<List<DriverOpenF1Dto>>(
            $"drivers?session_key={sessionKey}", 
            new JsonSerializerOptions(){PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower}, 
            cancellationToken);

        return drivers ?? new List<DriverOpenF1Dto>();
    }

    public async Task<List<OpenF1StintDto>> GetStints(int sessionKey, CancellationToken cancellationToken)
    {
        await Task.Delay(_delay, cancellationToken);

        var stints = await _client.GetFromJsonAsync<List<OpenF1StintDto>>(
            $"stints?session_key={sessionKey}", 
            new JsonSerializerOptions(){PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower}, 
            cancellationToken);

        return stints ?? new List<OpenF1StintDto>();
    }

    public async Task<List<OpenF1PitDto>> GetPits(int sessionKey, CancellationToken cancellationToken)
    {
        await Task.Delay(_delay, cancellationToken);

        var pits = await _client.GetFromJsonAsync<List<OpenF1PitDto>>(
            $"pit?session_key={sessionKey}", 
            new JsonSerializerOptions(){PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower}, 
            cancellationToken);

        return pits ?? new List<OpenF1PitDto>();
    }

    public async Task<List<OpenF1RaceControlDto>> GetRaceControl(int sessionKey, CancellationToken cancellationToken)
    {
        await Task.Delay(_delay, cancellationToken);

        var messages = await _client.GetFromJsonAsync<List<OpenF1RaceControlDto>>(
            $"race_control?session_key={sessionKey}", 
            new JsonSerializerOptions(){PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower}, 
            cancellationToken);

        return messages ?? new List<OpenF1RaceControlDto>();
    }

    public async Task<List<OpenF1LapDto>> GetLaps(int sessionKey, CancellationToken cancellationToken)
    {
        await Task.Delay(_delay, cancellationToken);

        var laps = await _client.GetFromJsonAsync<List<OpenF1LapDto>>(
            $"laps?session_key={sessionKey}", 
            new JsonSerializerOptions(){PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower}, 
            cancellationToken);

        return laps ?? new List<OpenF1LapDto>();
    }
}
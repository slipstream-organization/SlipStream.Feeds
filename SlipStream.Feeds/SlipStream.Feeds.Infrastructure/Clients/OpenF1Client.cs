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

    public OpenF1Client(IOptions<OpenF1Options> options, HttpClient client)
    {
        _client = client;
        _client.BaseAddress = new Uri(options.Value.BaseUrl);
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
}
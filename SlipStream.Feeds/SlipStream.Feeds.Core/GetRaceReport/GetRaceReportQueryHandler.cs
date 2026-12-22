using System.Text.Json;
using MediatR;
using SlipStream.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;

namespace SlipStream.Feeds.Core.GetRaceReport;

public class GetRaceReportQuery : IRequest<RaceReportResponse>
{
    public int Year { get; set; }
    public int Round { get; set; }
}

public class GetRaceReportQueryHandler : IRequestHandler<GetRaceReportQuery, RaceReportResponse>
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IRaceRepository _raceRepository;
    private readonly IRaceReportRepository _raceReportRepository;

    public GetRaceReportQueryHandler(IRaceRepository raceRepository, IRaceReportRepository raceReportRepository)
    {
        _raceRepository = raceRepository;
        _raceReportRepository = raceReportRepository;
    }

    public async Task<RaceReportResponse> Handle(GetRaceReportQuery request, CancellationToken cancellationToken)
    {
        var race = request.Round > 0
            ? await _raceRepository.GetSeasonEvent(request.Year, request.Round, cancellationToken)
            : null;

        if (race is null || race.IsTesting)
        {
            throw new NotFoundException($"Event {request.Year}/{request.Round} not found");
        }

        var report = await _raceReportRepository.GetRaceReport(race.Id, cancellationToken);
        if (report is null)
        {
            throw new NotFoundException($"Report for {request.Year}/{request.Round} not found");
        }

        var response = JsonSerializer.Deserialize<RaceReportResponse>(report.Data, _jsonOptions)
                       ?? throw new NotFoundException($"Report for {request.Year}/{request.Round} not found");

        response.Round = race.Round;
        response.Laps = report.Laps;
        return response;
    }
}

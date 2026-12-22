using MediatR;
using SlipStream.Feeds.Core.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.ImportCalendar;
using SlipStream.Feeds.Core.ImportRaceReport;
using SlipStream.Feeds.Core.ImportRaceResults;
using SlipStream.Feeds.Core.ImportStandings;

namespace SlipStream.Feeds.EventConsumer;

public class ImportStandingsWorker : BackgroundService
{
    private readonly ILogger<ImportStandingsWorker> _logger;
    private readonly IServiceScopeFactory _factory;
    private readonly TimeSpan _interval = TimeSpan.FromDays(7);
    private readonly TimeSpan _requestDelay = TimeSpan.FromSeconds(2);

    public ImportStandingsWorker(ILogger<ImportStandingsWorker> logger, IServiceScopeFactory factory)
    {
        _logger = logger;
        _factory = factory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Start import standings");
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _factory.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var raceRepository = scope.ServiceProvider.GetRequiredService<IRaceRepository>();
            var raceResultRepository = scope.ServiceProvider.GetRequiredService<IRaceResultRepository>();
            var raceReportRepository = scope.ServiceProvider.GetRequiredService<IRaceReportRepository>();
            var year = DateTime.UtcNow.Year;

            try
            {
                await mediator.Send(new ImportCalendarCommand
                {
                    Season = year
                }, stoppingToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to import calendar {Season}", year);
            }

            try
            {
                await mediator.Send(new ImportStandingsCommand()
                {
                    Season = year
                }, stoppingToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to import standings {Season}", year);
            }

            var nowUtc = DateTime.UtcNow;
            var races = await raceRepository.GetSeasonEvents(year, stoppingToken);
            var imported = await raceResultRepository.GetRaceIdsWithResults(year, stoppingToken);
            var completed = races
                .Where(r => !r.IsTesting && EventStatusCalculator.GetRaceStatus(r, nowUtc) == EventStatusCalculator.Completed)
                .OrderBy(r => r.Round)
                .ToList();

            foreach (var race in completed)
            {
                if (imported.Contains(race.Id) && race != completed.Last())
                {
                    continue;
                }

                try
                {
                    await mediator.Send(new ImportRaceResultsCommand()
                    {
                        Season = year,
                        Round = race.Round
                    }, stoppingToken);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Failed to import results {Season}/{Round}", year, race.Round);
                }

                await Task.Delay(_requestDelay, stoppingToken);
            }

            var reported = await raceReportRepository.GetRaceIdsWithReports(year, stoppingToken);
            foreach (var race in completed)
            {
                if (reported.Contains(race.Id))
                {
                    continue;
                }

                try
                {
                    await mediator.Send(new ImportRaceReportCommand()
                    {
                        Season = year,
                        Round = race.Round
                    }, stoppingToken);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Failed to import report {Season}/{Round}", year, race.Round);
                }

                await Task.Delay(_requestDelay, stoppingToken);
            }
            _logger.LogInformation("Successful import");

            await Task.Delay(_interval);
        }
        _logger.LogWarning("Stop import standings");
    }
}
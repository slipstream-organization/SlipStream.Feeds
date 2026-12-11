using MediatR;
using SlipStream.Feeds.Core.ImportCalendar;
using SlipStream.Feeds.Core.ImportStandings;

namespace SlipStream.Feeds.EventConsumer;

public class ImportStandingsWorker : BackgroundService
{
    private readonly ILogger<ImportStandingsWorker> _logger;
    private readonly IServiceScopeFactory _factory;
    private readonly TimeSpan _interval = TimeSpan.FromDays(7);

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
            var year = DateTime.UtcNow.Year;

            await mediator.Send(new ImportCalendarCommand
            {
                Season = year
            }, stoppingToken);

            await mediator.Send(new ImportStandingsCommand()
            {
                Season = year
            }, stoppingToken);
            _logger.LogInformation("Successful import");

            await Task.Delay(_interval);
        }
        _logger.LogWarning("Stop import standings");
    }
}
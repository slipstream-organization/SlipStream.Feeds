using SlipStream.Common.Extensions;
using SlipStream.Feeds.Core.ImportStandings;
using SlipStream.Feeds.EventConsumer;
using SlipStream.Feeds.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddMediator(typeof(Program).Assembly, typeof(ImportStandingsCommandHandler).Assembly);
builder.Services.AddSingleton(TimeProvider.System);

builder.Services
    .AddInfrastructure(builder.Configuration);

builder.Services.AddHostedService<ImportStandingsWorker>();

var host = builder.Build();
host.Run();
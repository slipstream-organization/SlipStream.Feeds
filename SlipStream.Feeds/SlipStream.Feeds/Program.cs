using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using SlipStream.Common.Extensions;
using SlipStream.Feeds.Core.ImportStandings;
using SlipStream.Feeds.Infrastructure;
using SlipStream.Feeds.Options;

var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration;

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddHealthCheck(
    configuration.GetConnectionString("Postgres"),
    configuration.GetConnectionString("Redis"));

builder.Services.AddMediator(typeof(Program).Assembly, typeof(ImportStandingsCommandHandler).Assembly);
builder.Services.AddPlatformWeb();
builder.Services.AddInfrastructure(configuration);

builder.Services.Configure<FrontendOptions>(configuration.GetSection(FrontendOptions.Section));
var frontendUrl = configuration.GetSection(FrontendOptions.Section).Get<FrontendOptions>()?.Url
                  ?? new FrontendOptions().Url;

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(frontendUrl.TrimEnd('/'))
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();

app.UsePlatformWeb();
app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.UseHealthCheck();

app.Run();
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Infrastructure.Clients;
using SlipStream.Feeds.Infrastructure.Options;
using SlipStream.Feeds.Infrastructure.Persistence;
using SlipStream.Feeds.Infrastructure.Repositories;
using StackExchange.Redis;

namespace SlipStream.Feeds.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddPersistence(configuration)
            .AddOptions(configuration)
            .AddClients(configuration)
            .AddRepositories();

        return services;
    }
    
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var postgres = configuration.GetConnectionString("Postgres") ?? throw new InvalidOperationException("Empty db connection string");
        var redis = configuration.GetConnectionString("Redis") ?? throw new InvalidOperationException("Empty redis connection string");

        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(postgres));
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redis));
        
        return services;
    }

    public static IServiceCollection AddOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JolpicaOptions>(configuration.GetSection("Jolpica"));
        services.Configure<OpenF1Options>(configuration.GetSection("OpenF1"));
        return services;
    }
    
    public static IServiceCollection AddClients(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient<IJolpicaClient, JolpicaClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["Jolpica:BaseUrl"]);
        })
        .AddStandardResilienceHandler(options =>
        {
            options.Retry.MaxRetryAttempts = 8;
            options.Retry.Delay = TimeSpan.FromSeconds(2);
        });
        
        services.AddHttpClient<IOpenF1Client, OpenF1Client>(client =>
            {
                client.BaseAddress = new Uri(configuration["OpenF1:BaseUrl"]);
            })
            .AddStandardResilienceHandler(options =>
            {
                options.Retry.MaxRetryAttempts = 8;
                options.Retry.Delay = TimeSpan.FromSeconds(2);
            });
        
        return services;
    }
    
    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IStandingRepository, StandingRepository>();
        services.AddScoped<IDriverRepository, DriverRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<IRaceRepository, RaceRepository>();
        services.AddScoped<IRaceSessionsRepository, RaceSessionsRepository>();
        services.AddScoped<IRaceResultRepository, RaceResultRepository>();
        services.AddScoped<ISeasonRepository, SeasonRepository>();
        services.AddScoped<IRaceReportRepository, RaceReportRepository>();

        return services;
    }
}
using Microsoft.Extensions.Logging;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.DTOs.Race;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Common;

public static class EventMapper
{
    public static EventDto ToDto(Race race, DateTime nowUtc, ILogger logger)
    {
        var countryCode = CountryCodes.Get(race.Country);
        if (countryCode is null)
        {
            logger.LogWarning("Unknown country '{Country}' for event {Season}/{Round} ({Slug})",
                race.Country, race.Season, race.Round, race.Slug);
        }

        var sessions = race.Sessions ?? new List<RaceSession>();

        return new EventDto
        {
            Season = race.Season,
            Round = race.Round,
            Slug = race.Slug,
            OfficialName = race.OfficialName ?? race.Name,
            Name = race.Name,
            Country = race.Country,
            CountryCode = countryCode,
            City = race.City,
            CircuitId = race.CircuitId,
            StartDate = race.StartDate,
            EndDate = race.EndDate,
            Laps = null,
            Testing = race.IsTesting,
            Sprint = race.IsSprint,
            Status = EventStatusCalculator.GetRaceStatus(race, nowUtc),
            Sessions = sessions
                .OrderBy(s => s.StartAtUtc)
                .Select(s => new SessionDto
                {
                    Kind = s.Kind,
                    StartAtUtc = s.StartAtUtc,
                    EndAtUtc = s.EndAtUtc == default ? null : s.EndAtUtc,
                    Status = EventStatusCalculator.GetSessionStatus(s, nowUtc)
                })
                .ToList()
        };
    }
}

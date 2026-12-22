using SlipStream.Feeds.Core.DTOs;

namespace SlipStream.Feeds.Core.Common;

public static class NeutralisationCalculator
{
    public const string SafetyCar = "sc";
    public const string VirtualSafetyCar = "vsc";
    public const string RedFlag = "red";

    public static List<NeutralisationDto> Calculate(List<OpenF1RaceControlDto> messages, int laps)
    {
        var periods = new List<NeutralisationDto>();
        if (laps < 1)
        {
            return periods;
        }

        var ordered = messages
            .Where(m => m.LapNumber is not null && !string.IsNullOrWhiteSpace(m.Message))
            .OrderBy(m => m.Date)
            .ThenBy(m => m.LapNumber)
            .ToList();

        NeutralisationDto? open = null;

        foreach (var message in ordered)
        {
            var text = message.Message!.Trim().ToUpperInvariant();
            var lap = Math.Clamp(message.LapNumber!.Value, 1, laps);

            var started = GetStartedKind(text);
            if (started is not null)
            {
                open = Start(periods, open, started, lap);
                continue;
            }

            var ended = GetEndedKind(text);
            if (ended is not null && open is not null && open.Kind == ended)
            {
                open.ToLap = Math.Max(open.FromLap, lap);
                periods.Add(open);
                open = null;
            }
        }

        if (open is not null)
        {
            open.ToLap = laps;
            periods.Add(open);
        }

        return periods;
    }

    private static NeutralisationDto Start(List<NeutralisationDto> periods, NeutralisationDto? open, string kind, int lap)
    {
        if (open is not null)
        {
            if (open.Kind == kind)
            {
                return open;
            }

            if (lap > open.FromLap)
            {
                open.ToLap = lap - 1;
                periods.Add(open);
            }
        }

        if (periods.Count > 0 && periods[^1].ToLap >= lap)
        {
            var last = periods[^1];
            periods.RemoveAt(periods.Count - 1);

            if (last.Kind == kind)
            {
                return last;
            }

            if (lap > last.FromLap)
            {
                last.ToLap = lap - 1;
                periods.Add(last);
            }
        }

        return new NeutralisationDto
        {
            Kind = kind,
            FromLap = lap,
            ToLap = lap
        };
    }

    private static string? GetStartedKind(string message)
    {
        if (message.StartsWith("SAFETY CAR DEPLOYED"))
        {
            return SafetyCar;
        }

        if (message.StartsWith("VSC DEPLOYED"))
        {
            return VirtualSafetyCar;
        }

        if (message.StartsWith("RED FLAG"))
        {
            return RedFlag;
        }

        return null;
    }

    private static string? GetEndedKind(string message)
    {
        if (message.StartsWith("SAFETY CAR IN THIS LAP"))
        {
            return SafetyCar;
        }

        if (message.StartsWith("VSC ENDING"))
        {
            return VirtualSafetyCar;
        }

        if (message.StartsWith("RACE WILL RESUME"))
        {
            return RedFlag;
        }

        return null;
    }
}

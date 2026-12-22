using SlipStream.Feeds.Core.Common;
using SlipStream.Feeds.Core.DTOs;

namespace SlipStream.Feeds.Core.Tests.Common;

public class NeutralisationCalculatorTests
{
    private static readonly DateTimeOffset Start = new(2026, 3, 8, 4, 0, 0, TimeSpan.Zero);

    private static OpenF1RaceControlDto Message(int lap, string text, int minute) => new()
    {
        LapNumber = lap,
        Date = Start.AddMinutes(minute),
        Category = "SafetyCar",
        Message = text
    };

    private static void AssertPeriod(NeutralisationDto period, string kind, int fromLap, int toLap)
    {
        Assert.Equal(kind, period.Kind);
        Assert.Equal(fromLap, period.FromLap);
        Assert.Equal(toLap, period.ToLap);
    }

    [Fact]
    public void Calculate_SafetyCar_FromDeployedToInThisLap()
    {
        var periods = NeutralisationCalculator.Calculate(new()
        {
            Message(10, "SAFETY CAR DEPLOYED", 15),
            Message(13, "SAFETY CAR IN THIS LAP", 20)
        }, 56);

        Assert.Single(periods);
        AssertPeriod(periods[0], NeutralisationCalculator.SafetyCar, 10, 13);
    }

    [Fact]
    public void Calculate_SafetyCarWithoutEnd_LastsToFinish()
    {
        var periods = NeutralisationCalculator.Calculate(new()
        {
            Message(60, "SAFETY CAR DEPLOYED", 90)
        }, 66);

        Assert.Single(periods);
        AssertPeriod(periods[0], NeutralisationCalculator.SafetyCar, 60, 66);
    }

    [Fact]
    public void Calculate_VscTurnsIntoSafetyCar_TwoPeriodsWithoutOverlap()
    {
        var periods = NeutralisationCalculator.Calculate(new()
        {
            Message(43, "VSC DEPLOYED", 70),
            Message(45, "SAFETY CAR DEPLOYED", 72),
            Message(51, "SAFETY CAR IN THIS LAP", 80)
        }, 55);

        Assert.Equal(2, periods.Count);
        AssertPeriod(periods[0], NeutralisationCalculator.VirtualSafetyCar, 43, 44);
        AssertPeriod(periods[1], NeutralisationCalculator.SafetyCar, 45, 51);
    }

    [Fact]
    public void Calculate_RedFlagDuringSafetyCar_EndsSafetyCarBeforeRedFlag()
    {
        var periods = NeutralisationCalculator.Calculate(new()
        {
            Message(44, "SAFETY CAR DEPLOYED", 70),
            Message(45, "RED FLAG - RACE SUSPENDED", 72),
            Message(46, "RACE WILL RESUME AT 15:45", 90)
        }, 71);

        Assert.Equal(2, periods.Count);
        AssertPeriod(periods[0], NeutralisationCalculator.SafetyCar, 44, 44);
        AssertPeriod(periods[1], NeutralisationCalculator.RedFlag, 45, 46);
    }

    [Fact]
    public void Calculate_RedFlagOnSafetyCarLap_RedFlagReplacesSafetyCar()
    {
        var periods = NeutralisationCalculator.Calculate(new()
        {
            Message(3, "SAFETY CAR DEPLOYED", 5),
            Message(3, "RED FLAG - RACE SUSPENDED", 6),
            Message(4, "RACE WILL RESUME AT 15:39", 30)
        }, 53);

        Assert.Single(periods);
        AssertPeriod(periods[0], NeutralisationCalculator.RedFlag, 3, 4);
    }

    [Fact]
    public void Calculate_SafetyCarDeployedAgainOnEndLap_OnePeriod()
    {
        var periods = NeutralisationCalculator.Calculate(new()
        {
            Message(48, "SAFETY CAR DEPLOYED", 70),
            Message(51, "SAFETY CAR IN THIS LAP", 75),
            Message(51, "SAFETY CAR DEPLOYED", 76),
            Message(52, "SAFETY CAR IN THIS LAP", 78)
        }, 52);

        Assert.Single(periods);
        AssertPeriod(periods[0], NeutralisationCalculator.SafetyCar, 48, 52);
    }

    [Fact]
    public void Calculate_RaceWithoutPeriods_Empty()
    {
        var periods = NeutralisationCalculator.Calculate(new()
        {
            Message(0, "PINK HEAD PADDING MATERIAL MUST BE USED", 0),
            Message(73, "INCIDENT INVOLVING CAR 6 (HAD) NOTED - RED FLAG INFRINGEMENT", 100),
            Message(78, "CHEQUERED FLAG", 110)
        }, 78);

        Assert.Empty(periods);
    }
}

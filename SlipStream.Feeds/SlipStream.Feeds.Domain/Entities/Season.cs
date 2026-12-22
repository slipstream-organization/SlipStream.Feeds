namespace SlipStream.Feeds.Domain.Entities;

public class Season
{
    public int Year { get; set; }
    public int Rounds { get; set; }
    public int[] RacePoints { get; set; } = [];
    public int[] SprintPoints { get; set; } = [];
}
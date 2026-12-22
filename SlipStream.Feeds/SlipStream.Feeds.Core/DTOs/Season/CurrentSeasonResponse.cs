namespace SlipStream.Feeds.Core.DTOs;

public class CurrentSeasonResponse
{
    public int Year { get; set; }
    public int Rounds { get; set; }
    public int RoundsCompleted { get; set; }
    public PointsSystemDto PointsSystem { get; set; } = new();
    public string TieBreak { get; set; } = string.Empty;
}

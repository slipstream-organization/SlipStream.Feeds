namespace SlipStream.Feeds.Core.DTOs.Team;

public class TeamTableDto
{
    public int Position { get; set; }
    public string Id { get; set; }
    public double Points { get; set; }
    public int Wins { get; set; }
    public int Podiums { get; set; }
    public string? Name { get; set; }
    public string Color { get; set; }
}
namespace SlipStream.Feeds.Domain.Entities;

public class ConstructorStanding
{
    public Guid Id { get; set; }
    public int Season { get; set; }
    public int Round { get; set; }
    public string TeamId { get; set; }
    public int Position { get; set; }
    public double Points { get; set; }
    public int Wins { get; set; }
    public int Podiums { get; set; }
}
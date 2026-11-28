namespace SlipStream.Feeds.Domain.Entities;

public class Team
{
    public string Id { get; set; }
    public string Name { get; set; }
    public List<Driver> Drivers { get; set; }
    public string? Color { get; set; }

    public void Update(Team team)
    {
        Name = team.Name;
        Drivers = team.Drivers;
        Color = team.Color;
    }
}
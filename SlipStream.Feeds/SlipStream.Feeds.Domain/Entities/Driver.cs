namespace SlipStream.Feeds.Domain.Entities;

public class Driver
{
    public string Id { get; set; }
    public string Code { get; set; }
    public int Number { get; set; }
    public string Name { get; set; }
    public string Surname { get; set; }
    public string TeamId { get; set; }
    public DateOnly BirthDate { get; set; }
    public string? Headshot { get; set; }

    public void Update(Driver driver)
    {
        Code = driver.Code;
        Number = driver.Number;
        Name = driver.Name;
        Surname = driver.Surname;
        TeamId = driver.TeamId;
        Headshot = driver.Headshot;
        BirthDate = driver.BirthDate;
    }
}
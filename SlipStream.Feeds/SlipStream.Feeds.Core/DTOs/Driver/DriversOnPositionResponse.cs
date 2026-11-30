using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.DTOs;

public class DriversOnPositionResponse
{
    public int Round { get; set; }
    public int Season { get; set; }
    public int Position { get; set; }
    public string TrackName { get; set; }
    public string DriverId { get; set; }
    public string TeamId { get; set; }
}
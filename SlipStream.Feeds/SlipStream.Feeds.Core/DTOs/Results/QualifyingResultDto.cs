namespace SlipStream.Feeds.Core.DTOs;

public class QualifyingResultDto
{
    public int Position { get; set; }
    public string DriverCode { get; set; } = string.Empty;
    public string TeamId { get; set; } = string.Empty;
    public string? Q1 { get; set; }
    public string? Q2 { get; set; }
    public string? Q3 { get; set; }
}

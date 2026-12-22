using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.DTOs.Race;

namespace SlipStream.Feeds.Core.Contracts;

public interface IOpenF1Client
{
    Task<List<OpenF1MeetingDto>> GetMeetings(int year, CancellationToken cancellationToken);
    Task<List<OpenF1SessionDto>> GetSessions(int year, CancellationToken cancellationToken);
    Task<List<DriverOpenF1Dto>> GetDrivers(int sessionKey, CancellationToken cancellationToken);
    Task<List<OpenF1StintDto>> GetStints(int sessionKey, CancellationToken cancellationToken);
    Task<List<OpenF1PitDto>> GetPits(int sessionKey, CancellationToken cancellationToken);
    Task<List<OpenF1RaceControlDto>> GetRaceControl(int sessionKey, CancellationToken cancellationToken);
    Task<List<OpenF1LapDto>> GetLaps(int sessionKey, CancellationToken cancellationToken);
}
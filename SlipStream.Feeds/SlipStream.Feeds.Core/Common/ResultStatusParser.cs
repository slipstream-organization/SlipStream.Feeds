using SlipStream.Feeds.Domain.Common;

namespace SlipStream.Feeds.Core.Common;

public static class ResultStatusParser
{
    public static Status Parse(string positionText)
    {
        if (int.TryParse(positionText, out _))
        {
            return Status.Finished;
        }

        return positionText.ToUpperInvariant() switch
        {
            "D" or "E" => Status.Dsq,
            "W" or "F" => Status.Dns,
            _ => Status.Dnf
        };
    }
}

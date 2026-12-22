using SlipStream.Feeds.Core.Common;
using SlipStream.Feeds.Domain.Common;

namespace SlipStream.Feeds.Core.Tests.Common;

public class ResultStatusParserTests
{
    [Theory]
    [InlineData("1", Status.Finished)]
    [InlineData("20", Status.Finished)]
    [InlineData("R", Status.Dnf)]
    [InlineData("N", Status.Dnf)]
    [InlineData("D", Status.Dsq)]
    [InlineData("E", Status.Dsq)]
    [InlineData("W", Status.Dns)]
    [InlineData("F", Status.Dns)]
    public void Parse_MapsPositionTextToStatus(string positionText, Status expected)
    {
        Assert.Equal(expected, ResultStatusParser.Parse(positionText));
    }
}

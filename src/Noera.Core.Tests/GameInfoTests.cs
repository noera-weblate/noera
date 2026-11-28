namespace Noera.Core.Tests;

using Xunit;

public class GameInfoTests
{
    [Fact]
    public void Codename_is_Noera()
    {
        Assert.Equal("Noera", GameInfo.Codename);
    }
}

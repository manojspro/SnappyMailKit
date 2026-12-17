using SnappyMailKit.MailKit;
using Xunit;

namespace SnappyMailKit.Tests;

public sealed class SetupSmokeTests
{
    [Fact]
    public void CoreAndMailKitAdapter_ShareSemanticVersion()
    {
        Assert.Equal("1.0.0", SnappyMailKitMarker.Version);
        Assert.Equal("1.0.0", MailKitAdapterMarker.Version);
    }
}

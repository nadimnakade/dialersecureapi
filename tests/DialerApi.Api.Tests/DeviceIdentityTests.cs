using DialerApi.Api.Auth;

namespace DialerApi.Api.Tests;

public sealed class DeviceIdentityTests
{
    [Fact]
    public void Hash_IsStableAfterTrimming() =>
        Assert.Equal(DeviceIdentity.Hash(" handset-1 "), DeviceIdentity.Hash("handset-1"));

    [Fact]
    public void Matches_RejectsAnotherDevice()
    {
        var expected = DeviceIdentity.Hash("handset-1");
        Assert.True(DeviceIdentity.Matches("handset-1", expected));
        Assert.False(DeviceIdentity.Matches("handset-2", expected));
    }
}

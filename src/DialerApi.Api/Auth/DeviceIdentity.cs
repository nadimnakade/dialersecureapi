using System.Security.Cryptography;
using System.Text;

namespace DialerApi.Api.Auth;

public static class DeviceIdentity
{
    public static string Hash(string deviceId) => Convert.ToBase64String(
        SHA256.HashData(Encoding.UTF8.GetBytes(deviceId.Trim())));

    public static bool Matches(string deviceId, string expectedHash)
    {
        var actual = Encoding.UTF8.GetBytes(Hash(deviceId));
        var expected = Encoding.UTF8.GetBytes(expectedHash);
        return actual.Length == expected.Length && CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

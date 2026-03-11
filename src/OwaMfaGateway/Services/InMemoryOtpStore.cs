using System.Security.Cryptography;

namespace OwaMfaGateway.Services;

public sealed class InMemoryOtpStore : IOtpStore
{
    private readonly Dictionary<string, (string Code, DateTime ExpireAt)> _cache = new(StringComparer.OrdinalIgnoreCase);

    public string Issue(string username, int ttlSeconds, int length)
    {
        var max = (int)Math.Pow(10, length);
        var code = RandomNumberGenerator.GetInt32(0, max).ToString($"D{length}");
        _cache[username] = (code, DateTime.UtcNow.AddSeconds(ttlSeconds));
        return code;
    }

    public bool Verify(string username, string otp)
    {
        if (!_cache.TryGetValue(username, out var data))
        {
            return false;
        }

        if (DateTime.UtcNow > data.ExpireAt)
        {
            _cache.Remove(username);
            return false;
        }

        var ok = string.Equals(data.Code, otp, StringComparison.Ordinal);
        if (ok)
        {
            _cache.Remove(username);
        }

        return ok;
    }
}

using System.Security.Cryptography;

namespace OwaMfaGateway.Services;

public sealed class TotpService : ITotpService
{
    public bool Validate(string secret, string code, int stepSeconds = 30, int driftWindows = 1)
    {
        var key = Base32Decode(secret);
        var nowCounter = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / stepSeconds;

        for (var i = -driftWindows; i <= driftWindows; i++)
        {
            var candidate = Compute(key, nowCounter + i);
            if (string.Equals(candidate, code, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string Compute(byte[] key, long counter)
    {
        Span<byte> counterBytes = stackalloc byte[8];
        for (var i = 7; i >= 0; i--)
        {
            counterBytes[i] = (byte)(counter & 0xFF);
            counter >>= 8;
        }

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(counterBytes.ToArray());
        var offset = hash[^1] & 0x0F;
        var binaryCode = ((hash[offset] & 0x7f) << 24)
                         | ((hash[offset + 1] & 0xff) << 16)
                         | ((hash[offset + 2] & 0xff) << 8)
                         | (hash[offset + 3] & 0xff);

        return (binaryCode % 1_000_000).ToString("D6");
    }

    private static byte[] Base32Decode(string input)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = 0;
        var value = 0;
        var output = new List<byte>();

        foreach (var c in input.TrimEnd('=').ToUpperInvariant())
        {
            var idx = alphabet.IndexOf(c);
            if (idx < 0)
            {
                continue;
            }

            value = (value << 5) | idx;
            bits += 5;

            if (bits >= 8)
            {
                output.Add((byte)((value >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }

        return output.ToArray();
    }
}

namespace OwaMfaGateway.Services;

public interface IOtpStore
{
    string Issue(string username, int ttlSeconds, int length);
    bool Verify(string username, string otp);
}

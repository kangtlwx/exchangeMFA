namespace OwaMfaGateway.Services;

public interface ITotpService
{
    bool Validate(string secret, string code, int stepSeconds = 30, int driftWindows = 1);
}

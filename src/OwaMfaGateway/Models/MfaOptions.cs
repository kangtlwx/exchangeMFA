namespace OwaMfaGateway.Models;

public sealed class MfaOptions
{
    public string Issuer { get; set; } = "Exchange OWA";
    public int OtpLength { get; set; } = 6;
    public int OtpTtlSeconds { get; set; } = 300;
    public int MaxRetry { get; set; } = 5;
    public string SmsProvider { get; set; } = "Mock";
}

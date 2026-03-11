namespace OwaMfaGateway.Services;

public sealed class MockSmsSender(ILogger<MockSmsSender> logger) : ISmsSender
{
    public Task SendAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Mock SMS => {PhoneNumber}: {Message}", phoneNumber, message);
        return Task.CompletedTask;
    }
}

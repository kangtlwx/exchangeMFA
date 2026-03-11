namespace OwaMfaGateway.Models;

public sealed record UserMfaProfile(
    string Username,
    string PhoneNumber,
    bool AppBound,
    string? TotpSecret,
    string DeliveryChannel
);

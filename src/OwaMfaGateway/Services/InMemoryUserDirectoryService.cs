using OwaMfaGateway.Models;

namespace OwaMfaGateway.Services;

public sealed class InMemoryUserDirectoryService : IUserDirectoryService
{
    private readonly Dictionary<string, UserMfaProfile> _users = new(StringComparer.OrdinalIgnoreCase)
    {
        ["admin"] = new("admin", "+8613800000000", true, "JBSWY3DPEHPK3PXP", "app"),
        ["helpdesk"] = new("helpdesk", "+8613900000000", false, null, "sms")
    };

    public UserMfaProfile? GetByUsername(string username)
        => _users.TryGetValue(username, out var user) ? user : null;
}

using OwaMfaGateway.Models;

namespace OwaMfaGateway.Services;

public interface IUserDirectoryService
{
    UserMfaProfile? GetByUsername(string username);
}

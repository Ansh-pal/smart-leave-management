using SmartLeaveManagement.API.Models;

namespace SmartLeaveManagement.API.Services
{
    public interface IJwtTokenService
    {
        string GenerateToken(User user);
    }
}

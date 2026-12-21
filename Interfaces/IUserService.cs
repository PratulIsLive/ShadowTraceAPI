using ShadowTraceAPI.DTOs.User;

namespace ShadowTraceAPI.Interfaces;

public interface IUserService
{
    Task<List<UserSummaryResponse>> GetAllAsync();

    Task<bool> UpdateRoleAsync(int userId, string roleName);

    Task<bool> UpdateStatusAsync(int userId, bool isActive);
}
namespace ShadowTraceAPI.Interfaces;

public interface IUserService
{
    Task<bool> UpdateRoleAsync(int userId, string roleName);
}

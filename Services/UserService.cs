using Microsoft.EntityFrameworkCore;
using ShadowTraceAPI.Data;
using ShadowTraceAPI.Enums;
using ShadowTraceAPI.Exceptions;
using ShadowTraceAPI.Interfaces;
using ShadowTraceAPI.DTOs.User;

namespace ShadowTraceAPI.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _context;

    public UserService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<UserSummaryResponse>> GetAllAsync()
    {
        return await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new UserSummaryResponse
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role.ToString(),
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<bool> UpdateRoleAsync(int userId, string roleName)
    {
        if (!Enum.TryParse<Role>(roleName, true, out var role) ||
            !Enum.IsDefined(role) ||
            role == Role.Admin)
        {
            throw new ValidationException(
                "Only Supervisor or Investigator role can be assigned.");
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return false;
        }

        user.Role = role;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UpdateStatusAsync(int userId, bool isActive)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return false;
        }

        user.IsActive = isActive;

        await _context.SaveChangesAsync();

        return true;
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShadowTraceAPI.DTOs.User;
using ShadowTraceAPI.Interfaces;

namespace ShadowTraceAPI.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin,Supervisor")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<ActionResult<List<UserSummaryResponse>>> GetAll()
    {
        var users = await _userService.GetAllAsync();
        return Ok(users);
    }

    [HttpPut("{id:int}/role")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateRole(
        int id,
        UpdateUserRoleRequest request)
    {
        var updated = await _userService.UpdateRoleAsync(
            id, request.Role);

        if (!updated)
        {
            return NotFound(new
            {
                Message = "User not found."
            });
        }

        return Ok(new
        {
            Message = "User role updated successfully."
        });
    }

    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        UpdateUserStatusRequest request)
    {
        var updated = await _userService.UpdateStatusAsync(
            id, request.IsActive);

        if (!updated)
        {
            return NotFound(new
            {
                Message = "User not found."
            });
        }

        return Ok(new
        {
            Message = request.IsActive
                ? "User activated successfully."
                : "User deactivated successfully."
        });
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShadowTraceAPI.DTOs.User;
using ShadowTraceAPI.Interfaces;

namespace ShadowTraceAPI.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpPut("{id:int}/role")]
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
}

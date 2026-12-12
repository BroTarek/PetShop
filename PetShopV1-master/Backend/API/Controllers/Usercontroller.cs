using PetShop.BackendV2.API.Extensions;
using Microsoft.AspNetCore.Mvc;
using PetShop.BackendV2.Application.Services;
using PetShop.BackendV2.Domain.Entities.ViewModels;
using PetShop.BackendV2.Application.ViewModels;
using Microsoft.AspNetCore.Authorization;
using PetShop.BackendV2.Domain.Enums;
using Microsoft.AspNetCore.SignalR;
using PetShop.BackendV2.API.Hubs;
namespace PetShop.BackendV2.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly UserService _userService;
    private readonly IHubContext<AdoptionHub> _hubContext;

    public UserController(UserService userService, IHubContext<AdoptionHub> hubContext)
    {
        _userService = userService;
        _hubContext = hubContext;
    }



    #region User Management

    /// <summary>
    /// Get user by ID
    /// </summary>
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetUserById(string userId)
    {
        try
        {
            var user = await _userService.GetUserByIdAsync(userId);
            
            var response = new UserResponseVM
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role.ToString(),
                AccountStatus = user.AccountStatus.ToString(),
                CreatedAt = user.CreatedAt
            };
            
            return Ok(new { Success = true, User = response });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Error = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }

    /// <summary>
    /// Get user profile with statistics
    /// </summary>
    [HttpGet("{userId}/profile")]
    public async Task<IActionResult> GetUserProfile(string userId)
    {
        try
        {
            var profile = await _userService.GetUserProfileAsync(userId);
            return Ok(new { Success = true, Profile = profile });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Error = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }

    /// <summary>
    /// Update user profile
    /// </summary>
    [Authorize]
    [HttpPut("{userId}/profile")]
    public async Task<IActionResult> UpdateUserProfile(string userId, [FromBody] UpdateUserProfileRequest request)
    {
        if (!User.IsSelfOrAdmin(userId))
            return Forbid();

        try
        {
            var user = await _userService.UpdateUserProfileAsync(userId, request);
            
            return Ok(new
            {
                Success = true,
                Message = "Profile updated successfully",
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Error = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }



    /// <summary>
    /// Delete user account
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("{userId}")]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        try
        {
            await _userService.DeleteUserAsync(userId);
            
            return Ok(new
            {
                Success = true,
                Message = "User account deleted successfully"
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Error = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }

    #endregion

    #region Admin Operations

    /// <summary>
    /// Get all users (Admin only)
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("all")]
    public async Task<IActionResult> GetAllUsers()
    {
        try
        {
            var users = await _userService.GetAllUsersAsync();
            
            var response = users.Select(user => new UserResponseVM
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role.ToString(),
                AccountStatus = user.AccountStatus.ToString(),
                CreatedAt = user.CreatedAt
            });
            
            return Ok(new
            {
                Success = true,
                TotalUsers = response.Count(),
                Users = response
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }

    /// <summary>
    /// Get users by role
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("role/{role}")]
    public async Task<IActionResult> GetUsersByRole(string role)
    {
        try
        {
            if (!Enum.TryParse<Role>(role, true, out var userRole))
                return BadRequest(new { Success = false, Error = "Invalid role" });
            
            var users = await _userService.GetUsersByRoleAsync(userRole);
            
            var response = users.Select(user => new UserResponseVM
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role.ToString(),
                AccountStatus = user.AccountStatus.ToString(),
                CreatedAt = user.CreatedAt
            });
            
            return Ok(new
            {
                Success = true,
                Role = role,
                TotalUsers = response.Count(),
                Users = response
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }

    /// <summary>
    /// Get all pending users (Admin only)
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("pending")]
    public async Task<IActionResult> GetAllPendingUsers()
    {
        try
        {
            var users = await _userService.GetAllPendingUsersAsync();
            
            var response = users.Select(user => new UserResponseVM
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role.ToString(),
                AccountStatus = user.AccountStatus.ToString(),
                CreatedAt = user.CreatedAt
            });
            
            return Ok(new
            {
                Success = true,
                TotalPending = response.Count(),
                Users = response
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }

    /// <summary>
    /// Activate user account (Admin only)
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPut("{userId}/activate")]
    public async Task<IActionResult> ActivateUser(string userId)
    {
        try
        {
            var user = await _userService.UpdateUserStatusAsync(userId, AccountStatus.Approved);
            
            return Ok(new
            {
                Success = true,
                Message = "User account activated successfully",
                UserId = user.Id,
                Status = user.AccountStatus.ToString()
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Error = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }

    /// <summary>
    /// Deactivate user account (Admin only)
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPut("{userId}/deactivate")]
    public async Task<IActionResult> DeactivateUser(string userId)
    {
        try
        {
            var user = await _userService.UpdateUserStatusAsync(userId, AccountStatus.Suspended); // Or Rejected
            
            await _hubContext.Clients.User(userId).SendAsync("ForceLogout", new { message = "Your account has been deactivated by an admin." });
            
            return Ok(new
            {
                Success = true,
                Message = "User account deactivated successfully",
                UserId = user.Id,
                Status = user.AccountStatus.ToString()
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Success = false, Error = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }

    #endregion

    #region Statistics

    /// <summary>
    /// Get total user count
    /// </summary>
    [HttpGet("count")]
    public async Task<IActionResult> GetUserCount()
    {
        try
        {
            var count = await _userService.GetUserCountAsync();
            
            return Ok(new
            {
                Success = true,
                TotalUsers = count
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Error = ex.Message });
        }
    }



    #endregion

}

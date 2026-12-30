using Envygram_API.Data;
using Envygram_API.DTOs.Admin;
using Envygram_API.models;
using Envygram_API.services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Envygram_API.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly EnvygramDbContext _context;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ILogger<AdminController> _logger;



        public AdminController(
     UserManager<User> userManager,
     RoleManager<IdentityRole> roleManager,
     EnvygramDbContext context,
     ICloudinaryService cloudinaryService,
     ILogger<AdminController> logger
     )
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _cloudinaryService = cloudinaryService;
            _logger = logger;
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers(
            int pageNumber = 1,
            int pageSize = 10)
        {
            // Validate pagination parameters
            if (pageNumber < 1 || pageSize < 1)
            {
                return BadRequest("Page number and page size must be greater than zero.");
            }

            // Prevent excessively large requests
            pageSize = Math.Min(pageSize, 100); // sets the cap for the pagesize

            // Get total number of registered users
            var totalUsers = await _userManager.Users.CountAsync();

            // Calculate how many records to skip
            var skip = (pageNumber - 1) * pageSize;

            // Retrieve only the users required for this page
            var users = await _userManager.Users
                .OrderBy(user => user.UserName)
                .Skip(skip)
                .Take(pageSize)
                .Select(user => new UserDto
                {
                    Id = user.Id,
                    Username = user.UserName!,
                    Email = user.Email!,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    ProfilePicture = user.ProfilePicture
                })
                .ToListAsync();


            // Calculate total pages
            var totalPages = (int)Math.Ceiling(
                (double)totalUsers / pageSize
            );

            return Ok(new
            {
                pageNumber,
                pageSize,
                totalUsers,
                totalPages,
                users = users
            });
        }

        [HttpGet("users/{id}")]
        public async Task<IActionResult> GetUserById(string id)
        {
            // Find the user using their ID
            var user = await _userManager.FindByIdAsync(id);

            // Check whether the user exists
            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            // Retrieve the user's assigned roles
            var roles = await _userManager.GetRolesAsync(user);

            // Convert the User entity into a DTO
            var userDto = new AdminUserDetailsDto
            {
                Id = user.Id,
                Username = user.UserName!,
                Email = user.Email!,
                FirstName = user.FirstName,
                LastName = user.LastName,
                ProfilePicture = user.ProfilePicture,
                CoverPicture = user.CoverPicture,
                WorksAt = user.WorksAt,
                RelationshipStatus = user.RelationshipStatus,
                LivesIn = user.LivesIn,
                Country = user.Country,
                Roles = roles
            };

            return Ok(userDto);
        }

        [HttpPut("users/{id}/roles/{role}")]
        public async Task<IActionResult> AssignRole(string id, string role)
        {
            // Only allow these roles to be managed through this endpoint
            var allowedRoles = new[] { "Moderator", "Admin" };

            var selectedRole = allowedRoles.FirstOrDefault(
                r => r.Equals(role, StringComparison.OrdinalIgnoreCase)
            );

            if (selectedRole == null)
            {
                return BadRequest(new
                {
                    message = "Invalid role. Only Moderator and Admin can be assigned."
                });
            }

            // Find the user
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            // Check whether the role exists
            if (!await _roleManager.RoleExistsAsync(selectedRole))
            {
                return BadRequest(new { message = "Role does not exist." });
            }

            // Check whether the user already has the role
            if (await _userManager.IsInRoleAsync(user, selectedRole))
            {
                return BadRequest(new { message = "User already has this role." });
            }

            // Assign the role
            var result = await _userManager.AddToRoleAsync(user, selectedRole);

            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            return Ok(new
            {
                message = $"{user.UserName} has been assigned the {selectedRole} role."
            });
        }

        
        [HttpDelete("users/{id}/roles/{role}")]
        public async Task<IActionResult> RemoveRole(string id, string role)
        {
            var allowedRoles = new[] { "Moderator", "Admin" };

            var selectedRole = allowedRoles.FirstOrDefault(
                r => r.Equals(role, StringComparison.OrdinalIgnoreCase)
            );

            if (selectedRole == null)
            {
                return BadRequest(new { message = "Invalid role." });
            }

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            if (!await _userManager.IsInRoleAsync(user, selectedRole))
            {
                return BadRequest(new { message = "User does not have this role." });
            }

            // Prevent removing the last administrator
            if (selectedRole == "Admin")
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin");

                if (admins.Count <= 1)
                {
                    return BadRequest(new
                    {
                        message = "Cannot remove the last administrator."
                    });
                }
            }

            var result = await _userManager.RemoveFromRoleAsync(user, selectedRole);

            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            return Ok(new
            {
                message = $"{user.UserName} has been removed from the {selectedRole} role."
            });
        }

        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            // 1. Find the user
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound(new { message = "User not found." });

            // Save these IDs before deleting the user.
            var profilePicturePublicId = user.ProfilePicturePublicId;
            var coverPicturePublicId = user.CoverPicturePublicId;

            // 2. Start a database transaction
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // 3. Delete all likes made by this user
                var likes = await _context.PostLikes
                    .Where(l => l.UserId == user.Id)
                    .ToListAsync();

                _context.PostLikes.RemoveRange(likes);

                // 4. Delete all follow relationships involving this user
                var follows = await _context.Follows
                    .Where(f => f.FollowerId == user.Id ||
                                f.FollowingId == user.Id)
                    .ToListAsync();

                _context.Follows.RemoveRange(follows);

                // 5. Preserve the user's posts by removing their ownership
                var posts = await _context.Posts
                    .Where(p => p.UserId == user.Id)
                    .ToListAsync();

                foreach (var post in posts)
                {
                    post.UserId = null;
                    post.User = null;
                }

                // Save the relationship and post changes
                await _context.SaveChangesAsync();

                // 6. Delete the Identity account
                var result = await _userManager.DeleteAsync(user);

                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();

                    return BadRequest(new
                    {
                        message = "Could not delete the user.",
                        errors = result.Errors.Select(e => e.Description)
                    });
                }

                // 7. Commit all database changes
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                //_logger.LogError(ex, "Failed to delete user {UserId}", id);

                return StatusCode(500, new
                {
                    message = "An error occurred while deleting the user."
                });
            }

            // 8. Delete profile and cover images from Cloudinary.
            // These operations happen AFTER the database transaction commits.
            await DeleteCloudinaryImageSafelyAsync(profilePicturePublicId);
            await DeleteCloudinaryImageSafelyAsync(coverPicturePublicId);

            return Ok(new
            {
                message = "User deleted successfully. Their posts have been preserved."
            });
        }

        private async Task DeleteCloudinaryImageSafelyAsync(string? publicId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
                return;

            try
            {
                // Call your existing Cloudinary delete method here.
                // Example, if your service uses this method name:
                await _cloudinaryService.DeleteImageAsync(publicId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Could not delete Cloudinary image {PublicId}",
                    publicId);
            }
        }

    }
}

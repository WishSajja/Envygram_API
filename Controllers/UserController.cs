using Envygram_API.Data;
using Envygram_API.DTOs;
using Envygram_API.models;
using Envygram_API.Repositories.Interfaces;
using Envygram_API.services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Envygram_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly EnvygramDbContext _context;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly IUserRepository _userRepository;

        public UserController(UserManager<User> userManager, ICloudinaryService cloudinaryService, EnvygramDbContext context, SignInManager<User> signInManager, IUserRepository userRepository)
        {
            _userManager = userManager;
            _cloudinaryService = cloudinaryService;
            _context = context;
            _signInManager = signInManager;
            _userRepository = userRepository;
        }

       

        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            var user = await _userManager.GetUserAsync(User); // still needs tokens for this to work

            if (user == null)
                return NotFound();

            return Ok(new
            {
                user.Id,
                user.UserName,
                user.Email,
                user.FirstName,
                user.LastName,
                user.ProfilePicture,
                user.CoverPicture,
            });
        }


        [HttpGet("all")]
        [Authorize]
        public async Task<IActionResult> GetAllUsers()
        {
            var currentUserId = _userManager.GetUserId(User);

            if (currentUserId == null)
                return Unauthorized();

            var users = await _userManager.Users
                .Where(u => u.Id != currentUserId)
                .Select(u => new UserListDto
                {
                    Id = u.Id,
                    UserName = u.UserName!,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    ProfilePicture = u.ProfilePicture,

                    IsFollowedByCurrentUser = _context.Follows.Any(f =>
                        f.FollowerId == currentUserId &&
                        f.FollowingId == u.Id)
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpPatch("update")]
        public async Task<IActionResult> UpdateProfile(
        [FromForm] UpdateRequest request)
        {
            var user = await _userManager.GetUserAsync(User); // still needs tokens for this to work

            if (user == null)
                return NotFound("User not found.");

            // Keep the old image IDs so we can delete replaced images later.
            var oldProfilePictureId = user.ProfilePicturePublicId;
            var oldCoverPictureId = user.CoverPicturePublicId;

            // Track newly uploaded images in case saving to SQL Server fails.
            var newUploadedImageIds = new List<string>();

            try
            {
                // Update text information.
                if (request.FirstName != null)
                    user.FirstName = request.FirstName;

                if (request.LastName != null)
                    user.LastName = request.LastName;

                if (request.RelationshipStatus != null)
                    user.RelationshipStatus = request.RelationshipStatus;

                if (request.LivesIn != null)
                    user.LivesIn = request.LivesIn;

                if (request.WorksAt != null)
                    user.WorksAt = request.WorksAt;

                if (request.Country != null)
                    user.Country = request.Country;
                if (request.Occupation != null)
                    user.Occupation = request.Occupation;

                // Upload profile image.
                if (request.ProfileImage != null)
                {
                    var profileResult = await _cloudinaryService.UploadImageAsync(
                        request.ProfileImage,
                        "profiles"
                    );

                    user.ProfilePicture = profileResult.Url;
                    user.ProfilePicturePublicId = profileResult.PublicId;

                    newUploadedImageIds.Add(profileResult.PublicId);
                }

                // Upload cover image.
                if (request.CoverImage != null)
                {
                    var coverResult = await _cloudinaryService.UploadImageAsync(
                        request.CoverImage,
                        "covers"
                    );

                    user.CoverPicture = coverResult.Url;
                    user.CoverPicturePublicId = coverResult.PublicId;

                    newUploadedImageIds.Add(coverResult.PublicId);
                }

                // Save changes to SQL Server.
                var result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                {
                    foreach (var publicId in newUploadedImageIds)
                    {
                        await _cloudinaryService.DeleteImageAsync(publicId);
                    }

                    return BadRequest(result.Errors);
                }

                // Delete old images only after the database update succeeds.
                if (request.ProfileImage != null &&
                    !string.IsNullOrEmpty(oldProfilePictureId))
                {
                    await _cloudinaryService.DeleteImageAsync(oldProfilePictureId);
                }

                if (request.CoverImage != null &&
                    !string.IsNullOrEmpty(oldCoverPictureId))
                {
                    await _cloudinaryService.DeleteImageAsync(oldCoverPictureId);
                }

                return Ok(new
                {
                    message = "Profile updated successfully",
                    user = new
                    {
                        user.Id,
                        user.UserName,
                        user.Email,
                        user.FirstName,
                        user.LastName,
                        user.ProfilePicture,
                        user.CoverPicture
                    }
                });
            }
            catch (Exception ex)
            {
                // Clean up newly uploaded images if an operation fails.
                foreach (var publicId in newUploadedImageIds)
                {
                    await _cloudinaryService.DeleteImageAsync(publicId);
                }

                return StatusCode(500, new
                {
                    message = "An error occurred while updating your profile.",
                    error = ex.Message
                });
            }
        }


    }
}

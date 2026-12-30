using Envygram_API.Data;
using Envygram_API.models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Envygram_API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FollowController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly EnvygramDbContext _context;

        public FollowController(
            UserManager<User> userManager,
            EnvygramDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }


        // POST: api/follow/{userId}
        [HttpPost("{userId}")]
        public async Task<IActionResult> ToggleFollow(string userId)
        {
            // 1. Get the currently authenticated user
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Unauthorized();

            // 2. Find the user to follow/unfollow
            var userToFollow = await _userManager.FindByIdAsync(userId);

            if (userToFollow == null)
                return NotFound(new { message = "User not found." });

            // 3. Prevent following yourself
            if (currentUser.Id == userToFollow.Id)
                return BadRequest(new { message = "You cannot follow yourself." });

            // 4. Check whether the relationship already exists
            var existingFollow = await _context.Follows.FirstOrDefaultAsync(f =>
                f.FollowerId == currentUser.Id &&
                f.FollowingId == userToFollow.Id);

            // 5. If already following, remove the relationship
            if (existingFollow != null)
            {
                _context.Follows.Remove(existingFollow);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    isFollowing = false,
                    message = "User unfollowed successfully."
                });
            }

            // 6. Otherwise, create the relationship
            var follow = new Follow
            {
                FollowerId = currentUser.Id,
                FollowingId = userToFollow.Id
            };

            _context.Follows.Add(follow);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                isFollowing = true,
                message = "User followed successfully."
            });
        }



        // GET: api/follow/{userId}/followers
        [HttpGet("{userId}/followers")]
        public async Task<IActionResult> GetFollowers(string userId)
        {
            var userExists = await _userManager.FindByIdAsync(userId);

            if (userExists == null)
                return NotFound(new { message = "User not found." });

            var followers = await _context.Follows
                .Where(f => f.FollowingId == userId)
                .Include(f => f.Follower)
                .Select(f => new
                {
                    f.Follower.Id,
                    f.Follower.UserName,
                    f.Follower.FirstName,
                    f.Follower.LastName,
                    f.Follower.ProfilePicture,
                    f.FollowedAt
                })
                .ToListAsync();

            return Ok(followers);
        }

        // GET: api/follow/{userId}/following
        [HttpGet("{userId}/following")]
        public async Task<IActionResult> GetFollowing(string userId)
        {
            var userExists = await _userManager.FindByIdAsync(userId);

            if (userExists == null)
                return NotFound(new { message = "User not found." });

            var following = await _context.Follows
                .Where(f => f.FollowerId == userId)
                .Include(f => f.Following)
                .Select(f => new
                {
                    f.Following.Id,
                    f.Following.UserName,
                    f.Following.FirstName,
                    f.Following.LastName,
                    f.Following.ProfilePicture,
                    f.FollowedAt
                })
                .ToListAsync();

            return Ok(following);
        }

        [HttpGet("{userId}/counts")]
        public async Task<IActionResult> GetFollowCounts(string userId)
        {
            var followersCount = await _context.Follows
                .CountAsync(f => f.FollowingId == userId);

            var followingCount = await _context.Follows
                .CountAsync(f => f.FollowerId == userId);

            return Ok(new
            {
                followersCount,
                followingCount
            });
        }
    }
}

using Azure.Core;
using Envygram_API.Data;
using Envygram_API.DTOs;
using Envygram_API.Idempotency;
using Envygram_API.models;
using Envygram_API.Repositories.Interfaces;
using Envygram_API.services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Envygram_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PostsController : ControllerBase
    {
        private readonly EnvygramDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ILogger<PostsController> _logger;
        private readonly IIdempotencyService _idempotencyService;
        private readonly IPostRepository _postRepository;


        public PostsController(
            EnvygramDbContext context,
            UserManager<User> userManager,
            ICloudinaryService cloudinaryService,
            ILogger<PostsController> logger,
            IIdempotencyService idempotencyService,
            IPostRepository postRepository
            )
        {
            _context = context;
            _userManager = userManager;
            _cloudinaryService = cloudinaryService;
            _logger = logger;
            _idempotencyService = idempotencyService;
            _postRepository = postRepository;
        }

        // GET: api/posts
        [HttpGet("getposts")]
        public async Task<IActionResult> GetPosts(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            if (page < 1)
                return BadRequest("Page must be at least 1.");

            // Limit how many posts can be requested at once
            pageSize = Math.Clamp(pageSize, 1, 50);

            var currentUserId = _userManager.GetUserId(User);

            var totalCount = await _context.Posts.CountAsync();

            var posts = await _postRepository.fetchPosts(page, pageSize, currentUserId);

            var response = new PostFeedDto
            {
                Posts = posts,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(
                    totalCount / (double)pageSize)
            };

            return Ok(response);
        }

        [HttpGet("getpersonalposts")]
        public async Task<IActionResult> GetUserPosts()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            var currentUserId = _userManager.GetUserId(User);

            var posts = await _postRepository.fetchPersonalPosts(currentUserId);

            return Ok(posts);
        }

        // GET: api/posts/getpostcount
        [HttpGet("getpostcount")]
        public async Task<IActionResult> GetPostCount()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return Unauthorized();

            var postCount = await _context.Posts.CountAsync(p => p.UserId == userId);

            return Ok(postCount);
        }


        [HttpPost("createpost")]
        public async Task<IActionResult> CreatePost(
    [FromForm] CreatePostRequest request)
        {
            // 1. Get authenticated user.
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            // 2. Get and validate the idempotency key.
            var idempotencyKey =
                Request.Headers["Idempotency-Key"].ToString();

            if (string.IsNullOrWhiteSpace(idempotencyKey) ||
                idempotencyKey.Length > 128)
            {
                return BadRequest(new
                {
                    message = "A valid Idempotency-Key header is required."
                });
            }

            // 3. Normalize the description.
            var description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim();

            var hasImage = request.Image != null &&
                           request.Image.Length > 0;

            // 4. Validate the post.
            if (description == null && !hasImage)
            {
                return BadRequest(new
                {
                    message = "A post must contain text or an image."
                });
            }
            // 5. Calculate the request fingerprint.

            string? imageHash = null;

            if (hasImage)
            {
                await using var stream = request.Image!.OpenReadStream();

                using var sha256 = SHA256.Create();

                var imageHashBytes = await sha256.ComputeHashAsync(stream);

                imageHash = Convert.ToHexString(imageHashBytes);
            }

            var requestPayload = JsonSerializer.Serialize(new
            {
                Description = description,
                ImageHash = imageHash
            });

            var requestHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(requestPayload))
            );

            string? imagePublicId = null;

            try
            {
                // 6. Execute through the idempotency service.
                var result = await _idempotencyService.ExecuteAsync(
                    userId: user.Id,
                    operation: "CreatePost",
                    key: idempotencyKey,
                    requestHash: requestHash,

                    action: async () =>
                    {
                        string? imageUrl = null;

                        // Upload image only for a new request.
                        if (hasImage)
                        {
                            var uploadResult =
                                await _cloudinaryService.UploadImageAsync(
                                    request.Image!,
                                    "envygram/posts"
                                );

                            imageUrl = uploadResult.Url;
                            imagePublicId = uploadResult.PublicId;
                        }

                        // Create post.
                        var post = new Post
                        {
                            UserId = user.Id,
                            Description = description,
                            ImageUrl = imageUrl,
                            ImagePublicId = imagePublicId,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };

                        _context.Posts.Add(post);

                        await _context.SaveChangesAsync();

                        // Return the original response structure.
                        return new PostDto
                        {
                            Id = post.Id,
                            Description = post.Description,
                            ImageUrl = post.ImageUrl,
                            CreatedAt = post.CreatedAt,
                            UpdatedAt = post.UpdatedAt,

                            Author = new PostAuthorDto
                            {
                                Id = user.Id,
                                UserName = user.UserName ?? "Unknown",
                                ProfilePicture = user.ProfilePicture
                            },

                            LikesCount = 0,
                            IsLikedByCurrentUser = false
                        };
                    },

                    successStatusCode: StatusCodes.Status201Created
                );

                return StatusCode(result.StatusCode, result.Response);
            }
            catch (IdempotencyKeyConflictException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                await _cloudinaryService.DeleteImageAsync(imagePublicId);

                return BadRequest(new { message = ex.Message });
            }
            catch (Exception)
            {
                await _cloudinaryService.DeleteImageAsync(imagePublicId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message = "An error occurred while creating the post."
                    }
                );
            }
        }


        [HttpPost("{postId:int}/like")]
        public async Task<IActionResult> ToggleLike(int postId)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return Unauthorized();

            var postExists = await _context.Posts
                .AnyAsync(p => p.Id == postId);

            if (!postExists)
                return NotFound("Post not found.");

            var existingLike = await _context.PostLikes
                .FirstOrDefaultAsync(l =>
                    l.PostId == postId && l.UserId == userId);

            bool isLiked;

            if (existingLike != null)
            {
                // User already liked the post: remove the like.
                _context.PostLikes.Remove(existingLike);
                isLiked = false;
            }
            else
            {
                // User hasn't liked the post: create a like.
                var like = new PostLike
                {
                    PostId = postId,
                    UserId = userId,
                    LikedAt = DateTime.UtcNow
                };

                _context.PostLikes.Add(like);
                isLiked = true;
            }

            await _context.SaveChangesAsync();

            var likesCount = await _context.PostLikes
                .CountAsync(l => l.PostId == postId);

            return Ok(new
            {
                isLikedByCurrentUser = isLiked,
                likesCount = likesCount
            });
        }


        [HttpPut("{postId:int}/update")]
        public async Task<IActionResult> UpdatePost(
            int postId,
            [FromForm] UpdatePostRequest request)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return Unauthorized();

            var post = await _context.Posts
                .FirstOrDefaultAsync(p => p.Id == postId);

            if (post == null)
                return NotFound("Post not found.");

            // Only the author can edit this post.
            if (post.UserId != userId)
                return Forbid();

            if (request.Image != null && request.RemoveImage)
                return BadRequest("You cannot upload and remove an image simultaneously.");

            var newDescription = string.IsNullOrWhiteSpace(request.Description)
                    ? post.Description
                    : request.Description.Trim();

            var willHaveImage = request.Image != null ||
                                (!request.RemoveImage &&
                                 !string.IsNullOrEmpty(post.ImageUrl));

            if (newDescription == null && !willHaveImage)
                return BadRequest("A post must contain text or an image.");

            var oldImagePublicId = post.ImagePublicId;
            string? newImagePublicId = null;

            try
            {
                // Update description.
                post.Description = newDescription;

                // Remove existing image if requested.
                if (request.RemoveImage)
                {
                    post.ImageUrl = null;
                    post.ImagePublicId = null;
                }

                // Upload replacement image if provided.
                if (request.Image != null)
                {
                    var uploadResult = await _cloudinaryService.UploadImageAsync(
                        request.Image,
                        "Posts"
                    );

                    newImagePublicId = uploadResult.PublicId;

                    post.ImageUrl = uploadResult.Url;
                    post.ImagePublicId = uploadResult.PublicId;
                }

                post.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                // Delete the old image only after the database update succeeds.
                if (!string.IsNullOrEmpty(oldImagePublicId) &&
                    oldImagePublicId != post.ImagePublicId)
                {
                    await _cloudinaryService.DeleteImageAsync(oldImagePublicId);
                }

                return Ok("Post updated successfully.");
            }
            catch (ArgumentException ex)
            {
                if (!string.IsNullOrEmpty(newImagePublicId))
                    await _cloudinaryService.DeleteImageAsync(newImagePublicId);

                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(newImagePublicId))
                    await _cloudinaryService.DeleteImageAsync(newImagePublicId);

                _logger.LogError(ex, "Failed to update post {PostId}", postId);

                return StatusCode(500, "An error occurred while updating the post.");
            }
        }

        [HttpDelete("{postId:int}/delete")]
        public async Task<IActionResult> DeletePost(int postId)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return Unauthorized();

            var post = await _context.Posts
                .FirstOrDefaultAsync(p => p.Id == postId);

            if (post == null)
                return NotFound("Post not found.");

            // Only the author can delete this post.
            if (post.UserId != userId)
                return Forbid();

            var imagePublicId = post.ImagePublicId;

            _context.Posts.Remove(post);

            await _context.SaveChangesAsync();

            // Delete the Cloudinary image after deleting the database record.
            if (!string.IsNullOrEmpty(imagePublicId))
                await _cloudinaryService.DeleteImageAsync(imagePublicId);

            return Ok("Post deleted successfully.");
        }
    }
}


using Envygram_API.Data;
using Envygram_API.DTOs;
using Envygram_API.Exceptions;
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
    public class CommentController : ControllerBase
    {
        private readonly EnvygramDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IIdempotencyService _idempotencyService;
        private readonly ICommentRepository _commentRepository;

        public CommentController(
         EnvygramDbContext context,
         UserManager<User> userManager,
         IIdempotencyService idempotencyService,
         ICommentRepository commentRepository
         )
        {
            _context = context;
            _userManager = userManager;
            _idempotencyService = idempotencyService;
            _commentRepository = commentRepository;
        }

        [HttpGet("post/{postId:int}/comments")]
        public async Task<IActionResult> GetComments(int postId)
        {
            var postExists = await _context.Posts
                .AnyAsync(p => p.Id == postId);

            if (!postExists)
            {
                return NotFound(new { message = "Post not found." });
            }

            var comments = await _commentRepository.fetchComments(postId);

            return Ok(comments);
        }

        // CREATE COMMENT
        [HttpPost("{postId:int}/createcomment")]
        public async Task<IActionResult> CreateComment(
            int postId,
            [FromBody] CreateCommentRequest request)
        {
            // 1. Identify the authenticated user.
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            // 2. Validate the comment.
            if (string.IsNullOrWhiteSpace(request.CommentMessage))
            {
                return BadRequest(new
                {
                    message = "Comment cannot be empty."
                });
            }

            var commentMessage = request.CommentMessage.Trim();

            // 3. Read the idempotency key from the request header.
            var idempotencyKey =
                Request.Headers["Idempotency-Key"].ToString();

            if (string.IsNullOrWhiteSpace(idempotencyKey))
            {
                return BadRequest(new
                {
                    message = "Idempotency-Key header is required."
                });
            }

            if (idempotencyKey.Length > 128)
            {
                return BadRequest(new
                {
                    message = "Idempotency key is too long."
                });
            }

            // 4. Generate a request fingerprint.
            // Include postId so that different posts produce different hashes.
            var requestPayload = JsonSerializer.Serialize(new
            {
                PostId = postId,
                CommentMessage = commentMessage
            });

            var requestHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(requestPayload))
            );

            try
            {
                // 5. Execute through the idempotency service.
                var result = await _idempotencyService.ExecuteAsync(
                    userId: user.Id,
                    operation: "CreateComment",
                    key: idempotencyKey,
                    requestHash: requestHash,

                    action: async () =>
                    {
                        // This validation runs only for a new request.
                        // A duplicate request receives its original response.
                        var postExists = await _context.Posts
                            .AnyAsync(p => p.Id == postId);

                        if (!postExists)
                            throw new PostNotFoundException();

                        var comment = new Comment
                        {
                            Content = commentMessage,
                            PostId = postId,
                            UserId = user.Id
                        };

                        _context.Comments.Add(comment);

                        await _context.SaveChangesAsync();

                        // Build the original response.
                        return new CommentRespose
                        {
                            Id = comment.Id,
                            Content = comment.Content,
                            CommentedAt = comment.CommentedAt,
                            UpdatedAt = comment.UpdatedAt,
                            UserId = user.Id,
                            UserName = user.UserName,
                            ProfilePicture = user.ProfilePicture
                        };
                    },

                    successStatusCode: StatusCodes.Status201Created
                );

                // 6. Return the original or newly created response.
                return StatusCode(
                    result.StatusCode,
                    result.Response
                );
            }
            catch (IdempotencyKeyConflictException ex)
            {
                return Conflict(new
                {
                    message = ex.Message
                });
            }
            catch (PostNotFoundException)
            {
                return NotFound(new
                {
                    message = "Post not found."
                });
            }
        }


        // UPDATE COMMENT
        //[HttpPut("{commentId:int}")]
        //public async Task<IActionResult> UpdateComment(
        //    int commentId,
        //    [FromBody] UpdateCommentRequest request)
        //{
        //    var user = await _userManager.GetUserAsync(User);

        //    if (user == null)
        //        return Unauthorized();

        //    var comment = await _context.Comments
        //        .FirstOrDefaultAsync(c => c.Id == commentId);

        //    if (comment == null)
        //        return NotFound(new { message = "Comment not found." });

        //    if (comment.UserId != user.Id)
        //        return Forbid();

        //    if (string.IsNullOrWhiteSpace(request.Content))
        //        return BadRequest(new { message = "Comment cannot be empty." });

        //    comment.Content = request.Content.Trim();
        //    comment.UpdatedAt = DateTime.UtcNow;

        //    await _context.SaveChangesAsync();

        //    return Ok(new
        //    {
        //        message = "Comment updated successfully."
        //    });
        //}

        // DELETE COMMENT
        [HttpDelete("{commentId:int}/delete")]
        public async Task<IActionResult> DeleteComment(int commentId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Unauthorized();

            var comment = await _context.Comments
                .FirstOrDefaultAsync(c => c.Id == commentId);

            if (comment == null)
                return NotFound(new { message = "Comment not found." });

            var canDelete = user.Id == comment.UserId || User.IsInRole("Admin") || User.IsInRole("Moderator");
                
            if (!canDelete)
                return Forbid("You do not have the required permission to delete this comment");

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Comment deleted successfully."
            });
        }
    }
    
}

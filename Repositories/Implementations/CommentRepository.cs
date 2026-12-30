using Envygram_API.Data;
using Envygram_API.DTOs;
using Envygram_API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Envygram_API.Repositories.Implementations
{
    public class CommentRepository : ICommentRepository
    {
        private readonly EnvygramDbContext _context;

        public CommentRepository(EnvygramDbContext context)
        {
            _context = context;
        }
        public async Task<List<CommentRespose>> fetchComments(int postId)
        {
            return await _context.Comments
                .Where(c => c.PostId == postId)
                .OrderBy(c => c.CommentedAt)
                .Select(c => new CommentRespose
                {
                    Id = c.Id,
                    Content = c.Content,
                    CommentedAt = c.CommentedAt,
                    UpdatedAt = c.UpdatedAt,
                    UserId = c.UserId,
                    UserName = c.User != null
                        ? c.User.UserName!
                        : "Deleted user",
                    ProfilePicture = c.User != null
                        ? c.User.ProfilePicture
                        : null
                })
                .ToListAsync();
        }

    }
}

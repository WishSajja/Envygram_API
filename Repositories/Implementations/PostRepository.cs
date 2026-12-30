using Envygram_API.Data;
using Envygram_API.DTOs;
using Envygram_API.Repositories.Interfaces;
using Envygram_API.services;
using Microsoft.EntityFrameworkCore;

namespace Envygram_API.Repositories.Implementations
{
    public class PostRepository : IPostRepository
    {
        private readonly EnvygramDbContext _context;
        private readonly ICloudinaryService _cloudinaryService;

        public PostRepository(EnvygramDbContext context, ICloudinaryService cloudinaryService)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
        }

        public async Task<List<PostDto>> fetchPosts(int page, int pageSize, string currentUserId)
        {
            return await _context.Posts
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new PostDto
                {
                    Id = p.Id,
                    Description = p.Description,
                    ImageUrl = p.ImageUrl,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,

                    Author = p.User == null ? null : new PostAuthorDto
                    {
                        Id = p.User.Id,
                        UserName = p.User.UserName ?? "Unknown",
                        ProfilePicture = p.User.ProfilePicture
                    },

                    LikesCount = p.Likes.Count(),

                    IsLikedByCurrentUser = p.Likes.Any(
                        l => l.UserId == currentUserId)
                })
                .ToListAsync();
        }

        public async Task<List<PostDto>> fetchPersonalPosts(string currentUserId)
        {
            return await _context.Posts
                .AsNoTracking()
                .Where(p => p.UserId == currentUserId)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PostDto
                {
                    Id = p.Id,
                    Description = p.Description,
                    ImageUrl = p.ImageUrl,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,

                    Author = p.User == null ? null : new PostAuthorDto
                    {
                        Id = p.User.Id,
                        UserName = p.User.UserName!,
                        ProfilePicture = p.User.ProfilePicture
                    },

                    LikesCount = p.Likes.Count(),

                    IsLikedByCurrentUser = currentUserId != null &&
                        p.Likes.Any(l => l.UserId == currentUserId)
                })
                .ToListAsync();
        }

    }
}

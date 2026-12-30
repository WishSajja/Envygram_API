using Envygram_API.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Envygram_API.Repositories.Interfaces
{
    public interface IPostRepository
    {
        public Task<List<PostDto>> fetchPosts(int page, int pageSize, string currentUserId);
        public Task<List<PostDto>> fetchPersonalPosts(string currentUserId);
    }
}

using Envygram_API.DTOs;
using Envygram_API.models;

namespace Envygram_API.Repositories.Interfaces
{
    public interface ICommentRepository
    {
        public Task<List<CommentRespose>> fetchComments(int postId);

    }
}

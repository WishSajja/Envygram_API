using Envygram_API.DTOs;

namespace Envygram_API.Repositories.Interfaces
{
    public interface IUserRepository
    {
        public Task<List<UserListDto>> fetchAllUsers(string currentUserId);

    }
}

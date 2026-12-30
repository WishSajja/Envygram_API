using Envygram_API.Data;
using Envygram_API.DTOs;
using Envygram_API.models;
using Envygram_API.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Envygram_API.Repositories.Implementations
{
    public class UserRepository : IUserRepository
    {
        private readonly EnvygramDbContext _context;
        private readonly UserManager<User> _userManager;


        public UserRepository(EnvygramDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        public async Task<List<UserListDto>> fetchAllUsers(string currentUserId)
        {
            return await _userManager.Users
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
        }
    }
}

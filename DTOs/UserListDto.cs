namespace Envygram_API.DTOs
{
    public class UserListDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? ProfilePicture { get; set; }
        public bool IsFollowedByCurrentUser { get; set; }
    }
}

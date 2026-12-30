namespace Envygram_API.DTOs.Admin
{
    public class UserDto
    {
        public string Id { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string? ProfilePicture { get; set; }

        //public DateTimeOffset? CreatedAt { get; set; }
    }
}

namespace Envygram_API.DTOs
{
    public class UserProfileDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
        public string? CoverPicture { get; set; }
        public string? WorksAt { get; set; }
        public string? RelationshipStatus { get; set; }
        public string? LivesIn { get; set; }
        public string? Country { get; set; }
        public string? Occupation { get; set; }

    }
}

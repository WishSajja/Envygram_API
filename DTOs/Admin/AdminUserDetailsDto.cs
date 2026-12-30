namespace Envygram_API.DTOs.Admin
{
    public class AdminUserDetailsDto
    {
        public string Id { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string? ProfilePicture { get; set; }

        public string? CoverPicture { get; set; }

        public string? About { get; set; }

        public string? WorksAt { get; set; }

        public string? RelationshipStatus { get; set; }

        public string? LivesIn { get; set; }

        public string? Country { get; set; }

        public IList<string> Roles { get; set; } = new List<string>();
    }
}

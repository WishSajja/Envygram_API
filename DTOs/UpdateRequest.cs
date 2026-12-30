namespace Envygram_API.DTOs
{
    public class UpdateRequest
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? WorksAt { get; set; }
        public string? RelationshipStatus { get; set; }
        public string? LivesIn { get; set; }
        public string? Country { get; set; }
        public string? Occupation { get; set; }

        public IFormFile? ProfileImage { get; set; }
        public IFormFile? CoverImage { get; set; }

    }
}

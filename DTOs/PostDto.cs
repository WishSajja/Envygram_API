namespace Envygram_API.DTOs
{
    public class PostAuthorDto
    {
        public string? Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
    }

    public class PostDto
    {
        public int Id { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        // Null when the original author deleted their account
        public PostAuthorDto? Author { get; set; }

        public int LikesCount { get; set; }
        public bool IsLikedByCurrentUser { get; set; }
    }

   
}

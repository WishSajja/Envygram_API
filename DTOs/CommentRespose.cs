namespace Envygram_API.DTOs
{
    public class CommentRespose
    {
        public int Id { get; set; }

        public string Content { get; set; } = string.Empty;

        public DateTime CommentedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public string? UserId { get; set; }

        public string? UserName { get; set; }

        public string? ProfilePicture { get; set; }
    }
}

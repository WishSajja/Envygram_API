namespace Envygram_API.models
{
    public class Comment
    {
        public int Id { get; set; }
        public string? UserId { get; set; }
        public User? User { get; set; }
        public int PostId { get; set; }
        public Post Post { get; set; } = null!;
        public string Content{ get; set; }
        public DateTime CommentedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; }

    }
}

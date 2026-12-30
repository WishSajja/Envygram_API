namespace Envygram_API.models
{
    public class Post
    {
        public int Id { get; set; }

        // The user who created this post
        public string? UserId { get; set; } = string.Empty;
        public User? User { get; set; } = null!;

        // Post content
        public string? Description { get; set; }

        // Image stored in Cloudinary
        public string? ImageUrl { get; set; }
        public string? ImagePublicId { get; set; }

        // Post timestamps
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Users who liked this post
        public ICollection<PostLike> Likes { get; set; }
            = new List<PostLike>();
        public ICollection<Comment> Comments { get; set; }
            = new List<Comment>();
        
    }
}

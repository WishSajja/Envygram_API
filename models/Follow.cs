namespace Envygram_API.models
{
    public class Follow
    {
        public string FollowerId { get; set; } = string.Empty;

        public User Follower { get; set; } = null!;

        public string FollowingId { get; set; } = string.Empty;

        public User Following { get; set; } = null!;

        public DateTime FollowedAt { get; set; } = DateTime.UtcNow;
    }
}

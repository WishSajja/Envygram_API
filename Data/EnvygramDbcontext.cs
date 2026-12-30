using Envygram_API.Idempotency;
using Envygram_API.models;
using Envygram_API.models.Chatmodels;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Envygram_API.Data
{
    public class EnvygramDbContext : IdentityDbContext<User>
    {
        public EnvygramDbContext(
            DbContextOptions<EnvygramDbContext> options)
            : base(options)
        {
        }

        // Database tables
        public DbSet<Follow> Follows => Set<Follow>();
        public DbSet<Post> Posts => Set<Post>();
        public DbSet<PostLike> PostLikes => Set<PostLike>();
        public DbSet<Comment> Comments => Set<Comment>();
        public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; }

        public DbSet<Conversation> Conversations { get; set; }
        public DbSet<ConversationParticipant> ConversationParticipants { get; set; }
        public DbSet<Message> Messages { get; set; }



        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // =========================
            // FOLLOW RELATIONSHIPS
            // =========================

            builder.Entity<Follow>()
                .HasKey(f => new { f.FollowerId, f.FollowingId });

            builder.Entity<Follow>()
                .HasOne(f => f.Follower)
                .WithMany(u => u.Following)
                .HasForeignKey(f => f.FollowerId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Follow>()
                .HasOne(f => f.Following)
                .WithMany(u => u.Followers)
                .HasForeignKey(f => f.FollowingId)
                .OnDelete(DeleteBehavior.NoAction);


            // =========================
            // POST RELATIONSHIP
            // =========================

            builder.Entity<Post>()
                .HasOne(p => p.User)
                .WithMany(u => u.Posts)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.SetNull);


            // =========================
            // POST LIKE RELATIONSHIPS
            // =========================

            // A user can like a particular post only once
            builder.Entity<PostLike>()
                .HasKey(pl => new { pl.PostId, pl.UserId });

            // Deleting a post deletes its likes
            builder.Entity<PostLike>()
                .HasOne(pl => pl.Post)
                .WithMany(p => p.Likes)
                .HasForeignKey(pl => pl.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            // Deleting a user deletes the likes they made
            builder.Entity<PostLike>()
                .HasOne(pl => pl.User)
                .WithMany(u => u.LikedPosts)
                .HasForeignKey(pl => pl.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // comment relationship
            builder.Entity<Comment>()
                .HasKey(pl=> pl.Id);

            // Deleting a post deletes its comments
            builder.Entity<Comment>()
                .HasOne(pl => pl.Post)
                .WithMany(p => p.Comments)
                .HasForeignKey(pl => pl.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            // Deleting a user deletes until their comments are handled
            builder.Entity<Comment>()
                .HasOne(pl => pl.User)
                .WithMany(u => u.Comments)
                .HasForeignKey(pl => pl.UserId)
                .OnDelete(DeleteBehavior.SetNull);


            builder.Entity<IdempotencyRecord>(entity =>
            {
                entity.HasKey(r => r.Id);

                entity.Property(r => r.UserId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.Property(r => r.Operation)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(r => r.Key)
                    .IsRequired()
                    .HasMaxLength(128);

                entity.Property(r => r.RequestHash)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.Property(r => r.ResponseJson)
                    .IsRequired();

                entity.Property(r => r.StatusCode)
                    .IsRequired();

                entity.Property(r => r.CreatedAt)
                    .IsRequired();

                entity.Property(r => r.ExpiresAt)
                    .IsRequired();

                // One key per user per operation.
                entity.HasIndex(r => new
                {
                    r.UserId,
                    r.Operation,
                    r.Key
                })
                .IsUnique();

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(r => r.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // chat relationships
            builder.Entity<ConversationParticipant>()
                .HasKey(cp => new { cp.ConversationId, cp.UserId });

            builder.Entity<ConversationParticipant>()
                .HasOne(cp => cp.Conversation)
                .WithMany(c => c.Participants)
                .HasForeignKey(cp => cp.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ConversationParticipant>()
                .HasOne(u => u.User)
                .WithMany()
                .HasForeignKey(u => u.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Message>()
                .HasKey(m => m.Id);

            builder.Entity<Message>()
                .HasOne(m => m.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.NoAction);
            builder.Entity<Message>()
                .HasIndex(m => new
                {
                    m.ConversationId,
                    m.SentAt
                });

            builder.Entity<Message>()
                .HasIndex(m => m.SenderId);

            builder.Entity<ConversationParticipant>()
                .HasIndex(cp => cp.UserId);

        }
    }
}

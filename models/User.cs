using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Envygram_API.models
{
    public class User:IdentityUser
    {
        [Required]
        public string FirstName { get; set; }
        [Required]
        public string LastName { get; set; }

        public bool? IsAdmin { get; set; } = false;
        public string? ProfilePicture { get; set; }
        public string? ProfilePicturePublicId { get; set; }
        public string? CoverPicture { get; set; }
        public string? CoverPicturePublicId { get; set; }
        public string? LivesIn { get; set; }
        public string? WorksAt { get; set; }
        public string? RelationshipStatus { get; set; }
        public string? Country { get; set; }
        public string? Occupation { get; set; }

       
        public ICollection<Follow> Following { get; set; } = new List<Follow>();

        public ICollection<Follow> Followers { get; set; } = new List<Follow>();


        public ICollection<Post> Posts { get; set; }
            = new List<Post>();

        public ICollection<PostLike> LikedPosts { get; set; }
            = new List<PostLike>();

        public ICollection<Comment> Comments { get; set; }
            = new List<Comment>();


    }
}

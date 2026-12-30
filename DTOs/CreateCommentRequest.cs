using System.ComponentModel.DataAnnotations;

namespace Envygram_API.DTOs
{
    public class CreateCommentRequest
    {

        [Required]
        [MaxLength(1000)]
        public string CommentMessage { get; set; }

    }
}

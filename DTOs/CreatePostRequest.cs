using System.ComponentModel.DataAnnotations;

namespace Envygram_API.DTOs
{
    public class CreatePostRequest
    {
        [MaxLength(2000)]
        public string? Description { get; set; }

        public IFormFile? Image { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;

namespace Envygram_API.DTOs.ChatDTOs
{
    public class SendMessageRequest
    {
        [Required]
        [MaxLength(4000)]
        public string Content { get; set; } = string.Empty;
    }
}

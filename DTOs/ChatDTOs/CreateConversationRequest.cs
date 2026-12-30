using System.ComponentModel.DataAnnotations;

namespace Envygram_API.DTOs.ChatDTOs
{
    public class CreateConversationRequest
    {
        [Required]
        public string OtherUserId { get; set; } = string.Empty;
    }
}

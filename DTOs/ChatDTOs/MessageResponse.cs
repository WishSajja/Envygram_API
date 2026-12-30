namespace Envygram_API.DTOs.ChatDTOs
{
    public class MessageResponse
    {
        public int Id { get; set; }

        public int ConversationId { get; set; }

        public string Content { get; set; } = string.Empty;

        public string SenderId { get; set; } = string.Empty;

        public string SenderUserName { get; set; } = string.Empty;

        public string? SenderProfilePicture { get; set; }

        public DateTime SentAt { get; set; }

        public DateTime? EditedAt { get; set; }
    }
}

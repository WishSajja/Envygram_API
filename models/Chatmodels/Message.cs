using Microsoft.VisualBasic;

namespace Envygram_API.models.Chatmodels
{
    public class Message
    {
        public int Id { get; set; }

        public string Content { get; set; } = string.Empty;

        public DateTime SentAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? EditedAt { get; set; }

        public int ConversationId { get; set; }
        public Conversation Conversation { get; set; } = null!;

        public string SenderId { get; set; } = string.Empty;
        public User Sender { get; set; } = null!;
    }
}

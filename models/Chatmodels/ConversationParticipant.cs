using Microsoft.VisualBasic;

namespace Envygram_API.models.Chatmodels
{
    public class ConversationParticipant
    {
        public int ConversationId { get; set; }
        public Conversation Conversation { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;
        public User User { get; set; } = null!;

        public DateTime JoinedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? LastReadAt { get; set; }
    }
}

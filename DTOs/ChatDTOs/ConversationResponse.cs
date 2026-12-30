namespace Envygram_API.DTOs.ChatDTOs
{
    public class ConversationResponse
    {
        public int Id { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public IEnumerable<ConversationParticipantResponse>
            Participants
        { get; set; } = new List<ConversationParticipantResponse>();

        public LastMessageResponse? LastMessage { get; set; }

        public int UnreadCount { get; set; }
    }

    public class ConversationParticipantResponse
    {
        public string UserId { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;

        public string? ProfilePicture { get; set; }
    }

    public class LastMessageResponse
    {
        public int Id { get; set; }

        public string Content { get; set; } = string.Empty;

        public string SenderId { get; set; } = string.Empty;

        public DateTime SentAt { get; set; }
    }


}

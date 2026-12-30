namespace Envygram_API.DTOs.ChatDTOs
{
    public class MessagePageResponse
    {
        public IEnumerable<MessageResponse> Messages { get; set; }
            = new List<MessageResponse>();

        public int Page { get; set; }

        public int PageSize { get; set; }

        public int TotalCount { get; set; }

        public int TotalPages { get; set; }
    }
}

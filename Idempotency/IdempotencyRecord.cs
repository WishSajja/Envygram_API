namespace Envygram_API.Idempotency
{

    public class IdempotencyRecord
    {
        public int Id { get; set; }

        // The authenticated user who owns this request.
        public string UserId { get; set; } = string.Empty;

        // Identifies the operation, e.g. CreateComment.
        public string Operation { get; set; } = string.Empty;

        // Supplied by the client through the Idempotency-Key header.
        public string Key { get; set; } = string.Empty;

        // SHA256 hash of the request payload.
        public string RequestHash { get; set; } = string.Empty;

        // Original HTTP response.
        public string ResponseJson { get; set; } = string.Empty;

        public int StatusCode { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime ExpiresAt { get; set; }
    }

}

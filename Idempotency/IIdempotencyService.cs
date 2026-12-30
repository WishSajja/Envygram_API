namespace Envygram_API.Idempotency
{
    public interface IIdempotencyService
    {
        Task<IdempotencyResult<T>> ExecuteAsync<T>(
            string userId,
            string operation,
            string key,
            string requestHash,
            Func<Task<T>> action,
            int successStatusCode = StatusCodes.Status200OK);
    }

    public class IdempotencyResult<T>
    {
        public T? Response { get; set; }

        public int StatusCode { get; set; }

        public bool IsReplay { get; set; }
    }
}

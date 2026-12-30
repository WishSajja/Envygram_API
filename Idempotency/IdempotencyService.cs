using Envygram_API.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Data;

namespace Envygram_API.Idempotency
{
    public class IdempotencyService : IIdempotencyService
    {
        private readonly EnvygramDbContext _context;

        private static readonly JsonSerializerOptions JsonOptions =
            new(JsonSerializerDefaults.Web);

        public IdempotencyService(EnvygramDbContext context)
        {
            _context = context;
        }

        public async Task<IdempotencyResult<T>> ExecuteAsync<T>(
            string userId,
            string operation,
            string key,
            string requestHash,
            Func<Task<T>> action,
            int successStatusCode = StatusCodes.Status200OK)
        {
            // Serializable isolation coordinates concurrent requests
            // using the same user, operation and idempotency key.
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var existingRecord = await _context.IdempotencyRecords
                    .SingleOrDefaultAsync(r =>
                        r.UserId == userId &&
                        r.Operation == operation &&
                        r.Key == key);

                if (existingRecord != null)
                {
                    // Allow reuse after expiration.
                    if (existingRecord.ExpiresAt <= DateTime.UtcNow)
                    {
                        _context.IdempotencyRecords.Remove(existingRecord);
                    }
                    else
                    {
                        // Same key, different request body.
                        if (existingRecord.RequestHash != requestHash)
                        {
                            throw new IdempotencyKeyConflictException(
                                "This idempotency key has already been used " +
                                "with a different request.");
                        }

                        // Same request: replay the original response.
                        var previousResponse =
                            JsonSerializer.Deserialize<T>(
                                existingRecord.ResponseJson,
                                JsonOptions);

                        await transaction.CommitAsync();

                        return new IdempotencyResult<T>
                        {
                            Response = previousResponse,
                            StatusCode = existingRecord.StatusCode,
                            IsReplay = true
                        };
                    }
                }

                // Execute the actual business operation.
                var response = await action();

                // Save the original response for future retries.
                var responseJson = JsonSerializer.Serialize(
                    response,
                    JsonOptions);

                var record = new IdempotencyRecord
                {
                    UserId = userId,
                    Operation = operation,
                    Key = key,
                    RequestHash = requestHash,
                    ResponseJson = responseJson,
                    StatusCode = successStatusCode,
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddHours(24)
                };

                _context.IdempotencyRecords.Add(record);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return new IdempotencyResult<T>
                {
                    Response = response,
                    StatusCode = successStatusCode,
                    IsReplay = false
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }

    public class IdempotencyKeyConflictException : Exception
    {
        public IdempotencyKeyConflictException(string message)
            : base(message)
        {
        }
    }
}

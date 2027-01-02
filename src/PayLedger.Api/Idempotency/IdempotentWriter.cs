using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using PayLedger.Api.Database;
using PayLedger.Api.Ledger;

namespace PayLedger.Api.Idempotency;

// Runs a money movement at most once per Idempotency-Key.
//
// 1. Claim the key: insert it in the same SQL transaction as the movement.
// 2. Move the money, then save the response against the key, then commit. All or nothing.
// 3. A second request with the same key blocks on the first one's uncommitted key row. When the first
//    commits, the insert fails as a duplicate and the second returns the saved response instead.
//    If the first rolled back, nothing was saved, and the second simply goes ahead.
//
// A refused request (such as not enough funds) is rolled back with its key, so the client can try
// again with the same key once the problem is fixed.
public sealed class IdempotentWriter(SqlConnectionFactory database, TransactionReader reader, IFailurePoints failures)
{
    public const string Header = "Idempotency-Key";
    public const int MaxKeyLength = 100;

    private sealed record SavedKey(byte[] RequestHash, int? StatusCode, string? ResponseBody, string? Location);

    public static string? CheckKey(string? key) =>
        string.IsNullOrWhiteSpace(key) ? $"The {Header} header is required, so a retry can't move money twice. Send a new unique value, such as a GUID, for each new request."
        : key.Length > MaxKeyLength ? $"The {Header} header must be at most {MaxKeyLength} characters."
        : key.Any(c => c < 0x21 || c > 0x7E) ? $"The {Header} header may only contain printable ASCII characters without spaces."
        : null;

    public static byte[] Hash(string endpoint, object request) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(endpoint + "\n" + JsonSerializer.Serialize(request, JsonSerializerOptions.Web)));

    public async Task<IResult> RunAsync(string key, string endpoint, object request, Func<SqlConnection, SqlTransaction, Task<long>> move)
    {
        var hash = Hash(endpoint, request);
        await using var connection = await database.OpenAsync();

        await using (var transaction = connection.BeginTransaction())
        {
            if (await TryClaimAsync(connection, transaction, key, hash))
            {
                long transactionId;
                try
                {
                    transactionId = await move(connection, transaction);
                }
                catch (RefusedException refused)
                {
                    await transaction.RollbackAsync();
                    return Results.Problem(refused.Message, statusCode: refused.StatusCode, title: refused.Title);
                }

                var body = JsonSerializer.Serialize(await reader.FindAsync(connection, transaction, transactionId), JsonSerializerOptions.Web);
                var location = $"/transactions/{transactionId}";
                await connection.ExecuteAsync(
                    """
                    UPDATE ledger.IdempotencyKeys
                    SET StatusCode = 201, ResponseBody = @body, Location = @location, TransactionId = @transactionId
                    WHERE IdempotencyKey = @key;
                    """,
                    new { key, body, location, transactionId },
                    transaction);
                failures.Reached(FailurePoint.BeforeCommit);
                await transaction.CommitAsync();
                failures.Reached(FailurePoint.AfterCommit);
                return new StoredResponse(StatusCodes.Status201Created, body, location, replayed: false);
            }
        }

        // Another request with this key has already committed.
        var saved = await connection.QuerySingleAsync<SavedKey>(
            "SELECT RequestHash, StatusCode, ResponseBody, Location FROM ledger.IdempotencyKeys WHERE IdempotencyKey = @key",
            new { key });

        if (!saved.RequestHash.AsSpan().SequenceEqual(hash))
        {
            return Results.Problem(
                $"This {Header} was already used for a different request. Use a new key for a new request.",
                statusCode: StatusCodes.Status422UnprocessableEntity,
                title: "Idempotency key reused");
        }

        return new StoredResponse(saved.StatusCode!.Value, saved.ResponseBody!, saved.Location, replayed: true);
    }

    private static async Task<bool> TryClaimAsync(SqlConnection connection, SqlTransaction transaction, string key, byte[] hash)
    {
        try
        {
            await connection.ExecuteAsync(
                "INSERT INTO ledger.IdempotencyKeys (IdempotencyKey, RequestHash) VALUES (@key, @hash)",
                new { key, hash },
                transaction);
            return true;
        }
        catch (SqlException e) when (e.Number is 2627 or 2601)
        {
            return false;
        }
    }
}

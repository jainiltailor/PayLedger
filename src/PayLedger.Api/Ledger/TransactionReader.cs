using Dapper;
using Microsoft.Data.SqlClient;
using PayLedger.Api.Database;

namespace PayLedger.Api.Ledger;

public sealed record EntryResponse(string AccountCode, string Amount, long AmountPence);

public sealed record TransactionResponse(long Id, string Kind, string Description, DateTimeOffset CreatedAt, IReadOnlyList<EntryResponse> Entries);

public sealed class TransactionReader(SqlConnectionFactory database)
{
    private sealed record Row(long Id, string Kind, string Description, DateTimeOffset CreatedAt, string AccountCode, long AmountPence);

    public async Task<TransactionResponse?> FindAsync(long id)
    {
        await using var connection = await database.OpenAsync();
        return await FindAsync(connection, null, id);
    }

    // Inside a SQL transaction, this also sees the transaction's own uncommitted rows.
    public async Task<TransactionResponse?> FindAsync(SqlConnection connection, SqlTransaction? transaction, long id)
    {
        var rows = (await connection.QueryAsync<Row>(
            """
            SELECT t.Id, t.Kind, t.Description, t.CreatedAt, a.Code AS AccountCode, e.AmountPence
            FROM ledger.Transactions AS t
            JOIN ledger.Entries AS e ON e.TransactionId = t.Id
            JOIN ledger.Accounts AS a ON a.Id = e.AccountId
            WHERE t.Id = @id
            ORDER BY e.Id;
            """,
            new { id },
            transaction)).ToList();

        if (rows.Count == 0)
        {
            return null;
        }

        var first = rows[0];
        return new TransactionResponse(first.Id, first.Kind, first.Description, first.CreatedAt,
            rows.Select(r => new EntryResponse(r.AccountCode, new Money(r.AmountPence).ToString(), r.AmountPence)).ToList());
    }
}

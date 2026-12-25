using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;

namespace PayLedger.Api.Ledger;

// Writes transactions to the ledger. It never opens or commits a SQL transaction itself: the caller
// owns the SqlTransaction, so everything a request does is saved together or not at all.
public sealed class LedgerWriter
{
    public async Task<long> WriteAsync(SqlConnection connection, SqlTransaction transaction, NewTransaction newTransaction)
    {
        if (LedgerRules.Check(newTransaction) is { } problem)
        {
            throw new UnbalancedTransactionException(problem);
        }

        var transactionId = await connection.ExecuteScalarAsync<long>(
            """
            INSERT INTO ledger.Transactions (Kind, Description) VALUES (@Kind, @Description);
            SELECT CAST(SCOPE_IDENTITY() AS bigint);
            """,
            new { newTransaction.Kind, newTransaction.Description },
            transaction);

        await InsertEntriesAsync(connection, transaction, transactionId, newTransaction.Entries);
        return transactionId;
    }

    // All entries in one INSERT, so the balancing trigger sees the whole transaction at once.
    private static Task InsertEntriesAsync(SqlConnection connection, SqlTransaction transaction, long transactionId, IReadOnlyList<EntryLine> entries)
    {
        var sql = new StringBuilder("INSERT INTO ledger.Entries (TransactionId, AccountId, AmountPence) VALUES ");
        var parameters = new DynamicParameters(new { transactionId });
        for (var i = 0; i < entries.Count; i++)
        {
            sql.Append(i == 0 ? "" : ", ").Append($"(@transactionId, @account{i}, @amount{i})");
            parameters.Add($"account{i}", entries[i].AccountId);
            parameters.Add($"amount{i}", entries[i].Amount.Pence);
        }

        return connection.ExecuteAsync(sql.ToString(), parameters, transaction);
    }
}

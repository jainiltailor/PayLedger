using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;

namespace PayLedger.Api.Ledger;

// Writes transactions to the ledger. It never opens or commits a SQL transaction itself: the caller
// owns the SqlTransaction, so everything a request does is saved together or not at all.
public sealed class LedgerWriter(IFailurePoints failures)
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
        failures.Reached(FailurePoint.AfterEntries);
        await UpdateBalancesAsync(connection, transaction, newTransaction.Entries);
        failures.Reached(FailurePoint.AfterBalances);
        return transactionId;
    }

    // Moves each stored balance by the account's net change, lowest account id first.
    // The CHECK constraint on ledger.AccountBalances refuses a customer balance below zero.
    private static async Task UpdateBalancesAsync(SqlConnection connection, SqlTransaction transaction, IReadOnlyList<EntryLine> entries)
    {
        var changes = entries
            .GroupBy(e => e.AccountId)
            .Select(g => (AccountId: g.Key, Change: g.Aggregate(Money.Zero, (sum, e) => sum + e.Amount)))
            .Where(c => c.Change != Money.Zero)
            .OrderBy(c => c.AccountId);

        foreach (var (accountId, change) in changes)
        {
            try
            {
                var updated = await connection.ExecuteAsync(
                    """
                    UPDATE ledger.AccountBalances
                    SET BalancePence = BalancePence + @change, UpdatedAt = SYSDATETIMEOFFSET()
                    WHERE AccountId = @accountId;
                    """,
                    new { accountId, change = change.Pence },
                    transaction);
                if (updated != 1)
                {
                    throw new InvalidOperationException($"Account {accountId} has no balance row.");
                }
            }
            catch (SqlException e) when (e.Number == 547 && e.Message.Contains("CK_AccountBalances_NoOverdraft"))
            {
                throw new InsufficientFundsException("The account doesn't have enough money for this.");
            }
        }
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

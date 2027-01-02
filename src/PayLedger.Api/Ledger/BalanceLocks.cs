using Dapper;
using Microsoft.Data.SqlClient;

namespace PayLedger.Api.Ledger;

// Locks the stored balances a movement is about to change, before it reads or writes anything else.
//
// UPDLOCK: the row stays locked until the SQL transaction ends, and no other movement can lock it
// meanwhile, so the balance read here is still the balance when the entries are written.
// ROWLOCK: lock only that account's row, not a page of other accounts.
//
// Lowest account id first, always. Two transfers between the same two accounts in opposite directions
// then queue for the same first lock, instead of each holding one account and waiting for the other
// (a deadlock, which SQL Server ends by failing one of them).
public static class BalanceLocks
{
    public static async Task<IReadOnlyDictionary<int, Money>> LockAsync(SqlConnection connection, SqlTransaction transaction, IEnumerable<int> accountIds)
    {
        var balances = new Dictionary<int, Money>();
        foreach (var accountId in accountIds.Distinct().Order())
        {
            balances[accountId] = new Money(await connection.ExecuteScalarAsync<long>(
                "SELECT BalancePence FROM ledger.AccountBalances WITH (UPDLOCK, ROWLOCK) WHERE AccountId = @accountId",
                new { accountId },
                transaction));
        }

        return balances;
    }
}

using Microsoft.Data.SqlClient;
using PayLedger.Api.Accounts;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Ledger;

public class LedgerWriterTests(SqlServerFixture database) : ApiTestBase(database)
{
    private readonly LedgerWriter writer = new();

    private async Task<(int A, int B)> TwoAccountsAsync()
    {
        var store = new AccountStore(new(Database.ConnectionString));
        var a = await store.OpenAsync(UniqueCode(), "A");
        var b = await store.OpenAsync(UniqueCode(), "B");
        return (a.Id, b.Id);
    }

    // Writes inside one SqlTransaction and commits only if every write worked.
    private async Task<long> WriteAsync(NewTransaction newTransaction)
    {
        await using var connection = new SqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = connection.BeginTransaction();
        var id = await writer.WriteAsync(connection, transaction, newTransaction);
        await transaction.CommitAsync();
        return id;
    }

    private Task<int> CountAsync(string table, string description) =>
        Database.ScalarAsync<int>(table == "Transactions"
            ? $"SELECT COUNT(*) FROM ledger.Transactions WHERE Description = '{description}'"
            : $"SELECT COUNT(*) FROM ledger.Entries e JOIN ledger.Transactions t ON t.Id = e.TransactionId WHERE t.Description = '{description}'");

    [Fact]
    public async Task A_balanced_transaction_is_saved_with_all_its_entries()
    {
        var (a, b) = await TwoAccountsAsync();
        var description = Guid.NewGuid().ToString();

        var id = await WriteAsync(new(TransactionKind.Transfer, description, [new(a, new Money(-500)), new(b, new Money(500))]));

        Assert.True(id > 0);
        Assert.Equal((1, 2), (await CountAsync("Transactions", description), await CountAsync("Entries", description)));
        Assert.Equal(0L, await Database.ScalarAsync<long>($"SELECT SUM(AmountPence) FROM ledger.Entries WHERE TransactionId = {id}"));
    }

    [Fact]
    public async Task An_unbalanced_transaction_is_refused_before_anything_is_written()
    {
        var (a, b) = await TwoAccountsAsync();
        var description = Guid.NewGuid().ToString();

        await Assert.ThrowsAsync<UnbalancedTransactionException>(() =>
            WriteAsync(new(TransactionKind.Transfer, description, [new(a, new Money(-500)), new(b, new Money(499))])));

        Assert.Equal(0, await CountAsync("Transactions", description));
    }

    // The transaction row is written first. When an entry then fails (here, an account that doesn't exist),
    // the SqlTransaction is never committed, so the transaction row disappears with it.
    [Fact]
    public async Task When_an_entry_fails_the_transaction_row_is_not_saved_either()
    {
        var (a, _) = await TwoAccountsAsync();
        var description = Guid.NewGuid().ToString();

        await Assert.ThrowsAsync<SqlException>(() =>
            WriteAsync(new(TransactionKind.Transfer, description, [new(a, new Money(-500)), new(int.MaxValue, new Money(500))])));

        Assert.Equal(0, await CountAsync("Transactions", description));
    }
}

using Microsoft.Data.SqlClient;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Ledger;

// JK's part of task 3: the database refuses an unbalanced transaction even when the C# rules are
// bypassed completely, for example by someone running SQL by hand.
public class DatabaseBalanceRuleTests(SqlServerFixture database) : ApiTestBase(database)
{
    private async Task<(int A, int B)> TwoAccountIdsAsync()
    {
        var a = UniqueCode();
        var b = UniqueCode();
        // These two may go below zero (AllowNegative = 1): the tests are about balancing, not overdrafts.
        await Database.ExecuteAsync(
            $"""
            INSERT INTO ledger.Accounts (Code, Name, Kind) VALUES ('{a}', 'A', 'Customer'), ('{b}', 'B', 'Customer');
            INSERT INTO ledger.AccountBalances (AccountId, AllowNegative)
            SELECT Id, 1 FROM ledger.Accounts WHERE Code IN ('{a}', '{b}');
            """);
        return (await Database.ScalarAsync<int>($"SELECT Id FROM ledger.Accounts WHERE Code = '{a}'"),
                await Database.ScalarAsync<int>($"SELECT Id FROM ledger.Accounts WHERE Code = '{b}'"));
    }

    // A by-hand write that also moves the stored balances, as a careful person would, so the books
    // still reconcile when it is accepted.
    private static string Insert(string description, int a, int b, long amountA, long amountB, bool oneStatement = true) =>
        $"""
        BEGIN TRANSACTION;
        INSERT INTO ledger.Transactions (Kind, Description) VALUES ('Transfer', '{description}');
        DECLARE @id bigint = SCOPE_IDENTITY();
        {(oneStatement
            ? $"INSERT INTO ledger.Entries (TransactionId, AccountId, AmountPence) VALUES (@id, {a}, {amountA}), (@id, {b}, {amountB});"
            : $"INSERT INTO ledger.Entries (TransactionId, AccountId, AmountPence) VALUES (@id, {a}, {amountA}); INSERT INTO ledger.Entries (TransactionId, AccountId, AmountPence) VALUES (@id, {b}, {amountB});")}
        UPDATE ledger.AccountBalances SET BalancePence = BalancePence + {amountA} WHERE AccountId = {a};
        UPDATE ledger.AccountBalances SET BalancePence = BalancePence + {amountB} WHERE AccountId = {b};
        COMMIT;
        """;

    private Task<int> SavedAsync(string description) =>
        Database.ScalarAsync<int>($"SELECT COUNT(*) FROM ledger.Transactions WHERE Description = '{description}'");

    [Fact]
    public async Task The_database_refuses_entries_that_do_not_sum_to_zero_and_saves_nothing()
    {
        var (a, b) = await TwoAccountIdsAsync();
        var description = Guid.NewGuid().ToString();

        var error = await Assert.ThrowsAsync<SqlException>(() => Database.ExecuteAsync(Insert(description, a, b, -1000, 999)));

        Assert.Equal(50001, error.Number);
        Assert.Equal(0, await SavedAsync(description));
    }

    [Fact]
    public async Task The_database_accepts_entries_that_sum_to_zero()
    {
        var (a, b) = await TwoAccountIdsAsync();
        var description = Guid.NewGuid().ToString();

        await Database.ExecuteAsync(Insert(description, a, b, -1000, 1000));

        Assert.Equal(1, await SavedAsync(description));
    }

    // Even a pair that would balance is refused when written one entry at a time,
    // because the first entry on its own does not sum to zero.
    [Fact]
    public async Task Entries_written_one_at_a_time_are_refused()
    {
        var (a, b) = await TwoAccountIdsAsync();
        var description = Guid.NewGuid().ToString();

        await Assert.ThrowsAsync<SqlException>(() => Database.ExecuteAsync(Insert(description, a, b, -1000, 1000, oneStatement: false)));

        Assert.Equal(0, await SavedAsync(description));
    }
}

using Dapper;
using Microsoft.Data.SqlClient;
using PayLedger.Api.Database;
using PayLedger.Api.Ledger;

namespace PayLedger.Api.Accounts;

public sealed class DuplicateAccountException(string code) : Exception($"An account with code {code} already exists.");

public sealed class AccountStore(SqlConnectionFactory database)
{
    private const string SelectAccount =
        "SELECT Id, Code, Name, Kind, Currency, CreatedAt FROM ledger.Accounts";

    // The account and its zero balance are saved together, so an account never exists without a balance.
    public async Task<Account> OpenAsync(string code, string name, string kind = AccountKind.Customer)
    {
        await using var connection = await database.OpenAsync();
        await using var transaction = connection.BeginTransaction();
        try
        {
            var account = await connection.QuerySingleAsync<Account>(
                $"""
                INSERT INTO ledger.Accounts (Code, Name, Kind) VALUES (@code, @name, @kind);
                DECLARE @id int = SCOPE_IDENTITY();
                INSERT INTO ledger.AccountBalances (AccountId, AllowNegative) VALUES (@id, @allowNegative);
                {SelectAccount} WHERE Id = @id;
                """,
                new { code, name, kind, allowNegative = kind == AccountKind.System },
                transaction);
            await transaction.CommitAsync();
            return account;
        }
        catch (SqlException e) when (e.Number is 2627 or 2601)
        {
            throw new DuplicateAccountException(code);
        }
    }

    public async Task<Account?> FindAsync(string code)
    {
        await using var connection = await database.OpenAsync();
        return await FindAsync(connection, null, code);
    }

    public static Task<Account?> FindAsync(SqlConnection connection, SqlTransaction? transaction, string code) =>
        connection.QuerySingleOrDefaultAsync<Account>($"{SelectAccount} WHERE Code = @code", new { code }, transaction);

    public static async Task<Money> BalanceAsync(SqlConnection connection, SqlTransaction? transaction, int accountId) =>
        new(await connection.ExecuteScalarAsync<long>(
            "SELECT BalancePence FROM ledger.AccountBalances WHERE AccountId = @accountId", new { accountId }, transaction));

    // Creates any system account that is missing. Runs at startup, after the migrations.
    public async Task EnsureSystemAccountsAsync()
    {
        await using var connection = await database.OpenAsync();
        foreach (var account in SystemAccounts.All)
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO ledger.Accounts (Code, Name, Kind)
                SELECT @Code, @Name, 'System'
                WHERE NOT EXISTS (SELECT 1 FROM ledger.Accounts WHERE Code = @Code);

                INSERT INTO ledger.AccountBalances (AccountId, AllowNegative)
                SELECT a.Id, 1 FROM ledger.Accounts AS a
                WHERE a.Code = @Code AND NOT EXISTS (SELECT 1 FROM ledger.AccountBalances AS b WHERE b.AccountId = a.Id);
                """,
                account);
        }
    }
}

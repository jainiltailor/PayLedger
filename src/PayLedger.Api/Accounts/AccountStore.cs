using Dapper;
using Microsoft.Data.SqlClient;
using PayLedger.Api.Database;

namespace PayLedger.Api.Accounts;

public sealed class DuplicateAccountException(string code) : Exception($"An account with code {code} already exists.");

public sealed class AccountStore(SqlConnectionFactory database)
{
    private const string SelectAccount =
        "SELECT Id, Code, Name, Kind, Currency, CreatedAt FROM ledger.Accounts";

    public async Task<Account> OpenAsync(string code, string name, string kind = AccountKind.Customer)
    {
        await using var connection = await database.OpenAsync();
        try
        {
            return await connection.QuerySingleAsync<Account>(
                $"""
                INSERT INTO ledger.Accounts (Code, Name, Kind) VALUES (@code, @name, @kind);
                {SelectAccount} WHERE Id = SCOPE_IDENTITY();
                """,
                new { code, name, kind });
        }
        catch (SqlException e) when (e.Number is 2627 or 2601)
        {
            throw new DuplicateAccountException(code);
        }
    }

    public async Task<Account?> FindAsync(string code)
    {
        await using var connection = await database.OpenAsync();
        return await connection.QuerySingleOrDefaultAsync<Account>($"{SelectAccount} WHERE Code = @code", new { code });
    }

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
                """,
                account);
        }
    }
}

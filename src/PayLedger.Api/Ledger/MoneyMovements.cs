using Microsoft.Data.SqlClient;
using PayLedger.Api.Accounts;

namespace PayLedger.Api.Ledger;

// Turns a request to move money into a balanced ledger transaction. Money enters and leaves
// PayLedger only through the bank clearing account, so a deposit can never appear from nowhere.
public sealed class MoneyMovements(LedgerWriter writer)
{
    public async Task<long> DepositAsync(SqlConnection connection, SqlTransaction transaction, string code, Money amount, string description)
    {
        var account = await CustomerAccountAsync(connection, transaction, code);
        var clearing = await ClearingAccountAsync(connection, transaction);

        return await writer.WriteAsync(connection, transaction, new NewTransaction(
            TransactionKind.Deposit, description, [new(account.Id, amount), new(clearing.Id, -amount)]));
    }

    public async Task<long> WithdrawAsync(SqlConnection connection, SqlTransaction transaction, string code, Money amount, string description)
    {
        var account = await CustomerAccountAsync(connection, transaction, code);
        var clearing = await ClearingAccountAsync(connection, transaction);

        var balance = await AccountStore.BalanceAsync(connection, transaction, account.Id);
        if (BalanceRules.CheckWithdrawal(balance, amount) is { } problem)
        {
            throw new InsufficientFundsException(problem);
        }

        return await writer.WriteAsync(connection, transaction, new NewTransaction(
            TransactionKind.Withdrawal, description, [new(account.Id, -amount), new(clearing.Id, amount)]));
    }

    private static async Task<Account> CustomerAccountAsync(SqlConnection connection, SqlTransaction transaction, string code)
    {
        var account = await AccountStore.FindAsync(connection, transaction, code) ?? throw new AccountNotFoundException(code);
        return account.Kind == AccountKind.Customer ? account : throw new NotACustomerAccountException(code);
    }

    private static async Task<Account> ClearingAccountAsync(SqlConnection connection, SqlTransaction transaction) =>
        await AccountStore.FindAsync(connection, transaction, SystemAccounts.BankClearing.Code)
        ?? throw new InvalidOperationException("The bank clearing account is missing. It is created at startup.");
}

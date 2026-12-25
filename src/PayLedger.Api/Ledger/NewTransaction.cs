namespace PayLedger.Api.Ledger;

public static class TransactionKind
{
    public const string Deposit = "Deposit";
    public const string Withdrawal = "Withdrawal";
    public const string Transfer = "Transfer";
    public const string Reversal = "Reversal";
}

// One line of a transaction: how much an account gains (positive) or loses (negative).
public sealed record EntryLine(int AccountId, Money Amount);

public sealed record NewTransaction(string Kind, string Description, IReadOnlyList<EntryLine> Entries);

public sealed class UnbalancedTransactionException(string message) : Exception(message);

// A request the ledger understood but won't carry out, such as a withdrawal larger than the balance.
// Nothing is saved: the SQL transaction is rolled back and the caller gets StatusCode with Title and Detail.
public class RefusedException(int statusCode, string title, string detail) : Exception(detail)
{
    public int StatusCode { get; } = statusCode;

    public string Title { get; } = title;
}

public sealed class AccountNotFoundException(string code)
    : RefusedException(StatusCodes.Status404NotFound, "Account not found", $"There is no account with code {code}.");

public sealed class NotACustomerAccountException(string code)
    : RefusedException(StatusCodes.Status422UnprocessableEntity, "Not a customer account", $"{code} is a system account; money can only be paid into or out of customer accounts.");

public sealed class InsufficientFundsException(string detail)
    : RefusedException(StatusCodes.Status409Conflict, "Insufficient funds", detail);

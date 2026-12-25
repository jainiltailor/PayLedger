namespace PayLedger.Api.Accounts;

public static class AccountKind
{
    public const string Customer = "Customer";
    public const string System = "System";
}

public sealed record Account(int Id, string Code, string Name, string Kind, string Currency, DateTimeOffset CreatedAt);

public sealed record OpenAccountRequest(string? Code, string? Name);

public sealed record AccountResponse(string Code, string Name, string Kind, string Currency, DateTimeOffset CreatedAt)
{
    public static AccountResponse From(Account account) =>
        new(account.Code, account.Name, account.Kind, account.Currency, account.CreatedAt);
}

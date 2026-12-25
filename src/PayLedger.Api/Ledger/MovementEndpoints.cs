using PayLedger.Api.Accounts;
using PayLedger.Api.Database;

namespace PayLedger.Api.Ledger;

public sealed record MoneyMovementRequest(string? Amount, string? Description);

public sealed record BalanceResponse(string Code, string Balance, long BalancePence);

public static class MovementEndpoints
{
    public static IEndpointRouteBuilder MapMovementEndpoints(this IEndpointRouteBuilder app)
    {
        var accounts = app.MapGroup("/accounts").WithTags("Money");

        accounts.MapPost("/{code}/deposits", (string code, MoneyMovementRequest request, SqlConnectionFactory database, MoneyMovements movements, TransactionReader reader) =>
            MoveAsync(request, reader, (amount, description) =>
                database.InTransactionAsync((connection, transaction) =>
                    movements.DepositAsync(connection, transaction, AccountRules.NormaliseCode(code), amount, description))))
        .WithSummary("Pays money into a customer account from the bank clearing account.");

        accounts.MapPost("/{code}/withdrawals", (string code, MoneyMovementRequest request, SqlConnectionFactory database, MoneyMovements movements, TransactionReader reader) =>
            MoveAsync(request, reader, (amount, description) =>
                database.InTransactionAsync((connection, transaction) =>
                    movements.WithdrawAsync(connection, transaction, AccountRules.NormaliseCode(code), amount, description))))
        .WithSummary("Pays money out of a customer account to the bank clearing account. Refused if the balance is too low.");

        accounts.MapGet("/{code}/balance", async (string code, AccountStore store, SqlConnectionFactory database) =>
        {
            var account = await store.FindAsync(AccountRules.NormaliseCode(code));
            if (account is null)
            {
                return Results.Problem($"There is no account with code {code}.", statusCode: StatusCodes.Status404NotFound, title: "Account not found");
            }

            await using var connection = await database.OpenAsync();
            var balance = await AccountStore.BalanceAsync(connection, null, account.Id);
            return Results.Ok(new BalanceResponse(account.Code, balance.ToString(), balance.Pence));
        })
        .WithSummary("Reads an account's current balance.");

        app.MapGet("/transactions/{id:long}", async (long id, TransactionReader reader) =>
            await reader.FindAsync(id) is { } transaction
                ? Results.Ok(transaction)
                : Results.Problem($"There is no transaction {id}.", statusCode: StatusCodes.Status404NotFound, title: "Transaction not found"))
        .WithTags("Money")
        .WithSummary("Reads one transaction and its entries.");

        return app;
    }

    // Checks the request, runs the movement, and turns the outcome into a response.
    public static async Task<IResult> MoveAsync(MoneyMovementRequest request, TransactionReader reader, Func<Money, string, Task<long>> move)
    {
        var errors = new Dictionary<string, string[]>();
        if (!MoneyRules.TryParseAmount(request.Amount, out var amount, out var amountError))
        {
            errors["amount"] = [amountError];
        }

        var description = (request.Description ?? "").Trim();
        if (description.Length is 0 or > LedgerRules.MaxDescriptionLength)
        {
            errors["description"] = [$"Description is required, up to {LedgerRules.MaxDescriptionLength} characters: say why the money moves."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        try
        {
            var transactionId = await move(amount, description);
            return Results.Created($"/transactions/{transactionId}", await reader.FindAsync(transactionId));
        }
        catch (RefusedException refused)
        {
            return Results.Problem(refused.Message, statusCode: refused.StatusCode, title: refused.Title);
        }
    }
}

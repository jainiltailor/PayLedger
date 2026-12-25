namespace PayLedger.Api.Accounts;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var accounts = app.MapGroup("/accounts").WithTags("Accounts");

        accounts.MapPost("/", async (OpenAccountRequest request, AccountStore store) =>
        {
            var errors = AccountRules.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            try
            {
                var account = await store.OpenAsync(AccountRules.NormaliseCode(request.Code), request.Name!.Trim());
                return Results.Created($"/accounts/{account.Code}", AccountResponse.From(account));
            }
            catch (DuplicateAccountException e)
            {
                return Results.Problem(e.Message, statusCode: StatusCodes.Status409Conflict, title: "Duplicate account");
            }
        })
        .WithSummary("Opens a customer account.");

        accounts.MapGet("/{code}", async (string code, AccountStore store) =>
            await store.FindAsync(AccountRules.NormaliseCode(code)) is { } account
                ? Results.Ok(AccountResponse.From(account))
                : Results.Problem($"There is no account with code {code}.", statusCode: StatusCodes.Status404NotFound, title: "Account not found"))
        .WithSummary("Reads one account.");

        return app;
    }
}

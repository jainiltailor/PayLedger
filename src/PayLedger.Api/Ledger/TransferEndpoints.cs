using PayLedger.Api.Accounts;
using Microsoft.AspNetCore.Mvc;
using PayLedger.Api.Idempotency;

namespace PayLedger.Api.Ledger;

public sealed record TransferRequest(string? From, string? To, string? Amount, string? Description);

public static class TransferEndpoints
{
    public static IEndpointRouteBuilder MapTransferEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/transfers", (TransferRequest request, [FromHeader(Name = IdempotentWriter.Header)] string? key, IdempotentWriter idempotent, MoneyMovements movements) =>
        {
            var from = AccountRules.NormaliseCode(request.From);
            var to = AccountRules.NormaliseCode(request.To);
            var errors = new Dictionary<string, string[]>();
            if (from.Length == 0)
            {
                errors["from"] = ["From is required: the code of the account the money leaves."];
            }

            if (to.Length == 0)
            {
                errors["to"] = ["To is required: the code of the account the money goes to."];
            }
            else if (to == from)
            {
                errors["to"] = ["Money can't be transferred from an account to itself."];
            }

            if (errors.Count > 0)
            {
                return Task.FromResult(Results.ValidationProblem(errors));
            }

            return MovementEndpoints.MoveAsync(key, new MoneyMovementRequest(request.Amount, request.Description), idempotent, $"transfer {from} {to}", (connection, transaction, amount, description) =>
                movements.TransferAsync(connection, transaction, from, to, amount, description));
        })
        .WithTags("Money")
        .WithSummary("Moves money from one customer account to another, in one SQL transaction.");

        return app;
    }
}

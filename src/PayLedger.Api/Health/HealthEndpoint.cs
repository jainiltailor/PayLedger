using PayLedger.Api.Database;

namespace PayLedger.Api.Health;

public sealed record HealthResponse(string Status, string Database);

public static class HealthEndpoint
{
    public static IEndpointRouteBuilder MapHealthEndpoint(this IEndpointRouteBuilder app)
    {
        // 200 when the API can reach SQL Server, 503 when it can't. Docker Compose waits for the 200.
        app.MapGet("/health", async (SqlConnectionFactory database, CancellationToken cancellationToken) =>
        {
            try
            {
                await using var connection = await database.OpenAsync(cancellationToken);
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT 1";
                await command.ExecuteScalarAsync(cancellationToken);
                return Results.Ok(new HealthResponse("Healthy", "Reachable"));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return Results.Json(new HealthResponse("Unhealthy", "Unreachable"), statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        })
        .WithName("Health")
        .WithSummary("Reports whether the API can reach its database.");

        return app;
    }
}

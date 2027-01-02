namespace PayLedger.Api.Idempotency;

// Writes a saved JSON response exactly as it was first sent. A replay adds Idempotency-Replayed: true,
// so the client can tell that this request moved no money.
public sealed class StoredResponse(int statusCode, string body, string? location, bool replayed) : IResult
{
    public const string ReplayedHeader = "Idempotency-Replayed";

    public async Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = statusCode;
        if (location is not null)
        {
            httpContext.Response.Headers.Location = location;
        }

        if (replayed)
        {
            httpContext.Response.Headers[ReplayedHeader] = "true";
        }

        httpContext.Response.ContentType = "application/json; charset=utf-8";
        await httpContext.Response.WriteAsync(body);
    }
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PayLedger.Api.Health;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Health;

[Collection(SqlServerCollection.Name)]
public class HealthEndpointTests(SqlServerFixture database)
{
    [Fact]
    public async Task Health_returns_ok_when_the_database_is_reachable()
    {
        using var client = database.Api.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new HealthResponse("Healthy", "Reachable"), await response.Content.ReadFromJsonAsync<HealthResponse>());
    }

    // Nothing listens on port 1, so the connection fails at once instead of waiting for a timeout.
    [Fact]
    public async Task Health_returns_service_unavailable_when_the_database_is_unreachable()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:Database", "Server=127.0.0.1,1;Database=PayLedger;User Id=sa;Password=unused;TrustServerCertificate=True;Connect Timeout=2"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(new HealthResponse("Unhealthy", "Unreachable"), await response.Content.ReadFromJsonAsync<HealthResponse>());
    }
}

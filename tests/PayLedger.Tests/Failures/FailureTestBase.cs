using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Failures;

public sealed class FailAt(string point) : IFailurePoints
{
    public void Reached(string reached)
    {
        if (reached == point)
        {
            throw new InvalidOperationException($"Forced failure at {point}.");
        }
    }
}

public abstract class FailureTestBase(SqlServerFixture database) : ApiTestBase(database)
{
    protected sealed record LedgerCounts(int Transactions, int Entries, int Keys);

    // The same API on the same database, except that it throws at one failure point.
    protected WebApplicationFactory<Program> FailingApi(string point) =>
        Database.Api.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            services.AddSingleton<IFailurePoints>(new FailAt(point))));

    protected async Task<LedgerCounts> CountsAsync() => new(
        await Database.ScalarAsync<int>("SELECT COUNT(*) FROM ledger.Transactions"),
        await Database.ScalarAsync<int>("SELECT COUNT(*) FROM ledger.Entries"),
        await Database.ScalarAsync<int>("SELECT COUNT(*) FROM ledger.IdempotencyKeys"));
}

namespace PayLedger.Tests.Database;

// Base for tests that go through the API to the shared SQL Server. Nothing is deleted between
// tests (the ledger is append-only), so each test uses its own account codes from UniqueCode.
[Collection(SqlServerCollection.Name)]
public abstract class ApiTestBase(SqlServerFixture database)
{
    protected SqlServerFixture Database { get; } = database;

    protected HttpClient Client { get; } = database.CreateClient();

    protected static string UniqueCode(string prefix = "ACC") =>
        $"{prefix}-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
}

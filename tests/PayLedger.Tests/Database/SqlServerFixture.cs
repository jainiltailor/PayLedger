using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace PayLedger.Tests.Database;

// Starts one real SQL Server in Docker for all database tests, runs the API against it,
// and removes the container when the tests finish. Needs Docker to be running.
public sealed class SqlServerFixture : IAsyncLifetime
{
    // The same image Docker Compose uses, so tests and local runs behave the same way.
    // SQL Server takes up to 80% of Docker's memory unless told otherwise; 2 GB is plenty for the tests.
    private readonly MsSqlContainer container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .WithEnvironment("MSSQL_MEMORY_LIMIT_MB", "2048")
        .Build();

    public ApiFactory Api { get; private set; } = null!;

    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        ConnectionString = new SqlConnectionStringBuilder(container.GetConnectionString())
        {
            InitialCatalog = "PayLedgerTests",
        }.ConnectionString;

        Api = new ApiFactory(ConnectionString);

        // Creating the first client starts the API, which creates the database and applies every migration.
        Api.CreateClient().Dispose();
    }

    // Every test client goes through here, so a header every request needs can be added in one place.
    public HttpClient CreateClient() => Api.CreateClient();

    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        await container.DisposeAsync();
    }

    // Runs SQL straight against the database, as an administrator, bypassing the API.
    public async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }
}

public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Database", connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseEnvironment("Development");
    }
}

// Every test class in this collection shares one SQL Server and runs one at a time.
[CollectionDefinition(Name)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SQL Server";
}

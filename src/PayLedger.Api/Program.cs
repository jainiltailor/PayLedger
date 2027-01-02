using PayLedger.Api.Accounts;
using PayLedger.Api.Database;
using PayLedger.Api.Health;
using PayLedger.Api.Idempotency;
using PayLedger.Api.Ledger;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton(_ => new SqlConnectionFactory(builder.Configuration.GetConnectionString("Database")));
builder.Services.AddSingleton<AccountStore>();
builder.Services.AddSingleton<LedgerWriter>();
builder.Services.AddSingleton<MoneyMovements>();
builder.Services.AddSingleton<TransactionReader>();
builder.Services.AddSingleton<IdempotentWriter>();

var app = builder.Build();

// Compose and the tests set this, so the database is always on the latest migration before
// the first request. A real deployment would run the migrations as a separate step.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    DatabaseMigrator.Migrate(app.Services.GetRequiredService<SqlConnectionFactory>().ConnectionString);
    await app.Services.GetRequiredService<AccountStore>().EnsureSystemAccountsAsync();
}

app.MapOpenApi();
app.MapScalarApiReference();

app.MapHealthEndpoint();
app.MapAccountEndpoints();
app.MapMovementEndpoints();
app.MapTransferEndpoints();

app.Run();

// Lets the tests start the API with WebApplicationFactory<Program>.
public partial class Program;

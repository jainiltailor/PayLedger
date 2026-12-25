using PayLedger.Api.Database;
using PayLedger.Api.Health;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton(_ => new SqlConnectionFactory(builder.Configuration.GetConnectionString("Database")));

var app = builder.Build();

// Compose and the tests set this, so the database is always on the latest migration before
// the first request. A real deployment would run the migrations as a separate step.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    DatabaseMigrator.Migrate(app.Services.GetRequiredService<SqlConnectionFactory>().ConnectionString);
}

app.MapOpenApi();
app.MapScalarApiReference();

app.MapHealthEndpoint();

app.Run();

// Lets the tests start the API with WebApplicationFactory<Program>.
public partial class Program;

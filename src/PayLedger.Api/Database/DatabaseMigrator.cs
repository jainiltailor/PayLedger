using DbUp;

namespace PayLedger.Api.Database;

// Applies the numbered SQL scripts in Database/Migrations, in name order, each in its own transaction.
// DbUp records every applied script in dbo.SchemaVersions, so each one runs exactly once per database.
public static class DatabaseMigrator
{
    public static void Migrate(string connectionString)
    {
        EnsureDatabase.For.SqlDatabase(connectionString);

        var result = DeployChanges.To
            .SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DatabaseMigrator).Assembly, IsMigration)
            .WithTransactionPerScript()
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!result.Successful)
        {
            throw new InvalidOperationException($"Database migration {result.ErrorScript?.Name} failed.", result.Error);
        }
    }

    public static bool IsMigration(string resourceName) =>
        resourceName.StartsWith("PayLedger.Api.Database.Migrations.", StringComparison.Ordinal)
        && resourceName.EndsWith(".sql", StringComparison.Ordinal);
}

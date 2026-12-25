using PayLedger.Api.Database;

namespace PayLedger.Tests.Database;

[Collection(SqlServerCollection.Name)]
public class MigrationTests(SqlServerFixture database)
{
    private static int ScriptCount =>
        typeof(DatabaseMigrator).Assembly.GetManifestResourceNames().Count(DatabaseMigrator.IsMigration);

    [Fact]
    public async Task Every_migration_is_applied_to_a_new_database()
    {
        Assert.True(ScriptCount > 0, "No migration scripts are embedded in the API assembly.");
        Assert.Equal(ScriptCount, await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.SchemaVersions"));
        Assert.Equal(1, await database.ScalarAsync<int>("SELECT COUNT(*) FROM sys.schemas WHERE name = 'ledger'"));
    }

    // The API migrates on every start, so running the migrations again must change nothing.
    [Fact]
    public async Task Running_the_migrations_again_changes_nothing()
    {
        DatabaseMigrator.Migrate(database.ConnectionString);

        Assert.Equal(ScriptCount, await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.SchemaVersions"));
    }
}

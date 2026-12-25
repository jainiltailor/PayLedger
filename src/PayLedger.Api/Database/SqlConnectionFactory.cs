using Microsoft.Data.SqlClient;

namespace PayLedger.Api.Database;

// Opens connections to the PayLedger database. Each piece of work opens its own connection
// and, when it writes, its own SqlTransaction, so every transaction boundary is visible in the code.
public sealed class SqlConnectionFactory
{
    public SqlConnectionFactory(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Database is not set. Run the app with docker compose, or set ConnectionStrings__Database.");
        }

        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    // Runs work inside one SqlTransaction: committed if it finishes, rolled back if it throws.
    public async Task<T> InTransactionAsync<T>(Func<SqlConnection, SqlTransaction, Task<T>> work)
    {
        await using var connection = await OpenAsync();
        await using var transaction = connection.BeginTransaction();
        var result = await work(connection, transaction);
        await transaction.CommitAsync();
        return result;
    }

    public async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}

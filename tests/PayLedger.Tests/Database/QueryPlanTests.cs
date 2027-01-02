using System.Data;
using Microsoft.Data.SqlClient;

namespace PayLedger.Tests.Database;

// Runs an account lookup, then reads the plan SQL Server cached for it, to see whether it seeks on
// the code's unique index or scans every account.
[Collection(SqlServerCollection.Name)]
public class QueryPlanTests(SqlServerFixture database)
{
    private async Task<string> PlanAsync(SqlDbType parameterType)
    {
        var marker = $"plan-test-{Guid.NewGuid():N}";
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync();

        await using (var lookup = new SqlCommand($"SELECT Id FROM ledger.Accounts WHERE Code = @code /* {marker} */", connection))
        {
            lookup.Parameters.Add("@code", parameterType, 20).Value = "SYS-CLEARING";
            await lookup.ExecuteScalarAsync();
        }

        await using var plan = new SqlCommand(
            $"""
            SELECT CAST(p.query_plan AS nvarchar(max))
            FROM sys.dm_exec_cached_plans AS cp
            CROSS APPLY sys.dm_exec_sql_text(cp.plan_handle) AS t
            CROSS APPLY sys.dm_exec_query_plan(cp.plan_handle) AS p
            WHERE t.text LIKE '%{marker}%' AND t.text NOT LIKE '%dm_exec_cached_plans%';
            """,
            connection);
        return (string)(await plan.ExecuteScalarAsync())!;
    }

    [Fact]
    public async Task An_account_lookup_with_a_varchar_code_seeks_on_the_unique_index()
    {
        var plan = await PlanAsync(SqlDbType.VarChar);

        Assert.Contains("Index=\"[UQ_Accounts_Code]\"", plan);
        Assert.Contains("PhysicalOp=\"Index Seek\"", plan);
    }

    // The reason AccountStore sends codes as varchar: an nvarchar parameter makes SQL Server convert
    // every row's code before comparing, so it can't seek on the index.
    [Fact]
    public async Task An_account_lookup_with_an_nvarchar_code_converts_the_column_and_does_not_seek()
    {
        var plan = await PlanAsync(SqlDbType.NVarChar);

        Assert.Contains("CONVERT_IMPLICIT", plan);
        Assert.DoesNotContain("PhysicalOp=\"Index Seek\"", plan);
    }
}

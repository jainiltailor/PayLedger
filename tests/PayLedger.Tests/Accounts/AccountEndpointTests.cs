using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using PayLedger.Api.Accounts;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Accounts;

public class AccountEndpointTests(SqlServerFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task An_opened_account_can_be_read_back()
    {
        var code = UniqueCode();

        var created = await Client.PostAsJsonAsync("/accounts", new { code = code.ToLowerInvariant(), name = "Jane Smith" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal($"/accounts/{code}", created.Headers.Location?.OriginalString);
        var read = await Client.GetFromJsonAsync<AccountResponse>($"/accounts/{code}");
        Assert.Equal((code, "Jane Smith", AccountKind.Customer, "GBP"), (read!.Code, read.Name, read.Kind, read.Currency));
    }

    [Fact]
    public async Task The_same_code_cannot_be_opened_twice()
    {
        var code = UniqueCode();
        (await Client.PostAsJsonAsync("/accounts", new { code, name = "First" })).EnsureSuccessStatusCode();

        var second = await Client.PostAsJsonAsync("/accounts", new { code, name = "Second" });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("First", (await Client.GetFromJsonAsync<AccountResponse>($"/accounts/{code}"))!.Name);
    }

    [Fact]
    public async Task An_invalid_account_is_rejected_with_the_reason()
    {
        var response = await Client.PostAsJsonAsync("/accounts", new { code = "SYS-MINE", name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal(["code", "name"], problem!.Errors.Keys.Order());
    }

    [Fact]
    public async Task An_unknown_account_is_not_found()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/accounts/{UniqueCode()}")).StatusCode);
    }

    [Fact]
    public async Task Every_system_account_exists_after_startup()
    {
        foreach (var system in SystemAccounts.All)
        {
            var account = await Client.GetFromJsonAsync<AccountResponse>($"/accounts/{system.Code}");
            Assert.Equal((system.Name, AccountKind.System), (account!.Name, account.Kind));
        }
    }

    // The database refuses a customer account with a SYS- code even if the C# rule is bypassed.
    [Fact]
    public async Task The_database_refuses_a_customer_account_with_a_system_code()
    {
        var error = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() =>
            Database.ExecuteAsync("INSERT INTO ledger.Accounts (Code, Name, Kind) VALUES ('SYS-FAKE', 'Fake', 'Customer')"));
        Assert.Contains("CK_Accounts_SystemCode", error.Message);
    }
}

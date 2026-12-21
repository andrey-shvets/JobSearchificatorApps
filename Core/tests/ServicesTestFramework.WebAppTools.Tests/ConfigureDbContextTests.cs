using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServicesTestFramework.ExampleApi.Repositories;
using ServicesTestFramework.ExampleApi.Repositories.Entities;
using ServicesTestFramework.WebAppTools.Extensions;
using ServicesTestFramework.WebAppTools.Tests.Controllers;

namespace ServicesTestFramework.WebAppTools.Tests;

public class ConfigureDbContextTests : BaseTest
{
    [Test]
    public async Task Health_IsSuccessful_WithOKStatusCodeResponse()
    {
        await using var connection = await OpenInMemorySqliteConnection();
        await using var factory = CreateFactoryWithSqlite(connection);

        var testDatabaseClient = factory.CreateClient().ClientFor<ITestDatabaseController>();

        var healthResponse = await testDatabaseClient.Health();

        healthResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    public async Task SwapDbContext_AllowsToUseInMemorySqlite()
    {
        await using var connection = await OpenInMemorySqliteConnection();
        await using var factory = CreateFactoryWithSqlite(connection);

        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<TestDatabaseContext>().Database.EnsureCreatedAsync();

        var testDatabaseClient = factory.CreateClient().ClientFor<ITestDatabaseController>();

        var entityName = "Name";
        var entityIntValue = 42;

        var id = await testDatabaseClient.Add(entityName, entityIntValue);
        var newEntity = await testDatabaseClient.GetElement(id);

        var expected = new TestDatabaseEntity(id, entityName, entityIntValue);

        newEntity.Should().BeEquivalentTo(expected);
    }

    // An in-memory SQLite database lives as long as its connection is open, so the test owns the connection.
    private static async Task<SqliteConnection> OpenInMemorySqliteConnection()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        return connection;
    }

    private static WebApplicationFactory<Program> CreateFactoryWithSqlite(SqliteConnection connection) =>
        new WebApplicationBuilder<Program>()
            .SwapDbContext<TestDatabaseContext>(options => options.UseSqlite(connection))
            .Build();
}

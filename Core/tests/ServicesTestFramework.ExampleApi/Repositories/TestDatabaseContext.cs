using Microsoft.EntityFrameworkCore;
using ServicesTestFramework.ExampleApi.Repositories.Entities;

namespace ServicesTestFramework.ExampleApi.Repositories;

public class TestDatabaseContext(DbContextOptions<TestDatabaseContext> options) : DbContext(options)
{
    public DbSet<TestDatabaseEntity> TestDatabaseData => Set<TestDatabaseEntity>();
}

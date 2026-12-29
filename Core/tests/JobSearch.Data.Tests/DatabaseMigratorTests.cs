using JobSearch.Data.Jobs;
using JobSearch.Data.Tests.Infrastructure;
using Microsoft.Data.Sqlite;

namespace JobSearch.Data.Tests;

public class DatabaseMigratorTests
{
    private static MigrationScript CreateFirstTable { get; } = new(1, "CREATE TABLE first (value TEXT)");

    private static MigrationScript CreateSecondTable { get; } = new(2, "CREATE TABLE second (value TEXT)");

    [Test]
    public async Task CreateIfNotExists_NoDatabase_CreatesDatabaseThatCanBeMigrated()
    {
        await using var database = TestDatabase.WithoutFile();
        var migrator = database.Get<DatabaseMigrator>();

        await migrator.CreateIfNotExistsAsync(CancellationToken.None);

        await migrator.MigrateAsync(CancellationToken.None);
        var tables = await database.GetTablesAsync();
        tables.Should().BeEquivalentTo(SqliteSchema.Tables);
    }

    [Test]
    public async Task CreateIfNotExists_ExistingDatabase_KeepsData()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobsRepository = database.Get<IJobsRepository>();
        var jobId = await jobsRepository.AddAsync(TestJob.Job, TestJob.Metadata, CancellationToken.None);

        await database.Get<DatabaseMigrator>().CreateIfNotExistsAsync(CancellationToken.None);

        var savedJob = await jobsRepository.GetByIdAsync(jobId, CancellationToken.None);
        savedJob.Should().BeEquivalentTo(TestJob.Job);
    }

    [Test]
    public async Task CreateIfNotExists_MissingFolder_Throws()
    {
        await using var database = TestDatabase.WithoutFolder();
        var migrator = database.Get<DatabaseMigrator>();

        var create = () => migrator.CreateIfNotExistsAsync(CancellationToken.None);

        await create.Should().ThrowAsync<SqliteException>();
    }

    [Test]
    public async Task Migrate_EmptyDatabase_TurnsOnWalMode()
    {
        await using var database = new TestDatabase();

        await database.Get<DatabaseMigrator>().MigrateAsync(CancellationToken.None);

        database.UsesWalMode.Should().BeTrue();
    }

    [Test]
    public async Task Migrate_CurrentVersionWithoutWalMode_TurnsItOn()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        await database.TurnOffWalModeAsync();

        await database.Get<DatabaseMigrator>().MigrateAsync(CancellationToken.None);

        database.UsesWalMode.Should().BeTrue();
    }

    [Test]
    public async Task Migrate_NewerVersion_KeepsJournalMode()
    {
        await using var database = new TestDatabase();
        await database.MigratorWith(CreateFirstTable, CreateSecondTable).MigrateAsync(CancellationToken.None);
        await database.TurnOffWalModeAsync();

        await database.MigratorWith(CreateFirstTable).MigrateAsync(CancellationToken.None);

        database.UsesWalMode.Should().BeFalse();
    }

    [Test]
    public async Task Migrate_SeveralScripts_RunsThemInVersionOrder()
    {
        await using var database = new TestDatabase();
        var renameFirstTable = new MigrationScript(2, "ALTER TABLE first RENAME TO renamed");

        await database.MigratorWith(renameFirstTable, CreateFirstTable).MigrateAsync(CancellationToken.None);

        var tables = await database.GetTablesAsync();
        tables.Should().Equal("renamed");
    }

    [Test]
    public async Task Migrate_EmptyDatabase_CreatesAllTables()
    {
        await using var database = new TestDatabase();
        var latestVersion = MigrationScript.All.Max(script => script.Version);

        var result = await database.Get<DatabaseMigrator>().MigrateAsync(CancellationToken.None);

        result.Should().Be(new SchemaVersions(latestVersion, latestVersion));
        result.IsDatabaseNewer.Should().BeFalse();
        var storedVersions = await database.Get<DatabaseMigrator>().GetVersionsAsync(CancellationToken.None);
        storedVersions.Should().Be(result);
        var tables = await database.GetTablesAsync();
        tables.Should().BeEquivalentTo(SqliteSchema.Tables);
    }

    [Test]
    public async Task Migrate_CurrentVersion_KeepsData()
    {
        await using var database = new TestDatabase();
        var migrator = database.Get<DatabaseMigrator>();
        var jobsRepository = database.Get<IJobsRepository>();
        await migrator.MigrateAsync(CancellationToken.None);
        var jobId = await jobsRepository.AddAsync(TestJob.Job, TestJob.Metadata, CancellationToken.None);

        await migrator.MigrateAsync(CancellationToken.None);

        var savedJob = await jobsRepository.GetByIdAsync(jobId, CancellationToken.None);
        savedJob.Should().BeEquivalentTo(TestJob.Job);
    }

    [Test]
    public async Task Migrate_OlderVersion_RunsOnlyMissingScripts()
    {
        await using var database = new TestDatabase();
        await database.MigratorWith(CreateFirstTable).MigrateAsync(CancellationToken.None);

        // The first script would fail if it ran again.
        var result = await database.MigratorWith(CreateFirstTable, CreateSecondTable).MigrateAsync(CancellationToken.None);

        result.Should().Be(new SchemaVersions(Database: 2, Supported: 2));
        var tables = await database.GetTablesAsync();
        tables.Should().BeEquivalentTo("first", "second");
    }

    [Test]
    public async Task Migrate_NewerVersion_ReportsItAndChangesNothing()
    {
        await using var database = new TestDatabase();
        await database.MigratorWith(CreateFirstTable, CreateSecondTable).MigrateAsync(CancellationToken.None);

        var result = await database.MigratorWith(CreateFirstTable).MigrateAsync(CancellationToken.None);

        result.Should().Be(new SchemaVersions(Database: 2, Supported: 1));
        result.IsDatabaseNewer.Should().BeTrue();
        var tables = await database.GetTablesAsync();
        tables.Should().BeEquivalentTo("first", "second");
    }

    [Test]
    public async Task Migrate_ScriptFails_LeavesDatabaseUnchanged()
    {
        await using var database = new TestDatabase();
        var failingScript = new MigrationScript(3, "CREATE TABLE third (value TEXT); INSERT INTO unknown VALUES (1)");
        var firstMigrator = database.MigratorWith(CreateFirstTable);
        await firstMigrator.MigrateAsync(CancellationToken.None);
        var failingMigrator = database.MigratorWith(CreateFirstTable, CreateSecondTable, failingScript);

        var migrate = () => failingMigrator.MigrateAsync(CancellationToken.None);

        await migrate.Should().ThrowAsync<SqliteException>();
        var tables = await database.GetTablesAsync();
        tables.Should().Equal("first");
        var versions = await firstMigrator.GetVersionsAsync(CancellationToken.None);
        versions.Database.Should().Be(CreateFirstTable.Version);
    }
}

using AetherView.App.Data;
using AetherView.App.Data.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AetherView.Tests;

internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection connection;

    private TestDatabase(SqliteConnection connection)
    {
        this.connection = connection;

        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        ContextFactory = new Factory(options);
        Initializer = new AppDatabaseInitializer(ContextFactory);
        Projects = new ProjectRepository(ContextFactory, Initializer);
        Images = new ImageRepository(ContextFactory, Initializer);
    }

    public IDbContextFactory<AppDbContext> ContextFactory { get; }

    public AppDatabaseInitializer Initializer { get; }

    public ProjectRepository Projects { get; }

    public ImageRepository Images { get; }

    public static async Task<TestDatabase> CreateAsync()
    {
        SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();

        return new TestDatabase(connection);
    }

    public ValueTask DisposeAsync() => connection.DisposeAsync();

    private sealed class Factory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(CreateDbContext());
        }
    }
}

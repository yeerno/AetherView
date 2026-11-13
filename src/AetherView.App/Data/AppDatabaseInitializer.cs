using Microsoft.EntityFrameworkCore;

namespace AetherView.App.Data;

public interface IAppDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

public sealed class AppDatabaseInitializer(
    IDbContextFactory<AppDbContext> contextFactory) : IAppDatabaseInitializer
{
    private readonly SemaphoreSlim initializationLock = new(1, 1);
    private volatile bool initialized;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (initialized)
        {
            return;
        }

        await initializationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (initialized)
            {
                return;
            }

            await using AppDbContext context = await contextFactory
                .CreateDbContextAsync(cancellationToken)
                .ConfigureAwait(false);
            await context.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            initialized = true;
        }
        finally
        {
            initializationLock.Release();
        }
    }
}

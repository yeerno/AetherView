using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Services.Statistics;
using Microsoft.EntityFrameworkCore;

namespace AetherView.App.Data.Repositories;

public interface IStatisticsRepository
{
    /// <summary>Projects whose feedback was revealed (cancelled and invalidated ones are excluded).</summary>
    Task<IReadOnlyList<ProjectOutcomeRecord>> GetFinishedAsync(CancellationToken cancellationToken = default);

    Task<int> CountAwaitingFeedbackAsync(CancellationToken cancellationToken = default);
}

public sealed class StatisticsRepository(
    IDbContextFactory<AppDbContext> contextFactory,
    IAppDatabaseInitializer databaseInitializer) : IStatisticsRepository
{
    public async Task<IReadOnlyList<ProjectOutcomeRecord>> GetFinishedAsync(
        CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        List<ArvProject> projects = await context.Projects
            .AsNoTracking()
            .Include(project => project.PredictionResult)
            .Include(project => project.FeedbackResult)
            .Where(project => (project.Status == ArvProjectStatus.FeedbackRevealed
                    || project.Status == ArvProjectStatus.Completed)
                && project.FeedbackResult != null
                && project.PredictionResult != null)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return projects
            .Select(project => new ProjectOutcomeRecord(
                project.Id,
                project.Name,
                project.EventType,
                project.PlannedTrialCount,
                project.FeedbackResult!.RevealedAt,
                project.PredictionResult!.Decision,
                project.FeedbackResult.WasPredictionCorrect,
                project.PredictionResult.SignalDifference))
            .ToArray();
    }

    public async Task<int> CountAwaitingFeedbackAsync(CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);

        await using AppDbContext context = await contextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        return await context.Projects
            .CountAsync(
                project => project.Status == ArvProjectStatus.AwaitingEvent
                    || project.Status == ArvProjectStatus.AwaitingFeedback,
                cancellationToken)
            .ConfigureAwait(false);
    }
}

using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using AetherView.App.Services.Clock;
using AetherView.App.Services.Images;
using AetherView.App.Services.Notifications;
using AetherView.App.Services.Scoring;
using AetherView.App.Services.Sessions;

namespace AetherView.App.Services.Judging;

public sealed record JudgeableProject(Guid ProjectId, string Name);

public sealed record JudgingImageView(int Position, byte[] Content);

public sealed record JudgingTrialView(
    Guid TrialId,
    int SequenceNumber,
    IReadOnlyList<string> Notes,
    string? DrawingJson,
    int? SelectedPosition,
    decimal? Confidence);

public sealed record JudgingSnapshot(
    Guid ProjectId,
    string ProjectName,
    IReadOnlyList<JudgingTrialView> Trials,
    IReadOnlyList<JudgingImageView> Images);

public enum FinishJudgingStatus
{
    Predicted,
    UnjudgedTrialsNeedConfirmation,
    TooFewJudgements,
    Failed
}

public sealed record FinishJudgingResult(FinishJudgingStatus Status, int UnjudgedCount);

public interface IJudgingService
{
    Task<JudgeableProject?> FindJudgeableProjectAsync(CancellationToken cancellationToken);

    Task<JudgingSnapshot?> BeginAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>Stores the judgement; <paramref name="position"/> is the 1-based image position shown.</summary>
    Task<bool> SaveJudgementAsync(
        Guid projectId,
        Guid trialId,
        int position,
        decimal confidence,
        CancellationToken cancellationToken);

    Task<FinishJudgingResult> FinishAsync(
        Guid projectId,
        bool allowUnjudged,
        CancellationToken cancellationToken);
}

public sealed class JudgingService(
    IJudgingRepository judgingRepository,
    IImageStorage imageStorage,
    IDrawingStorage drawingStorage,
    IPredictionScoringService scoring,
    IClock clock,
    IReminderService? reminders = null) : IJudgingService
{
    public async Task<JudgeableProject?> FindJudgeableProjectAsync(CancellationToken cancellationToken)
    {
        ArvProject? project = await judgingRepository
            .FindJudgeableProjectAsync(cancellationToken)
            .ConfigureAwait(false);

        return project is null ? null : new JudgeableProject(project.Id, project.Name);
    }

    public async Task<JudgingSnapshot?> BeginAsync(Guid projectId, CancellationToken cancellationToken)
    {
        JudgingWorkspace? workspace = await judgingRepository
            .BeginJudgingAsync(projectId, clock.UtcNow, cancellationToken)
            .ConfigureAwait(false);

        return workspace is null
            ? null
            : await BuildAsync(workspace, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> SaveJudgementAsync(
        Guid projectId,
        Guid trialId,
        int position,
        decimal confidence,
        CancellationToken cancellationToken)
    {
        JudgingWorkspace? workspace = await judgingRepository
            .GetWorkspaceAsync(projectId, cancellationToken)
            .ConfigureAwait(false);

        if (workspace is null || position is < 1 or > 2)
        {
            return false;
        }

        DomainResult result = await judgingRepository
            .SaveJudgementAsync(
                projectId,
                trialId,
                workspace.Images[position - 1].ImageId,
                confidence,
                clock.UtcNow,
                cancellationToken)
            .ConfigureAwait(false);

        return result.IsSuccess;
    }

    public async Task<FinishJudgingResult> FinishAsync(
        Guid projectId,
        bool allowUnjudged,
        CancellationToken cancellationToken)
    {
        JudgingWorkspace? workspace = await judgingRepository
            .GetWorkspaceAsync(projectId, cancellationToken)
            .ConfigureAwait(false);

        if (workspace is null)
        {
            return new FinishJudgingResult(FinishJudgingStatus.Failed, 0);
        }

        IReadOnlyList<TrialJudgement> judgements = await judgingRepository
            .GetJudgementsAsync(projectId, cancellationToken)
            .ConfigureAwait(false);
        int unjudged = workspace.Trials.Count - judgements.Count;

        if (unjudged > 0 && !allowUnjudged)
        {
            return new FinishJudgingResult(FinishJudgingStatus.UnjudgedTrialsNeedConfirmation, unjudged);
        }

        if (judgements.Count < PredictionScoringV1.RequiredJudgedTrials(workspace.Trials.Count))
        {
            return new FinishJudgingResult(FinishJudgingStatus.TooFewJudgements, unjudged);
        }

        DateTimeOffset now = clock.UtcNow;
        DomainResult<PredictionResult> prediction = scoring.Calculate(workspace.Project, judgements, now);

        if (!prediction.IsSuccess || prediction.Value is null)
        {
            return new FinishJudgingResult(FinishJudgingStatus.Failed, unjudged);
        }

        DomainResult recorded = await judgingRepository
            .RecordPredictionAsync(projectId, prediction.Value, now, cancellationToken)
            .ConfigureAwait(false);

        if (recorded.IsSuccess && reminders is not null)
        {
            // A reminder problem must never undo or hide a recorded prediction.
            try
            {
                await reminders.ScheduleForProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                System.Diagnostics.Debug.WriteLine($"Reminder scheduling failed: {exception.GetType().Name}");
            }
        }

        return new FinishJudgingResult(
            recorded.IsSuccess ? FinishJudgingStatus.Predicted : FinishJudgingStatus.Failed,
            unjudged);
    }

    private async Task<JudgingSnapshot> BuildAsync(
        JudgingWorkspace workspace,
        CancellationToken cancellationToken)
    {
        List<JudgingImageView> images = [];

        for (int index = 0; index < workspace.Images.Count; index++)
        {
            byte[] content = [];

            await using Stream? stream = await imageStorage
                .OpenReadAsync(workspace.Images[index].StorageKey, cancellationToken)
                .ConfigureAwait(false);

            if (stream is not null)
            {
                using MemoryStream buffer = new();
                await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
                content = buffer.ToArray();
            }

            images.Add(new JudgingImageView(index + 1, content));
        }

        List<JudgingTrialView> trials = [];

        foreach (JudgingTrial trial in workspace.Trials)
        {
            string? drawing = trial.DrawingKey is { } key
                ? await drawingStorage.ReadAsync(key, cancellationToken).ConfigureAwait(false)
                : null;
            int? position = trial.SelectedImageId is { } selected
                ? workspace.Images.ToList().FindIndex(image => image.ImageId == selected) + 1
                : null;

            trials.Add(new JudgingTrialView(
                trial.TrialId,
                trial.SequenceNumber,
                string.IsNullOrWhiteSpace(trial.Notes)
                    ? []
                    : trial.Notes.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                drawing,
                position is > 0 ? position : null,
                trial.Confidence));
        }

        return new JudgingSnapshot(workspace.Project.Id, workspace.Project.Name, trials, images);
    }
}

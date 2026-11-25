using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Results;

namespace AetherView.App.Data.Repositories;

/// <summary>A trial prepared for judging; image order is independent of the outcome mapping.</summary>
public sealed record JudgingTrial(
    Guid TrialId,
    int SequenceNumber,
    string? Notes,
    string? DrawingKey,
    Guid? SelectedImageId,
    decimal? Confidence);

public sealed record JudgingImage(Guid ImageId, string StorageKey);

public sealed record JudgingWorkspace(
    ArvProject Project,
    IReadOnlyList<JudgingTrial> Trials,
    IReadOnlyList<JudgingImage> Images);

public interface IJudgingRepository
{
    Task<ArvProject?> FindJudgeableProjectAsync(CancellationToken cancellationToken = default);

    /// <summary>Moves TrialsCompleted to JudgingInProgress (idempotent) and returns the workspace.</summary>
    Task<JudgingWorkspace?> BeginJudgingAsync(
        Guid projectId,
        DateTimeOffset at,
        CancellationToken cancellationToken = default);

    Task<JudgingWorkspace?> GetWorkspaceAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<DomainResult> SaveJudgementAsync(
        Guid projectId,
        Guid trialId,
        Guid selectedImageId,
        decimal confidence,
        DateTimeOffset at,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TrialJudgement>> GetJudgementsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<DomainResult> RecordPredictionAsync(
        Guid projectId,
        PredictionResult prediction,
        DateTimeOffset at,
        CancellationToken cancellationToken = default);

    Task<PredictionSummary?> GetPredictionAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}

public sealed record PredictionSummary(ArvProject Project, PredictionResult Prediction);

using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using AetherView.App.Services.Clock;
using AetherView.App.Services.Images;
using AetherView.App.Services.Notifications;

namespace AetherView.App.Services.Feedback;

public enum FeedbackPhase
{
    /// <summary>The project has not reached the feedback stage (e.g. still judging).</summary>
    NotReady,
    WaitingForFeedbackTime,
    ReadyToReveal,
    Revealed,
    Completed
}

public sealed record FeedbackView(
    Guid ProjectId,
    string ProjectName,
    string Question,
    string OutcomeAName,
    string OutcomeBName,
    PredictionDecision? Prediction,
    DateTimeOffset FeedbackAvailableAt,
    FeedbackPhase Phase,
    ActualOutcome? ActualOutcome,
    byte[] RevealedImage,
    bool? WasPredictionCorrect,
    DateTimeOffset? RevealedAt)
{
    public string? PredictedOutcomeName => Prediction switch
    {
        PredictionDecision.OutcomeA => OutcomeAName,
        PredictionDecision.OutcomeB => OutcomeBName,
        _ => null
    };

    public string? WinnerName => ActualOutcome switch
    {
        Domain.Enums.ActualOutcome.OutcomeA => OutcomeAName,
        Domain.Enums.ActualOutcome.OutcomeB => OutcomeBName,
        _ => null
    };
}

public enum RevealStatus
{
    Revealed,
    NotYetAvailable,
    AlreadyRevealed,
    NotAllowed,
    Failed
}

public interface IFeedbackService
{
    Task<Guid?> FindPendingProjectAsync(CancellationToken cancellationToken);

    Task<FeedbackView?> GetAsync(Guid projectId, CancellationToken cancellationToken);

    Task<RevealStatus> RevealAsync(
        Guid projectId,
        ActualOutcome actualOutcome,
        CancellationToken cancellationToken);

    Task<bool> CompleteAsync(Guid projectId, CancellationToken cancellationToken);
}

public sealed class FeedbackService(
    IFeedbackRepository repository,
    IFeedbackRevealService revealService,
    IImageStorage imageStorage,
    IClock clock,
    IReminderService? reminders = null) : IFeedbackService
{
    public async Task<Guid?> FindPendingProjectAsync(CancellationToken cancellationToken)
    {
        ArvProject? project = await repository.FindPendingAsync(cancellationToken).ConfigureAwait(false);

        return project?.Id;
    }

    public async Task<FeedbackView?> GetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        ArvProject? project = await repository.GetAsync(projectId, cancellationToken).ConfigureAwait(false);

        if (project is null)
        {
            return null;
        }

        FeedbackPhase phase = project.Status switch
        {
            ArvProjectStatus.AwaitingEvent or ArvProjectStatus.AwaitingFeedback =>
                clock.UtcNow >= project.FeedbackAvailableAt
                    ? FeedbackPhase.ReadyToReveal
                    : FeedbackPhase.WaitingForFeedbackTime,
            ArvProjectStatus.FeedbackRevealed => FeedbackPhase.Revealed,
            ArvProjectStatus.Completed => FeedbackPhase.Completed,
            _ => FeedbackPhase.NotReady
        };

        FeedbackResult? feedback = project.FeedbackResult;
        byte[] image = [];

        if (feedback is not null && phase is FeedbackPhase.Revealed or FeedbackPhase.Completed)
        {
            image = await LoadImageAsync(feedback.RevealedImageId, cancellationToken).ConfigureAwait(false);
        }

        return new FeedbackView(
            project.Id,
            project.Name,
            project.Question,
            project.OutcomeAName,
            project.OutcomeBName,
            project.PredictionResult?.Decision,
            project.FeedbackAvailableAt,
            phase,
            feedback?.ActualOutcome,
            image,
            feedback?.WasPredictionCorrect,
            feedback?.RevealedAt);
    }

    public async Task<RevealStatus> RevealAsync(
        Guid projectId,
        ActualOutcome actualOutcome,
        CancellationToken cancellationToken)
    {
        DomainResult result = await repository.UpdateAsync(
            projectId,
            project =>
            {
                if (project.FeedbackResult is not null)
                {
                    return DomainResult.Failure(DomainError.FeedbackAlreadyRevealed);
                }

                DateTimeOffset now = clock.UtcNow;

                if (project.Status is ArvProjectStatus.AwaitingEvent)
                {
                    if (now < project.FeedbackAvailableAt)
                    {
                        return DomainResult.Failure(DomainError.FeedbackNotAvailable);
                    }

                    DomainResult promoted = project.MarkAwaitingFeedback(now);

                    if (!promoted.IsSuccess)
                    {
                        return promoted;
                    }
                }

                DomainResult<FeedbackResult> revealed = revealService.Reveal(project, actualOutcome);

                return revealed.IsSuccess ? DomainResult.Success() : DomainResult.Failure(revealed.Error);
            },
            cancellationToken).ConfigureAwait(false);

        if (result.IsSuccess && reminders is not null)
        {
            await reminders.CancelForProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        }

        return result.IsSuccess
            ? RevealStatus.Revealed
            : result.Error switch
            {
                DomainError.FeedbackNotAvailable => RevealStatus.NotYetAvailable,
                DomainError.FeedbackAlreadyRevealed => RevealStatus.AlreadyRevealed,
                DomainError.InvalidProjectStatus or DomainError.ActualOutcomeRequired => RevealStatus.NotAllowed,
                _ => RevealStatus.Failed
            };
    }

    public async Task<bool> CompleteAsync(Guid projectId, CancellationToken cancellationToken)
    {
        DomainResult result = await repository
            .UpdateAsync(projectId, project => project.Complete(clock.UtcNow), cancellationToken)
            .ConfigureAwait(false);

        return result.IsSuccess;
    }

    private async Task<byte[]> LoadImageAsync(Guid imageId, CancellationToken cancellationToken)
    {
        string? key = await repository.GetImageStorageKeyAsync(imageId, cancellationToken).ConfigureAwait(false);

        if (key is null)
        {
            return [];
        }

        await using Stream? stream = await imageStorage.OpenReadAsync(key, cancellationToken).ConfigureAwait(false);

        if (stream is null)
        {
            return [];
        }

        using MemoryStream buffer = new();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);

        return buffer.ToArray();
    }
}

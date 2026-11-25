using System.Security.Cryptography;
using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using AetherView.App.Services.Clock;
using AetherView.App.Services.Images;
using AetherView.App.Services.Randomization;

namespace AetherView.App.Services.Projects;

public enum ProtocolCheck
{
    OutcomesAreDifferent,
    FeedbackTimeIsValid,
    ImageLibraryAvailable,
    ReadyForTrials
}

public enum ProtocolLockStatus
{
    Locked,
    ProjectNotFound,
    ImageLibraryUnavailable,
    NotLockable,
    Failed
}

/// <summary>
/// Presentation-safe view of a project protocol. It intentionally carries no
/// image or outcome-to-image information.
/// </summary>
public sealed record ProtocolReview(
    Guid ProjectId,
    string Name,
    string Question,
    string OutcomeAName,
    string OutcomeBName,
    DateTimeOffset EventStartsAt,
    DateTimeOffset FeedbackAvailableAt,
    int PlannedTrialCount,
    bool IsLocked,
    IReadOnlyDictionary<ProtocolCheck, bool> Checks)
{
    public bool CanLock => !IsLocked && Checks.Values.All(passed => passed);
}

public interface IProtocolLockService
{
    Task<ProtocolReview?> GetReviewAsync(Guid projectId, CancellationToken cancellationToken);

    Task<ProtocolLockStatus> LockAsync(Guid projectId, CancellationToken cancellationToken);
}

public sealed class ProtocolLockService(
    IProjectRepository projectRepository,
    IImageLibrary imageLibrary,
    IBlindAssignmentService assignmentService,
    IClock clock) : IProtocolLockService
{
    public async Task<ProtocolReview?> GetReviewAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        ArvProject? project = await projectRepository
            .GetByIdAsync(projectId, cancellationToken)
            .ConfigureAwait(false);

        if (project is null)
        {
            return null;
        }

        IReadOnlyList<ImageAsset> images = await imageLibrary
            .GetUsableImagesAsync(cancellationToken)
            .ConfigureAwait(false);

        bool outcomesDiffer = !string.Equals(
            project.OutcomeAName,
            project.OutcomeBName,
            StringComparison.OrdinalIgnoreCase);
        bool feedbackValid = project.FeedbackAvailableAt > project.EventStartsAt;
        bool imagesAvailable = HasBothTemperatures(images);
        bool isDraft = project.Status is ArvProjectStatus.Draft;

        Dictionary<ProtocolCheck, bool> checks = new()
        {
            [ProtocolCheck.OutcomesAreDifferent] = outcomesDiffer,
            [ProtocolCheck.FeedbackTimeIsValid] = feedbackValid,
            [ProtocolCheck.ImageLibraryAvailable] = imagesAvailable,
            [ProtocolCheck.ReadyForTrials] = isDraft && outcomesDiffer && feedbackValid && imagesAvailable
        };

        return new ProtocolReview(
            project.Id,
            project.Name,
            project.Question,
            project.OutcomeAName,
            project.OutcomeBName,
            project.EventStartsAt,
            project.FeedbackAvailableAt,
            project.PlannedTrialCount,
            !isDraft,
            checks);
    }

    public async Task<ProtocolLockStatus> LockAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        ArvProject? project = await projectRepository
            .GetByIdAsync(projectId, cancellationToken)
            .ConfigureAwait(false);

        if (project is null)
        {
            return ProtocolLockStatus.ProjectNotFound;
        }

        if (project.Status is not ArvProjectStatus.Draft || project.HasLockedAssignment)
        {
            return ProtocolLockStatus.NotLockable;
        }

        IReadOnlyList<ImageAsset> images = await imageLibrary
            .GetUsableImagesAsync(cancellationToken)
            .ConfigureAwait(false);

        ImageAsset[] warmImages = [.. images.Where(image => image.Temperature is ImageTemperature.Warm)];
        ImageAsset[] coldImages = [.. images.Where(image => image.Temperature is ImageTemperature.Cold)];

        if (warmImages.Length == 0 || coldImages.Length == 0)
        {
            return ProtocolLockStatus.ImageLibraryUnavailable;
        }

        DomainResult<BlindAssignment> assignment = assignmentService.Create(
            project.Id,
            ImageSelector.Pick(warmImages, RandomNumberGenerator.GetInt32),
            ImageSelector.Pick(coldImages, RandomNumberGenerator.GetInt32));

        if (!assignment.IsSuccess || assignment.Value is null)
        {
            return ProtocolLockStatus.Failed;
        }

        DomainResult result = await projectRepository
            .LockProtocolAsync(project.Id, assignment.Value, clock.UtcNow, cancellationToken)
            .ConfigureAwait(false);

        return result.IsSuccess ? ProtocolLockStatus.Locked : ProtocolLockStatus.Failed;
    }

    private static bool HasBothTemperatures(IReadOnlyList<ImageAsset> images)
    {
        return images.Any(image => image.Temperature is ImageTemperature.Warm)
            && images.Any(image => image.Temperature is ImageTemperature.Cold);
    }
}

using System.Collections.ObjectModel;
using System.Globalization;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Projects;

public sealed record ProtocolCheckItemViewModel(string Text, bool Passed)
{
    public string Glyph => Passed ? "✓" : "✕";

    public string Accent => Passed ? "#52D7A7" : "#FF7084";
}

public sealed partial class LockProtocolViewModel : WorkflowViewModelBase
{
    private readonly IProtocolLockService? lockService;
    private Guid projectId;

    public LockProtocolViewModel(
        IProtocolLockService? lockService,
        IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        this.lockService = lockService;
    }

    public ObservableCollection<ProtocolCheckItemViewModel> ValidationChecks { get; } = [];

    public string ImagePool { get; } = "1 Warm + 1 Cold image";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LockProtocolCommand))]
    public partial bool IsConfirmationAccepted { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LockProtocolCommand))]
    public partial bool CanLock { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LockProtocolCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string Question { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OutcomeAName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OutcomeBName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EventStartsAt { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FeedbackAvailableAt { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PlannedTrials { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string? Message { get; set; }

    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    public async Task LoadAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        this.projectId = projectId;

        if (lockService is null)
        {
            return;
        }

        try
        {
            ProtocolReview? review = await lockService.GetReviewAsync(projectId, cancellationToken);

            if (review is null)
            {
                Message = "This project could not be found.";
                CanLock = false;

                return;
            }

            Apply(review);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The protocol could not be loaded. Nothing was changed.";
            CanLock = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteLock), AllowConcurrentExecutions = false)]
    private async Task LockProtocolAsync(CancellationToken cancellationToken)
    {
        if (lockService is null || IsConfirmationAccepted is false)
        {
            return;
        }

        IsBusy = true;
        Message = null;

        try
        {
            ProtocolLockStatus status = await lockService.LockAsync(projectId, cancellationToken);

            if (status is ProtocolLockStatus.Locked)
            {
                await NavigateAsync(WorkflowPreviewDestination.Preparation, cancellationToken);

                return;
            }

            Message = status switch
            {
                ProtocolLockStatus.ImageLibraryUnavailable =>
                    "The image library needs at least one warm and one cold image. The project stays a draft.",
                ProtocolLockStatus.NotLockable => "This protocol is already locked or can no longer be locked.",
                ProtocolLockStatus.ProjectNotFound => "This project could not be found.",
                _ => "The protocol could not be locked. Nothing was changed; please try again."
            };

            await LoadAsync(projectId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The protocol could not be locked. Nothing was changed; please try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanExecuteLock() => IsConfirmationAccepted && CanLock && !IsBusy;

    private void Apply(ProtocolReview review)
    {
        Question = review.Question;
        OutcomeAName = review.OutcomeAName;
        OutcomeBName = review.OutcomeBName;
        EventStartsAt = string.Create(
            CultureInfo.CurrentCulture,
            $"{review.EventStartsAt.ToLocalTime():MMM d, yyyy  ·  h:mm tt}");
        TimeSpan lead = review.FeedbackAvailableAt - review.EventStartsAt;
        FeedbackAvailableAt = lead.TotalHours >= 1
            ? $"{Math.Round(lead.TotalHours):0} Hours after start"
            : $"{Math.Round(lead.TotalMinutes):0} Minutes after start";
        PlannedTrials = review.PlannedTrialCount.ToString(CultureInfo.CurrentCulture);

        ValidationChecks.Clear();

        foreach ((ProtocolCheck check, bool passed) in review.Checks)
        {
            ValidationChecks.Add(new ProtocolCheckItemViewModel(Describe(check), passed));
        }

        CanLock = review.CanLock;

        if (review.IsLocked)
        {
            Message = "This protocol is locked and read-only.";
        }
        else if (!review.Checks[ProtocolCheck.ImageLibraryAvailable])
        {
            Message = "Add at least one warm and one cold image to the library before locking.";
        }
    }

    private static string Describe(ProtocolCheck check)
    {
        return check switch
        {
            ProtocolCheck.OutcomesAreDifferent => "Outcomes are different",
            ProtocolCheck.FeedbackTimeIsValid => "Feedback time is valid",
            ProtocolCheck.ImageLibraryAvailable => "Image library available",
            _ => "Ready for trials"
        };
    }
}

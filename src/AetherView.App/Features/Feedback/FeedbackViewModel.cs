using System.Globalization;
using AetherView.App.Domain.Enums;
using AetherView.App.Services.Feedback;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Feedback;

public sealed partial class FeedbackViewModel : WorkflowViewModelBase
{
    private readonly IFeedbackService? feedbackService;
    private Guid projectId;
    private ActualOutcome? pendingOutcome;

    public FeedbackViewModel()
        : this(null, null)
    {
    }

    public FeedbackViewModel(
        IFeedbackService? feedbackService,
        IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        this.feedbackService = feedbackService;
    }

    [ObservableProperty]
    public partial string ProjectName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Question { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OutcomeAName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OutcomeBName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AvailabilityText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusTitle { get; set; } = "Feedback";

    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string? Message { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SelectOutcomeCommand))]
    public partial bool CanChoose { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotRevealed))]
    [NotifyCanExecuteChangedFor(nameof(CompleteProjectCommand))]
    public partial bool IsRevealed { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPendingSelection))]
    public partial string? PendingWinnerName { get; set; }

    [ObservableProperty]
    public partial string? WinnerName { get; set; }

    [ObservableProperty]
    public partial byte[] RevealedImage { get; set; } = [];

    [ObservableProperty]
    public partial string RevealedAtText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PredictionResultText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PredictionAccent { get; set; } = "#96A3BE";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CompleteProjectCommand))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmRevealCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CompleteProjectCommand))]
    public partial bool IsCompleted { get; set; }

    [ObservableProperty]
    public partial bool CanPostpone { get; set; }

    [ObservableProperty]
    public partial bool CanSnooze { get; set; }

    public bool IsNotRevealed => !IsRevealed;

    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    public bool HasPendingSelection => PendingWinnerName is not null;

    public async Task LoadAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        this.projectId = projectId;

        if (feedbackService is null)
        {
            return;
        }

        try
        {
            FeedbackView? view = await feedbackService.GetAsync(projectId, cancellationToken);

            if (view is null)
            {
                Message = "This project could not be found.";

                return;
            }

            Apply(view);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "Feedback could not be loaded. Nothing was changed.";
        }
    }

    [RelayCommand(CanExecute = nameof(CanChoose))]
    private void SelectOutcome(string? outcome)
    {
        pendingOutcome = outcome switch
        {
            "A" => ActualOutcome.OutcomeA,
            "B" => ActualOutcome.OutcomeB,
            _ => null
        };
        PendingWinnerName = pendingOutcome switch
        {
            ActualOutcome.OutcomeA => OutcomeAName,
            ActualOutcome.OutcomeB => OutcomeBName,
            _ => null
        };
        ConfirmRevealCommand.NotifyCanExecuteChanged();
    }

[RelayCommand(AllowConcurrentExecutions = false)]
    private async Task PostponeAsync(string? hours, CancellationToken cancellationToken)
    {
        if (feedbackService is null || !double.TryParse(hours, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) || value <= 0)
        {
            return;
        }

        try
        {
            PostponeStatus status = await feedbackService.PostponeAsync(
                projectId,
                TimeSpan.FromHours(value),
                cancellationToken);

            await LoadAsync(projectId, cancellationToken);
            Message = status switch
            {
                PostponeStatus.Postponed => "Feedback time moved. The reminder was rescheduled.",
                PostponeStatus.NotAllowed => "Feedback time can no longer be changed.",
                _ => "The feedback time could not be changed. Nothing was changed."
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The feedback time could not be changed. Nothing was changed.";
        }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task SnoozeAsync(string? hours, CancellationToken cancellationToken)
    {
        if (feedbackService is null || !double.TryParse(hours, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) || value <= 0)
        {
            return;
        }

        try
        {
            ReminderOutcome outcome = await feedbackService.SnoozeReminderAsync(
                projectId,
                TimeSpan.FromHours(value),
                cancellationToken);

            Message = outcome switch
            {
                ReminderOutcome.Scheduled => "We will remind you again later.",
                ReminderOutcome.DisabledInSettings => "Reminders are turned off in Settings.",
                ReminderOutcome.PermissionDenied => "Notification permission is denied, so no reminder was set.",
                _ => "The reminder could not be set. You can still reveal feedback here at any time."
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The reminder could not be set.";
        }
    }

    [RelayCommand]
    private void CancelSelection()
    {
        pendingOutcome = null;
        PendingWinnerName = null;
        ConfirmRevealCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanConfirm), AllowConcurrentExecutions = false)]
    private async Task ConfirmRevealAsync(CancellationToken cancellationToken)
    {
        if (feedbackService is null || pendingOutcome is not { } outcome)
        {
            return;
        }

        IsBusy = true;

        try
        {
            RevealStatus status = await feedbackService.RevealAsync(projectId, outcome, cancellationToken);

            Message = status switch
            {
                RevealStatus.Revealed => null,
                RevealStatus.NotYetAvailable => "Feedback is not available yet.",
                RevealStatus.AlreadyRevealed => "The result was already revealed and cannot change.",
                RevealStatus.NotAllowed => "This project is not ready for feedback.",
                _ => "The result could not be saved. Nothing was revealed; please try again."
            };

            PendingWinnerName = null;
            pendingOutcome = null;
            await LoadAsync(projectId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The result could not be saved. Nothing was revealed; please try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanComplete), AllowConcurrentExecutions = false)]
    private async Task CompleteProjectAsync(CancellationToken cancellationToken)
    {
        if (feedbackService is null)
        {
            return;
        }

        IsBusy = true;

        try
        {
            if (await feedbackService.CompleteAsync(projectId, cancellationToken))
            {
                await NavigateAsync(WorkflowPreviewDestination.Projects, cancellationToken);
            }
            else
            {
                Message = "The project could not be completed. Nothing was changed.";
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The project could not be completed. Nothing was changed.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanConfirm() => !IsBusy && pendingOutcome is not null;

    private bool CanComplete() => IsRevealed && !IsCompleted && !IsBusy;

    private void Apply(FeedbackView view)
    {
        ProjectName = view.ProjectName;
        Question = view.Question;
        OutcomeAName = view.OutcomeAName;
        OutcomeBName = view.OutcomeBName;
        AvailabilityText = string.Create(
            CultureInfo.CurrentCulture,
            $"{view.FeedbackAvailableAt.ToLocalTime():MMM d, yyyy 'at' h:mm tt}");
        IsRevealed = view.Phase is FeedbackPhase.Revealed or FeedbackPhase.Completed;
        IsCompleted = view.Phase is FeedbackPhase.Completed;
        CanChoose = view.Phase is FeedbackPhase.ReadyToReveal;
        CanPostpone = view.Phase is FeedbackPhase.ReadyToReveal or FeedbackPhase.WaitingForFeedbackTime;
        CanSnooze = view.Phase is FeedbackPhase.ReadyToReveal;

        (StatusTitle, StatusText) = view.Phase switch
        {
            FeedbackPhase.WaitingForFeedbackTime =>
                ("Feedback is not ready", $"It becomes available on {AvailabilityText}."),
            FeedbackPhase.ReadyToReveal =>
                ("Feedback is ready", "The event is over. Enter the real result to reveal the image."),
            FeedbackPhase.Revealed or FeedbackPhase.Completed =>
                ("Feedback revealed", "The result is recorded and cannot be changed."),
            _ => ("Not ready", "Finish the trials and judging first.")
        };

        if (IsRevealed)
        {
            WinnerName = view.WinnerName;
            RevealedImage = view.RevealedImage;
            RevealedAtText = view.RevealedAt is { } at
                ? string.Create(CultureInfo.CurrentCulture, $"Revealed at {at.ToLocalTime():HH:mm}")
                : string.Empty;
            (PredictionResultText, PredictionAccent) = view.WasPredictionCorrect switch
            {
                true => ("Prediction Hit", "#52D7A7"),
                false => ("Prediction Miss", "#FF7084"),
                _ => ("No prediction made", "#96A3BE")
            };
        }
        else
        {
            WinnerName = null;
            RevealedImage = [];
        }
    }
}

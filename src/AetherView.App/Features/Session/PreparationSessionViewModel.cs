using AetherView.App.Services.Judging;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Sessions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Session;

public sealed partial class PreparationSessionViewModel : WorkflowViewModelBase
{
    private static readonly (string Name, string Series)[] Tracks =
    [
        ("Silence", "No audio. The audio library is not available yet.")
    ];

    private readonly ITrialSessionService? sessionService;
    private readonly IJudgingService? judgingService;
    private int trackIndex;
    private Guid? projectId;
    private Guid? judgingProjectId;

    public PreparationSessionViewModel(
        ITrialSessionService? sessionService,
        IWorkflowPreviewNavigationService? navigationService,
        IJudgingService? judgingService = null)
        : base(navigationService)
    {
        this.sessionService = sessionService;
        this.judgingService = judgingService;

        Checklist =
        [
            new ChecklistItemViewModel("Headphones connected", "Audio output verified", true),
            new ChecklistItemViewModel("Notifications muted", "Do Not Disturb is on", true),
            new ChecklistItemViewModel("Quiet place", "Minimize distractions", true),
            new ChecklistItemViewModel("Drawing canvas ready", "Test your drawing area", true)
        ];
    }

    public IReadOnlyList<ChecklistItemViewModel> Checklist { get; }

    [ObservableProperty]
    public partial string ProjectName { get; set; } = "No project ready";

    [ObservableProperty]
    public partial string AudioTrack { get; set; } = Tracks[0].Name;

    [ObservableProperty]
    public partial string AudioSeries { get; set; } = Tracks[0].Series;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SessionDurationDisplay))]
    [NotifyPropertyChangedFor(nameof(EstimatedTime))]
    public partial double SessionDuration { get; set; } = 10;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstimatedTime))]
    [NotifyPropertyChangedFor(nameof(PlannedTrialsDisplay))]
    public partial int PlannedTrials { get; set; } = 12;

    [ObservableProperty]
    public partial string StartText { get; set; } = "✦  Start Session";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartSessionCommand))]
    public partial bool HasProject { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartSessionCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string? Message { get; set; } = "Lock a protocol in Projects to prepare a session.";

    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    public string PlannedTrialsDisplay => PlannedTrials.ToString();

    public string SessionDurationDisplay => $"{(int)Math.Round(SessionDuration):00}:00";

    public int TrialSeconds => CalculateTrialSeconds(SessionDuration, PlannedTrials);

    public string EstimatedTime => $"Time per trial: ~{TrialSeconds / 60}:{TrialSeconds % 60:00} min";

    internal static int CalculateTrialSeconds(double sessionMinutes, int plannedTrials)
    {
        if (plannedTrials <= 0)
        {
            return 180;
        }

        return Math.Clamp((int)Math.Round(sessionMinutes * 60 / plannedTrials), 30, 600);
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (sessionService is null)
        {
            return;
        }

        try
        {
            SessionCandidate? candidate = await sessionService.FindCandidateAsync(cancellationToken);

            judgingProjectId = null;
            StartText = "✦  Start Session";

            if (candidate is null)
            {
                projectId = null;
                JudgeableProject? judgeable = judgingService is null
                    ? null
                    : await judgingService.FindJudgeableProjectAsync(cancellationToken);

                if (judgeable is not null)
                {
                    judgingProjectId = judgeable.ProjectId;
                    ProjectName = judgeable.Name;
                    HasProject = true;
                    StartText = "✦  Continue to Judging";
                    Message = "Trials are finished. Judge them to calculate the prediction.";

                    return;
                }

                HasProject = false;
                ProjectName = "No project ready";
                Message = "Lock a protocol in Projects to prepare a session.";

                return;
            }

            projectId = candidate.ProjectId;
            ProjectName = candidate.Name;
            PlannedTrials = candidate.PlannedTrials;
            HasProject = true;
            Message = candidate.IsInProgress
                ? $"Session in progress: {candidate.CompletedTrials} of {candidate.PlannedTrials} trials done."
                : null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            HasProject = false;
            Message = "The session could not be prepared. Nothing was changed.";
        }
    }

    [RelayCommand]
    private void ChangeTrack()
    {
        trackIndex = (trackIndex + 1) % Tracks.Length;
        AudioTrack = Tracks[trackIndex].Name;
        AudioSeries = Tracks[trackIndex].Series;
    }

    [RelayCommand(CanExecute = nameof(CanStart), AllowConcurrentExecutions = false)]
    private async Task StartSessionAsync(CancellationToken cancellationToken)
    {
        if (judgingProjectId is { } judgingId)
        {
            await NavigateToProjectPageAsync(ProjectPage.Judging, judgingId, cancellationToken);

            return;
        }

        if (sessionService is null || projectId is not { } id)
        {
            return;
        }

        IsBusy = true;

        try
        {
            TrialSessionSnapshot? snapshot = await sessionService.BeginAsync(id, cancellationToken);

            if (snapshot is null)
            {
                Message = "The session could not be started. Nothing was changed.";

                return;
            }

            await NavigateToSessionAsync(id, TrialSeconds, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The session could not be started. Nothing was changed.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task SaveForLaterAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.Projects, cancellationToken);
    }

    private bool CanStart() => HasProject && !IsBusy;
}

public sealed partial class ChecklistItemViewModel(
    string title,
    string description,
    bool isChecked) : ObservableObject
{
    public string Title { get; } = title;

    public string Description { get; } = description;

    [ObservableProperty]
    public partial bool IsChecked { get; set; } = isChecked;

    [RelayCommand]
    private void Toggle()
    {
        IsChecked = !IsChecked;
    }
}

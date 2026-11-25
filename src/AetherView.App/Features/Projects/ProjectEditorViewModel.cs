using System.Collections.ObjectModel;
using AetherView.App.Domain;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Projects;

public sealed partial class ProjectEditorViewModel : WorkflowViewModelBase
{
    private readonly IProjectCreationService? creationService;
    private readonly IWorkflowPreviewNavigationService? navigationService;

    public ProjectEditorViewModel(
        IProjectCreationService? creationService,
        IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        this.creationService = creationService;
        this.navigationService = navigationService;

        DateTime start = DateTime.Today.AddDays(1);

        EventStartDate = start;
        EventStartTime = new TimeSpan(10, 0, 0);
        FeedbackDate = start.AddDays(1);
        FeedbackTime = new TimeSpan(10, 0, 0);
    }

    public IReadOnlyList<string> EventTypes { get; } =
        ["Sports", "Finance / Markets", "Politics", "Technology", "Environment", "Other"];

    public IReadOnlyList<string> ProtocolSummary { get; } =
        ["Offline", "Blind Assignment", "Manual Feedback"];

    public ObservableCollection<string> ValidationMessages { get; } = [];

    public double MinimumTrials => ProtocolDefaults.MinimumTrialCount;

    public double MaximumTrials => ProtocolDefaults.MaximumTrialCount;

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEventTypeMissing))]
    public partial string? EventType { get; set; }

    public bool IsEventTypeMissing => EventType is null;

    [ObservableProperty]
    public partial string Question { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OutcomeAName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OutcomeBName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime EventStartDate { get; set; }

    [ObservableProperty]
    public partial TimeSpan EventStartTime { get; set; }

    [ObservableProperty]
    public partial DateTime FeedbackDate { get; set; }

    [ObservableProperty]
    public partial TimeSpan FeedbackTime { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlannedTrialCount))]
    public partial double PlannedTrialsValue { get; set; } = 12;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveDraftCommand))]
    public partial bool IsSaving { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    public int PlannedTrialCount => (int)Math.Round(PlannedTrialsValue);

    public bool HasValidationMessages => ValidationMessages.Count > 0;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    partial void OnErrorMessageChanged(string? value)
    {
        OnPropertyChanged(nameof(HasError));
    }

    internal static DateTimeOffset ToDateTimeOffset(DateTime date, TimeSpan time, TimeZoneInfo zone)
    {
        DateTime local = DateTime.SpecifyKind(date.Date + time, DateTimeKind.Unspecified);

        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }

    [RelayCommand(CanExecute = nameof(CanSubmit), AllowConcurrentExecutions = false)]
    private async Task ContinueAsync(CancellationToken cancellationToken)
    {
        Guid? projectId = await CreateDraftAsync(cancellationToken);

        if (projectId is { } id && navigationService is not null)
        {
            await navigationService.NavigateToLockProtocolAsync(id, cancellationToken);
        }
    }

    [RelayCommand(CanExecute = nameof(CanSubmit), AllowConcurrentExecutions = false)]
    private async Task SaveDraftAsync(CancellationToken cancellationToken)
    {
        if (await CreateDraftAsync(cancellationToken) is not null)
        {
            await NavigateAsync(WorkflowPreviewDestination.Projects, cancellationToken);
        }
    }

    private bool CanSubmit() => !IsSaving && creationService is not null;

    private async Task<Guid?> CreateDraftAsync(CancellationToken cancellationToken)
    {
        if (creationService is null)
        {
            return null;
        }

        ErrorMessage = null;
        IsSaving = true;

        try
        {
            ProjectDraft draft = new(
                Name,
                Question,
                OutcomeAName,
                OutcomeBName,
                ToDateTimeOffset(EventStartDate, EventStartTime, TimeZoneInfo.Local),
                ToDateTimeOffset(FeedbackDate, FeedbackTime, TimeZoneInfo.Local),
                PlannedTrialCount,
                EventType);

            ProjectCreationResult result = await creationService
                .CreateDraftAsync(draft, cancellationToken);

            ValidationMessages.Clear();

            foreach (ProjectDraftIssue issue in result.Issues)
            {
                ValidationMessages.Add(ProjectDraftIssueMessages.Describe(issue));
            }

            OnPropertyChanged(nameof(HasValidationMessages));

            return result.ProjectId;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch
        {
            ErrorMessage = "The project could not be saved. Your input is still here; please try again.";

            return null;
        }
        finally
        {
            IsSaving = false;
        }
    }
}

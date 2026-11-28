using AetherView.App.Services.Judging;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Scoring;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Judging;

public sealed partial class JudgingViewModel : WorkflowViewModelBase
{
    internal const double DefaultConfidence = 2.0;

    private readonly IJudgingService? judgingService;
    private IReadOnlyList<JudgingTrialView> trials = [];
    private (int? Position, double Confidence)[] drafts = [];
    private Guid projectId;
    private bool unjudgedConfirmed;

    public JudgingViewModel()
        : this(null, null)
    {
    }

    public JudgingViewModel(
        IJudgingService? judgingService,
        IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        this.judgingService = judgingService;
    }

    /// <summary>Raised when the page must show the current trial's sketch (null clears it).</summary>
    public event EventHandler<string?>? DrawingChanged;

    [ObservableProperty]
    public partial string ProjectName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial byte[] FirstImage { get; set; } = [];

    [ObservableProperty]
    public partial byte[] SecondImage { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TrialCounter))]
    [NotifyPropertyChangedFor(nameof(NextText))]
    [NotifyCanExecuteChangedFor(nameof(PreviousTrialCommand))]
    public partial int CurrentIndex { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FirstImageSelected))]
    [NotifyPropertyChangedFor(nameof(SecondImageSelected))]
    [NotifyPropertyChangedFor(nameof(IsJudged))]
    public partial int SelectedImage { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConfidenceDisplay))]
    public partial double Confidence { get; set; } = DefaultConfidence;

    [ObservableProperty]
    public partial string TrialNotes { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string? Message { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextTrialCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextTrialCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviousTrialCommand))]
    public partial bool IsLoaded { get; set; }

    public bool FirstImageSelected => SelectedImage == 1;

    public bool SecondImageSelected => SelectedImage == 2;

    public bool IsJudged => SelectedImage != 0;

    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    public int TotalTrials => trials.Count;

    public string TrialCounter => TotalTrials == 0 ? "No trials" : $"Trial {CurrentIndex + 1} of {TotalTrials}";

    public string ConfidenceDisplay => Confidence.ToString("0.0");

    public string NextText => unjudgedConfirmed
        ? "Finish anyway"
        : CurrentIndex >= TotalTrials - 1 ? "Finish" : "Next Trial";

    public async Task LoadAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        this.projectId = projectId;

        if (judgingService is null)
        {
            return;
        }

        try
        {
            JudgingSnapshot? snapshot = await judgingService.BeginAsync(projectId, cancellationToken);

            if (snapshot is null || snapshot.Trials.Count == 0)
            {
                Message = "Judging is not available for this project.";
                IsLoaded = false;

                return;
            }

            ProjectName = snapshot.ProjectName;
            trials = snapshot.Trials;
            drafts = [.. trials.Select(trial => (
                trial.SelectedPosition,
                trial.Confidence is { } stored ? (double)stored : DefaultConfidence))];
            FirstImage = snapshot.Images[0].Content;
            SecondImage = snapshot.Images[1].Content;
            unjudgedConfirmed = false;

            int firstOpen = trials.ToList().FindIndex(trial => trial.SelectedPosition is null);
            CurrentIndex = Math.Max(0, firstOpen);
            ShowCurrent();
            OnPropertyChanged(nameof(TotalTrials));
            OnPropertyChanged(nameof(TrialCounter));
            IsLoaded = true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "Judging could not be loaded. Nothing was changed.";
            IsLoaded = false;
        }
    }

    [RelayCommand]
    private void SelectImage(string? image)
    {
        SelectedImage = image == "2" ? 2 : image == "1" ? 1 : 0;
        unjudgedConfirmed = false;
        OnPropertyChanged(nameof(NextText));
    }

    [RelayCommand(CanExecute = nameof(CanInteract), AllowConcurrentExecutions = false)]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (await PersistCurrentAsync(cancellationToken) && SelectedImage != 0)
        {
            Message = "Judgement saved.";
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private async Task PreviousTrialAsync(CancellationToken cancellationToken)
    {
        if (!await PersistCurrentAsync(cancellationToken))
        {
            return;
        }

        CurrentIndex--;
        ShowCurrent();
    }

    [RelayCommand(CanExecute = nameof(CanInteract), AllowConcurrentExecutions = false)]
    private async Task NextTrialAsync(CancellationToken cancellationToken)
    {
        if (!await PersistCurrentAsync(cancellationToken))
        {
            return;
        }

        if (CurrentIndex < TotalTrials - 1)
        {
            CurrentIndex++;
            ShowCurrent();

            return;
        }

        await FinishAsync(cancellationToken);
    }

    private bool CanInteract() => IsLoaded && !IsBusy;

    private bool CanGoPrevious() => IsLoaded && CurrentIndex > 0;

    private async Task FinishAsync(CancellationToken cancellationToken)
    {
        if (judgingService is null)
        {
            await NavigateAsync(WorkflowPreviewDestination.Prediction, cancellationToken);

            return;
        }

        IsBusy = true;

        try
        {
            FinishJudgingResult result = await judgingService.FinishAsync(
                projectId,
                unjudgedConfirmed,
                cancellationToken);

            switch (result.Status)
            {
                case FinishJudgingStatus.Predicted:
                    await NavigateToProjectPageAsync(ProjectPage.Prediction, projectId, cancellationToken);
                    break;
                case FinishJudgingStatus.UnjudgedTrialsNeedConfirmation:
                    unjudgedConfirmed = true;
                    Message = $"{result.UnjudgedCount} trial(s) have no judgement and will be skipped. "
                        + "Tap Finish anyway to continue, or go back to judge them.";
                    OnPropertyChanged(nameof(NextText));
                    break;
                case FinishJudgingStatus.TooFewJudgements:
                    Message = $"Judge at least {PredictionScoringV1.RequiredJudgedTrials(TotalTrials)} trial(s) to calculate a prediction.";
                    break;
                default:
                    Message = "The prediction could not be calculated. Nothing was changed.";
                    break;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The prediction could not be calculated. Nothing was changed.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<bool> PersistCurrentAsync(CancellationToken cancellationToken)
    {
        if (drafts.Length == 0)
        {
            return true;
        }

        drafts[CurrentIndex] = (SelectedImage == 0 ? null : SelectedImage, Confidence);

        if (judgingService is null || SelectedImage == 0)
        {
            return true;
        }

        try
        {
            bool saved = await judgingService.SaveJudgementAsync(
                projectId,
                trials[CurrentIndex].TrialId,
                SelectedImage,
                Math.Round((decimal)Confidence, 1),
                cancellationToken);

            if (!saved)
            {
                Message = "The judgement could not be saved. Please try again.";
            }

            return saved;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch
        {
            Message = "The judgement could not be saved. Please try again.";

            return false;
        }
    }

    private void ShowCurrent()
    {
        (int? position, double confidence) = drafts[CurrentIndex];
        JudgingTrialView trial = trials[CurrentIndex];

        SelectedImage = position ?? 0;
        Confidence = confidence;
        TrialNotes = trial.Notes.Count == 0
            ? "No notes were taken for this trial."
            : string.Join(" · ", trial.Notes);
        Message = null;
        unjudgedConfirmed = false;
        OnPropertyChanged(nameof(NextText));
        OnPropertyChanged(nameof(TrialCounter));
        DrawingChanged?.Invoke(this, trial.DrawingJson);
    }
}

using System.Collections.ObjectModel;
using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Session;

public sealed partial class SessionViewModel : WorkflowViewModelBase
{
    internal const int TrialDurationSeconds = 180;
    internal const int MaximumNotes = 10;

    public SessionViewModel()
        : this(null)
    {
    }

    public SessionViewModel(IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        TrialSegments = [.. Enumerable.Range(0, TotalTrials).Select(_ => new TrialSegmentViewModel())];
        RemainingSeconds = TrialDurationSeconds;
        RefreshSegments();
    }

    public int TotalTrials { get; } = 12;

    public ObservableCollection<string> Notes { get; } = [];

    public IReadOnlyList<TrialSegmentViewModel> TrialSegments { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TrialCounter))]
    [NotifyPropertyChangedFor(nameof(NextTrialText))]
    public partial int CurrentTrial { get; set; } = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemainingDisplay))]
    [NotifyPropertyChangedFor(nameof(ElapsedDisplay))]
    [NotifyPropertyChangedFor(nameof(RemainingProgress))]
    [NotifyPropertyChangedFor(nameof(StateText))]
    public partial int RemainingSeconds { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    [NotifyPropertyChangedFor(nameof(PauseText))]
    [NotifyPropertyChangedFor(nameof(PauseGlyph))]
    public partial bool IsPaused { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CompletedTrialsText))]
    public partial int CompletedTrials { get; set; }

    [ObservableProperty]
    public partial bool IsEraserActive { get; set; }

    [ObservableProperty]
    public partial bool IsAddingNote { get; set; }

    [ObservableProperty]
    public partial string NewNote { get; set; } = string.Empty;

    public string TrialCounter => $"Trial {CurrentTrial} of {TotalTrials}";

    public string CompletedTrialsText => $"{CompletedTrials} / {TotalTrials}";

    public string NotesCounter => $"{Notes.Count} / {MaximumNotes}";

    public string RemainingDisplay => FormatTime(RemainingSeconds);

    public string ElapsedDisplay => FormatTime(TrialDurationSeconds - RemainingSeconds);

    public double RemainingProgress => (double)RemainingSeconds / TrialDurationSeconds;

    public string StateText => RemainingSeconds == 0 ? "Time is up" : IsPaused ? "Paused" : "Active";

    public string PauseText => IsPaused ? "Resume" : "Pause";

    public string PauseGlyph => IsPaused ? "▶" : "❚❚";

    public string NextTrialText => CurrentTrial >= TotalTrials ? "Finish" : "Next Trial";

    /// <summary>Advances the countdown by one second; called by the page timer.</summary>
    public void Tick()
    {
        if (IsPaused || RemainingSeconds <= 0)
        {
            return;
        }

        RemainingSeconds--;
    }

    [RelayCommand]
    private void TogglePause()
    {
        IsPaused = !IsPaused;
    }

    [RelayCommand]
    private void UsePen()
    {
        IsEraserActive = false;
    }

    [RelayCommand]
    private void UseEraser()
    {
        IsEraserActive = true;
    }

    [RelayCommand]
    private void ToggleNoteEditor()
    {
        IsAddingNote = !IsAddingNote;
    }

    [RelayCommand]
    private void AddNote()
    {
        string note = NewNote.Trim();

        if (note.Length > 0 && Notes.Count < MaximumNotes)
        {
            Notes.Add(note);
            OnPropertyChanged(nameof(NotesCounter));
        }

        NewNote = string.Empty;
        IsAddingNote = false;
    }

    [RelayCommand]
    private void RemoveNote(string? note)
    {
        if (note is not null && Notes.Remove(note))
        {
            OnPropertyChanged(nameof(NotesCounter));
        }
    }

    [RelayCommand]
    private void SaveTrial()
    {
        CompletedTrials = Math.Max(CompletedTrials, CurrentTrial);
        RefreshSegments();
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task NextTrialAsync(CancellationToken cancellationToken)
    {
        SaveTrial();

        if (CurrentTrial >= TotalTrials)
        {
            await NavigateAsync(WorkflowPreviewDestination.Judging, cancellationToken);
            return;
        }

        CurrentTrial++;
        RemainingSeconds = TrialDurationSeconds;
        IsPaused = false;
        Notes.Clear();
        OnPropertyChanged(nameof(NotesCounter));
        RefreshSegments();
    }

    private void RefreshSegments()
    {
        for (int index = 0; index < TrialSegments.Count; index++)
        {
            TrialSegments[index].IsFilled = index < CompletedTrials;
        }
    }

    private static string FormatTime(int seconds)
    {
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }
}

public sealed partial class TrialSegmentViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Color))]
    public partial bool IsFilled { get; set; }

    public string Color => IsFilled ? "#7C5CF0" : "#1D2A4B";
}

using System.Collections.ObjectModel;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Sessions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Session;

public sealed partial class SessionViewModel : WorkflowViewModelBase
{
    internal const int DefaultTrialDurationSeconds = 180;
    internal const int TrialDurationSeconds = DefaultTrialDurationSeconds;
    internal const int MaximumNotes = 10;
    private const int AutosaveIntervalSeconds = 5;

    private readonly ITrialSessionService? sessionService;
    private readonly SemaphoreSlim saveGate = new(1, 1);
    private Guid? projectId;
    private int trialSeconds = DefaultTrialDurationSeconds;
    private int ticksSinceSave;

    public SessionViewModel()
        : this(null, null)
    {
    }

    public SessionViewModel(
        ITrialSessionService? sessionService,
        IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
        this.sessionService = sessionService;
        TrialSegments = [.. Enumerable.Range(0, TotalTrials).Select(_ => new TrialSegmentViewModel())];
        RemainingSeconds = trialSeconds;
        RefreshSegments();
    }

    /// <summary>Raised when the page must replace the sketch with the given JSON (null clears it).</summary>
    public event EventHandler<string?>? DrawingLoaded;

    public int TotalTrials { get; private set; } = 12;

    public ObservableCollection<string> Notes { get; } = [];

    public IReadOnlyList<TrialSegmentViewModel> TrialSegments { get; private set; }

    public string? CurrentDrawingJson { get; private set; }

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string? Message { get; set; }

    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    public string TrialCounter => $"Trial {CurrentTrial} of {TotalTrials}";

    public string CompletedTrialsText => $"{CompletedTrials} / {TotalTrials}";

    public string NotesCounter => $"{Notes.Count} / {MaximumNotes}";

    public string RemainingDisplay => FormatTime(RemainingSeconds);

    public string ElapsedDisplay => FormatTime(trialSeconds - RemainingSeconds);

    public double RemainingProgress => trialSeconds == 0 ? 0 : (double)RemainingSeconds / trialSeconds;

    public string StateText => RemainingSeconds == 0 ? "Time is up" : IsPaused ? "Paused" : "Active";

    public string PauseText => IsPaused ? "Resume" : "Pause";

    public string PauseGlyph => IsPaused ? "▶" : "❚❚";

    public string NextTrialText => CurrentTrial >= TotalTrials ? "Finish" : "Next Trial";

    public async Task LoadAsync(Guid projectId, int trialSeconds, CancellationToken cancellationToken = default)
    {
        this.projectId = projectId;
        this.trialSeconds = trialSeconds > 0 ? trialSeconds : DefaultTrialDurationSeconds;

        if (sessionService is null)
        {
            return;
        }

        try
        {
            TrialSessionSnapshot? snapshot = await sessionService.LoadAsync(projectId, cancellationToken);

            if (snapshot is null || snapshot.TrialId is null)
            {
                Message = "This session is not active. Open Session to prepare it.";

                return;
            }

            ApplySnapshot(snapshot);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The session could not be loaded. Nothing was changed.";
        }
    }

    /// <summary>Advances the countdown by one second; called by the page timer.</summary>
    public void Tick()
    {
        if (IsPaused || RemainingSeconds <= 0)
        {
            return;
        }

        RemainingSeconds--;

        if (++ticksSinceSave >= AutosaveIntervalSeconds)
        {
            _ = SaveNowAsync();
        }
    }

    /// <summary>Called by the page when the sketch changes.</summary>
    public void UpdateDrawing(string drawingJson)
    {
        CurrentDrawingJson = drawingJson;
        _ = SaveNowAsync();
    }

    public async Task SaveNowAsync()
    {
        ticksSinceSave = 0;

        if (sessionService is null || projectId is not { } id)
        {
            return;
        }

        await saveGate.WaitAsync();
        try
        {
            await sessionService.SaveProgressAsync(
                id,
                [.. Notes],
                trialSeconds - RemainingSeconds,
                CurrentDrawingJson,
                CancellationToken.None);
        }
        catch
        {
            Message = "Autosave failed. Your work stays on screen; keep this page open.";
        }
        finally
        {
            saveGate.Release();
        }
    }

    [RelayCommand]
    private void TogglePause()
    {
        IsPaused = !IsPaused;

        if (IsPaused)
        {
            _ = SaveNowAsync();
        }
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
            _ = SaveNowAsync();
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
            _ = SaveNowAsync();
        }
    }

    [RelayCommand]
    private async Task SaveTrialAsync()
    {
        if (sessionService is null)
        {
            CompletedTrials = Math.Max(CompletedTrials, CurrentTrial);
            RefreshSegments();

            return;
        }

        await SaveNowAsync();
        Message = "Trial progress saved.";
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task NextTrialAsync(CancellationToken cancellationToken)
    {
        if (sessionService is null || projectId is not { } id)
        {
            await AdvancePreviewAsync(cancellationToken);

            return;
        }

        try
        {
            await saveGate.WaitAsync(cancellationToken);
            TrialSessionSnapshot? snapshot;

            try
            {
                snapshot = await sessionService.CompleteTrialAsync(
                    id,
                    [.. Notes],
                    trialSeconds - RemainingSeconds,
                    CurrentDrawingJson,
                    cancellationToken);
            }
            finally
            {
                saveGate.Release();
            }

            if (snapshot is null)
            {
                Message = "The trial could not be completed. Nothing was changed.";

                return;
            }

            if (snapshot.IsFinished)
            {
                CompletedTrials = snapshot.CompletedTrials;
                RefreshSegments();
                await NavigateToProjectPageAsync(ProjectPage.Judging, id, cancellationToken);

                return;
            }

            ApplySnapshot(snapshot);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            Message = "The trial could not be completed. Nothing was changed.";
        }
    }

    private async Task AdvancePreviewAsync(CancellationToken cancellationToken)
    {
        CompletedTrials = Math.Max(CompletedTrials, CurrentTrial);
        RefreshSegments();

        if (CurrentTrial >= TotalTrials)
        {
            await NavigateAsync(WorkflowPreviewDestination.Judging, cancellationToken);

            return;
        }

        CurrentTrial++;
        RemainingSeconds = trialSeconds;
        IsPaused = false;
        Notes.Clear();
        OnPropertyChanged(nameof(NotesCounter));
        CurrentDrawingJson = null;
        DrawingLoaded?.Invoke(this, null);
    }

    private void ApplySnapshot(TrialSessionSnapshot snapshot)
    {
        TotalTrials = snapshot.TotalTrials;

        if (TrialSegments.Count != snapshot.TotalTrials)
        {
            TrialSegments = [.. Enumerable.Range(0, snapshot.TotalTrials).Select(_ => new TrialSegmentViewModel())];
            OnPropertyChanged(nameof(TrialSegments));
        }

        CurrentTrial = snapshot.CurrentTrialNumber;
        CompletedTrials = snapshot.CompletedTrials;
        RemainingSeconds = Math.Max(0, trialSeconds - snapshot.ElapsedSeconds);
        IsPaused = false;
        Message = null;
        Notes.Clear();

        foreach (string note in snapshot.Notes.Take(MaximumNotes))
        {
            Notes.Add(note);
        }

        CurrentDrawingJson = snapshot.DrawingJson;
        ticksSinceSave = 0;
        OnPropertyChanged(nameof(TotalTrials));
        OnPropertyChanged(nameof(TrialCounter));
        OnPropertyChanged(nameof(NotesCounter));
        OnPropertyChanged(nameof(CompletedTrialsText));
        RefreshSegments();
        DrawingLoaded?.Invoke(this, snapshot.DrawingJson);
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

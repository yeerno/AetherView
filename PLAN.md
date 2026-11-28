# Aether View — Implementation Plan

## 1. Objective

Build a stable offline-first MVP of Aether View using .NET MAUI and .NET 11.

The MVP must support the complete basic ARV workflow:

1. Create a binary project.
2. Select one warm and one cold image.
3. Randomly assign images to outcomes.
4. Lock the protocol.
5. Record multiple trials.
6. Perform self-judging.
7. Calculate a prediction.
8. Schedule a feedback notification.
9. Enter the actual winner.
10. Reveal the winner's assigned image.
11. Store the result and update statistics.

The solution must remain intentionally small:

- one production MAUI project;
- one unit test project.

## 2. MVP boundaries

### Included

- local projects;
- binary outcomes;
- warm and cold image library;
- cryptographically secure outcome assignment;
- text notes;
- drawing canvas;
- configurable trial count;
- self-judging;
- configurable confidence values;
- prediction calculation;
- local feedback notifications;
- manual winner entry;
- full-screen feedback image;
- local SQLite persistence;
- basic statistics;
- dark and light theme;
- Android and Windows as initial development targets.

### Excluded from MVP

- automatic sports result retrieval;
- cloud synchronization;
- user accounts;
- social functions;
- bookmaker integration;
- automated betting;
- AI image analysis;
- AI drawing assessment;
- lunar and solar correlations;
- public rankings;
- real-time device synchronization;
- embedded commercial Hemi-Sync recordings.

## 3. Architecture

### Projects

```text
AetherView.App
AetherView.Tests
```

### Architecture style

Use MVVM as the presentation architecture inside the MAUI project. Apply SOLID principles
and established design patterns where they solve concrete problems, without adding speculative
abstraction layers.

Current examples include dependency injection for application composition, repositories for
SQLite access, explicit domain state transitions, and result types for expected domain failures.
Keep responsibilities focused and dependencies directed through small interfaces.

```text
UI -> ViewModel -> Service/Repository -> SQLite
                   |
                   -> Domain rules
```

The application does not need separate Domain, Application, and Infrastructure projects for the MVP. Separation is achieved through folders, namespaces, interfaces, and tests.

### Main folders

```text
src/AetherView.App/
├── Domain/
├── Data/
├── Services/
├── Features/
├── Controls/
├── Converters/
└── Resources/
```

### Dependency rules

- Pages may reference their ViewModels.
- ViewModels may reference domain types and service interfaces.
- Domain rules must not reference MAUI controls.
- Persistence code must not contain UI logic.
- Notification services must be accessed through an interface.
- Hidden assignments must only be accessed through a dedicated service.
- Tests should reference production code without starting a MAUI application.

## 4. Proposed domain model

### Entities

```text
ArvProject
ProtocolConfiguration
ImageAsset
BlindAssignment
ArvTrial
TrialDrawing
TrialJudgement
PredictionResult
FeedbackResult
AudioTrack
UserSettings
AuditEvent
```

### Important enums

```text
ArvProjectStatus
ImageTemperature
PredictionDecision
ActualOutcome
TrialStatus
AuditEventType
```

### Recommended project fields

```text
Id
Name
Question
OutcomeAName
OutcomeBName
EventStartsAt
FeedbackAvailableAt
PlannedTrialCount
Status
ProtocolVersion
ScoringAlgorithmVersion
CreatedAt
UpdatedAt
```

### Recommended image fields

```text
Id
StorageKey
OriginalDisplayName
Temperature
IsBuiltIn
IsEnabled
UsageCount
LastUsedAt
CreatedAt
```

`StorageKey` must not reveal whether the image is warm, cold, or assigned to a particular outcome.

### Recommended blind-assignment fields

```text
Id
ProjectId
WarmImageId
ColdImageId
OutcomeAImageId
OutcomeBImageId
CreatedAt
IsLocked
RevealedAt
```

The application must validate that:

- one image is warm;
- one image is cold;
- the two image identifiers differ;
- each outcome has exactly one image;
- the assignment cannot change after protocol lock.

## 5. Project state machine

Allowed transitions:

```text
Draft -> ProtocolLocked
ProtocolLocked -> TrialsInProgress
TrialsInProgress -> TrialsCompleted
TrialsCompleted -> JudgingInProgress
JudgingInProgress -> PredictionCalculated
PredictionCalculated -> AwaitingEvent
AwaitingEvent -> AwaitingFeedback
AwaitingFeedback -> FeedbackRevealed
FeedbackRevealed -> Completed
```

Exceptional transitions:

```text
Draft -> Cancelled
ProtocolLocked -> Invalidated
TrialsInProgress -> Invalidated
TrialsCompleted -> Invalidated
JudgingInProgress -> Invalidated
AwaitingEvent -> Cancelled
```

Every transition should be implemented through explicit domain methods or a state transition service.

Avoid directly assigning arbitrary status values from ViewModels.

## 6. Layout source of truth and implementation path

### Canonical layout source

The visual source of truth for the MAUI screens is:

```text
src/AetherView.App/Docs/Layout/
```

The reference files are design inputs only. Runtime pages and ViewModels remain in
`src/AetherView.App/Features/` and must follow MVVM, dependency-injection, compiled
binding, accessibility, and protocol-blindness rules.

### Layout map

| Reference | MAUI feature | Implementation status |
| --- | --- | --- |
| `MAIN_VIEW.png` | Previous Home reference | Replaced for Home by the statistics layout at the user's request. |
| `PROJECTS_VIEW.png` | `Features/Projects/ProjectsPage` + `ProjectsViewModel` | Implemented with dummy project cards |
| `NEW_PROJECT_VIEW.png` | `Features/Projects/ProjectEditorPage` + `ProjectEditorViewModel` | Implemented as a preview form |
| `LOCK_PROTOCOL_VIEW.png` | `Features/Projects/LockProtocolPage` + `LockProtocolViewModel` | Implemented as a safe preview |
| `PREPARATION_SESSION_VIEW.png` | `Features/Session/PreparationSessionPage` + `PreparationSessionViewModel` | Implemented as a preview |
| `SESSION_VIEW.png` | `Features/Session/SessionPage` + `SessionViewModel` | Implemented; timer and canvas remain placeholders |
| `SELF_JUDGING_VIEW.png` | `Features/Judging/JudgingPage` + `JudgingViewModel` | Implemented with neutral image placeholders |
| `PREDICTION_VIEW.png` | `Features/Prediction/PredictionPage` + `PredictionViewModel` | Implemented with neutral score cards |
| `FEEDBACK_VIEW.png` | `Features/Feedback/FeedbackPage` + `FeedbackViewModel` | Implemented with protected reveal state |
| `AETHER_STATS_VIEW.png` | `Features/Home/HomePage` + `HomeViewModel`; `Features/Statistics/StatisticsPage` + `StatisticsViewModel` | Home uses the statistics layout with clearly marked chart previews and a persisted recent-project list; Statistics uses preview analytics. |

`SettingsPage`, `StartPage`, and `HistoryPage` currently have no dedicated image in
`Docs/Layout`. They remain supporting screens and use the same shared visual system.

### Layout implementation plan

1. [x] Extract the common palette, card, typography, field, chip, button, and
   navigation patterns into shared XAML resources.
2. [x] Change the application shell to the five primary destinations shown in the
   references: Home, Projects, Session, Stats, and Settings.
3. [x] Rebuild the existing mapped pages from the corresponding references.
4. [x] Add the missing Lock Protocol, Preparation Session, and Prediction pages with
   dedicated ViewModels and DI registrations.
5. [x] Use explicit dummy presentation data until SQLite repositories are implemented.
6. [x] Connect a safe preview path through all workflow layouts; domain mutations,
   persistence, scoring, and reveal remain unimplemented.
7. [ ] Manually validate phone and tablet rendering on Windows and Android. Compiled
   bindings, Windows build, Android build, and unit tests pass in the CLI.

The primary Shell destinations now share navigation icons and a common card, typography,
and light/dark color treatment. Projects, session preparation, statistics, and settings
still contain preview content; the remaining workflow pages need the same theme review.

### Safety adjustments to the references

- Judging images are named only `Image 1` and `Image 2`; they never include Outcome,
  warm/cold, filename, or storage-key information.
- Lock review displays the two textual outcomes and the fact that a warm/cold pair
  will be assigned, but never displays the generated mapping.
- Prediction score cards remain image-number based and do not expose the mapping.
- The Feedback image area stays protected until feedback time and actual-outcome
  confirmation have passed the domain rule.
- Audio, canvas persistence, notifications, and database writes are visual placeholders
  in this layout pass, not claimed as implemented behavior.

## 7. Delivery stages

### Current implementation status

Last updated: 2026-11-25 (after Stages 8–9 and reminder postpone/snooze).

| Stage | Status | Summary |
| --- | --- | --- |
| Stage 0 — Repository bootstrap | In progress | The solution, MAUI project, xUnit project, SDK pinning, central package management, documentation, restore, build, test, and Windows CLI launch flow exist. Manual UI review remains; Android builds report two duplicate SQLite native-library warnings. |
| Stage 1 — Application shell and navigation | In progress | All ten canonical layouts from `Docs/Layout` have Page/ViewModel mappings, shared Aether styling, DI registration, and a connected preview route. Manual device-size review and real workflow behavior remain. |
| Stage 2 — Domain model and protocol rules | In progress | The domain foundation now includes audited lifecycle transitions, explicit cancellation/invalidation rules, and monotonic transition timestamps. Scoring policy, remaining validation, and several domain tests are still pending. |
| Stage 3 — SQLite persistence | In progress | EF Core configurations, initial migration, migration initialization, project/image repositories, atomic protocol locking, and SQLite integration tests are implemented. Project creation and protocol lock are now wired to the repositories; trial, judgement, and feedback writes remain. |
| Stage 4 — Project creation | Mostly done | The editor validates input (`ProjectDraftValidator`), persists drafts, and opens the Lock Protocol page by project id; locking creates and stores the blind assignment atomically (`ProtocolLockService`), and the review never exposes it. Projects and Home list persisted projects. Event Type is persisted (migration `ProjectEventType`). Remaining: editing an existing draft, read-only display of locked fields, and manual device validation. |
| Stage 5 — Image library | Mostly done | Eight generated abstract images (4 warm, 4 cold, `Resources/Raw/ImageLibrary` + `manifest.json`) are imported once into private storage under opaque GUID names (`ImageLibrary`, `LocalImageStorage`), de-duplicated by SHA-256, with enable flag, usage counter and last-used time (migration `ImageLibraryMetadata`). Locking only uses enabled, readable images and avoids the most recently used one when possible; a library summary shows in Settings. Remaining: user image import, an enable/disable UI, and replacing the generated placeholders with licensed artwork. |
| Stage 6 — ARV trials | In progress | Preparation derives the per-trial length from the session duration and starts the session (`TrialSessionService`, `TrialRepository`; migration `TrialProgress`). The session page creates the trials, autosaves notes, elapsed time and the normalized sketch (JSON under opaque names), resumes after an app restart, completes trials with timestamps, and finishes the trial phase before opening judging. Trial code never loads the blind assignment. Remaining: audio, resume after OS suspension on mobile devices, and a manual check on Android. |
| Stage 7 — Self-judging | Mostly done | Decisions for `scoring-v1`: each judged trial credits its confidence (0.1–4.0) to the outcome of the selected image; skipped trials score 0; low-confidence trials are included; signal difference = \|A−B\|/(A+B); a difference below 10 % (or a tie) is `NoPrediction`; at least 3 judged trials are required (or all of them when fewer than 3 are planned; the planned trial count is configurable from 1 to 15); judgements can be revised until the final submission; unjudged trials need an explicit "Finish anyway"; recalculation is impossible because the prediction is recorded once and the project moves on (`AwaitingEvent`). Images are shown as "Image 1/2" ordered by opaque id, so the position never reveals the mapping, and the prediction page shows outcome totals instead of image totals. Judging resumes at the first unjudged trial. Remaining: manual Android check and a sketch/notes-free judging layout review on tablets. |
| Stage 8 — Feedback scheduling and reveal | Mostly done | Feedback is derived from the clock when the screen opens (`FeedbackService`): before `FeedbackAvailableAt` everything stays hidden and early reveal is rejected; after it the user picks the real winner, confirms an irreversible dialog, and the project moves `AwaitingEvent → AwaitingFeedback → FeedbackRevealed` atomically, storing the reveal time, the image assigned to the winner, and hit/miss (`NoPrediction` is stored as neither). Local reminders use `Plugin.LocalNotification` 14.2.0 behind `IReminderScheduler`/`IReminderService`: they are scheduled when a prediction is recorded, cancelled after the reveal, rebuilt for every waiting project at startup (this also covers device restarts), switched by the Settings toggle, and carry only the project id (`feedback:<guid>`); tapping one opens the feedback page, whose state is still derived from the clock. If the event runs long, the feedback page can postpone the feedback time (+1 hour / +1 day; moving it earlier is rejected by `ArvProject.PostponeFeedback`, audited as `FeedbackPostponed`) and the reminder is rescheduled; once feedback is available but not revealed, "Remind me in 1 h" sets a snooze reminder without changing the domain state. Scheduler failures degrade to no reminder. Remaining: verify delivery on Android/iOS devices and in unpackaged Windows builds. |
| Stage 9 — Basic statistics | Done | `StatisticsRepository`/`StatisticsService`/`StatisticsCalculator` rebuild all numbers from stored projects: completed projects (revealed feedback; cancelled and invalidated projects are excluded), hits, misses, no-prediction, hit rate (hits ÷ predicted projects, `NoPrediction` is never a miss), average signal, cumulative hit-rate trend, results by planned trial count (1–5, 6–10, 11–15, and 16+ for projects created before the limit was lowered), results by event type (Event Type is now persisted, migration `ProjectEventType`) and recent history. Empty data yields `—` instead of dividing by zero. Home and Statistics show real data with empty states; labels are descriptive only and imply no scientific validation. |
| Stage 10 — Audio and polish | Partly done | The preparation page no longer advertises fake audio tracks; sessions run silently. Audio (library, import, playback, timer sync, interruptions) is blocked on the package decision listed in section 12. Empty/error states exist on the data pages; a full accessibility pass and tablet review remain. |

### Current project résumé

Completed now:

- protocol-safe domain with audited lifecycle transitions, explicit failures, blind assignment (cryptographic randomness), `scoring-v1`, and the feedback reveal/postpone rules;
- EF Core SQLite persistence with four migrations (`InitialCreate`, `ImageLibraryMetadata`, `TrialProgress`, `ProjectEventType`) and repositories for projects, images, trials, judging, feedback, and statistics;
- all ten `Docs/Layout` screens on shared Aether styles, wired to real data (Stages 4–9): project creation with validation and atomic protocol lock, bundled image library, trials with autosaved notes/sketch and resume, self-judging and prediction, feedback reveal, statistics;
- local feedback reminders (`Plugin.LocalNotification` 14.2.0): schedule, cancel, rebuild at startup, Settings toggle, tap → Feedback page, payload with project id only; postponing the feedback time (+1 hour / +1 day) and a "remind me in 1 h" snooze;
- Windows build verified manually end to end; 113 unit/integration tests pass (run through the reflection runner, see section 12).

Still to do:

- Stage 10: audio (blocked on the package decision), accessibility pass, tablet/light-theme review;
- verification on Android/iOS devices and of Windows toast delivery (this machine has no mobile workloads);
- editing an existing draft, user image import with an enable/disable UI, licensed artwork;
- export/backup and the other "should/could have" items in section 10.

Recommended immediate next step:

- answer the open items in section 12 (audio package, artwork, device testing), then implement audio and polish.
## Stage 0 — Repository bootstrap

Deliverables:

- solution and both projects;
- `global.json`;
- `Directory.Build.props`;
- `Directory.Packages.props`;
- `.editorconfig`;
- `.gitignore`;
- `README.md`;
- `PLAN.md`;
- `AGENTS.md`;
- baseline build and test commands.

Exit criteria:

- `dotnet build` succeeds;
- `dotnet test` succeeds;
- MAUI app starts on Windows or Android;
- repository has no generated build artifacts committed.

## Stage 1 — Application shell and navigation

Deliverables:

- dependency injection setup;
- Shell navigation;
- application theme;
- placeholder pages:
  - Dashboard;
  - Projects;
  - Project editor;
  - Session;
  - Judging;
  - Feedback;
  - Statistics;
  - Settings.

Implemented foundation:

- feature-oriented `Features/Home` folder with `HomePage`, `HomeViewModel`, and a presentation model for recent sessions;
- `HomePage` configured as the application start screen;
- preview layouts and ViewModels for Projects, Project editor, Session, Judging, Feedback, Statistics, and Settings;
- preview layouts and ViewModels for Lock Protocol, Preparation Session, and Prediction;
- dedicated `StartPage` and `StartViewModel` with working commands for New session, History, and Dashboard;
- dedicated History page and ViewModel for completed-session previews;
- constructor-based dependency injection for `App`, `AppShell`, all pages, and all ViewModels;
- five-tab Shell navigation matching the canonical references;
- a safe, sequential preview route through every workflow layout;
- navigation isolated behind interfaces and implemented by Shell;
- a recent-project query interface with an explicit preview-data implementation until SQLite persistence is available;
- sorting by project update time and a hard limit of five items in the ViewModel;
- loading, pull-to-refresh, empty, and safe error states;
- compiled bindings on pages and data templates;
- shared feature styles plus responsive layouts with light and dark theme colors and semantic headings;
- neutral numbered image placeholders in judging without Outcome labels or hidden assignment data;
- a protected feedback placeholder that does not reveal an image before actual-outcome confirmation;
- explicit preview labels and disabled state-changing actions where a real domain
  operation would otherwise be implied;
- three ViewModel tests covering ordering, the five-item limit, empty data, and safe read errors;
- a navigation ViewModel test covering all three Start destinations.

Remaining Stage 1 work:

- replace preview records with repositories and persisted data after Stage 3;
- connect Home and Projects cards to project details;
- connect buttons and form actions only when their domain operations are implemented;
- manually verify the start screen on Windows and Android devices at phone and tablet sizes.

Functional gaps after layout review:

- replace every preview data source with SQLite-backed repositories and queries;
- implement New session save, validation, image-pair selection, protocol review, and atomic protocol lock;
- add project details and resume actions from Dashboard, Projects, and History cards;
- implement the real trial timer, notes autosave, drawing canvas, pause/resume, and suspension recovery;
- load the two real judging images without Outcome labels and implement confidence capture and scoring;
- implement actual-outcome confirmation, authoritative feedback-time validation, winner-image reveal, and persistence;
- implement notification permissions, scheduling, cancellation, rescheduling, and safe notification opening;
- calculate statistics from stored completed projects instead of preview values;
- persist settings and connect them to themes, notifications, haptics, and feedback confirmation;
- add loading, validation, retry, destructive-confirmation, and navigation error states to the operational flows;
- perform manual accessibility and responsive-layout checks on Windows, Android phone, and tablet widths.

Exit criteria:

- navigation works without service locator calls;
- ViewModels are resolved through dependency injection;
- dark and light themes render correctly.

## Stage 2 — Domain model and protocol rules

Deliverables:

- entities and enums;
- project state transitions;
- protocol validation;
- secure image-to-outcome assignment;
- prediction decision model;
- feedback reveal rules;
- audit event model.

Implemented foundation:

- the required `ArvProjectStatus`, `ImageTemperature`, `PredictionDecision`, `ActualOutcome`, and `TrialStatus` enums;
- minimal `ArvProject`, `ImageAsset`, `BlindAssignment`, `ArvTrial`, `TrialJudgement`, `PredictionResult`, and `FeedbackResult` entities;
- constructor validation for required identifiers, values, outcome names, timestamps, and opaque image storage keys;
- `IClock` and `SystemClock`, with domain services depending on the injected clock;
- secure assignment using `RandomNumberGenerator`;
- validation that an assignment contains one warm and one cold image with distinct identifiers;
- order-independent image-category handling;
- immutable assignment data and protection against replacing a project assignment after protocol lock;
- internal visibility for the protected Outcome-to-image mapping so it is not exposed through the public project model;
- explicit result types and safe domain error codes for expected failures;
- the main project path from `Draft` through `AwaitingFeedback`, plus `FeedbackRevealed` and `Completed`;
- feedback validation for project status, availability time, confirmed binary outcome, one-time reveal, and valid locked assignment;
- resolution of the image assigned to the confirmed actual outcome;
- recording of reveal time and hit/miss or `NoPrediction` semantics;
- dependency injection registration for the clock, assignment, and feedback services;
- a platform-neutral `net11.0` target used by domain tests without starting the MAUI host.

Remaining Stage 2 work:

- complete and test every allowed and forbidden project status transition;
- define the policy for transitions from `AwaitingFeedback` when an event is cancelled or invalidated;
- add the remaining domain models needed by this stage, including protocol configuration;
- complete protocol validation across project, trial, judging, prediction, and feedback state;
- finalize and implement the scoring formula, tie handling, signal threshold, and `InvalidSession` behavior;
- prevent silent recalculation with a different scoring algorithm version;
- add deterministic coverage that guards against a hard-coded assignment branch without claiming statistical proof of randomness;
- add the remaining time-zone and daylight-saving boundary tests where applicable.

Implemented in the current domain pass:

- project cancellation from `Draft` and `AwaitingEvent`;
- project invalidation from `ProtocolLocked`, `TrialsInProgress`, `TrialsCompleted`,
  `JudgingInProgress`, and `AwaitingEvent`;
- monotonic project lifecycle timestamps; rejected transitions leave status, timestamp,
  and audit history unchanged;
- append-only lifecycle audit records that contain no blind assignment details.

Required tests:

- assignment always uses one warm and one cold image;
- both outcomes receive different images;
- assignment distribution is not hard-coded;
- assignment cannot change after lock;
- feedback cannot be revealed too early;
- feedback cannot be revealed without an actual outcome;
- winner receives the correctly assigned image;
- invalid status transitions are rejected.

Exit criteria:

- domain tests pass;
- no domain rule depends on a MAUI control.

## Stage 3 — SQLite persistence

Implemented foundation:

- central package versions in `Directory.Packages.props`;
- `AppDbContext` and explicit configurations for projects, assignments, images, trials,
  judgements, predictions, feedback, and audit events;
- UTC-tick persistence for `DateTimeOffset` values;
- indexed project status and feedback availability, plus explicit restrictive/cascade
  delete rules;
- initial migration and migration-based initialization (no destructive schema recreation);
- project and image repositories, including a transaction that stores the blind assignment
  and protocol lock together;
- recent project list sourced from SQLite instead of preview data;
- SQLite integration coverage for migration, project reload, assignment persistence, and
  protocol-lock audit persistence, rollback on broken image references, and repeated
  migration initialization.

Remaining work:

- extend persistence tests to cover reloads and relationship constraints for trials,
  judgements, predictions, and feedback;
- connect project creation, trial, judgement, and feedback operations to repository writes;
- verify backup and restore behavior before shipping real user data.

Deliverables:

- `AppDbContext`;
- EF Core entity configurations;
- initial migration;
- database initialization;
- project repository;
- image repository;
- transaction handling for protocol lock and assignment;
- local paths for image and drawing data.

Exit criteria:

- app can create, close, reopen, and reload a project;
- assignment and project lock are stored atomically;
- database migrations are repeatable;
- deletion behavior is explicit.

## Stage 4 — Project creation

Deliverables:

- project list;
- project editor;
- binary outcomes;
- event and feedback date selection;
- trial count;
- validation messages;
- protocol review;
- lock protocol action.

Validation examples:

- Outcome A and Outcome B must be different.
- Feedback time must be later than event start.
- Trial count must remain inside the configured range.
- At least one enabled warm and one enabled cold image must exist.
- Locked protocol fields become read-only.

Exit criteria:

- a project can be created and locked;
- locking generates and saves a blind assignment;
- UI does not show the assignment.

## Stage 5 — Image library

Deliverables:

- bundled image import;
- warm/cold metadata;
- image enable/disable;
- usage counters;
- secure internal storage names;
- optional duplicate detection based on a content hash.

Rules:

- do not reveal outcome mapping in filenames;
- do not log assignment details during session or judging;
- do not show both feedback images before judging is complete;
- selection should avoid immediately repeating recently used images when possible.

Exit criteria:

- app can select one valid image from each category;
- missing or unreadable images are handled safely;
- the original asset remains unchanged.

## Stage 6 — ARV trials

Deliverables:

- session preparation screen;
- configurable timer;
- text notes;
- drawing canvas;
- autosave;
- trial counter;
- pause and resume;
- trial completion;
- recovery after application suspension.

Exit criteria:

- every completed trial has timestamps;
- notes survive app suspension;
- drawings reload correctly;
- the app cannot accidentally reveal target assignments.

## Stage 7 — Self-judging

Deliverables:

- trial-by-trial review;
- both images displayed without outcome labels;
- selected image;
- confidence from `0.1` to `4.0`;
- progress tracking;
- final confirmation;
- prediction calculation.

Before implementation, finalize:

- scoring formula;
- tie handling;
- `NoPrediction` threshold;
- whether judgments can be changed before final submission;
- whether low-confidence trials are included.

Exit criteria:

- all trials must be judged or explicitly skipped;
- final submission is explicit;
- the algorithm version is persisted;
- a prediction cannot be silently recalculated using another version.

## Stage 8 — Feedback scheduling and reveal

Deliverables:

- local notification permission handling;
- notification scheduling;
- notification cancellation and rescheduling;
- notification deep link to the correct project;
- `AwaitingFeedback` state;
- actual winner selection;
- irreversible confirmation step;
- full-screen winner image;
- reveal timestamp;
- hit/miss result.

Core rule:

```text
The notification makes feedback available.
It does not decide who won.
```

Feedback flow:

```text
Notification
  -> Open project
  -> Enter actual winner
  -> Confirm
  -> Resolve assigned image
  -> Display full-screen feedback
  -> Persist reveal
  -> Complete project
```

Exit criteria:

- notification is scheduled using the configured local time;
- opening the notification navigates to the correct project when supported;
- early reveal is blocked;
- the revealed image matches the actual winner;
- feedback can be revealed only once;
- timestamps use `DateTimeOffset`.

## Stage 9 — Basic statistics

Deliverables:

- total completed predictions;
- hits;
- misses;
- no-prediction count;
- hit rate;
- results by event type;
- results by trial count;
- recent project history.

Statistical labels should be descriptive and must not imply scientific validation.

Exit criteria:

- statistics can be reconstructed from stored projects;
- deleted or invalidated sessions are handled consistently;
- division by zero is handled.

## Stage 10 — Audio and polish

Deliverables:

- local audio library;
- user-provided audio import;
- playback controls;
- session timer integration;
- interruption handling;
- accessibility labels;
- responsive tablet layout;
- final empty, loading, and error states.

Do not bundle third-party commercial recordings unless licensing explicitly permits distribution.

## 8. Notification constraints

Mobile operating systems do not guarantee that arbitrary background code will execute at an exact time.

For the MVP:

- schedule a local notification;
- treat delivery time as best effort;
- validate feedback availability when the user opens the app;
- derive state from current time as well as stored notification metadata;
- reschedule notifications after project date changes;
- restore scheduled notifications after device restart where platform support requires it.

The domain rule remains authoritative even if a notification is delayed or not delivered.

## 9. Testing strategy

### Unit tests

Prioritize:

- protocol validation;
- assignment;
- state transitions;
- scoring;
- winner-image resolution;
- feedback time rules;
- hit/miss calculation;
- date handling.

### Integration tests

Use a temporary SQLite database for:

- migrations;
- repository operations;
- transaction rollback;
- relation constraints;
- project reload;
- feedback persistence.

### Manual platform tests

Test on at least:

- Windows;
- one physical Android device;
- one Android emulator.

Notification tests should include:

- permission denied;
- permission granted;
- app in foreground;
- app in background;
- app terminated;
- feedback time passed while device was offline;
- time zone changed;
- event rescheduled;
- notification tapped after feedback was already revealed.

## 10. Initial backlog

### Must have

- [x] Create solution.
- [x] Add MAUI project.
- [x] Add xUnit test project.
- [x] Configure central package management.
- [x] Configure MVVM Toolkit.
- [x] Configure MAUI Community Toolkit.
- [x] Add the Home start page with an overview limited to five recent sessions.
- [x] Add preview layouts and ViewModels for all planned Stage 1 feature pages.
- [x] Map and implement all ten canonical screens from `src/AetherView.App/Docs/Layout`.
- [x] Add Lock Protocol, Preparation Session, and Prediction Page/ViewModel pairs.
- [x] Add Shell navigation for reviewing all preview layouts.
- [x] Add the Start hub with New session, History, and Dashboard navigation.
- [x] Configure EF Core SQLite beyond package references; the initial context, migration,
  repositories, and transactional protocol lock are implemented, with workflow integration
  still pending.
- [x] Add the initial domain model foundation.
- [ ] Complete the remaining domain model and protocol state machine; lifecycle cancellation, invalidation, monotonic timestamps, and audit records are implemented, while scoring policy and full transition coverage remain.
- [x] Add warm/cold image library selection.
- [x] Add secure blind assignment.
- [x] Add the clock abstraction and feedback reveal domain rule.
- [x] Add project CRUD (creation; editing an existing draft remains).
- [x] Add trial notes.
- [x] Add drawing canvas.
- [x] Add judging.
- [x] Add prediction calculation.
- [x] Add local notification (delivery on Windows and mobile devices still needs verification).
- [x] Add manual winner entry.
- [x] Add winner-image reveal UI and persistence.
- [x] Add basic statistics.
- [ ] Complete tests for all critical rules; 113 tests currently pass, including the full lifecycle path, exceptional transitions, timestamp monotonicity, SQLite migration/reload, atomic protocol-lock rollback, and audit coverage.

### Should have

- [ ] Audio playback.
- [ ] Autosave indicator (autosave itself is implemented).
- [x] Trial recovery after an app restart.
- [x] Recently used image avoidance.
- [ ] Export to JSON.
- [ ] Export to CSV.
- [ ] Backup to a local archive.

### Could have

- [ ] Training mode.
- [ ] External sports result API.
- [ ] Cloud backup.
- [ ] Advanced charts.
- [ ] External environmental correlations.

## 11. Definition of done

A feature is complete when:

- behavior matches the approved protocol;
- error and empty states exist;
- relevant unit tests pass;
- database changes include a migration;
- no hidden assignment leaks through UI, logs, filenames, or exceptions;
- async operations do not block the UI thread;
- platform permissions are handled;
- public behavior is documented;
- `dotnet build` and `dotnet test` pass.

## 12. User action items

Things only the project owner can do or decide. The Windows build does not depend on them. Items are ordered by how much they block.

### Blocking further features

1. **Audio package decision** — choose how playback works (e.g. `CommunityToolkit.Maui.MediaElement`, matching the installed CommunityToolkit.Maui 15.0.0, or `Plugin.Maui.Audio`). Then audio import (user-provided files only), playback controls, timer sync, and interruption handling (Stage 10) can be added. Do not bundle commercial recordings.
2. **Images** — replace the 8 generated placeholders in `src/AetherView.App/Resources/Raw/ImageLibrary` (and `manifest.json`) with warm/cold artwork you are licensed to ship.

### Verification only you can do

3. **Android/iOS builds and devices** — run `dotnet workload restore` (the MAUI Android/iOS workloads are missing here) and test on real devices: notification permission prompt (Android 13+), exact-alarm permission, reminder delivery at the feedback time, snooze and postponed reminders, reminders after reboot/reinstall, tapping a reminder opens Feedback, session resume after OS suspension.
4. **Windows toasts** — confirm reminders appear in the unpackaged Windows build; if not, package the app (MSIX) or accept in-app-only reminders on Windows.
5. **Tablet and light-theme review** — check every page at tablet sizes and in light mode (the app currently forces the dark theme).
6. **Accessibility pass** — verify screen-reader order and labels (TalkBack/VoiceOver/Narrator) on real devices.

### Decisions

7. **Test runner** — `dotnet test` finds no tests (the xUnit adapter does not load on this SDK, also on a clean checkout); tests currently run through a reflection runner. Decide whether to upgrade the xUnit runner packages.
8. **Product decisions** — may drafts be edited; should history/statistics be exportable (JSON/CSV) or backed up; should the theme be user-selectable and persisted (the Settings theme row is informational only); are other postpone steps than +1 hour / +1 day wanted.
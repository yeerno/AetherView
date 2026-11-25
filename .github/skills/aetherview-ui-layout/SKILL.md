---
name: aetherview-ui-layout
description: Build or change AetherView MAUI pages so they match the mockups in src/AetherView.App/Docs/Layout. Use when creating/restyling views, charts, or when building and screenshotting the Windows app.
---

# AetherView UI layout

## Source of truth
`src/AetherView.App/Docs/Layout/*.png` are dark-only mockups. The app forces `UserAppTheme = Dark` in `App.xaml.cs`; do not add light-only colours.

| Mockup | Page | Notes |
|---|---|---|
| MAIN_VIEW | `Features/Home/HomePage` | summary, quick actions, active projects, recent results |
| PROJECTS_VIEW | `Features/Projects/ProjectsPage` | filter tabs + search, project cards |
| NEW_PROJECT_VIEW | `Features/Projects/ProjectEditorPage` | form rows, Continue → Lock |
| LOCK_PROTOCOL_VIEW | `Features/Projects/LockProtocolPage` | lock requires the confirmation checkbox |
| PREPARATION_SESSION_VIEW | `Features/Session/PreparationSessionPage` | tab page "Session" |
| SESSION_VIEW | `Features/Session/SessionPage` | ring timer, notes, sketch canvas |
| SELF_JUDGING_VIEW | `Features/Judging/JudgingPage` | image labels stay neutral ("Image 1/2") |
| PREDICTION_VIEW | `Features/Prediction/PredictionPage` | shown only after judging |
| FEEDBACK_VIEW | `Features/Feedback/FeedbackPage` | result hidden until the actual outcome is confirmed once |
| AETHER_STATS_VIEW | `Features/Statistics/StatisticsPage` | charts |

Settings, History and Start have no mockup; they reuse the same styles.

## How to build a page
- Use only the `Layout*` styles from `Resources/Styles/AetherLayout.xaml` (`LayoutPanel`, `LayoutIconWell`, `LayoutPrimaryButton`, `LayoutPageTitle`, ...). Titles use the bundled serif font (`SerifSemibold`, Crimson Text, OFL).
- Pushed pages hide the nav bar (`Shell.NavBarIsVisible="False"`) and draw their own back button bound to `GoBackCommand` from `WorkflowViewModelBase`.
- Custom drawing lives in `Controls/` (`LineChartView`, `BarChartView`, `DonutChartView`, `RingView`, `SketchCanvasView`). `Controls\**` is excluded from the plain `net11.0` build in the csproj; chart data records (`ChartSegment`, `BarChartItem`) live in `Features/Statistics` so ViewModels stay MAUI-free.
- ViewModels must not reference MAUI types; colours are hex strings bound to `Color`/`Stroke`.

## Pitfalls (each cost real debugging time)
- **Never nest a `FlexLayout` inside another `FlexLayout`** (e.g. wrap-chips + add button): WinUI throws a `COMException` from `UIElement.Measure` and the whole app dies. Use a `Grid` for the outer level.
- `FlexLayout.Basis="25%"` tiles do not constrain label wrapping on Windows. For equal columns use `Grid ColumnDefinitions="*,*,*,*"` with `BindableLayout` and `Grid.Column="{Binding Column}"` on the item root.
- A `Margin` on the root of a `CollectionView` item template is ignored on Windows; wrap the card in a `Grid Padding="18,0,18,12"` instead.
- Design widths are ~390 dp: put name/status in the first row and dates/trials in a second row; three-column cards squeeze titles to one word per line.
- `RelayCommand.Execute` does not honour `CanExecute`; guard inside the command method when state must not repeat (e.g. feedback reveal).
- `Maui.Graphics.LinearGradientPaint` has no 4-argument constructor; use the initializer (`StartColor`, `EndColor`, `StartPoint`, `EndPoint`). `DrawArc` angles are counter-clockwise from 3 o'clock.
- A MAUI Windows tab page is created at startup; pages with timers (`SessionPage`) start/stop them in `OnAppearing`/`OnDisappearing`.
- Pushed pages receive a project id through `[QueryProperty]` on the page code-behind (never put assignment data in a route); the page forwards it to `ViewModel.LoadAsync`.
- The Windows app stores its SQLite file under `%LOCALAPPDATA%\User Name\com.companyname.aetherview.app\Data\aetherview.db` (plus `images\` and `drawings\`); delete the whole `Data` folder after manual end-to-end runs. Bundled images are imported on first start from `Resources/Raw/ImageLibrary`.
- Generate migrations with `dotnet ef migrations add <Name> --project src\AetherView.App\AetherView.App.csproj --startup-project src\AetherView.App\AetherView.App.csproj --framework net11.0 --output-dir Data\Migrations -- -p:TargetFrameworks=net11.0`.
- UI automation on Windows: `SetCursorPos` + `mouse_event` clicks work, but dragging on a `GraphicsView` needs absolute-coordinate `mouse_event(0x8001, ...)` moves with ~80 ms pauses. `SendKeys` types into the focused Entry. Avoid a PowerShell function named `Move` (alias of `Move-Item`).
- Do not issue `Remove-Item` and `create` for the same path in one parallel tool batch (the create can run first and be deleted).
- Convert a double slider value with `Math.Round((decimal)value, 1)`; `(decimal)Math.Round(value, 1)` keeps double noise (3.3999…) and breaks decimal equality.
- Showing stored images: keep the ViewModel MAUI-free by exposing `byte[]` and bind through `Converters/BytesToImageSourceConverter` (declared in the page resources).
- Notifications: `Plugin.LocalNotification` 14.x lives in `Plugin.LocalNotification` (`UseLocalNotification()`, `LocalNotificationCenter`) and `Plugin.LocalNotification.Core.Models` (`NotificationRequest`); keep it behind `IReminderScheduler` and exclude the plugin-using files from the plain `net11.0` test build via `Compile Remove` in the csproj. Payloads carry only `feedback:<projectId>`; never put assignment data in them.
- Statistics: keep every number in `StatisticsCalculator` (pure, tested) fed by `StatisticsRepository` projections; `NoPrediction` is never a miss, empty data renders `—`, and Home/Statistics VMs expose replaceable `IReadOnlyList` properties (reassign, do not mutate) so BindableLayout/charts refresh.
- A `HorizontalStackLayout` of chips overflows and clips on narrow windows; wrap it in a horizontal `ScrollView`.
- In PowerShell scripts do not name helper functions `R`/`Rp` (aliases for `Invoke-History`/`Remove-ItemProperty`); prefer a descriptive name and set `[Environment]::CurrentDirectory` before using `[IO.File]` with relative paths.
- Seeding finished projects for a visual statistics check: insert rows into `Projects`/`PredictionResults`/`FeedbackResults` with Python `sqlite3` (GUIDs uppercase, timestamps as UTC ticks); delete `%LOCALAPPDATA%\User Name\com.companyname.aetherview.app\Data` afterwards.

## Build, test, screenshot (Windows)
- The machine lacks the `maui-android`/`tizen` workloads, so `dotnet build` of the default multi-target fails. Override the target frameworks:
  - App: `dotnet build .\src\AetherView.App\AetherView.App.csproj -f net11.0-windows10.0.19041.0 -p:TargetFrameworks=net11.0-windows10.0.19041.0`
  - Tests (plain `net11.0` app target): `dotnet build tests\AetherView.Tests -p:TargetFrameworks=net11.0`
- `dotnet test` reports "No test is available" here even on a clean checkout (xunit adapter does not load for net11.0). Run the built `AetherView.Tests.dll` through a small throw-away console runner that invokes `[Fact]` methods by reflection (skip `[Theory]` rows), or use Visual Studio.
- To check the UI, launch `bin\Debug\net11.0-windows10.0.19041.0\win-x64\AetherView.App.exe`, resize the window to ~440x940 (Win32 `MoveWindow`) and capture it with `Graphics.CopyFromScreen`. A crashed WinUI process lingers for ~30 s and locks the exe; wait for it to disappear before rebuilding. Do not leave debug navigation hooks or crash loggers in the source.

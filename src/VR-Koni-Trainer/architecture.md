# VR Koni Trainer Architecture

This document describes the intended architecture after refactoring Phase 7.5, with notes for Phase 8 platform UI work. It is written for future students and contributors who need to understand where code belongs, who owns lifecycle, and how scene/UI flow should work.

## Goals

- Keep Unity scene lifecycle deterministic.
- Keep UI Toolkit visual-tree rebuilds safe.
- Keep business behavior out of views and MonoBehaviours where possible.
- Keep database access behind repositories.
- Use dependency injection through VContainer instead of static singletons.
- Make file/folder structure match assembly boundaries.

## High-Level Layers

```mermaid
flowchart TD
    Domain["VR_Koni.Domain<br/>Plain models"]
    Core["VR_Koni.Core<br/>Interfaces and contracts"]
    Infrastructure["VR_Koni.Infrastructure<br/>SQLite, repositories, services"]
    UIBase["VR_Koni.UI.Base<br/>UI lifecycle helpers"]
    UIComponents["VR_Koni.UI.Components<br/>Reusable UI Toolkit controls"]
    UIAuth["VR_Koni.UI.Auth<br/>Auth presenters and state"]
    UIMain["VR_Koni.UI.MainMenu<br/>Main menu presenters and state"]
    UIOperation["VR_Koni.UI.Operation<br/>Operation presenters and state"]
    Export["VR_Koni.Export / Features.Export<br/>Export/upload feature"]
    Assembly["Assembly-CSharp<br/>Scenes, scopes, MonoBehaviours, UIManagers"]

    Domain --> Core
    Core --> Infrastructure
    Core --> UIBase
    UIBase --> UIComponents
    Core --> UIAuth
    Core --> UIMain
    Core --> UIOperation
    Core --> Export
    Infrastructure --> Assembly
    UIAuth --> Assembly
    UIMain --> Assembly
    UIOperation --> Assembly
    Export --> Assembly
    UIBase --> Assembly
    UIComponents --> Assembly
```

Direction matters: feature assemblies must not depend on `Assembly-CSharp`. Scene-facing MonoBehaviours may consume feature presenters and services, but feature presenters should depend on interfaces and plain view contracts where possible.

## Runtime Composition

VContainer owns dependency wiring.

```mermaid
flowchart TD
    Bootstrap["Bootstrap scene<br/>loaded once"]
    Root["RootLifetimeScope<br/>global container"]
    Consultation["ConsultationRoomScope<br/>Login + MainMenu scene"]
    Operation["OperationRoomScope<br/>VR scenes"]

    Bootstrap --> Root
    Root --> Repos["Repositories<br/>IUserRepository, ISurgeryRepository, ..."]
    Root --> Services["Core services<br/>ISessionService, INavigationService,<br/>IPatientSelectionService, IDatabaseService"]
    Root --> Migrator["DatabaseMigrator"]
    Root --> AppHost["ApplicationManager / app host<br/>non-scene application glue"]

    Consultation --> Auth["Auth presenters/state"]
    Consultation --> MainMenu["MainMenu presenters"]
    Consultation --> Export["Export presenter/services"]
    Consultation --> Entry["ConsultationRoomEntryPoint"]

    Operation --> Game["GameManager"]
    Operation --> Result["ResultPresenter"]
    Operation --> Patient["PatientScreenPresenter"]
    Operation --> VRComponents["Injected VR components"]
```

The intended architecture is a dedicated `Bootstrap` scene that is loaded once and contains the only `RootLifetimeScope`. `ConsultationRoom` and operation scenes are application scenes loaded additively by navigation. Scene scopes are recreated when their scene is loaded. Do not store scene-specific UI state in root services unless it is intentionally global session state.

Current transitional state: `RootLifetimeScope` still lives in `ConsultationRoom` and calls `DontDestroyOnLoad`. Because `ConsultationRoom` is reloaded after operation-room exits, a duplicate root scope can briefly appear. The current duplicate guard disables the duplicate object immediately before destroying it. This is a compatibility workaround, not the target architecture. After the bootstrap scene exists, `RootLifetimeScope` must be removed from `ConsultationRoom` and the duplicate guard can become unnecessary.

`ApplicationManager` is also transitional application glue. It may still host Unity-specific helpers such as coroutine startup, quit dialog handling, or XR shutdown while those responsibilities are being moved behind services. It must be owned by the persistent root, injected where needed, and not used as a global navigation singleton. Its private `instance` guard is only a temporary duplicate-protection mechanism while the root is still scene-owned. After the bootstrap scene owns the persistent app root, this guard should be removed or downgraded to a defensive configuration check.

The reason this matters: if a reloaded `ConsultationRoomScope` parents itself to a duplicate root scope that is about to be destroyed, the scene entry point may not reliably own the Login/MainMenu documents. The visible symptom is both `LoginRegisterUIDocument` and `MainMenuUIDocument` staying active, with a main-menu shell but no working content.

Target bootstrap lifecycle:

```mermaid
sequenceDiagram
    participant Unity as Unity Startup
    participant Bootstrap as Bootstrap Scene
    participant Root as RootLifetimeScope
    participant Nav as INavigationService
    participant Consultation as ConsultationRoom
    participant Scope as ConsultationRoomScope
    participant Entry as ConsultationRoomEntryPoint

    Unity->>Bootstrap: load first scene
    Bootstrap->>Root: build persistent root container
    Root->>Root: migrate database and register root services
    Bootstrap->>Nav: load initial ConsultationRoom
    Nav->>Consultation: load application scene additively
    Consultation->>Scope: build scene scope from root
    Scope->>Entry: inject scene entry point
    Entry->>Entry: activate Login or MainMenu document
```

Target scope lifetime:

```mermaid
stateDiagram-v2
    [*] --> BootstrapLoaded
    BootstrapLoaded --> ConsultationLoaded: app start
    ConsultationLoaded --> OperationLoaded: start operation
    OperationLoaded --> ConsultationLoaded: return to menu/login
    ConsultationLoaded --> OperationLoaded: repeat or start next operation
    ConsultationLoaded --> [*]: quit app

    note right of BootstrapLoaded
        RootLifetimeScope lives here only.
        It is not recreated by scene navigation.
    end note

    note right of ConsultationLoaded
        ConsultationRoomScope is recreated
        whenever ConsultationRoom reloads.
    end note

    note right of OperationLoaded
        OperationRoomScope is recreated
        for each operation attempt.
    end note
```

## Core Roles

### Domain Models

Domain models are plain data and domain concepts.

Full architectural list:

- `User`
- `UserPreferences`
- `Surgery`
- `SurgeryFrame`
- `AdminOperationSettings`
- `PatientSettings`
- `LoginResult`
- `LoseCriteria`

They should not know about Unity scenes, UI Toolkit, SQLite, VContainer, or navigation.

### Repositories

Repositories are the single source of truth for persisted data.

Full repository list:

- `IUserRepository` -> `SqliteUserRepository`
- `ISurgeryRepository` -> `SqliteSurgeryRepository`
- `IPreferencesRepository` -> `SqlitePreferencesRepository`
- `IPatientSettingsRepository` -> `SqlitePatientSettingsRepository`
- `IAdminSettingsRepository` -> `SqliteAdminSettingsRepository`
- `IPatientRepository` -> `ResourcePatientRepository`

Repository interfaces live in `Core`. SQLite implementations live in `Infrastructure`. UI and presenters should depend on repository interfaces, not SQLite classes.

### Services

Services own application-level behavior that is not specific to one view.

Full service list:

- `ISessionService` -> `SessionService`: login/logout and current user.
- `INavigationService` -> `ApplicationNavigationService`: scene/app-mode navigation and XR start/stop.
- `IPatientSelectionService` -> `PatientSelectionService`: active patient selection and patient cut settings.
- `IDatabaseService` -> `DatabaseService`: database maintenance tasks.
- `IOnboardingFlowService` -> `OnboardingFlowService`: onboarding progress decisions, pending launch progress, resume/completion rules, and preference persistence.

Infrastructure helpers:

- `DatabaseConnection`
- `DatabaseMigrator`
- `AppPaths`

Services should expose explicit methods and events. Avoid static global state.

### Views

Views are plain C# wrappers around UI Toolkit elements, or scene-facing `UIManager` MonoBehaviours.

A view may:

- query `VisualElement`s,
- expose user input values,
- raise C# events for user intent,
- show/hide UI elements,
- bind to a `*State` object.

A view should not:

- call repositories,
- call navigation directly,
- make business decisions,
- own database or session logic.

### Presenters

Presenters own screen behavior.

A presenter may:

- subscribe to view events,
- call services/repositories,
- validate user intent,
- update a `*State` object,
- call view methods to display results.

A presenter should not:

- be a MonoBehaviour,
- query scene objects,
- directly load scenes,
- own Unity lifecycle.

A presenter is active behavior. It answers "what should happen when the user does this?"

Full presenter list after Phase 7:

- Auth:
  - `LoginPresenter`
  - `RegisterPresenter`
  - `DsgvoPresenter`
- MainMenu:
  - `SettingsPresenter`
  - `StatisticsPresenter`
  - `PatientSelectionPresenter`
- Operation:
  - `ResultPresenter`
  - `PatientScreenPresenter`
- Export:
  - `ExportPresenter`

### State Objects

State objects are optional bindable data containers for UI display state. Use `*State`, not `*ViewModel`.

Full state list after Phase 7:

- `LoginState`
- `RegisterState`
- `ExportState`

State objects may:

- hold bindable values such as `ErrorMessage`, `IsLoading`, `ProgressPercent`, `SelectedItemId`, or `CanSubmit`,
- implement `INotifyBindablePropertyChanged`,
- expose small consistency-preserving setter methods such as `SetLoading()`, `SetError()`, `SetProgress()`, or `Reset()`.

State objects should not:

- call repositories or services,
- navigate,
- contain business workflows,
- query `VisualElement`s,
- know about concrete views.

A state object is passive data plus notification. It answers "what data should the UI show right now?"

Presenter vs State:

| Responsibility | Presenter | State |
|---|---|---|
| Handles button clicks / user events | Yes | No |
| Calls services or repositories | Yes | No |
| Decides workflow and validation | Yes | No |
| Stores bindable display values | Usually no | Yes |
| Raises property-change notifications | Usually no | Yes |
| Survives visual-tree rebuild so UI can rebind | Through ownership | Yes |
| Knows UI Toolkit elements | No | No |

The View decides which `VisualElement` property binds to which state property. For example, a label element may bind its `text` property to `LoginState.ErrorMessage`, but the state object does not hold a `Label`.

The app uses MVP with optional bindable State, not full MVVM.

### Scene Scopes And Entry Points

Scene scopes and entry points are the composition layer. They live in `Assembly-CSharp`.

Full scope/entry point list:

- `Bootstrap` scene: contains the only root composition object and starts application navigation.
- `RootLifetimeScope`: persistent root scope, repositories, global services, database migration.
- `ApplicationManager` or its successor app-host component: root-owned Unity glue only, not a static navigation singleton.
- `ConsultationRoomScope`: Login/MainMenu scene registrations.
- `ConsultationRoomEntryPoint`: activates Login/MainMenu and declares desired UI state.
- `OperationRoomScope`: VR operation scene registrations.
- `OperationRoomEntryPoint`: initializes operation-room UI managers.

### Scene-Facing UIManagers

These are MonoBehaviours that own `UIDocument` lifecycle and must be treated as scene-facing.

Full lifecycle-sensitive list:

- `LoginRegisterScreenManager`
- `MainMenuScreenManager`
- `ResultScreenManager`
- `PatientScreenManager`
- `HeightAdjustment`
- `OnBoardingView`

### Lifecycle-Sensitive Runtime MonoBehaviours

These components are not presenters or repositories. They live in scenes, are injected by scene scopes, and often subscribe to operation state.

Full operation-room injection list:

- `GameManager`
- `OnBoardingManager`
- `FailureChecker`
- `UserPreferenceLoader`
- `OnboardingScreenMover`
- `SwitchToLoginRegister`
- `SwitchToMainMenu`
- `ToggleAffordanceCalls`
- `SDFSling`
- `SDFTextureGenerator`
- `HapticFeedback`
- `SmokeExhaustSound`
- `TeleportPlayer`
- `HeadTriggerDetection`
- `ObjectScreenshot`
- `HandednessHandler`
- `HandednessHandlerSpline`
- `SwapInputActions`
- `RadialMenuTrigger`
- `ZoomAdjustment`
- `RayMarchHelper`

Editor-only:

- `DebugManager`
- `DebugUserService`

## Screen Boundary Pattern

```mermaid
flowchart LR
    User["User action"] --> View["View<br/>UI Toolkit elements"]
    View -->|C# event| Presenter["Presenter<br/>behavior"]
    Presenter -->|calls| Service["Service / Repository"]
    Service --> Presenter
    Presenter -->|updates| State["State<br/>optional"]
    State -->|one-way binding| View
    Presenter -->|Show... methods| View
```

Button clicks and user commands should go through C# events. Use UI Toolkit binding mainly for one-way display state such as errors, loading state, and progress.

## UI Lifecycle

`UIManager` owns the UI Toolkit visual-tree lifecycle for scene-facing screens.

Required lifecycle:

1. Dependencies are injected.
2. The scene entry point activates the `UIDocument` GameObject.
3. `UIManager` binds the current `UIDocument.rootVisualElement`.
4. Events are subscribed exactly once for that visual tree.
5. Desired state is replayed after every bind/rebind.
6. Events are unsubscribed when the visual tree is stale or disabled.

```mermaid
sequenceDiagram
    participant Entry as Scene EntryPoint
    participant Doc as UIDocument
    participant UI as UIManager
    participant Screen as ScreenManager/View

    Entry->>Doc: SetActive(true)
    Entry->>UI: Initialize()
    UI->>Doc: read current rootVisualElement
    UI->>Screen: SetupVisualElements(root)
    UI->>Screen: SubscribeToEvents()
    UI-->>Entry: VisualTreeReady
    Entry->>Screen: declare desired screen state
    Screen->>Screen: replay desired state
```

Important rules:

- Do not fix lifecycle races with `yield return null` or logging.
- `PanelSettings` changes may detach/rebuild the visual tree.
- Screen state must be stable data, not stale `VisualElement` references.
- `OnReinitialized()` should replay desired state.

For MainMenu specifically, the desired tab is durable state. Returning to `Home` must be as reliable as returning to `Statistics`.

Visual-tree rebuild lifecycle:

```mermaid
stateDiagram-v2
    [*] --> Inactive
    Inactive --> Binding: UIDocument active and Initialize called
    Binding --> Ready: rootVisualElement queried, elements cached, events subscribed
    Ready --> Rebinding: PanelSettings or source asset rebuilds visual tree
    Rebinding --> Ready: old handlers detached, new tree bound, desired state replayed
    Ready --> Inactive: UIDocument disabled or scene unloaded
    Rebinding --> Inactive: scene unload during rebuild

    note right of Ready
        Store selected tab as data,
        not as a VisualElement reference.
    end note
```

MainMenu restore sequence:

```mermaid
sequenceDiagram
    participant Nav as INavigationService
    participant Entry as ConsultationRoomEntryPoint
    participant Doc as MainMenuUIDocument
    participant Menu as MainMenuScreenManager
    participant Presenter as Presenter

    Nav->>Nav: store pending MainMenuTarget
    Nav->>Entry: ConsultationRoom loaded
    Entry->>Menu: SetDesiredView(target)
    Entry->>Doc: SetActive(true)
    Entry->>Menu: Initialize()
    Menu->>Menu: bind current visual tree
    Menu->>Menu: restore desired view synchronously
    Menu->>Presenter: refresh user-dependent data
```

## Navigation Lifecycle

`INavigationService` owns scene transitions and XR start/stop behavior.
Operation-room exits first go through `IOperationFlowService`, which performs
operation-specific cleanup and then calls `INavigationService`.

Application navigation lifecycle:

```mermaid
stateDiagram-v2
    [*] --> Login
    Login --> MainMenu: login succeeds
    Login --> Register: open registration
    Register --> Login: registration succeeds or cancel
    MainMenu --> OperationStarting: start VR
    OperationStarting --> OperationRunning: scenes and XR ready
    OperationRunning --> ResultScreen: success or failure
    ResultScreen --> OperationStarting: repeat operation
    ResultScreen --> MainMenuRestoring: back to main menu
    OperationRunning --> MainMenuRestoring: radial menu home
    OperationRunning --> Login: radial menu logout
    MainMenuRestoring --> MainMenu: ConsultationRoom loaded and target restored
```

```mermaid
sequenceDiagram
    participant Caller as Result/Radial/Onboarding
    participant Flow as IOperationFlowService
    participant Nav as INavigationService
    participant XR as XR Runtime
    participant Scene as SceneManager
    participant Entry as ConsultationRoomEntryPoint
    participant Menu as MainMenuScreenManager

    Caller->>Flow: LeaveToMainMenu(target, OperationFlowContext)
    Flow->>Flow: cleanup operation room
    Flow->>Nav: NavigateToMainMenu(target, NavigationContext)
    Nav->>XR: StopSubsystems if PC/Valve flow
    Nav->>Scene: Load ConsultationRoom
    Scene->>Entry: Build ConsultationRoomScope
    Entry->>Menu: SetDesiredView(target)
    Entry->>Menu: Initialize()
    Menu->>Menu: bind visual tree
    Menu->>Menu: restore desired view
```

Every operation-room exit must converge on the same operation-flow pipeline:

- result screen back,
- radial menu home,
- onboarding exit,
- debug exit.

Current implementation:

- `ResultScreenManager` calls `IOperationFlowService` for repeat and back-to-main-menu.
- Radial menu home/logout actions call `IOperationFlowService`.
- `OnBoardingManager.SkipOnBoarding()` calls `IOperationFlowService.RepeatOperation(...)`.
- `GameManager.RestartOperation()` resets gameplay state and emits restart events, but it no longer performs scene navigation.

`OperationFlowService` currently performs this cleanup before repeat, main-menu exit, or logout:

- save onboarding progress if needed,
- turn off onboarding callouts,
- deactivate onboarding outlines,
- hide onboarding screen,
- hide and disable radial-menu trigger input for the exiting scene,
- stop smoke-exhaust audio.

`OperationFlowService` must not constructor-inject scene cleanup targets that also depend on
`IOperationFlowService`. That creates a VContainer circular dependency and can break unrelated
operation-room injection. Until cleanup targets are extracted behind independent interfaces, keep
`OperationFlowService` constructor dependencies stable (`GameManager`, `INavigationService`) and
discover scene cleanup targets at exit time.

### Operation Result Persistence

`GameManager` owns operation finalization and surgery persistence. Runtime measurement components
such as `SDFSling` and `SDFTextureGenerator` provide recorded frames, cutout volume, and transform
data, but they do not decide whether an operation attempt exists in the database.

Result persistence rules:

- Successful operations require SDF frame data. A success without SDF data is an invalid result.
- Failed operations must still create a surgery row so the attempt appears in statistics.
- For immediate failures, SDF data is optional. Persist a minimal failed row with failure reason,
  user, timestamp, selected patient, partial frames if available, and zero volume.
- If SDF data arrives after an immediate failure, replace the minimal failed row with the richer
  cutout-backed failed row.
- Persist exactly once per operation attempt. Use explicit finalization state rather than relying
  on result-screen visibility or scene unload order.

Operation attempt persistence lifecycle:

```mermaid
stateDiagram-v2
    [*] --> Running
    Running --> FailedMinimalPersisted: terminal failure before SDF data
    Running --> SuccessPersisted: success with SDF data
    Running --> FailedWithCutoutPersisted: failure with SDF data
    FailedMinimalPersisted --> FailedWithCutoutPersisted: SDF data arrives later, replace row
    FailedMinimalPersisted --> ResultVisible
    FailedWithCutoutPersisted --> ResultVisible
    SuccessPersisted --> ResultVisible
    ResultVisible --> [*]: repeat, main menu, or logout

    note right of Running
        GameManager owns finalization.
        SDFSling provides measurement data.
    end note

    note right of FailedMinimalPersisted
        Row exists so failed attempts
        appear in statistics.
    end note
```

Operation persistence collaborators:

```mermaid
sequenceDiagram
    participant Failure as FailureChecker
    participant SDF as SDFSling
    participant Game as GameManager
    participant Repo as ISurgeryRepository
    participant Stats as StatisticsPresenter

    Failure->>Game: AddLoseCriteria(criteria)
    Game->>Repo: insert minimal failed Surgery when terminal
    SDF-->>Game: PostSurgery(frames, volume, transform)
    alt already finalized failed attempt with SDF data
        Game->>Repo: delete minimal row
        Game->>Repo: insert richer failed Surgery
    else success with SDF data
        Game->>Repo: insert successful Surgery
    end
    Stats->>Repo: load surgeries for current user
```

Open decision: failed operations with generated cutout data currently persist the row and depth data,
but cutout/statistics image assets may not be available after returning to the main menu. This should
be decided explicitly. If failed-with-cutout results should show cutouts in statistics, introduce a
separate cutout-assets-ready event after the final persisted surgery id is known, and let
`ObjectScreenshot` capture into that final `surgery.GetImagePath()` folder. Do not overload a generic
operation-completed event with both persistence and screenshot responsibilities.

### Navigation Contexts

`INavigationService` receives a `NavigationContext` for transition diagnostics. The context is not
business logic; it makes the state machine observable and helps future Play Mode tests verify that
the intended path was used.

```mermaid
stateDiagram-v2
    [*] --> Unknown
    Unknown --> Login: NavigateToLogin
    Login --> MainMenu: authenticated
    MainMenu --> Operation: NavigateToOperation(MainMenuStartOperation)
    MainMenu --> Operation: NavigateToOperation(MainMenuStartOperationWithOnboarding)
    MainMenu --> Operation: NavigateToOperation(MainMenuContinueOnboarding)
    Operation --> Operation: RepeatOperation
    Operation --> MainMenu: ResultScreenBackToMainMenu
    Operation --> MainMenu: RadialMenuHome
    Operation --> Login: RadialMenuLogout
```

Current contexts:

- `MainMenuStartOperation`: user starts VR without onboarding.
- `MainMenuStartOperationWithOnboarding`: user starts VR and onboarding should begin from the start.
- `MainMenuContinueOnboarding`: user starts VR and resumes unfinished onboarding.
- `RepeatOperation`: result screen repeat operation.
- `ResultScreenBackToMainMenu`: result screen back to statistics/main menu.
- `RadialMenuHome`: radial menu home action.
- `RadialMenuLogout`: radial menu logout action.

`OperationFlowContext` is the operation-room-facing context. `OperationFlowService` maps it to
`NavigationContext` when it calls `INavigationService`. This keeps operation cleanup language close
to operation code, while navigation logs still describe the app-level transition.

## Platform UI Modes

The app supports two important runtime modes.

Platform lifecycle comparison:

```mermaid
stateDiagram-v2
    [*] --> DetectPlatform
    DetectPlatform --> QuestWorldSpace: Android or forced world-space mode
    DetectPlatform --> PcScreenSpace: PC Valve flow

    QuestWorldSpace --> QuestOperation: start operation
    QuestOperation --> QuestWorldSpace: return to menu, keep XR/world-space

    PcScreenSpace --> PcStartingXR: start operation
    PcStartingXR --> PcOperation: XR started and operation scenes loaded
    PcOperation --> PcFallbackFrame: return to menu
    PcFallbackFrame --> PcStoppingXR: submit continue-on-PC frame
    PcStoppingXR --> PcScreenSpace: XR stopped, ConsultationRoom screen-space
```

### Quest / Standalone VR

On Quest, the app is expected to run in VR from the start.

- Login and MainMenu use world-space UI.
- Operation scenes also run in VR.
- Returning from operation to MainMenu should keep the app in the VR/world-space UI experience.
- The app may still respond to headset presence for layout, sizing, or positioning, but it should not use the PC-style "desktop ConsultationRoom" mode.

### PC + Valve Index

On PC with a Valve Index, ConsultationRoom and OperationRoom are intentionally separated.

- ConsultationRoom runs with XR subsystems stopped.
- Login and MainMenu use screen-space 2D UI.
- Starting an operation initializes the XR loader if needed, loads `VR_MainScene`, starts XR subsystems, then loads `VR_OperationRoom` so operation UI input binds in the live XR context.
- Returning to MainMenu stops XR subsystems and deinitializes the XR loader before loading ConsultationRoom again.
- Before XR is stopped on return to MainMenu, the app submits a PC fallback message to the headset so SteamVR/OpenXR freezes a deliberate "continue on PC" frame instead of the result screen.
- The headset fallback must not drive Login/MainMenu panel mode.
- This keeps desktop login/menu workflows usable without the headset and keeps the operation room fully VR.

#### Headset Fallback Frame

On PC + Valve Index, returning from the operation room to the 2D main menu should not leave the headset frozen on the result screen. Before XR is stopped, navigation submits a deliberate fallback frame to the headset:

```text
Bitte nehmen Sie das Headset ab

Die Anwendung wird auf dem PC-Bildschirm gezeigt
```

Lifecycle:

1. Operation exit starts from result screen, radial menu, onboarding, or debug flow.
2. Navigation creates or activates the headset fallback while XR is still running.
3. Navigation waits for the end of the current render frame so the fallback can be submitted to the headset.
4. Navigation stops XR subsystems and deinitializes the XR loader.
5. Navigation loads or shows `ConsultationRoom` in screen-space PC mode.

The `WaitForEndOfFrame()` in this path is allowed because it is a render handoff: "submit this fallback frame before stopping XR." It must not be copied as a general UI readiness pattern. UI readiness must still be represented by explicit lifecycle signals such as `VisualTreeReady`.

Rules:

- The fallback is PC/Valve only. Quest keeps world-space UI active.
- The fallback must not activate, rebuild, or bind `ConsultationRoom`.
- The fallback must not use `PresenceManager` to choose Login/MainMenu panel mode.
- The fallback must be visually simple and independent from operation result state.
- Long term, the generated fallback frame can be replaced by `VRHeadsetUIFallbackCanvas.prefab` or a dedicated `PCHeadsetFallback` scene.

```mermaid
flowchart TD
    Start["App start"] --> Detect["Platform / XR context"]

    Detect --> Quest["Quest / standalone VR"]
    Detect --> PC["PC + Valve Index"]

    Quest --> QuestMenu["ConsultationRoom<br/>world-space Login/MainMenu"]
    QuestMenu --> QuestOp["OperationRoom<br/>VR active"]
    QuestOp --> QuestMenu

    PC --> PcMenu["ConsultationRoom<br/>XR stopped<br/>screen-space Login/MainMenu"]
    PcMenu --> LoadRig["Load VR_MainScene"]
    LoadRig --> StartXR["Start XR subsystems"]
    StartXR --> PcOp["Load VR_OperationRoom<br/>VR active"]
    PcOp --> StopXR["Stop XR subsystems<br/>Deinitialize loader"]
    StopXR --> PcMenu
```

Ownership rules:

- `INavigationService` owns XR start/stop around scene transitions.
- `UIPanelSettingsSwitcher` / platform UI helpers own screen-space vs world-space panel settings. For PC/Valve this must be a platform decision, not a live headset-presence decision.
- `RuntimeDisplayMode` is the shared source for deciding whether ConsultationRoom uses screen-space or world-space behavior. On Android/Quest this is world-space. In Editor/development builds, `DebugRuntimeDisplayMode` can force world-space behavior and start XR to simulate the Quest lifecycle on PC/Valve.
- `ConsultationRoomEntryPoint` should activate the correct UI document and declare desired UI state; it should not contain platform-specific XR startup logic.
- MainMenu state restoration must work in both modes. Platform differences must not change the MainMenu view-selection contract.

## Scene Responsibilities

### Bootstrap

Owns the persistent application root.

Key classes and objects:

- `RootLifetimeScope`: the only root lifetime scope in the running application.
- `ApplicationManager` or successor app-host component: root-owned Unity integration for any remaining coroutine, quit, or XR shutdown glue.
- Optional startup component: loads `ConsultationRoom` as the first application scene if it is not already loaded.

Rules:

- `Bootstrap` is loaded once at application start.
- `Bootstrap` is never unloaded during normal app navigation.
- No other scene contains `RootLifetimeScope`.
- Application scenes are loaded/unloaded additively so the bootstrap scene remains present.
- `ConsultationRoomScope` and `OperationRoomScope` parent to this persistent root.
- The application must not rely on duplicate-root guards for normal operation after this refactor.
- `ApplicationManager` must not use a static `instance` field for normal lifecycle ownership once it is part of the bootstrap root.

### ConsultationRoom

Owns login/register and main menu UI.

Key classes:

- `ConsultationRoomScope`: registers scene presenters and scene UI managers.
- `ConsultationRoomEntryPoint`: activates Login or MainMenu and declares initial UI state.
- `LoginRegisterScreenManager`: owns Login/Register `UIDocument` lifecycle.
- `MainMenuScreenManager`: owns MainMenu `UIDocument` lifecycle and desired tab restore.

### Operation Room

Owns VR operation runtime.

Key classes:

- `OperationRoomScope`: registers operation presenters and scene MonoBehaviours.
- `OperationRoomEntryPoint`: initializes operation UI managers.
- `GameManager`: operation game state and surgery completion events.
- `ResultScreenManager`: result UI lifecycle.
- `OnboardingState`: plain enum for onboarding lesson state. It is not owned by a scene component.
- `OnboardingFlowService`: onboarding progress/resume/completion rules and persistence.
- `OnboardingOperationStateController`: scoped operation-room controller that maps `GameManager.GameState` to onboarding scene behavior.
- `OnBoardingManager`: scene-facing onboarding behavior: callouts, outlines, screen visibility, and tutorial state events.

`OnBoardingManager` must not decide raw database progress values directly. It asks
`IOnboardingFlowService` for progress decisions and persistence. Shared onboarding code must use
the plain `OnboardingState` enum instead of referencing `OnBoardingManager` as a type container.
`OnBoardingManager` also must not subscribe directly to `GameManager`; operation result mapping
belongs to `OnboardingOperationStateController`.

## Folder And Assembly Target

Expected structure after Phase 7:

```text
Assets/VR_Koni/Domain/                 Plain domain models
Assets/VR_Koni/Core/                   Interfaces and shared contracts
Assets/VR_Koni/Infrastructure/         Database/repository/service implementations
Assets/VR_Koni/UI/Base/                UI lifecycle helpers
Assets/VR_Koni/UI/Components/          Reusable UI controls
Assets/VR_Koni/UI/Auth/                Auth presenters and state
Assets/VR_Koni/UI/MainMenu/            MainMenu presenters and state
Assets/VR_Koni/UI/Operation/           Operation presenters and state
Assets/VR_Koni/Features/Export/        Export feature
Assets/VR_Koni/Scripts/Scopes/         Scene scopes and entry points
Assets/VR_Koni/UI/Views/               Scene-facing UIManagers and UXML-bound views
```

Scene-facing MonoBehaviours stay in `Assembly-CSharp` unless there is a strong reason to split them later.

## Rules Of Thumb

- Prefer constructor/injected dependencies over static access.
- Repositories persist and load data; presenters do not know SQLite details.
- Presenters own behavior; views own UI element references.
- State objects store display state; they do not perform workflows.
- Navigation calls should be explicit about the target mode or tab.
- A screen must be able to replay its visible state after `UIDocument` rebuilds.
- If a bug disappears when logging is added, assume lifecycle timing is still wrong.

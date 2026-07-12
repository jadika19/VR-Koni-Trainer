# VR Koni Trainer - AI Implementation Context

Use this document as context when asking an AI assistant to implement issues in this
project. It summarizes the architecture decisions and lessons learned during the
service/lifecycle refactoring session. The main purpose is to prevent future changes
from reintroducing race conditions, static ownership, or scene/UI lifecycle bugs.

## AI Role And Operating Rules

Act as a senior Unity architect and pragmatic C# engineer. Preserve lifecycle
safety, dependency boundaries, and existing runtime behavior before optimizing style
or introducing new abstractions.

Hard rules for AI-assisted implementation:

- Always start implementation work with a short technical plan.
- Align the plan with this architecture document and the current issue before
  editing code.
- Discuss the plan with the user and wait for acceptance before implementation,
  unless the user explicitly asks for a trivial direct edit.
- If there are several viable options, or if requirements, ownership, lifecycle, or
  platform behavior are unclear, stop and discuss the options with the user,
  including concrete pros and cons.
- If a change is safer or more correct in the Unity Editor, stop and let the user do
  that editor work. This includes moving/renaming Unity assets, creating assets that
  need `.meta` integrity, changing scenes or prefabs, changing string tables,
  editing localization assets, and other changes where Unity serialization or asset
  references may be affected.
- Read the relevant scene lifecycle, scope registration, and existing feature code
  before editing.
- Do not add static singleton access for new behavior.
- Do not add arbitrary frame delays as a fix for UI readiness.
- Do not make navigation shortcuts that bypass `IOperationFlowService` or
  `INavigationService`.
- Do not let views call repositories or load scenes.
- Do not let presenters query scene objects.
- Do not store durable UI state only in `VisualElement` references.
- Do not change PC/Valve, Quest, tablet, or review-source behavior without
  considering all affected runtime shapes.
- Keep database migrations backward-compatible; this application is used in a
  hospital context.

Good: inject and call a service instead of adding a static singleton.

```csharp
public class SettingsPresenter
{
    private readonly IPreferencesRepository preferencesRepository;

    public SettingsPresenter(IPreferencesRepository preferencesRepository)
    {
        this.preferencesRepository = preferencesRepository;
    }
}
```

Bad: new behavior reaches through a global singleton.

```csharp
public void Save()
{
    App.Instance.PreferencesRepository.Save(...);
}
```

Good: state is passive bindable data.

```csharp
public class ExportState
{
    public bool IsRunning { get; private set; }
    public string ErrorMessage { get; private set; }
}
```

Bad: state owns workflow or service calls.

```csharp
public class ExportState
{
    public Task StartUploadAsync(IUploadOrchestrator uploadOrchestrator) =>
        uploadOrchestrator.UploadAsync(...);
}
```

Good: Domain can store operation spatial values.

```csharp
public struct SurgeryFrame
{
    public Vector3 Position;
    public Quaternion Rotation;
}
```

Bad: Domain depends on scene objects or app paths.

```csharp
public SurgeryFrame(Transform transform, float depth, float timestamp) { }

public string GetImagePath() =>
    Path.Combine(Application.persistentDataPath, "surgeries", $"{Id}");
```

## Core Principle

The project is a Unity VR training application with two very different runtime modes:

- PC + Valve Index: Login/MainMenu are 2D screen-space UI on the PC. Operation scenes
  run in VR. Returning from VR stops XR and reloads ConsultationRoom.
- Quest / standalone VR: Login/MainMenu and operation run in world-space VR UI.
  Returning from operation keeps the user in VR.

Most bugs in this refactoring came from mixing these lifecycles, storing UI state in
scene objects that were later destroyed, or letting multiple navigation paths perform
slightly different cleanup.

Future code should make lifecycle ownership explicit.

## Layer Rules

```mermaid
flowchart TD
    Domain["Domain<br/>plain models"]
    Core["Core<br/>interfaces and contracts"]
    Infrastructure["Infrastructure<br/>SQLite, repositories, services"]
    Features["Feature presenters/state<br/>Auth, MainMenu, Operation, Export"]
    Scene["Assembly-CSharp<br/>scenes, scopes, MonoBehaviours, UIManagers"]

    Domain --> Core
    Core --> Infrastructure
    Core --> Features
    Infrastructure --> Scene
    Features --> Scene
```

Rules:

- Domain models are plain data. They must not know UI Toolkit, SQLite, VContainer,
  scenes, navigation, app paths, persistence formats, or Unity Editor APIs.
- The current domain may use Unity runtime spatial value types for persisted
  operation data, specifically `UnityEngine.Vector3` and `UnityEngine.Quaternion`.
  This is acceptable because surgeries store tracked tool positions and rotations
  that are later used for statistics and cutout reconstruction.
- Do not add scene-object dependencies to Domain. Domain must not depend on
  `Transform`, `GameObject`, `MonoBehaviour`, `ScriptableObject`, `Camera`,
  `Resources`, `Application`, `Debug`, or other APIs that imply scene ownership,
  asset loading, logging, or app runtime state.
- Do not add `UnityEditor` dependencies to Domain.
- Avoid adding new Unity math/helper dependencies in Domain. Prefer `System.Math` or
  `MathF` for simple calculations. Existing `Unity.Mathematics` usage should be
  removed when touched if a plain .NET equivalent is enough.
- Database serialization/parsing belongs in Infrastructure repository mappers, not
  on Domain models. For example, frame text parsing should live near
  `SqliteSurgeryRepository`, not on `Surgery`.
- File/path resolution belongs in Infrastructure or a dedicated path resolver, not
  on Domain models. For example, local and downloaded review-source surgery image
  folders must be resolved outside `Surgery`.
- Repository interfaces live in Core. SQLite implementations live in Infrastructure.
- Presenters are plain C# behavior objects. They should not be MonoBehaviours.
- Scene-facing MonoBehaviours live in Assembly-CSharp and may consume presenters and
  services.
- Feature assemblies must not depend on Assembly-CSharp.
- Prefer injected services over static singletons.

## Important Roles

Domain models:

- `User`
- `UserPreferences`
- `Surgery`
- `SurgeryFrame`
- `AdminOperationSettings`
- `PatientSettings`
- `LoginResult`
- `LoseCriteria`

Repositories:

- `IUserRepository` -> `SqliteUserRepository`
- `ISurgeryRepository` -> `SqliteSurgeryRepository`
- `IPreferencesRepository` -> `SqlitePreferencesRepository`
- `IPatientSettingsRepository` -> `SqlitePatientSettingsRepository`
- `IAdminSettingsRepository` -> `SqliteAdminSettingsRepository`
- `IPatientRepository` -> `ResourcePatientRepository`

Services:

- `ISessionService`: login/logout/current user.
- `INavigationService`: scene navigation and XR start/stop.
- `IOperationFlowService`: operation-room exit/repeat/logout cleanup, then navigation.
- `IPatientSelectionService`: active patient and selected cut settings.
- `IDatabaseService`: database maintenance tasks.
- `IOnboardingFlowService`: onboarding progress, resume, completion, persistence.

Presenters:

- `LoginPresenter`
- `RegisterPresenter`
- `DsgvoPresenter`
- `SettingsPresenter`
- `StatisticsPresenter`
- `PatientSelectionPresenter`
- `ResultPresenter`
- `PatientScreenPresenter`
- `ExportPresenter`

State objects:

- Use `*State`, not `*ViewModel`.
- State objects are passive bindable data containers.
- State objects may hold values such as `ErrorMessage`, `IsLoading`,
  `ProgressPercent`, `SelectedItemId`, or `CanSubmit`.
- State objects must not navigate, call repositories, query `VisualElement`s, or own
  business workflows.

Presenter vs State:

| Responsibility | Presenter | State |
|---|---|---|
| Handles user events | Yes | No |
| Calls services/repositories | Yes | No |
| Decides workflow/validation | Yes | No |
| Stores bindable display values | Usually no | Yes |
| Raises property-change notifications | Usually no | Yes |
| Knows UI Toolkit elements | No | No |

The app uses MVP with optional bindable State, not full MVVM.

## Runtime Composition

Target architecture:

```mermaid
flowchart TD
    Bootstrap["Bootstrap scene<br/>loaded once"]
    Root["RootLifetimeScope<br/>persistent root"]
    Consultation["ConsultationRoomScope<br/>Login + MainMenu"]
    Operation["OperationRoomScope<br/>VR operation scenes"]

    Bootstrap --> Root
    Root --> Repos["repositories"]
    Root --> Services["root services"]
    Root --> Migrator["DatabaseMigrator"]
    Root --> AppHost["ApplicationManager/app host"]

    Consultation --> Auth["Auth presenters/state"]
    Consultation --> MainMenu["MainMenu presenters"]
    Consultation --> Entry["ConsultationRoomEntryPoint"]

    Operation --> Game["GameManager"]
    Operation --> Result["ResultPresenter"]
    Operation --> Patient["PatientScreenPresenter"]
    Operation --> VR["scene VR components"]
```

Current transition note:

- `RootLifetimeScope` may still be scene-owned and protected by a duplicate guard.
- This is a temporary compatibility workaround.
- The target is a dedicated Bootstrap scene containing the only persistent root.
- After Bootstrap exists, remove or downgrade `ApplicationManager.instance` and any
  duplicate-root guard used for normal operation.

Why this matters:

- The worst race condition we saw was a reloaded `ConsultationRoomScope` attaching to
  a duplicate root that was about to be destroyed.
- Symptom: Login and MainMenu documents both active, visible navigation shell, no
  content view, buttons not working, no console error.

## Bootstrap Lifecycle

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
    Nav->>Consultation: load application scene
    Consultation->>Scope: build scene scope from root
    Scope->>Entry: inject scene entry point
    Entry->>Entry: activate Login or MainMenu document
```

```mermaid
stateDiagram-v2
    [*] --> BootstrapLoaded
    BootstrapLoaded --> ConsultationLoaded: app start
    ConsultationLoaded --> OperationLoaded: start operation
    OperationLoaded --> ConsultationLoaded: return to menu/login
    ConsultationLoaded --> OperationLoaded: start next operation
    ConsultationLoaded --> [*]: quit

    note right of BootstrapLoaded
        RootLifetimeScope lives here only.
        It is not recreated by navigation.
    end note

    note right of ConsultationLoaded
        ConsultationRoomScope is recreated
        when ConsultationRoom reloads.
    end note

    note right of OperationLoaded
        OperationRoomScope is recreated
        for each operation attempt.
    end note
```

## UI Toolkit Lifecycle Rules

`UIManager` owns the `UIDocument` visual-tree lifecycle for scene-facing screens.

Required lifecycle:

1. Dependencies are injected.
2. The scene entry point activates the `UIDocument` GameObject.
3. `UIManager` reads the current `UIDocument.rootVisualElement`.
4. Elements are queried and events are subscribed exactly once for that tree.
5. Desired state is replayed after every bind/rebind.
6. Events are unsubscribed when the tree is stale or disabled.

```mermaid
stateDiagram-v2
    [*] --> Inactive
    Inactive --> Binding: UIDocument active and Initialize called
    Binding --> Ready: root queried, elements cached, events subscribed
    Ready --> Rebinding: PanelSettings/source asset rebuilds visual tree
    Rebinding --> Ready: old handlers detached, new tree bound, state replayed
    Ready --> Inactive: UIDocument disabled or scene unloaded
    Rebinding --> Inactive: scene unload during rebuild

    note right of Ready
        Store selected tab as data,
        not as a VisualElement reference.
    end note
```

Important rules:

- Do not fix UI races with `yield return null`, arbitrary delays, or logging.
- Delays can hide races during testing and make them return later.
- `PanelSettings` changes may detach/rebuild the visual tree.
- Screen state must be stable data, not stale `VisualElement` references.
- `OnReinitialized()` or equivalent lifecycle hooks must replay desired state.
- Returning to `Home` must be as reliable as returning to `Statistics`.

## MainMenu Restore

The MainMenu target must be stored as durable state before the `UIDocument` is
activated or rebound.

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

Do not store the selected view only as a `VisualElement` or view object reference.
After a rebuild, that reference may point to an old tree.

## Navigation Lifecycle

`INavigationService` owns scene transitions and XR start/stop behavior.
`IOperationFlowService` owns operation-room cleanup before navigation.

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

All operation-room exits must converge on the same pipeline:

- result-screen back
- result-screen repeat
- radial-menu home
- radial-menu logout
- onboarding exit/repeat
- debug operation exit

```mermaid
sequenceDiagram
    participant Caller as Result/Radial/Onboarding
    participant Flow as IOperationFlowService
    participant Nav as INavigationService
    participant XR as XR Runtime
    participant Scene as SceneManager
    participant Entry as ConsultationRoomEntryPoint
    participant Menu as MainMenuScreenManager

    Caller->>Flow: exit/repeat/logout request
    Flow->>Flow: cleanup operation-room state
    Flow->>Nav: navigate with explicit target/context
    Nav->>XR: stop or keep XR depending on platform
    Nav->>Scene: load ConsultationRoom or operation scenes
    Scene->>Entry: build scene scope
    Entry->>Menu: declare desired MainMenu target
    Menu->>Menu: bind visual tree and restore view
```

`OperationFlowService` should clean up operation-room state:

- save onboarding progress if needed
- turn off onboarding callouts
- deactivate onboarding outlines
- hide onboarding screen
- disable radial-menu input for the exiting scene
- stop smoke-exhaust audio

Avoid constructor-injecting cleanup targets into `OperationFlowService` if those
targets also depend on `IOperationFlowService`; that created a VContainer circular
dependency. Until cleanup targets have independent interfaces, discover scene cleanup
targets at exit time or keep constructor dependencies stable.

## Navigation Contexts

Navigation should include a context for diagnostics and tests. The context is not
business logic; it explains why a transition happened.

Current contexts:

- `MainMenuStartOperation`
- `MainMenuStartOperationWithOnboarding`
- `MainMenuContinueOnboarding`
- `RepeatOperation`
- `ResultScreenBackToMainMenu`
- `RadialMenuHome`
- `RadialMenuLogout`

`OperationFlowContext` is operation-room-facing. `OperationFlowService` maps it to
`NavigationContext` when calling `INavigationService`.

## Operation Result Persistence

`GameManager` owns operation finalization and surgery persistence.

Important ownership rule:

- `SDFSling` and `SDFTextureGenerator` provide measurement data.
- They must not decide whether an operation attempt exists in the database.
- Failed operations still need a database row so they appear in statistics.

Persistence rules:

- Successful operations require SDF frame data.
- A success without SDF frame data is invalid and should not be silently persisted.
- Failed operations persist even without SDF data.
- Immediate failures create a minimal failed surgery row.
- If SDF data arrives later for an already failed operation, update the minimal row
  in place with the richer cutout-backed values so the existing id is preserved.
- Persist exactly once per operation attempt.
- Do not rely on result-screen visibility, scene unload order, or screenshot timing to
  decide persistence.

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
```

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
        Game->>Repo: update minimal row with cutout data
    else success with SDF data
        Game->>Repo: insert successful Surgery
    end
    Stats->>Repo: load surgeries for current user
```

Open product/technical decision:

- Operations without a cutout are currently not included in the statistics.
- Failed operations with generated cutout data currently persist the row and depth
  data, but cutout/statistics images may not be available later in statistics.
- If failed-with-cutout statistics should show cutout images, add a dedicated
  `OnCutoutAssetsReady` / `OnSurgeryCutoutReady(Surgery surgery)` event after the
  final persisted `Surgery.Id` is known.
- Do not overload a generic operation-completed event with both persistence and
  screenshot responsibilities.

## Platform Modes

```mermaid
stateDiagram-v2
    [*] --> DetectPlatform
    DetectPlatform --> QuestWorldSpace: Android/Quest or forced world-space
    DetectPlatform --> PcScreenSpace: PC + Valve flow

    QuestWorldSpace --> QuestOperation: start operation
    QuestOperation --> QuestWorldSpace: return to menu, keep XR/world-space

    PcScreenSpace --> PcStartingXR: start operation
    PcStartingXR --> PcOperation: XR started and operation scenes loaded
    PcOperation --> PcFallbackFrame: return to menu
    PcFallbackFrame --> PcStoppingXR: submit continue-on-PC frame
    PcStoppingXR --> PcScreenSpace: XR stopped, ConsultationRoom screen-space
```

Quest / standalone VR:

- Login and MainMenu use world-space UI.
- Operation scenes also run in VR.
- Returning from operation to MainMenu keeps XR/world-space behavior.

PC + Valve Index:

- ConsultationRoom uses screen-space 2D UI.
- XR is stopped while Login/MainMenu are active.
- Starting an operation starts XR, loads `VR_MainScene`, then loads
  `VR_OperationRoom`.
- Returning to MainMenu submits a deliberate headset fallback frame, then stops XR and
  loads ConsultationRoom in screen-space mode.

The fallback frame is allowed to use `WaitForEndOfFrame()` because it is a render
handoff: submit "continue on PC" to the headset before stopping XR. Do not copy this
pattern to UI readiness. UI readiness must use explicit lifecycle signals.

Rules:

- `INavigationService` owns XR start/stop around scene transitions.
- Platform UI helpers own screen-space vs world-space panel settings.
- `RuntimeDisplayMode` is the current shared decision source for whether
  ConsultationRoom uses world-space behavior.
- `DebugRuntimeDisplayMode` can force Quest-like world-space behavior on PC/Valve in
  Editor/development builds.
- Do not let `PresenceManager` or live headset presence rebuild Login/MainMenu.
- Headset fallback must not activate, rebuild, or bind ConsultationRoom.
- MainMenu state restoration must work in both platform modes.

## Onboarding Lessons

Onboarding became more reliable once progress and scene effects were separated.

Rules:

- `OnboardingState` is a plain enum/model, not a nested type inside a scene component.
- `OnboardingFlowService` owns progress/resume/completion decisions and persistence.
- `OnboardingOperationStateController` maps `GameManager.GameState` to onboarding
  operation behavior.
- `OnBoardingManager` owns scene-facing behavior only: callouts, outlines, screen
  visibility, and tutorial state events.
- `OnBoardingManager` should not directly decide database progress values.
- `OnBoardingManager` should not subscribe directly to `GameManager` for result-state
  mapping; keep that in `OnboardingOperationStateController`.

## Controller Guide System
The dynamic VR Controller Guide system displays context-aware button mappings on a controller image, automatically adapting to the currently connected headset (e.g., Meta Quest vs. Valve Index).
Architecture rules and separation of concerns:
- **Layout Data (`ControllerLayoutData` ScriptableObject)**: Owns the physical properties of a controller type. It stores the background image, font size, button anchors (relative coordinates), and leader lines. Layouts are purely visual data and have no logic.
- **Mapping Data (`ControllerGuideMapping` ScriptableObject)**: Owns the relationship between the Unity Input System (`InputActionReference`) and the localized display name. This allows changing bindings without touching the layout data.
- **Base Logic (`ControllerGuideBase`)**: Owns controller detection (via `InputSystem.devices`) and mapping retrieval. If `LocalizationSettings` fails or keys are missing, it provides safe hardcoded fallback names.
- **3D Implementation (`WorldSpaceControllerGuide`)**: Owns the projection of layout data onto a 3D poster using `TextMeshPro`. Calculates relative anchor positions and rotates UI lines dynamically.
- **Editor Tooling (`ControllerLayoutDataEditor`)**: A custom inspector allows developers to visually click on the controller image to define line coordinates and anchor points, avoiding manual coordinate entry.

## Coding Conventions

Use the repository's `.editorconfig` and Rider/ReSharper `.DotSettings` files as the
source of truth. The project currently has no meaningful C# style rules in `.idea`;
Rider reads the solution/project settings from:

- `.editorconfig`
- `VR-Koni-Trainer.sln.DotSettings`
- `Assembly-CSharp.csproj.DotSettings`

General rules:

- First try to minimize Rider warnings in every touched file.
- Every C# file must declare a block-scoped namespace. Do not use file-scoped
  namespaces.
- Remove unused `using` directives.
- Remove unused variables, fields, and parameters.
- Remove duplicate classes.
- Do not explicitly declare `public` on interface members because they are public by
  default.
- Configure `.asmdef` references to use GUIDs instead of names.

Type style:

- Prefer explicit local variable types. The configured style is
  `csharp_style_var_elsewhere = false`,
  `csharp_style_var_for_built_in_types = false`, and
  `csharp_style_var_when_type_is_apparent = false`.
- Use language keywords for predefined types: `int`, `float`, `bool`, `string`,
  `object`, not `Int32`, `Single`, `Boolean`, `String`, `Object`.
- Prefer target-typed `new()` only where the existing file already uses it or where
  the type remains obvious after the explicit declaration rule is satisfied.

Naming rules:

- Types, enums, delegates, namespaces, methods, and non-private properties use
  `PascalCase`.
- Interfaces use `I` + `PascalCase`, for example `INavigationService`.
- Private fields, private events, locals, and parameters use `camelCase` without an
  underscore prefix.
- Serialized private fields also use `camelCase` without an underscore prefix.
- Private properties use `camelCase`.
- Non-private properties use `PascalCase`.
- Public/protected fields use `PascalCase`, but prefer properties or private
  serialized fields unless Unity serialization requires a field.
- Public/protected events are configured with an `On` prefix, for example
  `OnLoggedIn`.
- Constants are configured as `ALL_UPPER` with underscores. Existing code contains
  both `ALL_UPPER` and `PascalCase` constants; for new code prefer the configured
  `ALL_UPPER` style unless a neighboring file has a strong local convention.
- Recognized abbreviations include `CSV` and `LLETZ`; keep them capitalized in type
  and member names where appropriate.
- Generated Unity code may follow Unity's generated naming such as `m_FieldName`.
  Do not manually restyle generated files.

Formatting rules:

- Use 4 spaces for indentation.
- Use LF line endings and keep a final newline.
- Braces go on a new line.
- Braces are required for `for`, `foreach`, `while`, and multiline `if`/`else`
  bodies.
- Keep `System.*` using directives sorted first.
- Avoid unnecessary `this.` qualification.
- Keep object and collection initializers readable; multiline initializers should be
  wrapped consistently with the surrounding file.

AI-assisted implementation rules:

- Before editing, inspect the existing file and follow its local style when it does
  not conflict with Rider rules.
- Do not introduce underscore-prefixed private fields in new code, even if nearby
  older code still has them.
- Do not perform broad style-only rewrites while implementing a feature. Fix style in
  touched code only, unless the issue explicitly asks for a formatting cleanup.
- If a Rider warning must be suppressed, add an inline comment directly above the
  suppression explaining why the suppression is justified and why a proper fix is not
  appropriate.
- Keep comments short and useful. Do not add comments that only repeat what the code
  says.

## Localization And File Moves

Future folder/namespace/localization refactors should be mechanical and testable.

Rules:

- Move C# files and UI assets in separate checkpoints.
- Move UXML/USS assets through the Unity Editor so `.meta` references survive.
- Namespace should usually match architectural ownership, not historical folders.
- Use `*State`, not `*ViewModel`.
- Split old generic `UIToolkitStringTableCollection` keys into feature tables:
  `Common`, `Auth`, `MainMenu`, `Statistics`, `Operation`, `OnBoarding`,
  `Patients`, `Export`.
- UXML localization references must be updated too:
  `<localize:LocalizedString table="..." entry="..."/>`.
- Replace GUID/id-based UXML localization references with readable table/key names.
- Use semantic keys such as `Navigation.Home.Label` or `Graphs.Depth.XAxisLabel`.

## Known Failure Modes From This Session

If an AI is changing lifecycle code, explicitly guard against these regressions:

- MainMenu shell visible but no content view and buttons not working.
- Login and MainMenu UIDocuments both active.
- Result-screen buttons not working after a failed operation.
- Radial-menu home/logout using a different path than result-screen buttons.
- Repeat operation working once, then second return to MainMenu breaking.
- Onboarding screen visible on PC but not in headset.
- Quest-like world-space behavior accidentally applied to PC screen-space flow.
- PC headset freezing on the result screen after returning to the 2D menu.
- Failed operations shown in result screen but missing from statistics/database.
- VContainer circular dependency caused by cleanup services injecting scene targets
  that also depend on the cleanup service.
- UI race hidden by logging or `yield return null`.

## Detailed AI Change Checklist

When asking an AI to implement a change, include these constraints:

- Re-read the hard rules at the top of this document.
- Read the relevant scene lifecycle and scope registration code first.
- Consider PC/Valve, Quest, tablet, and review-source behavior where relevant.
- Keep database migrations backward-compatible; this application is used in a hospital
  context.
- After changing operation flow, test result-screen back, repeat operation,
  radial-menu home, radial-menu logout, onboarding start/continue, and failed
  operation persistence.


## Minimal Test Checklist

Manual checks after lifecycle changes:

- Existing user: start operation, fail, back to MainMenu/Statistics.
- Existing user: start operation, fail, repeat, fail, back to MainMenu.
- Existing user: start operation with onboarding, complete/fail, back to MainMenu.
- New user: onboarding starts correctly and appears in the headset.
- Radial-menu home returns to a working MainMenu view.
- Radial-menu logout returns to Login, not a half-initialized MainMenu.
- Failed operation creates exactly one database/statistics row.
- Successful operation still requires SDF frame data.
- PC/Valve: headset shows the fallback frame before XR stops.
- Quest or `DebugRuntimeDisplayMode`: ConsultationRoom remains world-space.

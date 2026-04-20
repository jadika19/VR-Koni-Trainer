codex resume 019d9bdb-7e08-73c1-b986-9eca2d249b3c


<!--
  CONTINUATION PROMPT (paste at session start if context is lost):

  We are implementing the plan new-refactoring-plan.md — a step-by-step guide for moving the
  VR Koni Trainer Unity 6 project from god-objects/static singletons to VContainer + MVP.
  The architectural decisions below were agreed after discussion and must be reflected
  throughout the plan. 

  Key decisions already agreed (see full section below):
  - Pattern: MVP with optional bindable State objects for data-heavy screens
  - Layers: ScreenManager (MonoBehaviour) · View (plain C#) · Presenter (plain C#) · optional State (plain C# bindable display data)
  - No app-wide ViewModel layer; use State naming for bindable display data
  - Unity 6 binding: two-way OK for TextField/Slider/Toggle; button clicks always in C# code
  - PresenterBase<TView> with Bind()/Unbind() → OnBind()/OnUnbind() in Core/UI/
  - Interfaces in Core/UI/, implementations in feature folders (UI/Auth/, UI/MainMenu/…)
  - Naming: top-level screens stay explicit (`MainMenuScreenManager`), internal feature subviews stay short (`AdminView`, `SettingsView`, `StatisticsView`)
  - Feature-first folder structure, /Scripts/ subfolders removed, short file names
  - Localization: feature-scoped tables ("Auth"/"MainMenu"/"Statistics"/"Common"/…)
    Prefer short, table-scoped keys (e.g. `Login`, `Register`, `InvalidCredentials`) unless a prefix materially improves clarity
    UXML-first: bind in UXML, use LocalizationHelper.Get(table,key) only for runtime strings
  - Validation split: View = form guard (required fields, password match, DSGVO checkbox)
    Presenter = business rules (username taken, invalid credentials). Views hold zero
    LocalizedString fields — all error strings fetched inline via LocalizationHelper.Get().
  - Submit button disabled via SetSubmitEnabled(false) during async handler, re-enabled on failure
  - Show/hide for tabs; scene-level activation/deactivation for login↔main-menu under `ConsultationRoomEntryPoint`
  - Prefab roots must be INACTIVE in the asset — inject before SetActive(true)
  - ConsultationRoomScope uses [SerializeField]+RegisterComponent for scene-resident MonoBehaviours
    (RegisterComponentInHierarchy only searches the scope's own child hierarchy)
  - PasswordHasher.ToSHA256() shared utility — SessionService and RegisterPresenter both use it
  - LoginResult.Error is an internal English code — never show it directly; always localize
  - LoginResult type: defined in VR_Koni.Core.Services alongside ISessionService.
    Shape: LoginResult { bool IsSuccess; User User; string ErrorCode; }
    Factory methods: LoginResult.Ok(User), LoginResult.Fail(string errorCode).
    Required before Phase 9 tests can compile.
  - File renames deferred to Phase 6 (folder structure alignment)
  - Presenter template: use Assets/VR_Koni/Features/Export/ExportPresenter.cs as the
    reference implementation for all new Presenters (constructor injection, OnBind/OnUnbind,
    async handler pattern, SetSubmitEnabled guard).
  - VContainer injection order for MonoBehaviours: VContainer runs at [DefaultExecutionOrder(-100)].
    [Inject] method injection completes before any MonoBehaviour's Awake() at default order (0).
    Rule: if an injected dep is read in Awake(), the MonoBehaviour must have no special
    [DefaultExecutionOrder] that runs it before -100. If a MonoBehaviour itself needs to
    run early (e.g. [DefaultExecutionOrder(-50)]), read injected deps in Start() instead of
    Awake(), or restructure to use an explicit Initialize() called after injection.
  - UIManager lifecycle: screens that need injected dependencies before querying UI must
    override `RequiresExplicitInitialize => true`; their composition root activates the
    UIDocument, then calls `Initialize()`. Do not add per-screen setup/subscription guard
    booleans; `UIManager` owns idempotent setup, subscribe, unsubscribe, and reinitialize.
-->

## Phase Completion Log

> Update this table when a phase or out-of-plan task is finished.
> "Branch" = the branch the work landed in (or will be merged from).

| Phase / Task | Status | Branch | Notes |
|---|---|---|---|
| Phase 0 — Foundation cleanup | ✅ Done | main | Stale m_EditorClassIdentifier removed |
| Phase 1 — Auth MVP | ✅ Done | 810-refactoring-datamanager-UT | LoginPresenter, RegisterPresenter, DsgvoPresenter, ConsultationRoomEntryPoint |
| Phase 2 — MainMenu root MVP | ✅ Done | 810-refactoring-datamanager-UT | MainMenuPresenter, services registered in RootLifetimeScope |
| ⚡ UIPanelSettingsSwitcher fix | ✅ Done | 814-extract-services | Quest bugs: OnEnable init, SwitchDeferred coroutine, Reinitialize(). Phase 8.2 USS variants still pending. |
| ⚡ FormNavigationManipulator | ✅ Done | 814-extract-services | UI/Base/FormNavigationManipulator.cs — Tab/Enter form nav, wired in LoginView + RegisterView |
| ⚡ UIManager explicit initialization | ✅ Done | 814-extract-services | UIManager.Initialize() added; dependency-sensitive screens opt in with RequiresExplicitInitialize; MainMenu initialized from ConsultationRoomEntryPoint |
| Phase 3a — SettingsPresenter | ✅ Implemented | 814-extract-services | Core/UI/PresenterBase.cs + ISettingsView.cs created; SettingsPresenter in UI/MainMenu/Settings/; MainMenuSettingsView implements ISettingsView; lambda unsubscription bug fixed with named methods |
| Phase 3b — Export / Admin | ⏳ Pending | | |
| Phase 3c — StatisticsPresenter | ✅ Implemented | 814-extract-services | IStatisticsView + StatisticsPresenter added; statistics data pushed from ISurgeryRepository; static StatisticsService removed |
| Phase 3d — PatientSelectionPresenter | ✅ Implemented | 814-extract-services | IPatientSelectionView added; patient selection presenter bound from Admin lifecycle; service initialized once per active user |
| Phase 3e — Operation room (GameManager, ResultPresenter) | ✅ Implemented | 814-extract-services | GameManager, result UI, FailureChecker, PatientScreen, HeightAdjustment, UserPreferenceLoader moved to injected services; NavigationService preserves XR transition; Unity runtime verification pending |
| Phase 3f — OnBoardingManager | ✅ Implemented | 814-extract-services | OnBoardingManager injected with session/preferences/GameManager; DataManager/ApplicationManager/static OnBoardingManager usage removed; onboarding UI/mover/radial/magnifier callers injected |
| Phase 3g — NavigationService callers | ✅ Implemented | 814-extract-services | Radial menu Login/MainMenu actions now use injected INavigationService; Unity runtime verification pending |
| Phase 3h — VR misc (SDFSling, HapticFeedback, …) | ✅ Implemented | 814-extract-services | Remaining operation-room GameManager/OnBoardingManager static access removed; VR components use injected services; Unity runtime verification pending |
| Phase 4 — Remove static singletons | ⏳ Pending | | Blocked on Phase 3 complete |
| Phase 5 — Lifecycle stabilization | ⏳ Pending | | Deterministic scene/UI/XR/onboarding lifecycle; blocked on Phase 4 complete |
| Phase 6 — Folder structure alignment | ⏳ Pending | | Mechanical file moves before asmdefs |
| Phase 7 — Assembly definitions | ⏳ Pending | | Blocked on Phase 6 complete |
| Phase 7.5 — Bootstrap scene | ⏳ Pending | | Move RootLifetimeScope out of reloadable ConsultationRoom before Phase 8 platform UI work |
| Phase 8 — Multi-platform UI | ⏳ Pending | | IPlatformService, USS variants, VR/Tablet sizing |
| Phase 9 — Tests | ⏳ Pending | | Presenter unit tests + lifecycle Play Mode smoke tests |

---

# Architectural Decisions (agreed — do not revisit without team discussion)

## Pattern: MVP with optional bindable State objects

The app pattern is still **Model-View-Presenter (MVP)** at the screen boundary:
- `ScreenManager` owns Unity lifecycle
- `Presenter` owns behavior, orchestration, and service/repository calls
- `View` owns UI element queries and interaction events

For data-heavy screens, a presenter may additionally own a small bindable **State**
object that the View binds to. This is a UI-state helper, not a separate behavioral
layer. We intentionally call it `*State`, not `*ViewModel`, because the app is not
adopting full MVVM as its primary architecture.

Unity UI Toolkit has no command binding (`ICommand`/`RelayCommand`), so interactions
still go through plain C# events. Unity 6 data binding (`[CreateProperty]`,
`INotifyBindablePropertyChanged`) is used for display labels, visibility, editable
controls, and where helpful for complex display state. **Button clicks are always wired
in C# code**.

---

## Three layers, clear roles

| Suffix | Type | Responsibility |
|--------|------|----------------|
| `*ScreenManager` | `MonoBehaviour` (extends `UIManager`) | 1:1 with `UIDocument`. Handles Unity lifecycle (`OnEnable`/`OnDisable`). Creates Views, receives Presenter via `[Inject]`, calls `Bind()/Unbind()`. |
| `*View` | Plain C# (`IUIView`, optionally bindable) | Queries UI elements, fires C# interaction events, exposes `Show*(…)` methods or binds to an optional `*State` object. |
| `*State` | Plain C# bindable display-state object (optional) | Holds UI display state only: labels, lists, chart input data, visibility flags, selected row data. No service calls, no navigation, no business logic. |
| `*Presenter` | Plain C# (extends `PresenterBase<TView>`) | Business logic, service calls. Subscribes to view events in `OnBind()`, unsubscribes in `OnUnbind()`. |

**Naming rule:**
- top-level screen boundaries keep the feature context in the type name: `MainMenuScreenManager`, `LoginRegisterScreenManager`
- internal subviews do not repeat the parent feature when folder/namespace context already provides it: prefer `AdminView`, `SettingsView`, `StatisticsView`
- presenters follow the same rule: use the shortest unambiguous name inside the feature context

**No app-wide ViewModel layer.** If binding helps on a data-heavy panel, use a small
`*State` object owned and updated by the Presenter. Calling that object "ViewModel"
would imply a fuller MVVM commitment than this refactor intends.

Rule of thumb:
- simple screens: Presenter pushes directly to View methods
- data-heavy screens: Presenter may update a bindable `*State` object consumed by the View
- all interactions still return to the Presenter via C# events

---

## PresenterBase — shared abstract base class

All Presenters extend this. Lives in `VR_Koni.Core.UI` (Core asmdef):

```csharp
namespace VR_Koni.Core.UI
{
    public abstract class PresenterBase<TView> where TView : class
    {
        protected TView View { get; private set; }

        public void Bind(TView view)
        {
            View = view ?? throw new ArgumentNullException(nameof(view));
            OnBind();
        }

        public void Unbind()
        {
            OnUnbind();
            View = null;
        }

        protected abstract void OnBind();    // subscribe to view events, push initial state
        protected abstract void OnUnbind();  // unsubscribe from view events
    }
}
```

`Bind()/Unbind()` (not `SubscribeToEvents()`) because the signature carries the View
parameter and `Bind` describes the full action (store reference + subscribe + push state).
`Bind()` is always called in the ScreenManager's `SubscribeToEvents()` — after button
callbacks are wired — never in `SetupVisualElements()`.

---

## Who knows who

```
VContainer
  └─ constructs Presenter, injects it into ScreenManager via [Inject]

ScreenManager   knows → Presenter (concrete type, receives via [Inject])
                knows → View     (concrete type, creates with new())
                calls presenter.Bind(view) in SubscribeToEvents()
                calls presenter.Unbind()   in UnsubscribeFromEvents()

Presenter       knows → IView    (interface only — never the concrete View class)
                knows → IService (interfaces — injected via constructor)
                does NOT know ScreenManager

View            knows → nobody (only UnityEngine.UIElements types)
                fires C# events upward
                exposes Show*(…) / Set*(…) methods for Presenter to call
```

The ScreenManager is the only class that holds references to both concrete types.
The Presenter is fully testable because it only sees the `IView` interface — any mock
implementing the interface can substitute for the real View in unit tests.

**Presenter template**: use `Assets/VR_Koni/Features/Export/ExportPresenter.cs` as the
reference implementation for all new Presenters. It demonstrates: constructor injection,
`OnBind()`/`OnUnbind()`, async handler pattern, and the `SetSubmitEnabled` guard during
async operations.

---

## VContainer injection order for MonoBehaviours

VContainer runs at `[DefaultExecutionOrder(-100)]` and completes `[Inject]` method injection
before any MonoBehaviour at the default order (0) reaches `Awake()`.

**Rule**: if an injected dependency is read in `Awake()`, the consuming MonoBehaviour must
have a default or higher execution order (≥ 0). If a MonoBehaviour already carries a
`[DefaultExecutionOrder]` lower than −100 (i.e. runs before VContainer), read injected
deps in `Start()` instead — or restructure to use an explicit `Initialize()` call.

Check for this whenever adding `[Inject]` to any MonoBehaviour that has an existing
`[DefaultExecutionOrder]` attribute.

---

## UIManager initialization lifecycle

`UIManager` owns idempotent UI Toolkit setup and event subscription. By default, existing
UI managers still initialize from `OnEnable()`:

```
OnEnable() -> SetupVisualElements(root) -> SubscribeToEvents()
OnDisable() -> UnsubscribeFromEvents() only if subscription happened
Reinitialize() -> unsubscribe, rebuild root, setup, subscribe, OnReinitialized()
```

If a screen manager needs injected dependencies before it can safely query or construct
its view tree, it must opt into explicit initialization:

```csharp
protected override bool RequiresExplicitInitialize => true;
```

The composition root then controls the order:

```csharp
mainMenuDoc.gameObject.SetActive(true);
mainMenuScreenManager.Initialize();
```

This is the preferred solution for injection/lifecycle ordering issues. Do not add
screen-local `isSetupComplete`, `eventsSubscribed`, or deferred `SetupVisualElements()`
workarounds. Put lifecycle idempotency in `UIManager`; keep screen managers focused on
querying elements and binding presenters.

Use explicit initialization for screens that construct plain C# sub-views from injected
dependencies, for example `MainMenuScreenManager` creating `MainMenuAdminView` from
`ExportPresenter`, `ISessionService`, and repositories.

---

## Statistics view structure — one Presenter, sub-views are internal

The Statistics panel has four display tabs (Overview, Trend, TrendOutcome, SurgeryDetails).
These are **not** independent MVP actors — they all display the same surgery data from
different angles and have no independent interactions. They are rendering components
internal to `StatisticsView`.

```
StatisticsPresenter  ──→  IStatisticsView          (Core/UI/IStatisticsView.cs)
                                 │
                          StatisticsView             (UI/MainMenu/Statistics/StatisticsView.cs)
                          implements IStatisticsView
                          implements INotifyBindablePropertyChanged
                            ├── OverviewView         (internal rendering component)
                            ├── TrendView            (internal rendering component)
                            ├── TrendOutcomeView     (internal rendering component)
                            └── SurgeryDetailsView   (internal rendering component)
```

`IStatisticsView` can stay simple and presenter-driven, but Statistics is also the kind
of screen where a bindable `StatisticsState` would be acceptable if it materially reduces
UI complexity. In either case, the Presenter remains the owner of data loading and
transformation.

**Tab switching is handled entirely inside `StatisticsView`** — it is pure UI (show/hide
sub-view panels, update tab button selection). No event is fired to the Presenter when
the user switches tabs; the data is already in the View. The Presenter has no knowledge
of which tab is active.

```
StatisticsPresenter.OnBind()
  └─ loads List<Surgery> from ISurgeryRepository
  └─ either calls view.ShowSurgeries(list)
     OR updates StatisticsState with chart/list/display data

StatisticsView
  └─ either stores list and renders sub-views directly
     OR binds to StatisticsState and renders from bound state

User clicks Trend tab
  └─ StatisticsView handles internally (show TrendView, hide others)
  └─ Presenter is NOT notified
```

Sub-views have no events, no interface, no Presenter unless they later gain meaningful
independent behavior. `StatisticsView` delegates rendering to them internally.

If a sub-view later develops its own independent interactions (filters, sorting, inline
export) it can be promoted to a full MVP actor at that point. Start flat.

---

## Unity 6 data binding

`SetBinding()`, `[CreateProperty]`, `INotifyBindablePropertyChanged` are **runtime-ready
in Unity 6** (not editor-only).

**Two-way binding is fine for editable controls** — `TextField`, `Slider`, `Toggle` etc.
can bind to properties on either the View or an optional `*State` object. The binding
system handles value sync.

**One-way binding is fine for display labels, lists, chart inputs, and visibility** —
Statistics summary labels, empty-state toggles, patient details, username display etc.

**Button clicks are always wired in C# code** — Unity UI Toolkit has no `ICommand`/
`RelayCommand` equivalent. `button.clicked += ...` is the only mechanism. This is the
sole meaning of "interactions go through C# events" — it does not restrict binding on
text fields or sliders.

Charts and complex conditional rendering that have no direct binding API may still use
manual push (`label.text = value`, `chart.AddData(…)`) even when surrounding screen state
is bindable.

**Binding and initial state push — one rule per control:**

A control is either bound OR pushed manually — never both. Mixing them causes the
binding system and manual code to fight over the same property.

- **Bound control** (e.g. `[CreateProperty] public float Volume`): the Presenter sets
  the View's property directly — `view.Volume = prefs.Volume`. The setter fires
  `propertyChanged`, the binding system updates the UI control. Never call
  `slider.SetValueWithoutNotify()` on a bound control.
- **Unbound control**: the Presenter calls an explicit method — `view.SetVolume(v)` —
  which calls `slider.SetValueWithoutNotify(v)` to avoid re-firing the change event.

The plan's `SettingsPresenter` currently uses `view.SetVolume()` (unbound pattern).
When Settings is upgraded to use binding, replace `SetVolume()` with the property
setter and remove `SetValueWithoutNotify()` from `SettingsView`.

---

## Validation split — View is a form guard, Presenter owns business rules

This mirrors the two-tier model used in every major UI framework (HTML5 `required`,
Angular `Validators`, Flutter `FormKey.validate()`):

**Tier 1 — View (form guard)**: checks that the user has actually filled in the form
before firing a business event. These checks need no service call — the View can evaluate
them directly from its own UI elements.

| Check | Belongs in | Reason |
|-------|-----------|--------|
| Required field is still showing placeholder | View | View owns the value-as-placeholder mechanism |
| Passwords match | View | Two string fields — no service needed |
| DSGVO checkbox checked | View | View owns the toggle element and its CSS error state |

**Tier 2 — Presenter (business rules)**: checks that require a service or repository call,
or that encode a domain rule independent of which UI element triggered it.

| Check | Belongs in | Reason |
|-------|-----------|--------|
| Username already taken | Presenter | Requires `IUserRepository.UsernameExists()` |
| Invalid credentials | Presenter | Requires `ISessionService.LoginAsync()` result |
| Password complexity policy | Presenter | Domain rule — belongs with other domain rules |

**Consequence for error strings:**
- View form-guard errors have no `LocalizedString` fields. The View fetches them inline
  via `LocalizationHelper.Get(table, key).GetLocalizedString()` on demand — same pattern
  as the Presenter. No `readonly LocalizedString fieldName = new() { … }` declarations.
- The View holds zero state for error messages. Only the Presenter and UXML bindings
  supply localised strings.

**Consequence for DSGVO CSS:**
The Presenter owns the rule "DSGVO must be accepted." The View owns the CSS error state
on the toggle. These cooperate through a dedicated interface method:
`View.ShowDsgvoError()` applies the CSS class and shows the error label.
`View.HideDsgvoError()` removes it. The Presenter calls these; the View implements them.

> Analogy: the browser enforces `required` before the HTTP request is sent (Tier 1).
> The server enforces uniqueness after receiving valid form data (Tier 2). Neither tier
> duplicates the other's work.

---

## Error handling — never swallow exceptions

**Rule: every `catch` block must log the exception. Empty catch blocks and silent
discards are forbidden.**

All `async void` Presenter handler methods (`OnBind` subscriptions) must wrap their
body in try/catch:

```csharp
protected override void OnBind()
{
    View.OnLoginRequested += HandleLogin;
}

private async void HandleLogin(string username, string password)
{
    try
    {
        // … business logic …
    }
    catch (OperationCanceledException)
    {
        // expected — log at info level or ignore intentionally (document why)
    }
    catch (Exception ex)
    {
        Debug.LogError($"[LoginPresenter] HandleLogin failed: {ex}");
        View?.ShowError(LocalizationHelper.Get("Common", "Error.Unexpected").GetLocalizedString());
    }
}
```

`async void` is the only async pattern allowed for event handlers (C# requires it).
Because `async void` exceptions cannot be caught by the caller, the try/catch inside
the method is the only safety net — omitting it silently kills the operation with no
trace in the console.

**Minimum requirement**: `Debug.LogError($"[ClassName] {ex}")` — include the full
`ex` (not just `ex.Message`) so the stack trace appears in the Unity console.

---

## Show/hide vs. prefab swap

- **Show/hide** (`display: none / flex`): correct for the 7 main menu tabs. Fast, preserves
  scroll/filter state, no instantiation overhead. Keep the existing pattern.
- **Scene object activation/deactivation** (`ConsultationRoomEntryPoint`): correct for the
  login↔main-menu transition under the MR 438 baseline because both `UIDocument` roots already
  live in the scene. Keep that approach; do not generalise it to main-menu tabs.

---

## Folder structure — feature-first, no `/Scripts/` subfolders

Feature code is co-located. `/Scripts/` subfolder removed throughout.
File names are short — the folder provides context.

```
Assets/VR_Koni/
├── Core/
│   ├── Services/          ISessionService, INavigationService …
│   ├── Repositories/      IUserRepository, ISurgeryRepository …
│   └── UI/                ILoginView, IStatisticsView, IResultView, PresenterBase<T>
│
├── UI/
│   ├── Auth/
│   │   ├── LoginScreenManager.cs    ← ScreenManager (MonoBehaviour)
│   │   ├── LoginScreenManager.uxml  ← layout for the full login/register screen
│   │   ├── LoginView.cs             ← View (implements ILoginView from Core/UI/)
│   │   ├── LoginView.uxml
│   │   ├── LoginView.uss
│   │   ├── LoginPresenter.cs        ← Presenter (extends PresenterBase<ILoginView>)
│   │   ├── RegisterView.cs
│   │   ├── RegisterView.uxml
│   │   ├── RegisterView.uss
│   │   ├── RegisterPresenter.cs
│   │   ├── DsgvoView.cs
│   │   └── DsgvoView.uxml
│   ├── MainMenu/
│   │   ├── MainMenuScreenManager.cs
│   │   ├── MainMenuScreenManager.uxml
│   │   ├── MainMenuScreenManager.uss
│   │   ├── MainMenuPresenter.cs
│   │   ├── Settings/
│   │   │   ├── SettingsView.cs
│   │   │   ├── SettingsView.uxml
│   │   │   ├── SettingsView.uss
│   │   │   └── SettingsPresenter.cs
│   │   ├── Statistics/
│   │   │   ├── StatisticsView.cs      ← implements INotifyBindablePropertyChanged
│   │   │   ├── StatisticsView.uxml
│   │   │   ├── StatisticsPresenter.cs
│   │   │   ├── OverviewView.cs
│   │   │   ├── OverviewView.uxml
│   │   │   ├── TrendView.cs
│   │   │   ├── TrendView.uxml
│   │   │   ├── TrendOutcomeView.cs
│   │   │   ├── TrendOutcomeView.uxml
│   │   │   ├── SurgeryDetailsView.cs
│   │   │   └── SurgeryDetailsView.uxml
│   │   └── Admin/
│   │       ├── AdminView.cs
│   │       ├── AdminView.uxml
│   │       └── AdminPresenter.cs
│   └── Operation/
│       ├── ResultScreenManager.cs
│       ├── ResultScreenManager.uxml
│       ├── ResultPresenter.cs
│       ├── PatientInfoView.cs
│       └── PatientInfoView.uxml
```

UXML and USS files live in the same folder as their C# counterpart.
A shared USS theme file (used across the whole app) stays in `UI/Common/`.
No `UXML/` or `USS/` subfolders anywhere.

**Rule for interfaces**: `ILoginView`, `IStatisticsView`, `IResultView` etc. go in
`Core/UI/` — NOT in the feature folder — so test assemblies can reference them without
creating feature→feature asmdef dependencies.

---

## Localization — feature-scoped string tables

| Table name | Owner |
|------------|-------|
| `"Auth"` | Login, Register, DSGVO screens |
| `"MainMenu"` | Main menu root and tab labels |
| `"Statistics"` | Statistics panel |
| `"Export"` | Export/upload flow (already exists) |
| `"Operation"` | VR operation room |
| `"Common"` | Shared dialogs, generic button labels |

### Key naming convention: `Context.Role`

Since the table already scopes to the feature, keys must **not** repeat the class name,
view name, or folder path. Format: **`Context.Role`** — both segments in PascalCase,
separated by a dot.

**`Context`** — the dialog, section, or field group the string belongs to.
Use a short noun that describes the UI context, not the class that owns it.

**`Role`** — the semantic purpose of the string. Use one of the standard roles:

| Role | Used for |
|------|----------|
| `Header` | Dialog/section title |
| `Body` | Dialog description or body text |
| `Confirm` | Primary/confirm button label |
| `Cancel` | Secondary/cancel button label |
| `Label` | Field or column label |
| `Placeholder` | Input field placeholder text |
| `Error` | Generic error message |
| `Error.Reason` | Specific error (e.g. `Error.InvalidCredentials`) |

For strings shared across contexts (e.g. "Yes" / "No" / "OK") use the `"Common"` table
with just a `Role` key (no context prefix): `Confirm`, `Cancel`, `Yes`, `No`.

**Examples — old key → new table + key:**

| Old key (current) | New table | New key |
|-------------------|-----------|---------|
| `MainMenuScreenManagerEnterVRPopupHeader` | `"MainMenu"` | `EnterVr.Header` |
| `MainMenuScreenManagerEnterVRPopupDescription` | `"MainMenu"` | `EnterVr.Body` |
| `MainMenuScreenManagerEnterVRPopUpRightButtonText` | `"MainMenu"` | `EnterVr.Confirm` |
| `MainMenuScreenManagerEnterVRCheckboxLabel` | `"MainMenu"` | `EnterVr.OnboardingCheckbox` |
| `MainMenuScreenManagerLogOutPopupHeader` | `"MainMenu"` | `Logout.Header` |
| `MainMenuScreenManagerLogOutPopupDescription` | `"MainMenu"` | `Logout.Body` |
| `LoginViewPopupHeaderText` | `"Auth"` | **verify before Phase 6** — popup purpose unclear from code |
| `LoginErrorInvalidCredentials` | `"Auth"` | `InvalidCredentials` |
| `RegisterErrorUserAlreadyExists` | `"Auth"` | `UserExists` |
| `RegisterErrorPasswordNotMatching` | `"Auth"` | `PasswordMismatch` |
| `RegisterErrorDSGVONotAccepted` | `"Auth"` | `DsgvoRequired` |
| `UsernamePlaceholder` | `"Auth"` | `UsernamePlaceholder` |
| `PasswordPlaceholder` | `"Auth"` | `PasswordPlaceholder` |
| `EmptyFieldsError` | `"Common"` | `Field.Error.Empty` |
| `MainMenuStatisticsViewOverviewSubViewShowAllSurgeries` | `"Statistics"` | `Overview.ShowAll` |
| `MainMenuAdminSubViewPatientSelectionTabAgeLabel` | `"MainMenu"` | `PatientCard.Age` |
| `MainMenuAdminSubViewPatientSelectionTabDifficultyEasy` | `"MainMenu"` | `PatientCard.Difficulty.Easy` |
| `UploadProviderNextcloudValidationEmptyUrl` | `"Export"` | `Nextcloud.Error.EmptyUrl` |
| `UploadProviderNextcloudValidationInvalidFormat` | `"Export"` | `Nextcloud.Error.InvalidFormat` |
| `UploadProviderNextcloudUploadSuccess` | `"Export"` | `Nextcloud.Success` |

Key renames are applied in Phase 6 together with file renames, before asmdefs enforce the final boundaries.
Until then, existing keys remain unchanged.

### Localization binding — UXML first

**Rule: if a string belongs to an element that exists in a UXML file, bind it in the
UXML file. Never set it from C#.**

The project already does this correctly in `LoginView.uxml` and others:

```xml
xmlns:localize="UnityEngine.Localization"
…
<ui:Button name="LoginButton">
    <Bindings>
        <localize:LocalizedString property="text" table="Auth" entry="Login" />
    </Bindings>
</ui:Button>
```

No `LocalizedString` field in C#, no `SetBinding()` call, no `GetLocalizedStringAsync()`.
The localization package resolves the binding automatically at runtime and on locale change.

**Use C# `LocalizedString` only when the element does not exist in a UXML file:**
- Dialogs built programmatically with `DialogBuilder` (no UXML template)
- Dynamic lists where elements are created in a loop (e.g. `ToggleFailureCriteria`)
- Error messages whose key is selected at runtime based on a result code

In these cases use the existing helper:
```csharp
// Assets/VR_Koni/UI/Base/LocalizationHelper.cs
LocalizationHelper.Get("Auth", "InvalidCredentials")
// returns a LocalizedString — pass directly to DialogBuilder or SetBinding()
```

---

## File rename map (deferred to Phase 6 — folder structure alignment)

Until Phase 6 all phases use the **current (old) paths**. Renames happen in the dedicated
folder-alignment phase so the project stays buildable at every phase boundary.

| Current path (used in Phases 1–5) | Target path (Phase 6) |
|------------------------------------|-----------------------|
| `UI/Views/LoginRegister/SubViews/Login/Scripts/LoginView.cs` | `UI/Auth/LoginView.cs` |
| `UI/Views/LoginRegister/SubViews/Register/Scripts/RegisterView.cs` | `UI/Auth/RegisterView.cs` |
| `UI/Views/LoginRegister/SubViews/Dsgvo/Scripts/DsgvoView.cs` | `UI/Auth/DsgvoView.cs` |
| `UI/Views/LoginRegister/Scripts/LoginRegisterScreenManager.cs` | `UI/Auth/LoginScreenManager.cs` |
| `UI/Views/MainMenu/Scripts/MainMenuScreenManager.cs` | `UI/MainMenu/MainMenuScreenManager.cs` |
| `UI/Views/MainMenu/SubViews/Settings/Scripts/MainMenuSettingsView.cs` | `UI/MainMenu/Settings/SettingsView.cs` |
| `UI/Views/MainMenu/SubViews/Statistics/Scripts/MainMenuStatisticsView.cs` | `UI/MainMenu/Statistics/StatisticsView.cs` |
| `UI/Views/MainMenu/SubViews/Statistics/SubViews/Overview/Scripts/…OverviewSubView.cs` | `UI/MainMenu/Statistics/OverviewView.cs` |
| `UI/Views/MainMenu/SubViews/Statistics/SubViews/Trend/Scripts/…TrendSubView.cs` | `UI/MainMenu/Statistics/TrendView.cs` |
| `UI/Views/MainMenu/SubViews/Statistics/SubViews/Trend/SubViews/TrendOutcome/Scripts/…TrendOutcomeSubView.cs` | `UI/MainMenu/Statistics/TrendOutcomeView.cs` |
| `UI/Views/MainMenu/SubViews/Statistics/SubViews/Details/Scripts/…SurgeryDetailsSubView.cs` | `UI/MainMenu/Statistics/SurgeryDetailsView.cs` |
| `UI/Views/MainMenu/SubViews/Admin/Scripts/MainMenuAdminView.cs` | `UI/MainMenu/Admin/AdminView.cs` |
| `Features/Export/ExportViewModel.cs` | `Features/Export/ExportState.cs` |
| `Features/Export/ExportPresenter.cs` | `Features/Export/ExportPresenter.cs` *(keep path if `VR_Koni.Export` remains the feature boundary)* |
| `Features/Export/Views/ExportView.uxml` | `Features/Export/Views/ExportView.uxml` *(keep path if `VR_Koni.Export` remains the feature boundary)* |
| `Features/Export/Views/DatabaseUploadView.uxml` | `Features/Export/Views/DatabaseUploadView.uxml` *(keep path if `VR_Koni.Export` remains the feature boundary)* |
| `UI/Views/ResultScreen/Scripts/ResultScreenManager.cs` | `UI/Operation/ResultScreenManager.cs` |
| `UI/Views/LoginRegister/SubViews/Login/UXML/LoginView.uxml` | `UI/Auth/LoginView.uxml` |
| `UI/Views/LoginRegister/SubViews/Register/UXML/RegisterView.uxml` | `UI/Auth/RegisterView.uxml` |
| `UI/Views/LoginRegister/SubViews/Dsgvo/UXML/DsgvoView.uxml` | `UI/Auth/DsgvoView.uxml` |
| *(created at final location in Phase 1)* `Core/UI/ILoginView.cs` | — no move needed |
| *(created at final location in Phase 1)* `Core/UI/IRegisterView.cs` | — no move needed |
| *(created at final location in Phase 1)* `Core/UI/PresenterBase.cs` | — no move needed |
| *(created at final location in Phase 1)* `UI/Auth/LoginPresenter.cs` | — no move needed |
| *(created at final location in Phase 1)* `UI/Auth/RegisterPresenter.cs` | — no move needed |
| `Features/MainMenu/MainMenuPresenter.cs` | `UI/MainMenu/MainMenuPresenter.cs` |
| `Features/MainMenu/Settings/SettingsPresenter.cs` | `UI/MainMenu/Settings/SettingsPresenter.cs` |

---

# VR Koni Trainer – Revised Refactoring Plan

## Context

The project is mid-refactoring toward VContainer + MVP. Foundation is partially in place:
- `Scripts/RootLifetimeScope.cs` registers repositories + core services (`SessionService`, `NavigationService`, `PatientSelectionService`)
- the codebase already contains a newer repository/service layer alongside older singleton-driven UI and scene flow
- the Export feature is the cleanest existing reference for injected services and presenter-driven logic

**Current supported targets for this refactor plan:**
- Windows build
- Android build for Meta Quest
- PC runtime with attached Valve Index

**Explicitly out of scope for now:**
- Android tablet / non-VR mobile runtime

**Non-negotiable execution rule:** after every phase in this plan, the application must still be runnable:
- in the Unity Editor
- as a Windows build
- on Meta Quest
- on PC with Valve Index

**Blocker in Phase 2**: Views contain business logic AND reference their parent ScreenManager via static events, creating mutual assembly-level circular dependencies:
- `LoginView` → `DataManager.Instance` + `ApplicationManager.Static()` + `LoginRegisterScreenManager.LoginScreenSelected` (static event)
- `LoginRegisterScreenManager` → `LoginView` (creates it with `new LoginView()`)

When you split these into separate assemblies, the mutual reference makes compilation impossible.

---

## Root Cause Analysis

| Source | Target | Problem |
|--------|--------|---------|
| `LoginView.ShowRegisterScreen()` | `LoginRegisterScreenManager.LoginScreenSelected` | View references parent class statically |
| `LoginView.Login()` | `DataManager.Instance`, `ApplicationManager.SwitchToMainMenu()` | Business logic in View |
| `MainMenuScreenManager.SetupVisualElements` | `DataManager.Instance.CurrentUser` | Screen Manager reads from god-object |
| `MainMenuAdminView.SetupVisualElements` | `ExportFactory.Create(...)` | Sub-view creates presenter manually |
| `MainMenuScreenManager.EnterVR()` | `DataManager.Instance`, `ApplicationManager.SwitchToVROperation()` | Business logic in Manager |

---

## Architectural Pattern (the fix)

**Rule**: Views NEVER reference any class by name except UI Toolkit types. They only fire plain C# events.

```
┌──────────────────────────────────────────────────────────┐
│ ConsultationRoomScope (LifetimeScope on scene GameObject) │
│   registers: LoginPresenter, RegisterPresenter, …        │
└──────────────────────────────────────────────────────────┘
         │ constructs + injects via [Inject] Construct()
         ▼
┌────────────────────────────────────┐
│ LoginScreenManager                 │  MonoBehaviour, extends UIManager
│   holds: loginPresenter            │  ← injected by VContainer
│   holds: loginView (concrete)      │  ← created with new LoginView()
│   SubscribeToEvents():             │
│     loginPresenter.Bind(loginView) │  ← wires presenter to view
│   UnsubscribeFromEvents():         │
│     loginPresenter.Unbind()        │
└──────────┬─────────────────────────┘
           │ passes ILoginView to Bind()
           ▼
┌────────────────────────────────────┐
│ LoginPresenter                     │  plain C#, extends PresenterBase<ILoginView>
│   knows: ILoginView (interface)    │  ← never the concrete LoginView
│   knows: ISessionService           │  ← constructor-injected
│   OnBind():   View.OnLoginReq += … │
│   OnUnbind(): View.OnLoginReq -= … │
└──────────┬─────────────────────────┘
           │ fires events / receives method calls
           ▼
┌────────────────────────────────────┐
│ LoginView                          │  plain C#, implements ILoginView
│   knows: nobody                    │  ← only UIElements types
│   event OnLoginRequested           │  ← fires, knows nothing else
│   ShowError(msg)                   │  ← presenter calls this
│   HideError()                      │
└────────────────────────────────────┘
```

**Injection timing**: VContainer's `LifetimeScope` runs at `[DefaultExecutionOrder(-100)]`,
so injection into MonoBehaviours completes before any `OnEnable` / `Start` runs. Safe.

---

## Coding Standards for All New Presenters

### async void Error Handling

All presenter event handlers that call async repository methods use `async void`, which silently swallows exceptions. Wrap every `async void Handle*` in a try/catch:

```csharp
// Pattern for all async void handlers in presenters:
private async void HandleVolumeChanged(float volume)
{
    try
    {
        UserPreferences prefs = sessionService.CurrentUser?.Preferences;
        if (prefs == null) return;
        prefs.PreferredVolume = volume;
        await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
    }
    catch (System.Exception ex)
    {
        UnityEngine.Debug.LogError($"[SettingsPresenter] Failed to save volume: {ex.Message}");
    }
}
```

Apply this pattern to every `async void Handle*` method in:
- `SettingsPresenter` (HandleVolumeChanged, HandleLanguageChanged, HandleHandednessChanged, HandleMirrorMovementToggled)
- `OnBoardingManager` (any `_ = prefsRepo.SaveAsync(...)` calls — wrap in try/catch rather than fire-and-forget)
- Any future presenter that calls repository methods from event handlers


## Current State Checklist (verify before starting)

- [x] `Assets/VR_Koni/Scripts/RootLifetimeScope.cs` is the active VContainer root scope and registers repositories/services
- [x] `Assets/VR_Koni/Core/Scopes/RootLifetimeScope.cs` exists as an empty duplicate and should not remain in the project
- [x] `Assets/VR_Koni/Scenes/ConsultationRoom.unity` references the correct script GUID for the real root scope
- [x] `ConsultationRoom.unity` still contains a stale `m_EditorClassIdentifier` pointing at the wrong type name
- [x] Existing app asmdefs already cover some folders under `Assets/VR_Koni/`; broader asmdef consolidation still belongs to a later phase
- [x] The current runtime baseline still depends on old singletons (`DataManager`, `ApplicationManager`, `GameManager`, `PresenceManager`) and must remain functional until later phases replace them

---

## Phase 0 — Baseline Stabilization [~45–60min] → App still runs exactly as today

### Goal

Establish a trustworthy starting point for the refactor without changing behaviour.

Phase 0 is intentionally narrow:
- remove the duplicate `RootLifetimeScope` trap
- repair the stale scene type metadata
- adopt the MR 438 runtime baseline for ConsultationRoom / VR scene transitions
- make `RootLifetimeScope` robust against scene reload after returning from VR
- run database migration from the root scope before repositories are used
- document the supported runtime targets for the next phases
- define the verification bar that every later phase must satisfy

No architecture changes yet. No presenter extraction yet. No tablet work yet.

### Root cause

The scene GUID is correct (`7f898208233cad249964bdedb105f542` → `Scripts/RootLifetimeScope.cs`),
but `m_EditorClassIdentifier` is stale — it still names the empty duplicate:

```
m_EditorClassIdentifier: VR_Koni.Core::VR_Koni.Core.Scopes.RootLifetimeScope
```

Unity uses this string to resolve the serialized type. A mismatch makes the component show
as "Script Missing" in the Inspector — `Configure()` never runs, nothing gets registered,
injection fails silently.

---

### 0.1 Remove the empty duplicate `RootLifetimeScope`

**Files to delete**:
- `Assets/VR_Koni/Core/Scopes/RootLifetimeScope.cs`
- `Assets/VR_Koni/Core/Scopes/RootLifetimeScope.cs.meta`

Safe to delete: the scene does NOT reference their GUID (`629a9c925f006444199a92cc4dbacbd0`),
and the real active scope is `Assets/VR_Koni/Scripts/RootLifetimeScope.cs`.

---

### 0.2 Fix `ConsultationRoom.unity` scene metadata

**File**: `Assets/VR_Koni/Scenes/ConsultationRoom.unity`

Find the MonoBehaviour block with the stale identifier. Change only `m_EditorClassIdentifier`:

```yaml
# BEFORE
  m_Script: {fileID: 11500000, guid: 7f898208233cad249964bdedb105f542, type: 3}
  m_Name: 
  m_EditorClassIdentifier: VR_Koni.Core::VR_Koni.Core.Scopes.RootLifetimeScope

# AFTER
  m_Script: {fileID: 11500000, guid: 7f898208233cad249964bdedb105f542, type: 3}
  m_Name: 
  m_EditorClassIdentifier: Assembly-CSharp::VR_Koni.RootLifetimeScope
```

GUID stays unchanged — it already points to the correct file.
`Assembly-CSharp` is the assembly `Scripts/RootLifetimeScope.cs` compiles into (no `.asmdef` in Scripts/).

> **Alternative (Unity Editor)**: Select the GameObject with the RootLifetimeScope component →
> drag `Assets/VR_Koni/Scripts/RootLifetimeScope.cs` onto the Script field in the Inspector.
> Unity rewrites both GUID and identifier automatically. Save the scene.

`Assets/VR_Koni/Scripts/RootLifetimeScope.cs` — **no changes needed**.

---

### 0.3 Record the supported runtime baseline

If MR 438 is applied first, treat the following as the **runtime baseline** for all later phases:

- `ConsultationRoom` contains scene-resident Login and MainMenu `UIDocument`s
- `ConsultationRoomScope` exists in the scene and is the scene-level VContainer scope
- Login/MainMenu switching in ConsultationRoom is controlled by scope/entry-point orchestration, not by `UILoginMainMenuLoader`
- `VR_MainScene` is treated as the persistent root scene and `ConsultationRoom` / `VR_OperationRoom` are swapped additively
- `RootLifetimeScope` must survive ConsultationRoom reloads without creating a duplicate singleton graph

This replaces the earlier assumption that ConsultationRoom UI is instantiated from prefabs at runtime.

Add this rule block near the top of the plan and treat it as binding for all later phases:

```md
Supported targets for Phases 0–5:
- Windows build
- Android build for Meta Quest
- PC runtime with Valve Index

Deferred:
- Android tablet / non-VR mobile mode

Phase exit rule:
- The app must still be runnable after every phase.
- "Runnable" means:
  - Unity Editor play mode reaches the login flow without new errors
  - Windows build still compiles
  - XR path for Quest is not knowingly broken
  - XR path for PC + Valve Index is not knowingly broken
```

This is not just documentation. It constrains the implementation order:
- no phase may leave the project in a half-migrated non-runnable state
- scene/prefab wiring must be completed in the same phase that introduces new presenters/scopes
- singleton removal only happens after the replacement path is fully wired and verified

### 0.4 Confirm

Open Unity. Console: no new errors caused by Phase 0. Inspector: `RootLifetimeScope`
component shows the correct class (no "Script Missing" badge).

**Minimum verification for Phase 0:**
- Play `ConsultationRoom` in the Editor → login/register UI appears as before
- Enter the main menu through the existing flow → works as before
- Existing VR scene transition path is unchanged

**Build verification expectation for later phases (starting with Phase 1):**
- Windows build must still compile after each completed phase
- Quest / PC+ValveIndex support must not be intentionally regressed

### 0.5 Phase boundary (strict)

Phase 0 must stay behaviour-preserving. It is a cleanup/stabilization phase only.

**Files allowed to change in Phase 0:**
- `Assets/VR_Koni/Core/Scopes/RootLifetimeScope.cs`
- `Assets/VR_Koni/Core/Scopes/RootLifetimeScope.cs.meta`
- `Assets/VR_Koni/Scenes/ConsultationRoom.unity`
- `new-refactoring-plan.md`

**Files explicitly NOT to change in Phase 0:**
- `Assets/VR_Koni/Scripts/RootLifetimeScope.cs`
- `Assets/VR_Koni/Scripts/ApplicationManager.cs`
- `Assets/VR_Koni/Scripts/UserData/DataManager.cs`
- `Assets/VR_Koni/Scenes/VR_MainScene.unity`
- `Assets/VR_Koni/Scenes/VR_OperationRoom.unity`
- any UI View / ScreenManager / Presenter / Service / Repository file

**Rule for Unity scene serialization noise:**
- if Unity rewrites unrelated fields while fixing `ConsultationRoom.unity`, inspect the diff carefully
- keep only the `RootLifetimeScope`-related repair and discard unrelated scene churn

**Exit criteria for Phase 0:**
- Unity compiles with no new compile errors
- `ConsultationRoom` enters play mode successfully
- login/register screen still appears
- login → main menu flow still works
- the existing "Enter VR" entry path from the main menu is still reachable
- return from VR does not create a duplicate `RootLifetimeScope`
- ConsultationRoom scene switching follows the MR 438 additive baseline without new XR loader errors
- no intended behaviour changes outside the `RootLifetimeScope` cleanup

---

## Phase 1 — Auth MVP With Runnable Compatibility [~5–6h] → Login/Register works via clean MVP and the app still reaches MainMenu

### Goal
Move all business logic out of `LoginView`, `RegisterView`, and `DsgvoView`. Break the static event couplings (`LoginScreenSelected`, `PrivacyPolicyIsOpen`) and wire Auth through MVP + VContainer.

**Critical constraint for Phase 1:** the rest of the application still depends on legacy post-login state in `DataManager` / `ApplicationManager`, especially the current MainMenu. Therefore Phase 1 must use a **temporary compatibility bridge**, but that bridge lives in `ConsultationRoomEntryPoint`, not in the auth presenters:
- Auth presenters validate credentials and registration through the newer repository/service layer
- `ISessionService.OnLoggedIn` is the single success signal
- `ConsultationRoomEntryPoint` mirrors the logged-in user into `DataManager`
- `ConsultationRoomEntryPoint` performs the Login -> MainMenu activation change

This compatibility bridge is intentional and temporary. It is removed only after the MainMenu boundary is migrated and later phases remove the remaining legacy callers.

**Updated runtime baseline from MR 438:** Phase 1 no longer uses `UILoginMainMenuLoader` as the UI composition path. ConsultationRoom now keeps Login and MainMenu `UIDocument`s scene-resident and toggles them through `ConsultationRoomScope` + `ConsultationRoomEntryPoint`. Presenter bindings must therefore be re-established whenever a `UIDocument` GameObject is reactivated.

**Failure-prevention rule from MR 438:** do not treat ConsultationRoom binding as a one-time startup action. Any binding that depends on queried `VisualElement`s must be assumed invalid after `SetActive(false)` / `SetActive(true)` on the owning `UIDocument` GameObject. Phase 1 and Phase 2 must therefore use visibility-time rebinding and visibility-time state refresh, not startup-only initialization.

**Architecture note on MR 438:** the MR introduces bindable auth helper classes. In this plan, if you keep that pattern, rename them conceptually to `LoginState` / `RegisterState` and treat them only as **Phase 1 auth-local bindable state objects**. They are **not** the architectural direction for the rest of the refactor, and Phase 2+ should continue toward the agreed MVP shape (`PresenterBase<TView>`, presenter knows interface, ScreenManager owns lifecycle).

**UI Toolkit note:** this phase uses UI Toolkit in a reasonable runtime pattern:
- UXML/runtime binding for static labels and localised element text
- plain C# events for interactions
- button clicks wired in code, not via command binding

This matches Unity runtime capabilities: **property binding exists, command binding does not**.

**New directories to create** (final locations — no `.asmdef` yet, all compile into Assembly-CSharp):
- `Assets/VR_Koni/Core/UI/` — view interfaces and `PresenterBase<T>` (permanent home)
- `Assets/VR_Koni/UI/Auth/` — presenters for the Auth feature (permanent home)

**Existing files** keep their current paths until Phase 6 (folder structure alignment).

**Important repo-state note:** some app asmdefs already exist under `Assets/VR_Koni/`, but Phase 1 should still compile cleanly in the current mixed state where many scene-facing scripts remain in `Assembly-CSharp`.
Phase 1 must therefore avoid depending on a finalized asmdef split.

---

### 1.0 Create PresenterBase\<TView\>

**New file**: `Assets/VR_Koni/Core/UI/PresenterBase.cs`

```csharp
using System;

namespace VR_Koni.Core.UI
{
    public abstract class PresenterBase<TView> where TView : class
    {
        protected TView View { get; private set; }

        public void Bind(TView view)
        {
            View = view ?? throw new ArgumentNullException(nameof(view));
            OnBind();
        }

        public void Unbind()
        {
            OnUnbind();
            View = null;
        }

        /// <summary>Subscribe to view events and push initial state here.</summary>
        protected abstract void OnBind();

        /// <summary>Unsubscribe from view events here.</summary>
        protected abstract void OnUnbind();
    }
}
```

---

### 1.1 Create ILoginView

**New file**: `Assets/VR_Koni/Core/UI/ILoginView.cs`

Only exposes what `LoginPresenter` needs. `OnShowRegisterRequested` is a ScreenManager
navigation concern — it stays on the concrete `LoginView`, not on this interface.

```csharp
using System;

namespace VR_Koni.Core.UI
{
    public interface ILoginView
    {
        event Action<string, string> OnLoginRequested;
        void ShowError(string message);
        void HideError();
        void SetSubmitEnabled(bool enabled);  // Presenter disables on submit, re-enables on failure
    }
}
```

---

### 1.2 Create IRegisterView

**New file**: `Assets/VR_Koni/Core/UI/IRegisterView.cs`

`OnShowLoginRequested` and `OnShowPrivacyPolicyRequested` are ScreenManager navigation
concerns — they stay on the concrete `RegisterView` only.

```csharp
using System;

namespace VR_Koni.Core.UI
{
    public interface IRegisterView
    {
        /// username, password, dsgvoAccepted — fired after View's form guards pass
        event Action<string, string, bool> OnRegisterRequested;
        void ShowError(string message);
        void HideError();
        void ShowDsgvoError();          // Presenter calls when DSGVO rule violated; View handles CSS + label
        void HideDsgvoError();          // Presenter calls on next valid submit attempt
        void SetSubmitEnabled(bool enabled);  // Presenter disables on submit, re-enables on failure
    }
}
```

---

### 1.3 LoginView — strip to pure UI

**File**: `Assets/VR_Koni/UI/Views/LoginRegister/SubViews/Login/Scripts/LoginView.cs`

With the MR 438 baseline, `LoginView` becomes a thin UI wrapper plus optional auth-local
bindable state support.

Required changes:

- remove direct login business logic from `Login()`
- remove direct navigation to register from inside the view
- expose the controls the presenter needs:
  - `LoginButton`
  - `RegisterLink`
  - read-only `Username` / `Password` accessors
  - `event Action OnSubmitRequested` for Enter on the password field
- keep only UI-only behavior in the view:
  - password visibility toggle
  - field focus behavior
  - `ClearAll()`
  - `SetState(...)` if the auth-local bindable state object is kept

Important Phase 1 rule:

- the Enter key fix belongs here: pressing Enter in the password field must raise
  `OnSubmitRequested` instead of silently doing nothing
- `LoginButton.clicked` and `RegisterLink` click are wired by the presenter / entry point,
  not by the view itself

If the auth bindable state helper is kept, `LoginView` may expose `SetState(LoginState state)`
to bind error text and loading state. That is tolerated in Phase 1 only as an auth-local
runtime state helper, not as the long-term app-wide pattern.

**UXML**: `Assets/VR_Koni/UI/Views/LoginRegister/SubViews/Login/UXML/LoginView.uxml`

Update all `table` and `entry` attributes — replace `UIToolkitStringTableCollection` with `"Auth"`.

| Element | Property | Old entry | New entry |
|---------|----------|-----------|-----------|
| `UsernameTextField` | `label` | `LoginRegisterViewUsernameTextfieldLabelText` | `Username` |
| `PasswordTextField` | `label` | `LoginRegisterViewPasswordTextfieldLabelText` | `Password` |
| `LoginButton` | `text` | `LoginViewLoginButtonLabelText` | `Login` |
| `NotRegisteredLabel` | `text` | `LoginViewNotRegisteredLabelText` | `NotRegisteredYet` |
| `LinkToRegisterScreenLabel` | `text` | `LoginViewLinkToRegisterScreenLabelText` | `Register` |

---

### 1.4 RegisterView — strip to pure UI

**File**: `Assets/VR_Koni/UI/Views/LoginRegister/SubViews/Register/Scripts/RegisterView.cs`

With the MR 438 baseline, `RegisterView` follows the same pattern as `LoginView`:
UI-only behavior plus optional auth-local bindable state support.

Required changes:

- remove direct registration business logic
- remove direct static navigation calls
- expose the controls/state the presenter needs:
  - `RegisterButton`
  - `ShowPrivacyPolicyLink`
  - `LinkToLoginLabel`
  - read-only `Username`, `Password`, `PasswordRepeat`, `DsgvoAccepted`
  - `event Action OnSubmitRequested`
- keep only UI-only behavior in the view:
  - password visibility toggles
  - DSGVO toggle error styling (`SetDsgvoToggleError(bool)`)
  - `ClearAll()`
  - `SetState(...)` if the auth-local bindable state object is kept

Business validation ownership in Phase 1:

- presenter: DSGVO accepted, username exists, registration, auto-login
- view: only lightweight form state and UI styling

This phase should not leave registration logic in the view.

**UXML**: `Assets/VR_Koni/UI/Views/LoginRegister/SubViews/Register/UXML/RegisterView.uxml`

Update all `table="UIToolkitStringTableCollection"` → `table="Auth"`.

| Element | Property | Old entry | New entry |
|---------|----------|-----------|-----------|
| `UsernameTextField` | `label` | `LoginRegisterViewUsernameTextfieldLabelText` | `Username` |
| `PasswordTextField` | `label` | `LoginRegisterViewPasswordTextfieldLabelText` | `Password` |
| `PasswordRepeatTextField` | `label` | `RegisterViewPasswordRepeatTextfieldLabelText` | `PasswordRepeat` |
| `DSGVOLabel` | `text` | `RegisterViewPrivacyPolicyLabelText` | `PrivacyPolicyCheckbox` |
| `ShowPrivacyPolicyLabel` | `text` | `RegisterViewShowPrivacyPolicyLabelText` | `PrivacyPolicy` |
| `RegisterButton` | `text` | `RegisterViewRegisterButtonLabelText` | `Register` |
| `RegisterButtonHint` | `text` | `RegisterViewHintLabelText` | `PasswordImmutableHint` |
| `AlreadyRegistered` | `text` | `RegisterViewAlreadyRegisteredLabelText` | `AlreadyRegistered` |
| `LinkToLoginScreenLabel` | `text` | `RegisterViewLinkToLoginScreenLabelText` | `Login` |

---

### 1.5 DsgvoView — remove static event call

**File**: `Assets/VR_Koni/UI/Views/LoginRegister/SubViews/Dsgvo/Scripts/DsgvoView.cs`

With the MR 438 baseline, `DsgvoView` becomes passive:

- remove the static callback to `LoginRegisterScreenManager.PrivacyPolicyIsOpen`
- expose the back label/control for binding by a small `DsgvoPresenter` or by the entry point
- keep no business logic and no navigation logic inside the view

**UXML**: `Assets/VR_Koni/UI/Views/LoginRegister/SubViews/Dsgvo/UXML/DsgvoView.uxml`

Update localization bindings:

| Element | Property | Old entry | New entry |
|---------|----------|-----------|-----------|
| `GoBackToRegisterScreenLabel` | `text` | `DsgvoViewLinkToRegisterScreenLabelText` | `Common.Back` |
| `PrivacyPolicyLabel` | `text` | `DsgvoViewPrivacyPolicyText` | `Auth.PrivacyPolicyText` |

---

### 1.5a Extract PasswordHasher utility

**New file**: `Assets/VR_Koni/Infrastructure/Security/PasswordHasher.cs`

`SessionService` contains `private static string ToSHA256(string)`. `RegisterPresenter` needs the
same algorithm to produce a hash that `SessionService.LoginAsync` can verify. Two private copies
of the same algorithm is a DRY violation — if the format changes in one place, the other silently
breaks authentication.

```csharp
using System.Security.Cryptography;
using System.Text;

namespace VR_Koni.Infrastructure.Security
{
    public static class PasswordHasher
    {
        public static string ToSHA256(string input)
        {
            using SHA256 sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
            var sb = new StringBuilder();
            foreach (byte b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
```

Update `SessionService.cs`: remove the private `ToSHA256` method and call
`PasswordHasher.ToSHA256(password)` instead (add `using VR_Koni.Infrastructure.Security`).

`RegisterPresenter` (step 1.7) then calls `PasswordHasher.ToSHA256(password)` — no private copy.

---

### 1.5b Update LocalizationHelper

**File**: `Assets/VR_Koni/UI/Base/LocalizationHelper.cs`

The existing helper only has `L(key, table)` (parameters reversed). The Presenters and architectural
decisions use `Get(table, key)` (table first — matches UXML binding attribute order). Add the new
overload without removing the old one (not to break any existing callers):

```csharp
namespace VR_Koni.UI.Base
{
    public class LocalizationHelper
    {
        // Legacy — kept for any existing callers.
        public static LocalizedString L(string key, string table)
            => new LocalizedString { TableReference = table, TableEntryReference = key };

        // Preferred: table first, key second — matches UXML binding attribute order.
        public static LocalizedString Get(string table, string key)
            => new LocalizedString { TableReference = table, TableEntryReference = key };
    }
}
```

---

### 1.5c Create the `"Auth"` string table and migrate only Auth-owned keys

**Reason:** Phase 1 changes `LoginView.uxml`, `RegisterView.uxml`, and `DsgvoView.uxml` to bind against an Auth-specific table instead of the shared legacy `UIToolkitStringTableCollection`.

**New string table collection:** `Assets/VR_Koni/Localization/Auth/Auth.asset`

Create:
- `Assets/VR_Koni/Localization/Auth/Auth Shared Data.asset`
- `Assets/VR_Koni/Localization/Auth/Auth_en.asset`
- `Assets/VR_Koni/Localization/Auth/Auth_de.asset`

**Keys required in `"Auth"` for Phase 1:**

| Key | Used by |
|-----|---------|
| `Username` | Login/Register username field label |
| `Password` | Login/Register password field label |
| `PasswordRepeat` | Register repeat-password field label |
| `UsernamePlaceholder` | Login/Register username placeholder text |
| `PasswordPlaceholder` | Login/Register password placeholder text |
| `PasswordRepeatPlaceholder` | Register repeat-password placeholder text |
| `Login` | Login button |
| `NotRegisteredYet` | Login helper text |
| `Register` | Link to register screen / register button |
| `InvalidCredentials` | Presenter-side invalid login error |
| `PrivacyPolicyCheckbox` | DSGVO/privacy checkbox text |
| `PrivacyPolicy` | Link to full privacy policy |
| `PasswordImmutableHint` | Register hint text |
| `AlreadyRegistered` | Register helper text |
| `UserExists` | Presenter-side username-exists error |
| `PasswordMismatch` | View-side password mismatch error |
| `DsgvoRequired` | Presenter-side DSGVO requirement error |
| `Back` | Privacy policy back link |
| `PrivacyPolicyText` | Full privacy policy body text |

**Common table keys still required in Phase 1 (do not move yet):**
- `Field.Error.Empty`
- `Error.Unexpected`

**Do not migrate these to `"Auth"` in Phase 1 unless verified as live runtime dependencies:**
- `LoginViewPopupHeaderText`
- `LoginViewPopupDescriptionText`
- `LoginViewPopupLeftButtonText`
- `LoginViewPopupRightButtonText`

Those keys exist in the legacy table today, but the current `LoginView` code does not use them in the active auth flow.

---

### 1.6 Create LoginPresenter

**New file**: `Assets/VR_Koni/UI/Auth/LoginPresenter.cs`

With the MR 438 baseline, `LoginPresenter` owns login submission but **does not** own the
top-level screen swap.

Required behavior:

- bind to `LoginButton.clicked` and `OnSubmitRequested`
- call `ISessionService.LoginAsync(username, password)`
- show localized invalid-credentials error on failure
- invoke an injected/constructor-supplied success callback on success

Compatibility ownership changes in Phase 1:

- do **not** call `ApplicationManager.SwitchToMainMenu()` directly from `LoginPresenter`
- do **not** mirror to `DataManager` directly from `LoginPresenter`
- instead, let `ConsultationRoomEntryPoint` react to `ISessionService.OnLoggedIn` and:
  - call `DataManager.Instance.AcceptLogin(user)` as the temporary compatibility bridge
  - activate the MainMenu `UIDocument`
  - deactivate the Login `UIDocument`

This keeps the presenter focused on auth business flow and moves ConsultationRoom composition
back into the entry point where the MR baseline already places it.

---

### 1.7 Create RegisterPresenter

**New file**: `Assets/VR_Koni/UI/Auth/RegisterPresenter.cs`

With the MR 438 baseline, `RegisterPresenter` owns registration and auto-login but
does not own the top-level screen swap.

Required behavior:

- bind to `RegisterButton.clicked` and `OnSubmitRequested`
- validate:
  - DSGVO accepted
  - fields present
  - passwords match
  - username not already taken
- create the user
- auto-login via `ISessionService.LoginAsync(...)`
- invoke a success callback on successful auto-login

Compatibility ownership changes in Phase 1:

- do **not** call `ApplicationManager.SwitchToMainMenu()` directly from `RegisterPresenter`
- do **not** mirror to `DataManager` directly from `RegisterPresenter`
- let `ConsultationRoomEntryPoint` handle MainMenu activation and temporary legacy state sync

If MR 438 is the baseline, the presenter may still temporarily use an auth-local bindable
`*State` object for loading/error display. That remains Phase-1-local and should not leak
into later architecture.

---

### 1.8 LoginRegisterScreenManager — pure screen navigation only

**File**: `Assets/VR_Koni/UI/Views/LoginRegister/Scripts/LoginRegisterScreenManager.cs`

With the MR 438 baseline, `LoginRegisterScreenManager` is no longer the presenter-binding root.
It becomes a pure screen manager for the three auth sub-views.

Required changes:

- remove static events `PrivacyPolicyIsOpen` and `LoginScreenSelected`
- expose public accessors for:
  - `LoginView`
  - `RegisterView`
  - `DsgvoView`
- keep only local screen navigation methods:
  - `SwitchToLoginView()`
  - `SwitchToRegisterView()`
  - `ShowPrivacyPolicy(bool show)`
- keep quit-button wiring
- do **not** inject or bind auth presenters here when using the MR 438 baseline

Presenter binding ownership in Phase 1:

- `ConsultationRoomEntryPoint` binds/unbinds the auth presenters
- `LoginRegisterScreenManager` only exposes the concrete sub-views and local screen switching

> **Why navigation events go in `SubscribeToEvents()`, not `SetupVisualElements()`**:
> `SetupVisualElements()` only queries elements and sets up the view hierarchy — no subscriptions.
> Under the MR 438 baseline, presenter binding is handled by `ConsultationRoomEntryPoint`.
> `LoginRegisterScreenManager` only keeps its own UI-local subscriptions such as the quit button.

---

### 1.9 Create ConsultationRoomScope

**New file**: `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomScope.cs`

Phase 1 now assumes the MR 438 baseline: both `UIDocument`s already live in the scene and the
scope owns their registration.

```csharp
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;
using VR_Koni.UI.Auth;
using VR_Koni.UI.Views.LoginRegister.Scripts;
using VR_Koni.UI.Views.MainMenu.Scripts;

namespace VR_Koni.Scopes
{
    public class ConsultationRoomScope : LifetimeScope
    {
        [SerializeField] private UIDocument loginDoc;
        [SerializeField] private UIDocument mainMenuDoc;
        [SerializeField] private LoginRegisterScreenManager loginRegisterScreenManager;
        [SerializeField] private MainMenuScreenManager mainMenuScreenManager;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(loginRegisterScreenManager);
            builder.RegisterComponent(mainMenuScreenManager);

            builder.Register<LoginPresenter>(Lifetime.Scoped);
            builder.Register<RegisterPresenter>(Lifetime.Scoped);

            builder.RegisterEntryPoint<ConsultationRoomEntryPoint>()
                   .WithParameter("loginDoc", loginDoc)
                   .WithParameter("mainMenuDoc", mainMenuDoc);
        }
    }
}
```

Do not re-introduce `UILoginMainMenuLoader` into the scene if MR 438 is the baseline.

---

### 1.10 Create ConsultationRoomEntryPoint

**New file**: `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomEntryPoint.cs`

This becomes the top-level ConsultationRoom composition/orchestration point for Phase 1.

Responsibilities in Phase 1:

- subscribe to `ISessionService.OnLoggedIn` / `OnLoggedOut`
- activate/deactivate the scene-resident login/main menu `UIDocument`s
- re-bind auth presenters after `UIDocument` reactivation
- apply system locale when no user is logged in
- keep the temporary compatibility bridge that mirrors modern login state into `DataManager`

Important runtime rule:

> `UIDocument` recreates its visual tree when its GameObject is reactivated. Any presenter
> bindings that depend on queried `VisualElement`s must therefore be re-established after
> reactivation. This replaces the older inactive-prefab-root / loader-injection constraint.

This entry-point orchestration is acceptable in Phase 1 because it is composition/lifecycle work,
not business logic. Do not move auth business rules into it.

Required lifecycle order in Phase 1:

1. Activate/deactivate the correct scene-resident `UIDocument` GameObjects
2. Let the active screen manager finish `OnEnable()` / `SetupVisualElements()` / `SubscribeToEvents()`
3. Then bind or re-bind the presenter logic that depends on the recreated visual tree
4. Only after that, push initial state or navigate within the active screen

Do not bind auth presenters against a `UIDocument` tree that is about to be recreated by `SetActive(true)`.

Suggested shape:

```csharp
public void Start()
{
    session.OnLoggedIn += OnLoggedIn;
    session.OnLoggedOut += OnLoggedOut;

    if (session.CurrentUser == null)
        ShowLoginRegister();
    else
        ShowMainMenu();
}

private void ShowLoginRegister()
{
    if (session.CurrentUser == null)
        LocalizationUtility.ApplySystemLocale();

    mainMenuDoc.gameObject.SetActive(false);
    loginDoc.gameObject.SetActive(true);

    RebindAuthPresenters();
    loginScreenManager.SwitchToLoginView();
}

private void ShowMainMenu()
{
    loginDoc.gameObject.SetActive(false);
    mainMenuDoc.gameObject.SetActive(true);

    DataManager.Instance.AcceptLogin(session.CurrentUser);
    // If the current MainMenu implementation needs a visibility-time refresh hook,
    // call it here after activation. In Phase 2 this becomes RefreshMainMenuViewAfterActivation().
}

private void RebindAuthPresenters()
{
    loginPresenter.Dispose();
    registerPresenter.Dispose();
    dsgvoPresenter.Dispose();

    loginScreenManager.LoginView.SetState(loginState);
    loginScreenManager.RegisterView.SetState(registerState);

    loginPresenter.Bind(...);
    registerPresenter.Bind(...);
    dsgvoPresenter.Bind(...);
}
```

The exact method names can differ, but the activation-before-rebind order must not.

---

### 1.11 Unity Editor steps for Phase 1

These editor steps are part of the phase. Phase 1 is not complete until they are done.

1. Open scene `Assets/VR_Koni/Scenes/ConsultationRoom.unity`
2. Verify there is a `ConsultationRoomScope` object in the scene
3. In the `ConsultationRoomScope` Inspector, set `Parent Scope` to the `RootLifetimeScope` scene object
4. Assign `loginDoc` to the scene-resident Login `UIDocument`
5. Assign `mainMenuDoc` to the scene-resident MainMenu `UIDocument`
6. Assign `loginRegisterScreenManager` to the Login scene object
7. Assign `mainMenuScreenManager` to the MainMenu scene object
8. Verify both `UIDocument`s exist in the scene hierarchy at edit time
9. Verify the old `UILoginMainMenuLoader` component is not responsible for active runtime switching anymore
10. Verify Login and MainMenu scene objects start in the intended default active state for your bootstrap path, and document that `ConsultationRoomEntryPoint` is the only runtime authority allowed to flip them
11. On both scene-resident `UIDocument`s, verify `PanelSettings`, `UIDocument`, and any world-space / panel-switcher references are assigned before testing Play Mode
12. Verify the `UIPanelSettingsSwitcher` or equivalent world-space/screen-space helper is attached to the same scene-resident objects that `ConsultationRoomEntryPoint` activates, not to unused legacy objects
13. If Login/MainMenu are prefab instances in the scene, apply the prefab overrides after wiring the scope references so reactivation tests use the real configured objects
14. Save scene `Assets/VR_Koni/Scenes/ConsultationRoom.unity`

**Scene-resident UIDocument rule (required in Phase 1):**

> Login/MainMenu activation is now done by toggling scene objects on/off, not by instantiating
> prefabs at runtime. Whenever either `UIDocument` is reactivated, the Phase 1 entry point must
> re-bind the presenters because the visual tree is rebuilt.

**Editor-side localization work required in Phase 1:**

15. Create string table collection `"Auth"` under `Assets/VR_Koni/Localization/Auth/` if MR 438 has not already done so
16. Add all keys listed in **1.5c** for each supported locale (`en`, `de`)
17. Update `LoginView.uxml`, `RegisterView.uxml`, and `DsgvoView.uxml` bindings to use table `"Auth"`
18. Do **not** remove the old legacy entries from `UIToolkitStringTableCollection` yet; cleanup can happen later once no caller remains

---

### 1.12 Verification

- Play the ConsultationRoom scene. Console: 0 errors.
- Press Enter in the password field on Login -> submit fires correctly ✓
- Login with valid credentials → navigates to MainMenu ✓
- Login with wrong credentials → error label shown ✓
- Click "Register" link → register form shows ✓
- Register new user → auto-logs in and navigates to MainMenu ✓
- Click back to login from register → login form shows ✓
- Privacy policy opens and closes ✓
- MainMenu still shows the logged-in username (proves `DataManager.CurrentUser` compatibility bridge is intact) ✓
- After successful login, MainMenu opens on Home / default root content instead of staying blank ✓
- MainMenu still behaves exactly as before after login (admin visibility, buttons, current legacy state) ✓
- Login/MainMenu scene-resident world-space UI switching works without `UIPanelSettingsSwitcher` errors ✓
- Existing Windows build still compiles ✓
- No intentional regression to Quest / PC+Valve Index startup/login path ✓
- Repeated Login/MainMenu toggles do not duplicate handlers: Enter submits exactly once after logout -> login -> logout -> login ✓
- Login/MainMenu switching keeps the correct world-space / screen-space setup after each activation path ✓
- Returning from VR while already authenticated still lands on MainMenu without blank root state ✓

### 1.13 Phase boundary (strict)

Phase 1 is complete only if **all** of the following are true:
- Auth views no longer perform business logic directly
- Auth views no longer call `DataManager.CreateUser`, `DataManager.LogInUser`, or `ApplicationManager.SwitchToMainMenu()` directly
- `LoginRegisterScreenManager` no longer relies on static navigation events from auth sub-views
- `ConsultationRoomScope` owns the scene-level auth wiring
- `ConsultationRoomEntryPoint` owns Login/MainMenu activation and rebinding
- the app still reaches MainMenu successfully after login/register

**Files allowed to remain legacy after Phase 1:**
- `MainMenuScreenManager`
- `ApplicationManager`
- `DataManager`
- all post-login screens and VR scene logic

**What Phase 1 explicitly does NOT do yet:**
- migrate MainMenu away from `DataManager`
- move MainMenu root business logic into a presenter
- introduce asmdefs
- remove legacy auth helpers from `DataManager`

---

## Phase 2 — MainMenu Root MVP [~3–4h] → MainMenu root is presenter-driven and the app still reaches Login, MainMenu, and VR

### Goal
Move only the **outer MainMenu root** to MVP:

- `MainMenuScreenManager` stops pulling username, admin visibility, onboarding state, and root navigation decisions from `DataManager.Instance`
- Enter-VR and logout become presenter-owned interactions
- All MainMenu **sub-views** remain legacy in this phase (`Settings`, `Statistics`, `Admin`, `Guide`, `Tutorials`, `About`, `Home`)

This is intentionally a **root-only** phase. Do not pull Phase 3 work forward.

**New directory to create**: `Assets/VR_Koni/UI/MainMenu/`

> **Naming note**: rename the existing tab sub-view interface from `IMainMenuView` to
> **`IMainMenuTabView`**. That frees up the clearer presenter-facing name **`MainMenuView`**
> for the outer MainMenu view object created by `MainMenuScreenManager`.

> **Current-codebase fit note**: the current repo still has callers to
> `ApplicationManager.SwitchToMainMenu(MainMenuScreenManager.MainMenuView.Statistics)`
> (`ResultScreenManager`). Therefore **do not remove `MainMenuScreenManager.NextViewToSelect`
> in Phase 2**. Keep it as a temporary compatibility bridge until those callers are migrated.

> **Phase 2 prerequisite from MR 438 baseline**: ConsultationRoom UI is scene-resident and
> orchestrated by `ConsultationRoomScope` / `ConsultationRoomEntryPoint`, not by
> `UILoginMainMenuLoader`. Phase 2 should build on that baseline and must not re-introduce
> runtime-instantiated login/main-menu UI prefabs as the composition path.

---

### 2.0 Rename tab interface to IMainMenuTabView and create IMainMenuScreen

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Common/Scripts/IMainMenuView.cs`

Rename the interface to:

```csharp
public interface IMainMenuTabView
```

Update all Phase 2 references accordingly:
- `foreach (IMainMenuView view in allViews)` → `foreach (IMainMenuTabView view in allViews)`
- any implementing sub-view classes should implement `IMainMenuTabView`

This rename removes the collision and allows the outer presenter-facing view to use the natural name `MainMenuView`.

---

### 2.1 Create IMainMenuScreen

**New file**: `Assets/VR_Koni/Core/UI/IMainMenuScreen.cs`

```csharp
using System;
using VR_Koni.Core.Services;

namespace VR_Koni.Core.UI
{
    /// <summary>
    /// Presenter-facing root interface for MainMenuScreenManager.
    /// Distinct from IMainMenuTabView, which is the tab sub-view interface.
    /// </summary>
    public interface IMainMenuScreen
    {
        event Action<bool> OnEnterVRRequested;   // bool = skip onboarding
        event Action OnLogoutRequested;

        void SetUsername(string username);
        void SetAdminTabVisible(bool visible);
        void SetEnterVRDialogState(bool showCheckbox, bool checkboxDefault);
        void NavigateTo(MainMenuTarget target);
    }
}
```

Keep this interface root-only. Do not add Settings/Statistics/Admin APIs here.

This interface is implemented by a **plain C# root view**, not by `MainMenuScreenManager`
itself. That keeps Phase 2 aligned with the architecture defined at the top of this document:

- `MainMenuScreenManager` owns Unity lifecycle and concrete object wiring
- `MainMenuView` owns presenter-facing UI events + push methods
- `MainMenuPresenter` only knows `IMainMenuScreen`

---

### 2.2 Create MainMenuView

**New file**: `Assets/VR_Koni/UI/MainMenu/MainMenuView.cs`

This is the presenter-facing root view. It is a plain C# object created by
`MainMenuScreenManager`, not a `MonoBehaviour`.

```csharp
using System;
using UnityEngine.UIElements;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.UI.Common.Scripts.Components.Dialog;
using VR_Koni.UI.Components.Dialog;

namespace VR_Koni.UI.MainMenu
{
    public sealed class MainMenuView : IMainMenuScreen
    {
        private readonly Action<string> setUsername;
        private readonly Action<bool> setAdminTabVisible;
        private readonly Action<MainMenuTarget> navigateTo;
        private readonly Action<VisualElement> addToRoot;
        private readonly Func<CheckboxContent, bool, DialogBuilder> createEnterVRDialog;
        private readonly Func<Action, Dialog> createLogoutDialog;
        private readonly Action beforeShellNavigation;

        private bool showOnboardingCheckbox;
        private bool onboardingCheckboxDefault;

        public event Action<bool> OnEnterVRRequested;
        public event Action OnLogoutRequested;

        public MainMenuView(
            Action<string> setUsername,
            Action<bool> setAdminTabVisible,
            Action<MainMenuTarget> navigateTo,
            Action<VisualElement> addToRoot,
            Func<CheckboxContent, bool, DialogBuilder> createEnterVRDialog,
            Func<Action, Dialog> createLogoutDialog,
            Action beforeShellNavigation)
        {
            this.setUsername = setUsername ?? throw new ArgumentNullException(nameof(setUsername));
            this.setAdminTabVisible = setAdminTabVisible ?? throw new ArgumentNullException(nameof(setAdminTabVisible));
            this.navigateTo = navigateTo ?? throw new ArgumentNullException(nameof(navigateTo));
            this.addToRoot = addToRoot ?? throw new ArgumentNullException(nameof(addToRoot));
            this.createEnterVRDialog = createEnterVRDialog ?? throw new ArgumentNullException(nameof(createEnterVRDialog));
            this.createLogoutDialog = createLogoutDialog ?? throw new ArgumentNullException(nameof(createLogoutDialog));
            this.beforeShellNavigation = beforeShellNavigation ?? throw new ArgumentNullException(nameof(beforeShellNavigation));
        }

        public void SetUsername(string username)
            => setUsername(username);

        public void SetAdminTabVisible(bool visible)
            => setAdminTabVisible(visible);

        public void SetEnterVRDialogState(bool showCheckbox, bool checkboxDefault)
        {
            showOnboardingCheckbox = showCheckbox;
            onboardingCheckboxDefault = checkboxDefault;
        }

        public void NavigateTo(MainMenuTarget target)
            => navigateTo(target);

        public void ShowEnterVRDialog()
        {
            CheckboxContent checkBoxContent = new CheckboxContent(default, onboardingCheckboxDefault);
            DialogBuilder dialog = createEnterVRDialog(checkBoxContent, showOnboardingCheckbox);

            dialog.OnClose(confirmed =>
            {
                if (!confirmed) return;

                bool skipOnboarding = showOnboardingCheckbox && !checkBoxContent.Value;
                beforeShellNavigation();
                OnEnterVRRequested?.Invoke(skipOnboarding);
            });

            addToRoot(dialog.Build());
        }

        public void ShowLogoutDialog()
        {
            Dialog dialog = createLogoutDialog(() => OnLogoutRequested?.Invoke());
            addToRoot(dialog);
        }
    }
}
```

Notes:

- The root view may delegate actual tab switching and label updates back to callbacks supplied by `MainMenuScreenManager`
- It does **not** know services, repositories, or `ApplicationManager`
- It does **not** know the concrete `MainMenuScreenManager`
- It is still intentionally root-only. It does not absorb sub-view responsibilities

---

### 2.3 Create MainMenuPresenter

**New file**: `Assets/VR_Koni/UI/MainMenu/MainMenuPresenter.cs`

```csharp
using System;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;

namespace VR_Koni.UI.MainMenu
{
    public class MainMenuPresenter : PresenterBase<IMainMenuScreen>
    {
        private readonly ISessionService sessionService;
        private readonly INavigationService navigationService;
        private readonly IPreferencesRepository prefsRepo;

        public MainMenuPresenter(
            ISessionService sessionService,
            INavigationService navigationService,
            IPreferencesRepository prefsRepo)
        {
            this.sessionService = sessionService;
            this.navigationService = navigationService;
            this.prefsRepo = prefsRepo;
        }

        protected override void OnBind()
        {
            View.OnEnterVRRequested += HandleEnterVR;
            View.OnLogoutRequested += HandleLogout;
            PushShellState();
        }

        protected override void OnUnbind()
        {
            View.OnEnterVRRequested -= HandleEnterVR;
            View.OnLogoutRequested -= HandleLogout;
        }

        public void RefreshAfterActivation()
        {
            if (View == null) return;
            PushShellState();
        }

        private void PushShellState()
        {
            User user = sessionService.CurrentUser;

            View.SetUsername(user?.Username ?? "<ERROR>");
            View.SetAdminTabVisible(user?.IsAdmin() ?? false);

            int onboarding = user?.Preferences?.IsOnboardingCompleted ?? 0;
            View.SetEnterVRDialogState(
                showCheckbox: onboarding >= 2,
                checkboxDefault: onboarding != 2);

            MainMenuTarget target = navigationService.PendingMainMenuTarget ?? MainMenuTarget.Home;
            View.NavigateTo(target);
        }

        private async void HandleEnterVR(bool skipOnboarding)
        {
            try
            {
                if (skipOnboarding)
                {
                    User user = sessionService.CurrentUser;
                    if (user != null)
                    {
                        user.Preferences.IsOnboardingCompleted = 2;
                        await prefsRepo.SaveAsync(user.Username, user.Preferences);
                    }
                }

                // TEMPORARY Phase 2 compatibility bridge:
                // ApplicationManager still owns VR scene loading and still calls
                // DataManager.SetKoniTexture for the operation-room startup path.
                ApplicationManager.SwitchToVROperation();
                // navigationService.NavigateToOperation(); // Phase 4
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MainMenuPresenter] EnterVR failed: {ex}");
            }
        }

        private void HandleLogout()
        {
            sessionService.Logout();

            // TEMPORARY Phase 2 compatibility bridge:
            // ApplicationManager still performs the legacy MainMenu/Login swap and
            // clears DataManager.CurrentUser on the old path.
            ApplicationManager.SwitchToLoginRegister();
            // navigationService.NavigateToLogin(); // Phase 4
        }
    }
}
```

Notes:

- `sessionService.Logout()` stays pure; temporary legacy cleanup does **not** move into `SessionService`
- Do **not** also call `DataManager.Instance.LogOutCurrentUser()` here. `ApplicationManager.SwitchToLoginRegister()` already does that today, and Phase 2 should avoid split ownership of the same compatibility action
- Log with `{ex}`, not `{ex.Message}`

---

### 2.4 MainMenuScreenManager — inject presenter, create MainMenuView, keep lifecycle ownership

**File**: `Assets/VR_Koni/UI/Views/MainMenu/Scripts/MainMenuScreenManager.cs`

Update the existing class, but keep all tab sub-view wiring intact.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using VContainer;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.UI.MainMenu;
using VR_Koni.UI.Views.MainMenu.SubViews.About.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Guide.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Home.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Settings.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Tutorial.Scripts;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.MainMenu.Scripts
{
    public class MainMenuScreenManager : UIManager
    {
        // KEEP: all sub-view fields and the existing MainMenuView enum
        // KEEP: public static MainMenuView? NextViewToSelect;   // temporary compatibility bridge

        private MainMenuPresenter mainMenuPresenter;
        private MainMenuView mainMenuView;

        [Inject]
        public void Construct(MainMenuPresenter presenter) => mainMenuPresenter = presenter;

        public override void SetupVisualElements(VisualElement rootElement)
        {
            // KEEP all existing root queries and sub-view SetupVisualElements() calls
            // KEEP viewsDictionary / viewToButtonMap creation

            // REQUIRED REMOVAL:
            // userNameLabel.text = DataManager.Instance?.CurrentUser?.Username ?? "<ERROR>";

            // REQUIRED REMOVAL:
            // SetAdminButtonVisibility();

            // KEEP:
            // SetStatisticsButtonVisibility();

            mainMenuView ??= new MainMenuView(
                setUsername: SetUsernameLabel,
                setAdminTabVisible: SetAdminTabVisibleInternal,
                navigateTo: NavigateToInternal,
                addToRoot: element => RootElement.Add(element),
                createEnterVRDialog: BuildEnterVRDialog,
                createLogoutDialog: BuildLogoutDialog,
                beforeShellNavigation: HandleRootNavigationStart);
        }

        internal void SetUsernameLabel(string username)
            => userNameLabel.text = username;

        internal void SetAdminTabVisibleInternal(bool visible)
            => switchAdminViewButton.SetIsVisible(visible);

        internal void NavigateToInternal(MainMenuTarget target)
        {
            MainMenuView view = target switch
            {
                MainMenuTarget.Home => MainMenuView.Home,
                MainMenuTarget.Statistics => MainMenuView.Statistics,
                MainMenuTarget.Guide => MainMenuView.Guide,
                MainMenuTarget.Settings => MainMenuView.Settings,
                MainMenuTarget.Tutorials => MainMenuView.Tutorials,
                MainMenuTarget.Admin => MainMenuView.Admin,
                MainMenuTarget.About => MainMenuView.About,
                _ => MainMenuView.Home
            };

            SwitchToView(null, viewsDictionary[view]);
        }

        private void Start()
        {
            // TEMPORARY compatibility:
            // if a legacy caller (for example ResultScreenManager via ApplicationManager)
            // preselected a tab, consume and clear that legacy request here.
            // This is a best-effort fallback bridge, not a strict arbitration layer
            // between NavigationService and legacy callers.
            if (NextViewToSelect.HasValue)
            {
                SwitchToView(null, viewsDictionary[NextViewToSelect.Value]);
                NextViewToSelect = null;
            }
        }

        /// <summary>
        /// Called by ConsultationRoomEntryPoint after the MainMenu UIDocument becomes active again.
        /// Phase 2 keeps this explicit hook so root state is refreshed on visibility changes,
        /// not only on first startup.
        /// </summary>
        public void RefreshMainMenuViewAfterActivation()
        {
            mainMenuPresenter?.RefreshAfterActivation();
        }

        public override void SubscribeToEvents()
        {
            // KEEP all existing button RegisterCallback / .clicked wiring,
            // except for the two root actions below.
            //
            // REQUIRED REPLACEMENT:
            // startVRButton.clicked += mainMenuView.ShowEnterVRDialog;
            // logoutButton.clicked += mainMenuView.ShowLogoutDialog;
            //
            // REQUIRED REMOVAL:
            // startVRButton.clicked += EnterVR;
            // logoutButton.clicked += Logout;
            //
            // KEEP foreach (IMainMenuTabView view in allViews) view.SubscribeToEvents();

            mainMenuPresenter.Bind(mainMenuView);
        }

        public override void UnsubscribeFromEvents()
        {
            mainMenuPresenter?.Unbind();

            // KEEP all existing button unhooking,
            // except for the two root actions below.
            //
            // REQUIRED REPLACEMENT:
            // startVRButton.clicked -= mainMenuView.ShowEnterVRDialog;
            // logoutButton.clicked -= mainMenuView.ShowLogoutDialog;
            //
            // REQUIRED REMOVAL:
            // startVRButton.clicked -= EnterVR;
            // logoutButton.clicked -= Logout;
            //
            // KEEP foreach (IMainMenuTabView view in allViews) view.UnsubscribeFromEvents();
        }

        private void HandleRootNavigationStart()
        {
            UnsubscribeFromEvents();
        }

        private DialogBuilder BuildEnterVRDialog(CheckboxContent checkBoxContent, bool showOnboardingCheckbox)
        {
            DialogBuilder dialog = new DialogBuilder()
                .WithHeader(popupHeaderEnterVRLocalized)
                .WithDescription(popupDescriptionEnterVRLocalized)
                .WithPrimaryButton(popupRightButtonTextEnterVRLocalized)
                .WithSecondaryButton();

            if (showOnboardingCheckbox)
            {
                // Create the checkbox content with the localized label in the real implementation.
                dialog.WithContent(checkBoxContent);
            }

            return dialog;
        }

        private Dialog BuildLogoutDialog(Action onConfirmed)
        {
            return new DialogBuilder()
                .WithHeader(popupHeaderLogOutLocalized)
                .WithDescription(popupDescriptionLogOutLocalized)
                .WithPrimaryButton(popupRightButtonTextLogOutLocalized)
                .WithSecondaryButton()
                .OnClose(confirmed =>
                {
                    if (confirmed) onConfirmed?.Invoke();
                })
                .Build();
        }

        // REMOVE SetAdminButtonVisibility()
        // KEEP SetStatisticsButtonVisibility(), UpdateSidebarButtonSelection(), SwitchToView()
        // KEEP QuitButtonClicked() unchanged; ApplicationManager.AskToQuit stays for now (see Phase 4)
        // KEEP all LocalizedString fields
        //
        // REQUIRED REMOVAL:
        // delete the old private EnterVR() method
        // delete the old private Logout() method
    }
}
```

Important implementation notes:

- `MainMenuScreenManager` no longer implements `IMainMenuScreen`; it creates a plain C# `MainMenuView` and binds the presenter to that object
- `Bind(mainMenuView)` belongs in `SubscribeToEvents()`, not `SetupVisualElements()`, because the root view must finish querying elements and wiring callbacks before `OnBind()` can safely call `NavigateTo()`
- `RefreshMainMenuViewAfterActivation()` is required in addition to `Bind(mainMenuView)`: MR 438 showed that root-visible state can go stale across Login/MainMenu/VR return paths even when the presenter already exists
- `RefreshMainMenuViewAfterActivation()` must be called only after the MainMenu `UIDocument` GameObject is active again; calling it before `SetActive(true)` risks pushing state into a tree that is about to be recreated
- Keep `Start()` in Phase 2, but reduce it to a **legacy deep-link fallback only**. It is not a full priority/arbitration system; it simply consumes any leftover `NextViewToSelect` request. Removing it outright would break the existing `ResultScreenManager -> ApplicationManager.SwitchToMainMenu(MainMenuView.Statistics)` path
- Use an explicit `switch` mapping from `MainMenuTarget` to `MainMenuView`; do **not** rely on enum ordinal casts across two separate enums
- Let `MainMenuView` own root state and presenter-facing events; let `MainMenuScreenManager` own Unity lifecycle, concrete element access, dialog construction, and the pre-navigation unsubscribe step
- This keeps lifecycle authority in the ScreenManager and avoids giving the View the power to call `UnsubscribeFromEvents()` on a concrete owner
- The presenter must never cache `VisualElement` references across MainMenu deactivation/reactivation. Rebinding and root refresh must always target the currently active `UIDocument` tree
- Do not touch any sub-view internals here. `MainMenuSettingsView`, `MainMenuStatisticsView`, and `MainMenuAdminView` still rely on `DataManager.Instance` in this phase

---

### 2.5 Register MainMenuPresenter in the ConsultationRoom scope

Phase 1 is assumed complete first.

**File**: `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomScope.cs`

Add `MainMenuPresenter` there:

```csharp
builder.Register<LoginPresenter>(Lifetime.Scoped);
builder.Register<RegisterPresenter>(Lifetime.Scoped);
builder.Register<MainMenuPresenter>(Lifetime.Scoped);   // ADD
builder.RegisterComponent(mainMenuScreenManager);
```

`MainMenuScreenManager` is scene-resident under the MR 438 baseline and should be registered
as a scene component in `ConsultationRoomScope`. Do not re-introduce loader-based prefab
instantiation for ConsultationRoom UI.

### 2.5a MainMenu UXML boundary

**UXML files to check in this phase:**
- `Assets/VR_Koni/UI/Views/MainMenu/UXML/MainMenuScreen.uxml`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Home/UXML/MainMenuHomeView.uxml`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Guide/UXML/MainMenuGuideView.uxml`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Tutorial/UXML/MainMenuTutorialsView.uxml`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/About/UXML/AboutSubView.uxml`

Phase 2 is a **C# composition/lifecycle refactor**, not a structural MainMenu UXML rewrite. Therefore:
- keep the existing element names queried by `MainMenuScreenManager` / `MainMenuView` (`HomeButton`, `StatisticsButton`, `GuideButton`, `SettingsButton`, `TutorialsButton`, `AdminButton`, `AboutButton`, `StartVRButton`, `LogoutButton`, `QuitButton`, `UserButtonLabel`, `ContentName`)
- keep tab/sub-view composition in `MainMenuScreen.uxml` unchanged
- keep static labels localized in UXML; do **not** move them into `MainMenuPresenter`
- do **not** add button command bindings; Enter VR / Logout remain C# event-driven in MVP

If you also migrate static MainMenu chrome labels off the legacy shared table in this phase, update the UXML bindings to use table `"MainMenu"` without changing the queried element names. That localization cleanup is compatible with Phase 2 but must not change screen structure.

---

### 2.6 Unity Editor steps for Phase 2

These editor steps are part of the phase.

1. Open scene `Assets/VR_Koni/Scenes/ConsultationRoom.unity`
2. Verify `ConsultationRoomScope` exists and `MainMenuPresenter` is registered there
3. Select the scene-resident MainMenu UI object and confirm it still has `UIDocument`, `MainMenuScreenManager`, and any required panel/world-space components assigned correctly
4. Verify `ConsultationRoomScope` references the scene-resident `MainMenuScreenManager`
5. Verify `ConsultationRoomEntryPoint` or equivalent composition root calls `RefreshMainMenuViewAfterActivation()` after making MainMenu visible again
6. Enter Play Mode and confirm `MainMenuPresenter` resolves without injection errors
7. While in Play Mode, run the real reactivation paths: login -> MainMenu, logout -> login -> MainMenu, and VR return -> MainMenu
8. Save scene `Assets/VR_Koni/Scenes/ConsultationRoom.unity`

**Why the Phase 2 check changed**:

> Under the MR 438 baseline, ConsultationRoom UI is scene-resident. The critical runtime risk
> is no longer "active prefab root before injection", but "reactivated `UIDocument` with stale
> presenter/view bindings". Phase 2 must preserve the entry-point/scope-driven rebind behavior
> introduced in Phase 1.

---

### 2.7 Verification

- Play `ConsultationRoom` -> login with a normal user -> MainMenu loads and shows the correct username
- Login with an admin user -> Admin sidebar tab is visible
- Login with a non-admin user -> Admin sidebar tab is hidden
- All 7 sidebar buttons still switch views correctly
- Click `Enter VR` -> confirm dialog -> accept -> VR scene loads
- For a user with `IsOnboardingCompleted >= 2`: uncheck the checkbox, enter VR, return, re-login -> checkbox is no longer shown
- Click `Logout` -> confirm dialog -> Login/Register screen shows
- Existing legacy deep-link still works: returning through `ApplicationManager.SwitchToMainMenu(MainMenuView.Statistics)` still opens Statistics, not Home
- Console stays free of new null-reference errors during UI swap
- No duplicate event handling after canceling and reopening Enter VR / Logout dialogs
- Username/admin root state refreshes correctly after logout -> login and after returning from VR
- Guide/Home/default root content is populated after each MainMenu activation, not only on the first login
- Complete the real return path: Enter VR -> finish operation -> ResultScreen -> back to MainMenu -> no `MainMenuScreenManager` errors and the requested tab still opens

---

### 2.8 Phase boundary (strict)

At the end of Phase 2:

- `MainMenuScreenManager` no longer reads `DataManager.Instance` for root state
- `MainMenuScreenManager` no longer decides logout / enter-VR behavior itself
- `MainMenuPresenter` owns root state push + root interactions
- `MainMenuView` is the presenter-facing root view object
- The app is still runnable through Login -> MainMenu -> VR -> back to MainMenu/Login paths
- `NextViewToSelect` is still present as a temporary bridge for old callers
- `ApplicationManager.SwitchToLoginRegister()` and `ApplicationManager.SwitchToVROperation()` are still used as temporary bridges
- `QuitButtonClicked()` still uses `ApplicationManager.AskToQuit()`
- MainMenu sub-views still use legacy code and are migrated only in Phase 3

Do **not** do any of this in Phase 2:

- no Settings presenter yet
- no Statistics presenter yet
- no Admin/export rewrite yet
- no PatientSelection presenter yet
- no deletion of `ApplicationManager.SwitchToMainMenu(MainMenuView ...)` compatibility
- no deletion of `DataManager` compatibility relied on by sub-views

---

## Phase 3 — Sub-feature Presenters (least-coupled first)

Each presenter follows the same Bind/Unbind pattern as Phases 1–2. Implement in this order.

**Runnable execution rule for Phase 3:** although this phase is long, it is intentionally split into runnable checkpoints. Treat **each sub-phase (`3a` through `3h`) as its own stop point**. Do not batch multiple sub-phases before verifying. After each sub-phase, the app must still be runnable through the flows that sub-phase affects before continuing.

**Phase 3 runtime rule carried forward from MR 438:** any ConsultationRoom sub-feature presenter that binds to UI Toolkit elements must still follow the MainMenu screen lifecycle from Phase 2. Bind in `SubscribeToEvents()`, unbind in `UnsubscribeFromEvents()`, and assume the `UIDocument` tree may be recreated whenever the MainMenu screen is hidden and shown again.

**Phase 3 scope split:** ConsultationRoom feature presenters continue to register in `ConsultationRoomScope`; VR-room MonoBehaviours and operation presenters register in `OperationRoomScope`. Do not move ConsultationRoom feature composition back into `ApplicationManager` or other static bootstrapping.

---

### 3a — Settings Presenter [~2h]

#### Goal
`MainMenuSettingsView` currently reads and writes `DataManager.Instance.CurrentUser.Preferences.*` directly. Move all preference I/O to `SettingsPresenter`.

#### 3a.0 Create ISettingsView

**New file**: `Assets/VR_Koni/Core/UI/ISettingsView.cs`

```csharp
using System;

namespace VR_Koni.Core.UI
{
    public interface ISettingsView
    {
        event Action<float>  OnVolumeChanged;         // new volume 0–1
        event Action<string> OnLanguageCodeChanged;   // culture code e.g. "de"
        event Action<bool>   OnHandednessChanged;     // true = left-handed
        event Action<bool>   OnMirrorMovementToggled; // new toggle value

        void SetVolume(float volume);
        void SetMirrorMovement(bool value);
        void SetHandedness(bool isLeftHanded);
    }
}
```

#### 3a.1 Strip MainMenuSettingsView to pure UI

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Settings/Scripts/MainMenuSettingsView.cs`

Add to class declaration: `: ISettingsView`

Remove:
- `using VR_Koni.UserData;`

Add view events (fire instead of writing directly to DataManager):
```csharp
public event Action<float>  OnVolumeChanged;
public event Action<string> OnLanguageCodeChanged;
public event Action<bool>   OnHandednessChanged;
public event Action<bool>   OnMirrorMovementToggled;
```

Add public methods (called by Presenter to push initial state):
```csharp
public void SetVolume(float volume)
{
    AudioListener.volume = volume;                        // sync runtime audio
    volumeSlider.SetValueWithoutNotify(volume);           // sync slider without firing OnVolumeChanged
}
public void SetMirrorMovement(bool value) => mirrorMovementControlsToggle.SetValueWithoutNotify(value);
public void SetHandedness(bool isLeftHanded) => UpdateHandednessUI(isLeftHanded);
```

In `SetupVisualElements()` replace the two `DataManager.Instance.*` reads:
```csharp
// OLD:
mirrorMovementControlsToggle.value = DataManager.Instance.CurrentUser?.Preferences.MirrorMovementControls ?? false;
UpdateHandednessUI(DataManager.Instance.CurrentUser?.Preferences.IsLeftHanded ?? false);

// NEW: both lines removed — Presenter calls SetMirrorMovement/SetHandedness from OnBind()
```

In each callback that previously wrote to DataManager, replace the write with the corresponding event:
- `VolumeSliderChanged` → fire `OnVolumeChanged?.Invoke(AudioListener.volume);` (remove null-user guard — Presenter handles it)
- `LanguageSelectorChanged` → fire `OnLanguageCodeChanged?.Invoke(culture.Identifier.Code);`
- `HandednessButtonClicked(isLeftHanded)` → fire `OnHandednessChanged?.Invoke(isLeftHanded);`
- `MirrorMovementControlsToggleClicked` → fire `OnMirrorMovementToggled?.Invoke(evt.newValue);`

Keep all UI-only logic: AudioListener.volume assignment, locale switch, UpdateHandednessUI — these are pure UI responses with no persistence.

#### 3a.2 Create SettingsPresenter

**New file**: `Assets/VR_Koni/UI/MainMenu/Settings/SettingsPresenter.cs`

```csharp
using System;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;

namespace VR_Koni.UI.MainMenu.Settings
{
    public class SettingsPresenter : PresenterBase<ISettingsView>
    {
        private readonly ISessionService sessionService;
        private readonly IPreferencesRepository prefsRepo;

        public SettingsPresenter(ISessionService sessionService, IPreferencesRepository prefsRepo)
        {
            this.sessionService = sessionService;
            this.prefsRepo      = prefsRepo;
        }

        protected override void OnBind()
        {
            // Push current preferences — View does NOT pull from Presenter
            UserPreferences prefs = sessionService.CurrentUser?.Preferences;
            if (prefs != null)
            {
                View.SetVolume((float)prefs.PreferredVolume);  // also syncs AudioListener.volume
                View.SetMirrorMovement(prefs.MirrorMovementControls);
                View.SetHandedness(prefs.IsLeftHanded);
            }
            View.OnVolumeChanged         += HandleVolumeChanged;
            View.OnLanguageCodeChanged   += HandleLanguageChanged;
            View.OnHandednessChanged     += HandleHandednessChanged;
            View.OnMirrorMovementToggled += HandleMirrorMovementToggled;
        }

        protected override void OnUnbind()
        {
            View.OnVolumeChanged         -= HandleVolumeChanged;
            View.OnLanguageCodeChanged   -= HandleLanguageChanged;
            View.OnHandednessChanged     -= HandleHandednessChanged;
            View.OnMirrorMovementToggled -= HandleMirrorMovementToggled;
        }

        private async void HandleVolumeChanged(float volume)
        {
            try
            {
                UserPreferences prefs = sessionService.CurrentUser?.Preferences;
                if (prefs == null) return;
                prefs.PreferredVolume = volume;
                await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsPresenter] Failed to save volume: {ex}");
            }
        }

        private async void HandleLanguageChanged(string code)
        {
            try
            {
                UserPreferences prefs = sessionService.CurrentUser?.Preferences;
                if (prefs == null) return;
                prefs.PreferredLanguage = code;
                await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsPresenter] Failed to save language: {ex}");
            }
        }

        private async void HandleHandednessChanged(bool isLeft)
        {
            try
            {
                UserPreferences prefs = sessionService.CurrentUser?.Preferences;
                if (prefs == null) return;
                prefs.IsLeftHanded = isLeft;
                await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsPresenter] Failed to save handedness: {ex}");
            }
        }

        private async void HandleMirrorMovementToggled(bool value)
        {
            try
            {
                UserPreferences prefs = sessionService.CurrentUser?.Preferences;
                if (prefs == null) return;
                prefs.MirrorMovementControls = value;
                await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsPresenter] Failed to save mirror movement: {ex}");
            }
        }
    }
}
```

> All four error log calls use `{ex}` (not `{ex.Message}`) — prints type, message, and stack.

#### 3a.3 Wire into MainMenuScreenManager

**File**: `Assets/VR_Koni/UI/Views/MainMenu/Scripts/MainMenuScreenManager.cs`

Add a new `[Inject]` method — do NOT change the Phase 2 `Construct()`. VContainer calls all `[Inject]` methods:
```csharp
using VR_Koni.UI.MainMenu.Settings;   // ADD at top

private SettingsPresenter settingsPresenter;

[Inject]
public void InjectSettings(SettingsPresenter settingsPresenter)
{
    this.settingsPresenter = settingsPresenter;
}
```

In `SubscribeToEvents()`: add `settingsPresenter.Bind(settingsView);`
In `UnsubscribeFromEvents()`: add `settingsPresenter.Unbind();`

#### 3a.4 Register in ConsultationRoomScope

```csharp
builder.Register<SettingsPresenter>(Lifetime.Scoped);
```

No new Unity Editor wiring is required for 3a beyond confirming that `ConsultationRoomScope` still resolves `MainMenuScreenManager` and that Play Mode shows no new injection errors after adding the presenter registration.

#### 3a.4a Settings UXML boundary

**UXML file**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Settings/UXML/MainMenuSettingsView.uxml`

No structural UXML change is required in 3a. Keep:
- `VolumeSlider`
- `LanguageDropdownSelector`
- `LeftHandedButton`
- `RightHandedButton`
- `MirrorMovementControlsToggle`

Static text stays localized in UXML. The presenter owns preference persistence only.

Do **not** introduce command bindings in UXML for settings interactions. Slider, dropdown, button, and toggle events remain wired in `SettingsView`.

If you choose to migrate these labels away from the legacy `UIToolkitStringTableCollection` in this phase, do it only as a table-entry update in UXML; no layout or element-name changes are required.

#### 3a.5 HeightAdjustment (VR Operation Room)

**File**: `Assets/VR_Koni/UI/Views/HeightAdjustment/Scripts/HeightAdjustment.cs`

`HeightAdjustment` is a `UIManager` MonoBehaviour used inside the VR scene. It reads and writes `PatientHeight` from `DataManager.Instance.CurrentUser.Preferences`. Handle in **Phase 3e / OperationRoomScope**:

- Add `[Inject] public void Construct(ISessionService sessionService, IPreferencesRepository prefsRepo)`
- Replace `DataManager.Instance.CurrentUser.Preferences` with `sessionService.CurrentUser?.Preferences`
- Replace `DataManager.Instance.WriteCurrentUserPreferences()` with `_ = prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs)`
- Register via `builder.RegisterComponentInHierarchy<HeightAdjustment>()` in `OperationRoomScope`

#### 3a.6 Verification

- Open Settings tab in MainMenu
- Volume slider, language dropdown, handedness buttons, mirror toggle all still work ✓
- Changes persist after logout and re-login ✓
- Settings values still refresh correctly after MainMenu is hidden and shown again ✓

**Runnable checkpoint after 3a:** Login -> MainMenu -> Settings -> logout -> login must still work before starting 3b.

---

### 3b — Admin/Export: Replace ExportFactory with VContainer [~2h]

#### Goal
`MainMenuAdminView` creates `ExportPresenter` via the manual `ExportFactory.Create()` which internally calls `DataManager.Instance.*`. Replace with proper DI.

**Architecture fit for Export:** this feature is a good candidate for the agreed hybrid pattern:
- `ExportPresenter` remains the behavioral owner
- an optional bindable export **state** object is acceptable because export/upload is flow-state-heavy
- `MainMenuAdminView` remains the host view in this phase
- export UXML files stay passive and declarative: static labels/localization in UXML, interactions still wired in C#

To stay aligned with the architecture section, stop calling the bindable object a ViewModel in the plan. Treat it as `ExportState` (even if the current code still uses the old class name until the implementation catches up).

**Focused rename decision for Export:** use a two-step path so the app stays runnable:
- **Phase 3b**: refactor behavior/composition first; if needed, keep the existing `ExportViewModel` type name temporarily but use it architecturally as state only
- **Phase 6**: do the mechanical rename to `ExportState` during folder structure alignment, before asmdefs are adjusted

#### What ExportFactory currently does (read before changing)

```
ExcelExportService   ← Func<List<Surgery>> (calls DataManager.GetAllSurgeriesExceptAdmin)
UploadOrchestrator   ← ExcelExportService + UploadManager
                     ← Func<string> dbPath    (DataManager.DBPath)
                     ← Func<string> surgPath  (DataManager.SurgeryDataPath)
                     ← Func<bool>   prepareForUpload (DataManager.Instance.PrepareForUpload)
ExportState
ExportPresenter      ← all of the above + IFolderPicker
```

#### 3b.0 Pre-conditions (verified)

**`IAdminSettingsRepository`** exists at `Assets/VR_Koni/Core/Repositories/IAdminSettingsRepository.cs` and `SqliteAdminSettingsRepository` exists. Both are **already registered in `RootLifetimeScope`** (line 35) — no action needed.

**`DatabaseConnection`** (`Assets/VR_Koni/Infrastructure/Database/DatabaseConnection.cs`) does NOT hold open connections. Each repository opens a fresh connection via `using (var conn = dbConnection.OpenConnection())` and disposes it immediately. There is no connection pool manager or `ISqliteConnectionProvider`. The `DataManager.CloseAllConnections()` method calls `SqliteConnection.ClearAllPools()` + GC to release file handles before an upload. `DatabaseService` mirrors this directly — no interface dependency needed (see 3b.2).

**UXML check (current codebase):**
- `Assets/VR_Koni/Features/Export/Views/ExportView.uxml`
- `Assets/VR_Koni/Features/Export/Views/DatabaseUploadView.uxml`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Admin/UXML/MainMenuAdminView.uxml`

These files already bind their static localized text in UXML, which is correct. In this phase:
- keep static text localization in UXML
- keep behavior wiring in C#
- do not move service logic into any bindable state object
- if progress/status later becomes a persistent bound panel instead of only dialogs, bind it to `ExportState`, not directly to repository/service code

---

#### 3b.1 Update ExcelExportService constructor

**File**: `Assets/VR_Koni/Features/Export/Data/ExcelExportService.cs`

Change the constructor's data-source parameter from `Func<List<Surgery>>` to `ISurgeryRepository`:
```csharp
// OLD:
public ExcelExportService(Func<List<Surgery>> getAllSurgeries) { ... }

// NEW:
public ExcelExportService(ISurgeryRepository surgeryRepository)
{
    // internally calls: surgeryRepository.GetAllExcludingAdmin()
}
```

> `ISessionService` is NOT needed here — the export covers all users, not just the current one. `ISurgeryRepository.GetAllExcludingAdmin()` confirmed — returns all surgeries except those by admin users.

#### 3b.2 Update UploadOrchestrator paths

**File**: `Assets/VR_Koni/Features/Export/Data/UploadOrchestrator.cs`

The current constructor takes `Func<string> dbPathProvider`, `Func<string> surgeryDataPathProvider`, and `Func<Task> prepareForUpload`. Replace all three with direct dependencies:

```csharp
// OLD:
public UploadOrchestrator(
    IExcelExportService excelExportService,
    UploadManager uploadManager,
    Func<string> dbPathProvider,
    Func<string> surgeryDataPathProvider,
    Func<Task> prepareForUpload) { ... }

// NEW: plain strings for paths, IDatabaseService for connection lifecycle
public UploadOrchestrator(
    IExcelExportService excelExportService,
    UploadManager uploadManager,
    string dbPath,
    string surgeryDataPath,
    IDatabaseService databaseService) { ... }
```

Update usages inside `UploadAsync()`:
- `dbPathProvider()` → `dbPath`
- `surgeryDataPathProvider()` → `surgeryDataPath`
- `await prepareForUpload()` → `await databaseService.PrepareForUploadAsync()`

**`PrepareForUpload()` confirmed** (DataManager.cs line 318): calls `SqliteConnection.ClearAllPools()` + GC + `Task.Delay(100)`. `DatabaseConnection` creates short-lived connections per repository call — there is no shared connection pool object to inject. `DatabaseService` calls `ClearAllPools()` directly:

```csharp
// New file: Assets/VR_Koni/Core/Services/IDatabaseService.cs
public interface IDatabaseService
{
    Task PrepareForUploadAsync(); // flushes SQLite connection pool before file upload
}

// New file: Assets/VR_Koni/Infrastructure/Services/DatabaseService.cs
using System.Threading.Tasks;
using Mono.Data.Sqlite;
using VR_Koni.Core.Services;

namespace VR_Koni.Infrastructure.Services
{
    public class DatabaseService : IDatabaseService
    {
        // No constructor params needed — ClearAllPools() is a static Mono.Data.Sqlite call.
        public async Task PrepareForUploadAsync()
        {
            SqliteConnection.ClearAllPools();
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            System.GC.Collect();
            await Task.Delay(100); // ensure file handles are released
        }
    }
}
```

VContainer named parameter injection uses reflection to match the exact constructor parameter name. The parameter names `dbPath` and `surgeryDataPath` must match exactly in `.WithParameter()`.

#### 3b.3 Register services

**File**: `Assets/VR_Koni/Scripts/RootLifetimeScope.cs`

`IDatabaseService` is a global concern and belongs in `RootLifetimeScope`. `IAdminSettingsRepository` is **already registered** there — no change needed for it.

```csharp
// ADD to RootLifetimeScope.Configure():
builder.Register<IDatabaseService, DatabaseService>(Lifetime.Singleton);
// IAdminSettingsRepository — already registered at line 35, no change needed.
```

**File**: `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomScope.cs`

Add the export-specific registrations (these are scoped to the consultation room session):

```csharp
// Paths (compute once, must match UploadOrchestrator constructor parameter names exactly):
string dbPath        = Path.Combine(Application.persistentDataPath, "koni.sqlite");
string surgeryDataPath = Path.Combine(Application.persistentDataPath, "surgeries");

// IDatabaseService and IAdminSettingsRepository are registered in RootLifetimeScope — not here.
builder.Register<IExcelExportService, ExcelExportService>(Lifetime.Scoped);
builder.Register<UploadManager>(Lifetime.Scoped);
builder.Register<IUploadOrchestrator, UploadOrchestrator>(Lifetime.Scoped)
    .WithParameter("dbPath", dbPath)
    .WithParameter("surgeryDataPath", surgeryDataPath); // name must match constructor param exactly
builder.Register<ExportState>(Lifetime.Scoped);
builder.Register<IFolderPicker, SimpleFileBrowserFolderPicker>(Lifetime.Scoped);
builder.Register<ExportPresenter>(Lifetime.Scoped);
```

If the implementation is not ready to rename the class from `ExportViewModel` to `ExportState` in this phase, keep the existing class temporarily but treat it architecturally as a state object and plan the rename for Phase 6 together with folder cleanup.

Even if the old class name remains temporarily in 3b, this rule is mandatory:
- `ExportViewModel` / `ExportState` is display state only
- no repository calls in the state class
- no upload/export orchestration in the state class
- no folder picking in the state class
- all behavior stays in `ExportPresenter`

#### 3b.4 Update MainMenuAdminView

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Admin/Scripts/MainMenuAdminView.cs`

Remove:
- `using VR_Koni.UserData;`
- `using VR_Koni.UserData.Export;`
- `exportPresenter = ExportFactory.Create();`

Since `MainMenuAdminView` is a plain C# class (not MonoBehaviour), it cannot receive `[Inject]` directly. Two options:

**Option A (recommended)**: Receive `ExportPresenter` through `MainMenuScreenManager`.

Add a new `[Inject]` method to `MainMenuScreenManager` — do NOT change earlier methods:
```csharp
private ExportPresenter exportPresenter;

[Inject]
public void InjectExport(ExportPresenter exportPresenter)
{
    this.exportPresenter = exportPresenter;
}
```

Pass it into adminView at setup time:
```csharp
// In MainMenuScreenManager.SetupVisualElements():
adminView.SetupVisualElements(rootElement.Q("MainMenuAdminView"), exportPresenter);

// Update adminView.SetupVisualElements signature:
public void SetupVisualElements(VisualElement rootElement, ExportPresenter exportPresenter)
```

**Option B**: Register `MainMenuAdminView` as a component-in-hierarchy (requires it to become a MonoBehaviour). Not recommended — it's deliberately a plain class.

Use **Option A**.

`MainMenuAdminView` stays the host view in Phase 3b. Do not introduce a second behavioral layer here. The export-specific presenter may continue to own:
- button wiring
- provider selection orchestration
- dialog lifecycle
- export/upload progress transitions

That is still consistent with the architecture because the bindable export state, if kept, remains display state only.

#### 3b.5 Fix ExportPresenter.GetSavedNextcloudUrl()

**File**: `Assets/VR_Koni/Features/Export/ExportPresenter.cs`

The method currently returns `""` with a TODO comment. Add `ISessionService` as a constructor dependency and implement properly:
```csharp
public string GetSavedNextcloudUrl()
    => sessionService?.CurrentUser?.Preferences?.NextcloudUrl ?? "";
```

Also update the presenter constructor accordingly so session-backed display state is read from injected services, not from `DataManager`.

#### 3b.6 Fix MainMenuAdminView.SaveNextcloudUrl()

`SaveNextcloudUrl()` writes directly to DataManager. Replace by passing in a save callback at construction, or passing `ISessionService + IPreferencesRepository`:

```csharp
// In MainMenuAdminView constructor or SetupVisualElements:
private ISessionService sessionService;
private IPreferencesRepository prefsRepo;

// Pass these from MainMenuScreenManager:
public void SetupVisualElements(VisualElement rootElement, ExportPresenter ep,
                                 ISessionService sessionService, IPreferencesRepository prefsRepo)
```

Then in `SaveNextcloudUrl()`:
```csharp
private async void SaveNextcloudUrl(string url)
{
    UserPreferences prefs = sessionService.CurrentUser?.Preferences;
    if (prefs == null) return;
    prefs.NextcloudUrl = url;
    await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
}
```

> Add `IPreferencesRepository` to `MainMenuScreenManager`'s `[Inject] Construct()` alongside the existing params, then pass through to `adminView`.

#### 3b.7 Fix ToggleFailureCriteria

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Admin/UXML/ToggleFailureCriteria.cs`

This is a `[UxmlElement]` — it cannot be constructor-injected by VContainer. It is instantiated by the UXML parser and `OnAttach()` fires during `UIDocument.Awake()` — before `SetupVisualElements()` is called. Do NOT use `OnAttach()` to read settings (they won't be set yet).

Instead, add an `Initialize()` method that applies data directly to the already-attached element. Call it from `MainMenuAdminView.SetupVisualElements()` after `Q<ToggleFailureCriteria>()`:
```csharp
// In ToggleFailureCriteria.cs:
public void Initialize(AdminOperationSettings settings, Action onSave)
{
    // Element is already attached — apply immediately
    this.value = settings.GetValueForThisToggle(); // read initial state from settings
    this.RegisterValueChangedCallback(evt =>
    {
        settings.SetValueForThisToggle(evt.newValue);
        onSave();
    });
}
```

Remove all `DataManager.Instance.*` calls and any `OnAttach()` logic that reads settings.

`MainMenuAdminView` gets `AdminOperationSettings` from `IAdminSettingsRepository` (passed in from the screen manager).

Add `IAdminSettingsRepository` to `MainMenuScreenManager`'s inject chain and forward to `adminView`.

#### 3b.7a Export UXML binding boundary

Keep the export UXML files as passive fragments under the Admin tab:

- `ExportView.uxml` owns static labels and the `ExportStatisticsButton`
- `DatabaseUploadView.uxml` owns static labels plus:
  - `ProviderDropdown`
  - `ProviderFieldsContainer`
  - `StatusLabel`
  - `UploadButton`
- `MainMenuAdminView.uxml` only composes those fragments via templates

Required plan checks for this phase:

- do **not** move `ExportStatisticsButton` / `UploadButton` click logic into UXML; those stay presenter-wired in C#
- preserve the queried element names exactly, because `ExportPresenter.Setup(...)` currently depends on them:
  - `ExportStatisticsButton`
  - `UploadButton`
  - `ProviderDropdown`
  - `ProviderFieldsContainer`
  - `StatusLabel`
- if you start binding any persistent export/upload status into UXML, bind to `ExportState` properties only
- keep dialogs built programmatically; dialog content is ephemeral and does not need a separate bound UXML document in this phase

#### 3b.8 Delete ExportFactory

**File**: `Assets/VR_Koni/Scripts/UserData/Export/ExportFactory.cs`

Delete file and `.meta` once all callers are gone (verify with global search for `ExportFactory`).

#### 3b.9 Verification

- Admin tab opens without errors ✓
- Export button → folder picker → export completes ✓
- Nextcloud URL saved and restored across sessions ✓
- Failure criteria toggles save correctly ✓
- `ExportView.uxml`, `DatabaseUploadView.uxml`, and `MainMenuAdminView.uxml` still resolve all queried element names correctly ✓
- Export localization remains UXML-driven for static text; no new code-side localization regressions ✓
- If the implementation already renamed `ExportViewModel` to `ExportState` in this phase: search `ExportViewModel` project-wide → 0 hits ✓

**Runnable checkpoint after 3b:** Login -> MainMenu -> Admin -> export/upload flow -> logout must still work before starting 3c.

---

### 3c — Statistics Presenter [~3h]

#### Goal
`MainMenuStatisticsView`, `MainMenuStatisticsOverviewSubView`, `MainMenuStatisticsTrendSubView`, and `MainMenuStatisticsTrendOutcomeSubView` all call `DataManager.Instance?.CurrentUser` to get the surgeries list. Replace with a single presenter that pushes data in.

Also: `StatisticsService` is a static class calling `DataManager.Instance` — migrate it.

#### 3c.1 Delete StatisticsService

**File to delete**: `Assets/VR_Koni/Scripts/Services/StatisticsService.cs`

This static class has three methods that all delegate to `DataManager.Instance.CurrentUser.Surgeries`:
- `CountOperationsForCurrentUser()`
- `HasAnyOperationForCurrentUser()`
- `HasTrendDataForCurrentUser(int)`

All callers are in `MainMenuStatisticsView.cs`. After Phase 3c, `MainMenuStatisticsView` receives surgeries via `LoadData()` and no longer needs this service. Delete the file once `MainMenuStatisticsView` is updated.

Also remove `using VR_Koni.Services;` from any file that imported it.

#### 3c.2 Extract IStatisticsView interface

**New file**: `Assets/VR_Koni/Core/UI/IStatisticsView.cs`

Interfaces in `Core/UI/` — not in the feature folder — so cross-assembly test projects
can reference them without creating feature→feature dependencies.

```csharp
using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.UI
{
    public interface IStatisticsView
    {
        void LoadData(List<Surgery> surgeries);
    }
}
```

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/Scripts/MainMenuStatisticsView.cs`

Add to the class declaration:
```csharp
public class MainMenuStatisticsView : UIManager, IStatisticsView   // ADD IStatisticsView
```

---

#### 3c.3 Create StatisticsPresenter

**New file**: `Assets/VR_Koni/UI/MainMenu/Statistics/StatisticsPresenter.cs`

```csharp
using System.Collections.Generic;
using System.Linq;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;

namespace VR_Koni.UI.MainMenu.Statistics
{
    public class StatisticsPresenter : PresenterBase<IStatisticsView>
    {
        private readonly ISessionService sessionService;
        private readonly ISurgeryRepository surgeryRepository;

        public StatisticsPresenter(ISessionService sessionService, ISurgeryRepository surgeryRepository)
        {
            this.sessionService    = sessionService;
            this.surgeryRepository = surgeryRepository;
        }

        protected override void OnBind()
        {
            RefreshData();
        }

        protected override void OnUnbind()
        {
            // IStatisticsView has no interaction events — nothing to unsubscribe
        }

        /// <summary>
        /// Reloads surgeries from the DB and pushes them into the view.
        /// Called from OnBind() and also directly by MainMenuScreenManager when
        /// the Statistics tab is re-selected after a surgery completes.
        /// </summary>
        public void RefreshData()
        {
            string username = sessionService.CurrentUser?.Username;
            // Read from DB, not from in-memory User.Surgeries — SqliteSurgeryRepository.Insert()
            // only writes to the DB and does not update the in-memory list.
            List<Surgery> surgeries = username != null
                ? surgeryRepository.GetByUsername(username).ToList()
                : new List<Surgery>();
            View.LoadData(surgeries);
        }
    }
}
```

> **Staleness note**: `Bind()` runs once when the main menu opens. If the user completes a surgery and returns to the Statistics tab in the same session, the tab must show the new surgery. Fix: in `MainMenuScreenManager.SwitchToView()`, add the refresh call at the end of the method body, immediately after the target view's `ResetViewSelections()` is called:
> ```csharp
> // In MainMenuScreenManager.SwitchToView(ClickEvent evt, IUIView view) — add after view.ResetViewSelections():
> if (view == statisticsView) statisticsPresenter?.RefreshData();   // ADD
> ```

Register in `ConsultationRoomScope`:
```csharp
builder.Register<StatisticsPresenter>(Lifetime.Scoped);
```

#### 3c.3 Update MainMenuStatisticsView

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/Scripts/MainMenuStatisticsView.cs`

**Remove**:
- `using VR_Koni.UserData;`
- `using VR_Koni.Services;`
- The entire `ApplyStatisticsAvailability()` method (lines 77–97)
- Lines 68–73 in `SetupVisualElements()` (the `ApplyStatisticsAvailability()` call and the DataManager block):
  ```csharp
  // DELETE these lines:
  ApplyStatisticsAvailability();
  if (DataManager.Instance?.CurrentUser != null && StatisticsService.HasAnyOperationForCurrentUser())
  {
      ShowSubView(overviewSubView);
  }
  ```
- The special-case line inside `ShowSubView()`:
  ```csharp
  // DELETE this line:
  trendSubView.LoadTrendCharts(trendSubView.AllSurgeries);
  ```
  (After refactoring, `TrendSubView.ResetViewSelections()` reloads charts from its stored field)

**Add** a `LoadData()` method the presenter calls (call this after `SetupVisualElements()` — the presenter triggers it in `Bind()`):
```csharp
public void LoadData(List<Surgery> surgeries)
{
    bool hasSurgeries = surgeries != null && surgeries.Count > 0;

    statisticsTabView?.SetIsVisible(hasSurgeries);
    statisticsContentRoot?.SetIsVisible(hasSurgeries);
    statisticsEmptyState?.SetIsVisible(!hasSurgeries);

    if (!hasSurgeries)
    {
        surgeryDetailsSubView.RootElement?.SetIsVisible(false);
        return;
    }

    overviewSubView.LoadSurgeries(surgeries);
    trendSubView.LoadSurgeries(surgeries);
    ShowSubView(overviewSubView);
}
```

#### 3c.3a Statistics UXML boundary

**UXML files to check in this phase:**
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/UXML/MainMenuStatisticsView.uxml`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Overview/UXML/MainMenuStatisticsOverviewSubView.uxml`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Trend/UXML/MainMenuStatisticsTrendSubView.uxml`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Trend/SubViews/TrendOutcome/UXML/MainMenuStatisticsTrendOutcomeSubView.uxml`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Details/UXML/MainMenuStatisticsSurgeryDetailsSubView.uxml`

Phase 3c does **not** require a structural rewrite of the statistics UXML hierarchy. Keep:
- the existing template composition
- the existing empty-state container names
- the existing tab labels and detail container names queried from code

The change in 3c is data flow: statistics data now comes from `StatisticsPresenter`, not from `DataManager` or `StatisticsService`.

Static labels and tab captions should stay localized in UXML. If you migrate them to the dedicated `"Statistics"` string table in this phase, do so in UXML bindings only. Do not move those strings into presenter code.

#### 3c.4 Update MainMenuStatisticsOverviewSubView

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Overview/Scripts/MainMenuStatisticsOverviewSubView.cs`

**Remove**:
- `using VR_Koni.UserData;`
- Lines 79–84 in `SetupVisualElements()`:
  ```csharp
  // DELETE:
  User user = DataManager.Instance?.CurrentUser;
  if (user != null && user.Surgeries != null && user.Surgeries.Count > 0)
  {
      allSurgeries = user.Surgeries;
      ApplyFilterAndSort();
  }
  ```
- The entire `RefreshSurgeries()` method (lines 114–122) — replaced by `LoadSurgeries()`

**Add** (public method, called by parent view):
```csharp
public void LoadSurgeries(List<Surgery> surgeries)
{
    allSurgeries = surgeries ?? new List<Surgery>();
    ApplyFilterAndSort();
}
```

#### 3c.5 Update MainMenuStatisticsTrendSubView

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Trend/Scripts/MainMenuStatisticsTrendSubView.cs`

**Remove**:
- `using VR_Koni.UserData;`
- `public List<Surgery> AllSurgeries => allSurgeries;` (line 26) — no longer needed externally
- Lines 71–76 in `SetupVisualElements()`:
  ```csharp
  // DELETE:
  User user = DataManager.Instance?.CurrentUser;
  if (user != null && user.Surgeries != null && user.Surgeries.Count > 0)
  {
      allSurgeries = user.Surgeries;
      LoadTrendCharts(allSurgeries);
  }
  ```

**Add** public method called by parent view:
```csharp
public void LoadSurgeries(List<Surgery> surgeries)
{
    allSurgeries = surgeries ?? new List<Surgery>();
    outcomeSubView.LoadSurgeries(allSurgeries);
    LoadTrendCharts(allSurgeries);
}
```

**Update** `ResetViewSelections()` to reload charts when tab is revisited:
```csharp
public void ResetViewSelections()
{
    foreach (IUIView view in allSubViews)
        view.ResetViewSelections();

    // Re-apply charts from stored data when switching back to this tab
    if (allSurgeries != null && allSurgeries.Count > 0)
        LoadTrendCharts(allSurgeries);
}
```

Note: `LoadTrendCharts(List<Surgery>)` (line 235) already exists and is correct — it takes the top 5 surgeries and passes to depth/velocity/deviation sub-views. No changes needed there.

#### 3c.6 Update MainMenuStatisticsTrendOutcomeSubView

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Trend/SubViews/TrendOutcome/Scripts/MainMenuStatisticsTrendOutcomeSubView.cs`

**Remove**:
- `using VR_Koni.UserData;`
- The private `AddDataToPieCharts()` method body (lines 64–108)

**Add** a stored surgeries field and a public `LoadSurgeries()` entry point:
```csharp
private List<Surgery> loadedSurgeries = new();
```

**Replace** the parameterless `AddDataToPieCharts()` with a parameterized version:
```csharp
public void LoadSurgeries(List<Surgery> surgeries)
{
    loadedSurgeries = surgeries ?? new List<Surgery>();
    winLossPieChart.ClearData();
    lletzScorePieChart.ClearData();
    AddDataToPieCharts(loadedSurgeries);
}

private void AddDataToPieCharts(List<Surgery> surgeries)
{
    if (surgeries == null || surgeries.Count == 0) return;

    int lletzScoreGreen  = surgeries.Count(s => s.LLETZ >= 0 && s.LLETZ < 4);
    int lletzScoreYellow = surgeries.Count(s => s.LLETZ >= 4 && s.LLETZ <= 8);
    int lletzScoreRed    = surgeries.Count(s => s.LLETZ > 8);

    AddDataToPieChart(lletzScorePieChart,
        BuildLegendLabel(LegendLocalizationKeys.LletzGreen, lletzScoreGreen),
        lletzScoreGreen, ChartColors.Lime);
    AddDataToPieChart(lletzScorePieChart,
        BuildLegendLabel(LegendLocalizationKeys.LletzYellow, lletzScoreYellow),
        lletzScoreYellow, ChartColors.Yellow);
    AddDataToPieChart(lletzScorePieChart,
        BuildLegendLabel(LegendLocalizationKeys.LletzRed, lletzScoreRed),
        lletzScoreRed, ChartColors.Red);

    int surgeryLoss = surgeries.Count(s => s.GetFailureReasons().Length > 0);
    int surgeryWin  = surgeries.Count(s => s.GetFailureReasons().Length == 0);

    AddDataToPieChart(winLossPieChart,
        BuildLegendLabel(LegendLocalizationKeys.Success, surgeryWin),
        surgeryWin, ChartColors.Lime);
    AddDataToPieChart(winLossPieChart,
        BuildLegendLabel(LegendLocalizationKeys.Failure, surgeryLoss),
        surgeryLoss, ChartColors.Red);
}
```

**Update** `SetupVisualElements()` — remove the `AddDataToPieCharts()` call (data arrives via `LoadSurgeries()` later):
```csharp
// REMOVE this line from SetupVisualElements:
AddDataToPieCharts();
```

**Update** `OnLocaleChanged()` to use stored data:
```csharp
private void OnLocaleChanged(Locale locale)
{
    winLossPieChart.ClearData();
    lletzScorePieChart.ClearData();
    AddDataToPieCharts(loadedSurgeries);
}
```

#### 3c.7 Wire StatisticsPresenter into MainMenuScreenManager

**File**: `Assets/VR_Koni/UI/Views/MainMenu/Scripts/MainMenuScreenManager.cs`

**Add a second `[Inject]` method** for `StatisticsPresenter`. VContainer calls ALL `[Inject]` methods on a MonoBehaviour. Splitting by phase avoids growing one method to 7+ parameters and makes git diffs per phase clean:
```csharp
private StatisticsPresenter statisticsPresenter;  // ADD

[Inject]
public void InjectStatistics(StatisticsPresenter statisticsPresenter)  // ADD — new method, don't touch Construct()
{
    this.statisticsPresenter = statisticsPresenter;
}
```

> **Note on `[Inject]` method naming**: VContainer supports multiple `[Inject]` methods on the same MonoBehaviour and calls all of them. Each phase adds its own `Inject*` method. The initial Phase 2 method stays as `Construct(MainMenuPresenter)`. Do NOT merge all params into one giant method.

Add `using VR_Koni.UI.MainMenu.Statistics;` at the top.

**In `SubscribeToEvents()`** — add after `presenter?.Bind(this)`:
```csharp
statisticsPresenter?.Bind(statisticsView);
```

**In `UnsubscribeFromEvents()`** — add after `presenter?.Unbind()`:
```csharp
statisticsPresenter?.Unbind();
```

Note: `statisticsView` is the existing `MainMenuStatisticsView statisticsView` field already in `MainMenuScreenManager`. Verify it is assigned in `SetupVisualElements()` — it should be since it is one of the sub-views created as `readonly` fields at the top of the class.

#### 3c.8 Verification

- Statistics tab shows empty state for new user ✓
- Statistics tab shows surgery list for user with data ✓
- Filter dropdown (all / failed / succeeded) works ✓
- Trend charts render ✓
- Sort button works ✓

**Runnable checkpoint after 3c:** Login -> MainMenu -> Statistics -> switch away -> Statistics again -> logout must still work before starting 3d.

---

### 3d — Patient Selection Presenter [~1h]

#### Goal
`PatientSelectionSubView` calls `DataManager.Instance.Patients`, `DataManager.Instance.SelectedPatient`, and `DataManager.Instance.SetSelectedPatient()`. `IPatientSelectionService` already wraps all of these.

#### 3d.1 Strip PatientSelectionSubView

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Admin/SubViews/PatientSelection/Scripts/PatientSelectionSubView.cs`

Add to class declaration: `: IPatientSelectionView`

Remove `using VR_Koni.UserData;`.
Replace `PatientSO` with `IPatientData` — `IPatientData` exposes all required properties (`Name`, `Age`, `ChildWish`, `CancerDiagnosis`, `MedicalHistory`, `CurrentMedication`, `CervixUIScreenshot`, `IdealCuttingDepth`).

Add event:
```csharp
public event Action<int> OnPatientSelected; // patientId
```

In `LoadPatients()`, replace `DataManager.Instance.Patients` with an `IReadOnlyList<IPatientData>` parameter passed via a new method:
```csharp
public void LoadPatients(IReadOnlyList<IPatientData> patients, IPatientData currentSelection)
{
    // replaces LoadPatients() private method, same card-building logic
    // fires OnPatientSelected instead of calling DataManager.Instance.SetSelectedPatient
}
```

In `SelectPatient()`, replace `DataManager.Instance.SetSelectedPatient(patient.ID, true)` with `OnPatientSelected?.Invoke(patient.ID)`.

**`PatientCard.Bind()` confirmed** (read PatientCard.cs): currently takes `PatientSO`. However `IPatientRepository.GetAll()` returns `IReadOnlyList<IPatientData>`, so `PatientCard.Bind()` must be changed to accept `IPatientData`. This is safe because:
- `PatientCard` only accesses `patient.Name` and `patient.CancerDiagnosis` — both are on `IPatientData`
- `PatientCard.Patient` property has no external callers (confirmed by search)
- Change: `public PatientSO Patient` → `public IPatientData Patient`, `public void Bind(PatientSO patient)` → `public void Bind(IPatientData patient)`

Similarly `PatientSelectionSubView.LoadPatients()` currently uses `List<PatientSO>` — must switch to `IReadOnlyList<IPatientData>`. And `SelectPatient(PatientSO, PatientCard)` → `SelectPatient(IPatientData, PatientCard)`, `UpdateDetails(PatientSO)` → `UpdateDetails(IPatientData)`.

#### 3d.1b Create IPatientSelectionView

**New file**: `Assets/VR_Koni/Core/UI/IPatientSelectionView.cs`

```csharp
using System;
using System.Collections.Generic;
using VR_Koni.Core;

namespace VR_Koni.Core.UI
{
    public interface IPatientSelectionView
    {
        event Action<int> OnPatientSelected; // patientId
        void LoadPatients(IReadOnlyList<IPatientData> patients, IPatientData currentSelection);
    }
}
```

#### 3d.2 Create PatientSelectionPresenter

**New file**: `Assets/VR_Koni/UI/MainMenu/Admin/PatientSelectionPresenter.cs`

```csharp
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;

namespace VR_Koni.UI.MainMenu.Admin
{
    public class PatientSelectionPresenter : PresenterBase<IPatientSelectionView>
    {
        private readonly IPatientSelectionService patientService;

        public PatientSelectionPresenter(IPatientSelectionService patientService)
        {
            this.patientService = patientService;
        }

        protected override void OnBind()
        {
            View.OnPatientSelected += HandlePatientSelected;
            View.LoadPatients(patientService.AllPatients, patientService.SelectedPatient);
        }

        protected override void OnUnbind()
        {
            View.OnPatientSelected -= HandlePatientSelected;
        }

        private void HandlePatientSelected(int patientId)
        {
            patientService.SelectPatient(patientId);
        }
    }
}
```

Register in `ConsultationRoomScope`:
```csharp
builder.Register<PatientSelectionPresenter>(Lifetime.Scoped);
```

#### 3d.3 Initialize IPatientSelectionService at the ConsultationRoom composition boundary

`IPatientSelectionService.Initialize(username)` must be called once when a user session becomes active for ConsultationRoom so `SelectedPatient` is populated. **Do NOT put this in `LoginPresenter`** and do **not** put it in `MainMenuPresenter.OnBind()`:

- `LoginPresenter` would miss the register -> auto-login path
- `MainMenuPresenter.OnBind()` is a visibility-time binding hook in the Phase 2 lifecycle and may run multiple times for the same logged-in user
- re-running `Initialize()` on every MainMenu bind risks resetting the current patient selection during harmless Login/MainMenu/VR return cycles

Put the initialization in `ConsultationRoomEntryPoint.ShowMainMenu()` or the equivalent "session became active for ConsultationRoom" path, guarded so it only reinitializes when the logged-in username changes.

**File**: `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomEntryPoint.cs`

Add:

```csharp
private string initializedPatientSelectionForUser;
```

Inside the method that activates MainMenu after login / register / return:

```csharp
private void EnsurePatientSelectionInitialized()
{
    string username = session.CurrentUser?.Username;
    if (string.IsNullOrEmpty(username)) return;
    if (initializedPatientSelectionForUser == username) return;

    patientSelectionService.Initialize(username);
    initializedPatientSelectionForUser = username;
}
```

Call `EnsurePatientSelectionInitialized()` immediately before the MainMenu-side refresh that makes Admin content visible.

On logout, clear the guard:

```csharp
initializedPatientSelectionForUser = null;
```

No changes are needed in `MainMenuPresenter` for this step. `IPatientSelectionService` already resolves from the parent scope.

#### 3d.4 Wire PatientSelectionPresenter into MainMenuAdminView

Add a new `[Inject]` method to `MainMenuScreenManager` (do NOT change earlier Inject methods):
```csharp
private PatientSelectionPresenter patientSelectionPresenter;

[Inject]
public void InjectPatientSelection(PatientSelectionPresenter patientSelectionPresenter)
{
    this.patientSelectionPresenter = patientSelectionPresenter;
}
```

In `MainMenuScreenManager.SetupVisualElements()`, pass the presenter to the admin view (for storage only at this point — do NOT call `Bind()` here):
```csharp
adminView.SetupVisualElements(rootElement.Q("MainMenuAdminView"), exportPresenter, patientSelectionPresenter);
```

Update `MainMenuAdminView.SetupVisualElements()` signature to store it. If Phase 3b already extended this signature with `ISessionService`, `IPreferencesRepository`, or `IAdminSettingsRepository`, extend that same signature further here rather than introducing a parallel overload.
```csharp
private PatientSelectionPresenter patientPresenter;  // ADD field

public void SetupVisualElements(VisualElement rootElement, ExportPresenter ep,
                                 PatientSelectionPresenter patientPresenter)
{
    this.patientPresenter = patientPresenter;  // store — do NOT call Bind() yet
    // ... existing setup ...
}
```

Call `Bind()` and `Unbind()` in `MainMenuAdminView`'s own subscribe/unsubscribe lifecycle — button callbacks must be wired before presenter subscribes to events (same rule as all other presenters):
```csharp
public void SubscribeToEvents()
{
    // ... existing button subscriptions ...
    patientPresenter?.Bind(patientSubView);   // ADD (after all button callbacks are wired)
}

public void UnsubscribeFromEvents()
{
    patientPresenter?.Unbind();               // ADD
    // ... existing button unsubscriptions ...
}
```

Make sure `MainMenuScreenManager.SubscribeToEvents()` and `UnsubscribeFromEvents()` call through to `adminView.SubscribeToEvents()` and `adminView.UnsubscribeFromEvents()` — verify this already happens; if not, add those calls.

#### 3d.5 Verification

- Admin → patient list populates ✓
- Clicking a patient selects it and shows details ✓
- Entering VR uses the selected patient ✓
- Selected patient is preserved across harmless MainMenu hide/show cycles and is not reset by presenter rebinding alone ✓

#### 3d.5a Patient selection UXML boundary

**UXML file**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Admin/SubViews/PatientSelection/UXML/PatientSelectionSubView.uxml`

No structural UXML change is required for 3d. Keep the existing patient-list and details layout. The refactor is behavioral:
- the patient cards/details are now populated from `IPatientSelectionService` via `PatientSelectionPresenter`
- static section labels remain localized in UXML
- patient row creation and selection events still happen in C#, not through UXML command bindings

Only change UXML in this phase if a queried element name is missing or inconsistent with the presenter/view wiring. Otherwise leave the structure intact.

**Runnable checkpoint after 3d:** Login -> MainMenu -> Admin -> select patient -> Enter VR -> return to MainMenu must still work before starting 3e.

---

### 3e — Operation Room: GameManager + SuccessView + HeightAdjustment [~3h]

#### Goal
VR operation scenes contain **five** DataManager/singleton callers (confirmed by source search):
1. `GameManager` — writes surgeries, reads current user + selected patient ID
2. `SuccessView` — reads `GameManager.Instance` (static) + `DataManager.Instance.CurrentUser.Surgeries.Last()`
3. `HeightAdjustment` — reads/writes PatientHeight preference (covered in 3a.5)
4. **`FailureChecker`** — reads `DataManager.Instance.SelectedPatient.MaxDepthMm` in `FixedUpdate()` → `CheckSlingDepth()`
5. **`PatientScreenManager`** (in-VR patient info UI) — reads `DataManager.Instance.SelectedPatient` for all display properties

**`CervixCancerTexture` gap**: `PatientSO` has a second texture `CervixCancerTexture` (for the VR shader) that is NOT on `IPatientData`. It is loaded by `ApplicationManager.SetKoniTexture(patient.ID)` before VR scene load, and also used in the statistics detail view. **Add `Texture2D CervixCancerTexture { get; }` to `IPatientData` interface** (in `Assets/VR_Koni/Core/IPatientData.cs`) before starting Phase 3e — otherwise `FailureChecker` and the texture loading cannot use the interface cleanly.

#### 3e.1 Create OperationRoomScope

**New file**: `Assets/VR_Koni/Scripts/Scopes/OperationRoomScope.cs`

```csharp
public class OperationRoomScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.Register<ResultPresenter>(Lifetime.Scoped);
        builder.RegisterComponentInHierarchy<GameManager>();
        builder.RegisterComponentInHierarchy<HeightAdjustment>();
    }
}
```

Unity Editor steps:
1. Open scene `Assets/VR_Koni/Scenes/VR_OperationRoom.unity`
2. Create Empty GameObject → rename **"OperationRoomScope"**
3. Add Component → **"OperationRoomScope"**
4. Set **Parent** field to the `RootLifetimeScope` GameObject (it persists via DontDestroyOnLoad)
5. Verify all scene objects that will be registered via `RegisterComponentInHierarchy<T>()` are children of the same scope hierarchy
6. Save scene

#### 3e.2 Inject into GameManager

**File**: `Assets/VR_Koni/Scripts/GameManager.cs`

Add `[Inject]` and remove `DataManager.Instance` calls:
```csharp
private ISessionService sessionService;
private IPatientSelectionService patientService;
private ISurgeryRepository surgeryRepo;

[Inject]
public void Construct(ISessionService sessionService,
                      IPatientSelectionService patientService,
                      ISurgeryRepository surgeryRepo)
{
    this.sessionService = sessionService;
    this.patientService = patientService;
    this.surgeryRepo = surgeryRepo;
}
```

In `PostSurgery()`:
- Replace `DataManager.Instance.CurrentUser.Username` → `sessionService.CurrentUser.Username`
- Replace `DataManager.Instance.SelectedPatient?.ID` → `patientService.SelectedPatient?.ID ?? -1`
- Replace `DataManager.Instance.WriteSurgery(surgery)` → `surgeryRepo.Insert(surgery)` (check ISurgeryRepository for the write method name)
- Remove `DataManager.Instance.SetKoniTexture(...)` call from `GameManager` — texture loading happens in `ApplicationManager.SwitchToVROperation()` before scene load; after Phase 4 this moves to `NavigationService.NavigateToOperation()` which can call `patientSelectionService.SelectedPatient.CervixCancerTexture` directly (requires `CervixCancerTexture` on `IPatientData`, see goal section above)

In `RestartOperation()`:
- Replace `ApplicationManager.SwitchToVROperation()` → inject `INavigationService` and call `navigationService.NavigateToOperation()`
- Add `INavigationService` to `[Inject] Construct()`

> **XR lifecycle requirement carried forward from MR 438 / current runtime**: the current
> Windows + Valve Index flow depends on ConsultationRoom running **without** active XR and
> Login/MainMenu staying in screen-space 2D. Do not use headset presence to decide the
> ConsultationRoom panel mode on PC/Valve; the headset fallback image is separate from the
> PC main-menu UI. Entering the operation room then starts XR again for the VR scenes.
> Therefore the Phase 3e/4 replacement for `ApplicationManager.SwitchToVROperation()` and
> `SwitchToLoginRegister()` / `SwitchToMainMenu()` must preserve the XR loader transition:
> - `NavigateToOperation()` (or a dedicated XR runtime service it calls) must initialize the XR loader if needed, load fresh `VR_MainScene`, start XR subsystems, then load `VR_OperationRoom` so operation UI input binds in the live XR context.
> - `NavigateToLogin()` / `NavigateToMainMenu()` must stop XR subsystems and deinitialize the loader before re-entering `ConsultationRoom` on PC/Valve; keeping the loader initialized left the Valve/OpenXR runtime in a bad state during testing.
> - Before stopping XR on PC/Valve, submit a headset fallback frame ("continue on the PC screen") so the runtime freezes an intentional message instead of the result screen. The `WaitForEndOfFrame` used for this is an explicit render handoff, not a UI-readiness timing workaround.
>
> Do **not** replace the `ApplicationManager` calls with plain scene loads only. That would
> break the PC/Valve flow, leave stale operation-room state around, or let ConsultationRoom
> initialize with the wrong UI mode after returning from VR.

In `Start()`:
- Remove `_ = DataManager.Instance;` (no longer needed)

Note: keep `GameManager.Instance` static field through Phase 3e. `ResultScreenManager`, `SuccessView`, and `LooseView` must stop using it in 3e, but other VR-room callers are migrated in Phase 3h. Remove the static field in Phase 3h after those remaining callers are injected.

#### 3e.3 Add event to GameManager

**File**: `Assets/VR_Koni/Scripts/GameManager.cs`

`SqliteSurgeryRepository.Insert()` only writes to the DB — it does NOT update `sessionService.CurrentUser.Surgeries`. So `ResultPresenter` cannot safely read `currentUser.Surgeries.LastOrDefault()` after insert.

The clean fix: `GameManager.PostSurgery()` already holds the `Surgery` object in memory right after creating it. Add an event that passes it directly:

```csharp
// Add to GameManager:
public event Action<Surgery> OnOperationCompleted;
```

In `PostSurgery()`, after `surgeryRepo.Insert(surgery)`:
```csharp
OnOperationCompleted?.Invoke(surgery);
```

#### 3e.3b Create IResultView

**New file**: `Assets/VR_Koni/Core/UI/IResultView.cs`

```csharp
namespace VR_Koni.Core.UI
{
    public interface IResultView
    {
        void ShowSuccess(int lletz, float maxDepth, float contactTime);
        void ShowFailure(string description);
    }
}
```

`ResultScreenManager` implements `IResultView` and delegates to its internal `successView`
and `looseView` sub-views (see step 3e.5).

#### 3e.4 Create ResultPresenter

Handles both success and failure outcomes. `GameManager` is a constructor dependency
(it is a MonoBehaviour registered via `RegisterComponentInHierarchy` in `OperationRoomScope`).

**New file**: `Assets/VR_Koni/UI/Operation/ResultPresenter.cs`

```csharp
using VR_Koni.Core.UI;
using VR_Koni.Domain;

namespace VR_Koni.UI.Operation
{
    public class ResultPresenter : PresenterBase<IResultView>
    {
        private readonly GameManager gameManager;

        public ResultPresenter(GameManager gameManager)
        {
            this.gameManager = gameManager;
        }

        protected override void OnBind()
        {
            gameManager.OnOperationCompleted += HandleOperationCompleted;
            gameManager.OnGameStateChanged   += HandleGameStateChanged;
        }

        protected override void OnUnbind()
        {
            gameManager.OnOperationCompleted -= HandleOperationCompleted;
            gameManager.OnGameStateChanged   -= HandleGameStateChanged;
        }

        private void HandleOperationCompleted(Surgery surgery)
        {
            View.ShowSuccess(surgery.LLETZ, surgery.MaxDepthInMm, surgery.ContactTimeInSeconds);
        }

        private void HandleGameStateChanged(GameManager.GameState state)
        {
            if (state != GameManager.GameState.OperationFailed) return;
            string description = gameManager.loseCriteria.Count > 0
                ? FailureChecker.GetLoseCriteriaAsString(gameManager.loseCriteria[0])
                : string.Empty;
            View.ShowFailure(description);
        }
    }
}
```

#### 3e.5 Wire ResultPresenter + fix ResultScreenManager

The host MonoBehaviour is **`ResultScreenManager`** (`Assets/VR_Koni/UI/Views/ResultScreen/Scripts/ResultScreenManager.cs`). It holds both `successView` and `looseView` as plain C# fields and currently subscribes to `GameManager.Instance.OnGameStateChanged` three places, calls `GameManager.Instance.RestartOperation()`, and calls `ApplicationManager.SwitchToMainMenu(MainMenuScreenManager.MainMenuView.Statistics)`.

`ResultScreenManager` implements `IResultView` — it delegates `ShowSuccess` / `ShowFailure`
to the two sub-views, so `ResultPresenter` has no knowledge of `SuccessView` or `LooseView`.

**File**: `Assets/VR_Koni/UI/Views/ResultScreen/Scripts/ResultScreenManager.cs`

```csharp
using VContainer;                   // ADD
using VR_Koni.Core.Services;        // ADD
using VR_Koni.Core.UI;              // ADD (for IResultView)
using VR_Koni.UI.Operation;         // ADD (for ResultPresenter)

public class ResultScreenManager : UIManager, IResultView  // ADD IResultView

// ADD fields:
private ResultPresenter resultPresenter;
private GameManager gameManager;
private INavigationService navigationService;

[Inject]
public void Construct(ResultPresenter resultPresenter, GameManager gameManager,
                      INavigationService navigationService)
{
    this.resultPresenter   = resultPresenter;
    this.gameManager       = gameManager;
    this.navigationService = navigationService;
}

// IResultView implementation — delegates to sub-views:
public void ShowSuccess(int lletz, float maxDepth, float contactTime)
    => successView.ShowResults(lletz, maxDepth, contactTime);

public void ShowFailure(string description)
    => looseView.ShowMistake(description);
```

In `SubscribeToEvents()`:
```csharp
// REMOVE: GameManager.Instance.OnGameStateChanged += OnGameStateChanged;
gameManager.OnGameStateChanged += OnGameStateChanged;  // REPLACE
resultPresenter.Bind(this);                            // ADD (after all callbacks are wired)
```

In `UnsubscribeFromEvents()`:
```csharp
// REMOVE: GameManager.Instance.OnGameStateChanged -= OnGameStateChanged;
resultPresenter.Unbind();                              // ADD
gameManager.OnGameStateChanged -= OnGameStateChanged;  // REPLACE
```

In `RepeatOperationButtonClicked()`:
```csharp
// REMOVE: GameManager.Instance.RestartOperation();
gameManager.RestartOperation();                                 // REPLACE
```

In `BackToMainMenuButtonClicked()`:
```csharp
// REMOVE: ApplicationManager.SwitchToMainMenu(MainMenuScreenManager.MainMenuView.Statistics);
navigationService.NavigateToMainMenu(MainMenuTarget.Statistics);  // REPLACE
```

**File**: `Assets/VR_Koni/Scripts/Scopes/OperationRoomScope.cs`

```csharp
builder.RegisterComponentInHierarchy<ResultScreenManager>();  // ADD
```

---

#### 3e.6 Strip SuccessView

**File**: `Assets/VR_Koni/UI/Views/ResultScreen/SubViews/Success/Scripts/SuccessView.cs`

Remove `using VR_Koni.UserData;`.
Remove `GameManager.Instance.OnGameStateChanged` subscription (moved to `ResultPresenter.Bind()`).

Add (field names and types confirmed against actual `SuccessView.cs`):
```csharp
public void ShowResults(int lletz, float maxDepth, float contactTime)
{
    // Field names confirmed: LLETZScoreLabel (Label), maximumDepthLabel (Label), contactTimeLabel (Label)
    // Types confirmed: Surgery.LLETZ=int, Surgery.MaxDepthInMm=float, Surgery.ContactTimeInSeconds=float
    LLETZScoreLabel.text = lletz.ToString();
    maximumDepthLabel.text = maxDepth.ToString("F1") + " mm";
    contactTimeLabel.text = contactTime.ToString("F2") + " s";
}
```

Note: after this step, `SuccessView` and `LooseView` no longer require `GameManager.Instance`. Do not remove the static field yet; Phase 3h owns the remaining VR-room `GameManager.Instance` callers and removes the field once they are migrated.

#### 3e.7 Strip LooseView

**File**: `Assets/VR_Koni/UI/Views/ResultScreen/SubViews/Loose/Scripts/LooseView.cs`

Remove `using VR_Koni;` (removes `GameManager` reference). Remove the `GameManager.Instance.OnGameStateChanged` subscription and `SetMistakes()` handler.

Add a `ShowMistake()` method called by `ResultPresenter`:

```csharp
// REMOVE: SubscribeToEvents / UnsubscribeFromEvents body (GameManager.Instance refs)
// REMOVE: SetMistakes(GameState) method

public void SubscribeToEvents() { }     // REPLACE — nothing to subscribe now
public void UnsubscribeFromEvents() { } // REPLACE

public void ShowMistake(string description)   // ADD
{
    descriptionOfMistakeLabel.text = description;
}
```

---

#### 3e.8 Inject into FailureChecker

**File**: `Assets/VR_Koni/Scripts/OperationRoom/FailureChecker.cs`

`FailureChecker` has three singleton references to fix:
1. `gameManager = GameManager.Instance` in `Awake()` — must become injected (GameManager is already registered in OperationRoomScope via 3e.1)
2. `DataManager.Instance.SelectedPatient.MaxDepthMm` in `CheckSlingDepth()` — replace with `IPatientSelectionService`
3. `DataManager.Instance.AdminSettings` in `AddLoseCriteriaIfEnabled()` — replace with `IAdminSettingsRepository`

Add to `OperationRoomScope`:
```csharp
builder.RegisterComponentInHierarchy<FailureChecker>();
```

Replace the existing private `gameManager` field assignment and add `[Inject]`:
```csharp
private IPatientSelectionService patientService;
private AdminOperationSettings adminSettings;

[Inject]
public void Construct(
    GameManager gm,
    IPatientSelectionService patientService,
    IAdminSettingsRepository adminRepo)
{
    gameManager = gm;
    this.patientService = patientService;
    // Admin settings are global and don't change during a session — cache once.
    adminSettings = adminRepo.GetForUser(null);
}
```

Remove the `gameManager = GameManager.Instance;` line from `Awake()`. `Awake()` only needs `SetLayerMasks()` after this change.

In `CheckSlingDepth()`: replace `DataManager.Instance.SelectedPatient.MaxDepthMm` → `patientService.SelectedPatient?.MaxDepthMm ?? 20f`

In `AddLoseCriteriaIfEnabled()`: replace `DataManager.Instance.AdminSettings` → `adminSettings`

#### 3e.9 Create PatientScreenPresenter (in-VR patient info UI)

**File to strip**: `Assets/VR_Koni/UI/Views/Patient/Scripts/PatientScreenManager.cs`

Remove `DataManager.Instance.SelectedPatient` direct access. `PatientScreenManager` is a MonoBehaviour — inject `PatientScreenPresenter` directly and wire it in the subscribe lifecycle:

```csharp
// ADD fields and [Inject]:
private PatientScreenPresenter patientPresenter;

[Inject]
public void Construct(PatientScreenPresenter patientPresenter)
{
    this.patientPresenter = patientPresenter;
}
```

```csharp
// In SubscribeToEvents():
patientPresenter.Bind(this);   // ADD — presenter calls ShowPatient() immediately

// In UnsubscribeFromEvents():
patientPresenter.Unbind();     // ADD
```

**Changes to `PatientScreenManager`**:

Remove:
- `using VR_Koni.UserData;` and `using VR_Koni.ScriptableObjects;`
- `private PatientSO patientData;` field
- Line `patientData = DataManager.Instance.SelectedPatient;` from `SetupVisualElements()`
- Line `SetPatientData(patientData);` from `SetupVisualElements()`
- The entire `private void SetPatientData(PatientSO patient)` method

Add `using VR_Koni.Core;` (for `IPatientData`).

Rename and make public the data-setting method (called by the presenter after Bind):
```csharp
public void ShowPatient(IPatientData patient)   // was: private void SetPatientData(PatientSO patient)
{
    if (patient == null) return;

    patientName.text        = patient.Name;
    patientAge.text         = $"{ageLocalized.GetLocalizedString()}: {patient.Age}";
    patientChildWish.text   = $"{childWishLocalized.GetLocalizedString()}: " +
                              $"{(patient.ChildWish ? yesLocalized.GetLocalizedString() : noLocalized.GetLocalizedString())}";
    patientDiagnosis.text   = $"{diagnosisLocalized.GetLocalizedString()}: CIN {patient.CancerDiagnosis}";
    parameterTitle.text     = "Cut parameters";
    minDepth.text           = $"{minCutLocalized.GetLocalizedString()}: {patient.IdealCuttingDepth.x} mm";
    maxDepth.text           = $"{maxCutLocalized.GetLocalizedString()}: {patient.IdealCuttingDepth.y} mm";
    patientDescriptionTitle.text    = medicalHistoryLocalized.GetLocalizedString();
    patientDescriptionText.text     = patient.MedicalHistory;
    medicationDescriptionTitle.text = medicationLocalized.GetLocalizedString();
    medicationDescriptionText.text  = patient.CurrentMedication;
}
```

**New file**: `Assets/VR_Koni/Features/Operation/PatientScreenPresenter.cs`
```csharp
public class PatientScreenPresenter
{
    private readonly IPatientSelectionService patientService;
    private PatientScreenManager view;

    public PatientScreenPresenter(IPatientSelectionService patientService)
    {
        this.patientService = patientService;
    }

    public void Bind(PatientScreenManager patientScreenManager)
    {
        view = patientScreenManager;
        view.ShowPatient(patientService.SelectedPatient);
    }

    public void Unbind()
    {
        view = null;
    }
}
```

Register in `OperationRoomScope`:
```csharp
builder.Register<PatientScreenPresenter>(Lifetime.Scoped);
builder.RegisterComponentInHierarchy<PatientScreenManager>();
```

#### 3e.10 Inject into UserPreferenceLoader

**File**: `Assets/VR_Koni/Scripts/OperationRoom/UserPreferenceLoader.cs`

`UserPreferenceLoader.Start()` calls `DataManager.Instance.CurrentUser.Preferences.PatientHeight` to position the patient GameObject at the user's saved height.

Add to `OperationRoomScope`:
```csharp
builder.RegisterComponentInHierarchy<UserPreferenceLoader>();
```

Add `[Inject]`:
```csharp
private ISessionService sessionService;

[Inject]
public void Construct(ISessionService sessionService)
{
    this.sessionService = sessionService;
}
```

In `Start()`: replace `DataManager.Instance.CurrentUser.Preferences.PatientHeight` → `sessionService.CurrentUser?.Preferences?.PatientHeight ?? 0f`

#### 3e.11 Verification

- VR session completes successfully → result screen shows correct LLETZ, depth, contact time ✓
- VR session fails → loose screen shows localized failure reason ✓
- "Repeat operation" button reloads the operation scene ✓
- "Back to main menu" button navigates to MainMenu and opens Statistics tab ✓
- Height adjustment up/down buttons work ✓
- Height preference saves and restores on next login ✓
- `FailureChecker` correctly reads `MaxDepthMm` and `AdminSettings` from injected services ✓
- In-VR patient info screen shows correct patient name, diagnosis, depth range ✓
- Patient GameObject positioned at correct height on scene load ✓

#### 3e.11a Result / Patient / HeightAdjustment UXML boundary

**UXML files to check in this phase:**
- `Assets/VR_Koni/UI/Views/ResultScreen/UXML/ResultScreen.uxml`
- `Assets/VR_Koni/UI/Views/ResultScreen/SubViews/Success/UXML/SuccessView.uxml`
- `Assets/VR_Koni/UI/Views/ResultScreen/SubViews/Loose/UXML/LooseView.uxml`
- `Assets/VR_Koni/UI/Views/Patient/UXML/PatientInput.uxml`
- `Assets/VR_Koni/UI/Views/HeightAdjustment/UXML/HeightAdjustmentScreen.uxml`

Phase 3e is primarily a presenter/injection refactor. For UXML:
- keep the existing element names queried by `ResultScreenManager`, `SuccessView`, `LooseView`, `PatientScreenManager`, and `HeightAdjustment`
- keep static button/label localization in UXML where it already exists (`ResultScreen.uxml` already does this correctly for the two action buttons)
- do **not** move result-screen button wiring into UXML

Only make UXML edits in 3e if the current names/templates do not match the new presenter wiring. Otherwise the structure should stay unchanged.

**Runnable checkpoint after 3e:** full Login -> MainMenu -> select patient -> Enter VR -> finish operation -> ResultScreen -> back to MainMenu path must work before starting 3f.

---

## Phase 3f — OnBoarding: Remove DataManager and ApplicationManager [~3h]

### Goal

`OnBoardingManager` has five `DataManager.Instance` calls and one `ApplicationManager` call plus two static event subscriptions. It is a MonoBehaviour with many `[SerializeField]` callout GameObjects and must stay as a component — it cannot be converted to a plain C# class.

**Callers to fix:**
| Location | Singleton call | Replacement |
|----------|---------------|-------------|
| `Awake()` | `DataManager.Instance?.CurrentUser` | `ISessionService.CurrentUser` |
| `Start()` | `DataManager.Instance.CurrentUser.Preferences.IsLeftHanded` | `ISessionService.CurrentUser?.Preferences?.IsLeftHanded` |
| `UpdateOnbordingState()` | `DataManager.Instance.WriteCurrentUserPreferences()` | `IPreferencesRepository.SaveAsync()` |
| `SaveOnBoardingStatusOnLeaving()` | `DataManager.Instance.WriteCurrentUserPreferences()` | `IPreferencesRepository.SaveAsync()` |
| `SkipOnBoarding()` | `DataManager.Instance.WriteCurrentUserPreferences()` | `IPreferencesRepository.SaveAsync()` |
| `SkipOnBoarding()` | `GameManager.Instance.RestartOperation()` | injected `GameManager` |
| `Awake()` / `OnDestroy()` | `ApplicationManager.OnSwitchToLoginOrMainMenu` static event | remove (see note below) |
| `Awake()` / `OnDestroy()` | `GameManager.OnRestartOperation` static event | injected `GameManager` instance event |

> **`ApplicationManager.OnSwitchToLoginOrMainMenu` note**: this event fires before scene reload. `OnBoardingManager` subscribes to call `SaveOnBoardingStatusOnLeaving()`. After Phase 4, `ApplicationManager` is deleted. Replace by subscribing to `INavigationService.OnNavigating` if that event exists, OR simply call `SaveOnBoardingStatusOnLeaving()` directly from the `OnDestroy()` lifecycle — `OnBoardingManager` lives in the VR scene and is destroyed whenever the scene unloads (logout, restart), which is exactly when saving should happen. Remove the static event subscription and move the save call to `OnDestroy()`.

### 3f.1 Inject into OnBoardingManager

**File**: `Assets/VR_Koni/OnBoarding/Scripts/OnBoardingManager.cs`

Add to `OperationRoomScope`:
```csharp
builder.RegisterComponentInHierarchy<OnBoardingManager>();
```

Add `[Inject]`:
```csharp
private ISessionService sessionService;
private IPreferencesRepository prefsRepo;
private GameManager gameManager;

[Inject]
public void Construct(ISessionService sessionService, IPreferencesRepository prefsRepo, GameManager gameManager)
{
    this.sessionService = sessionService;
    this.prefsRepo = prefsRepo;
    this.gameManager = gameManager;
}
```

In `Awake()`:
- Replace `user = DataManager.Instance?.CurrentUser;` → remove this line; access user via `sessionService.CurrentUser` on demand
- Remove `ApplicationManager.OnSwitchToLoginOrMainMenu += SaveOnBoardingStatusOnLeaving;`
- Keep `GameManager.OnRestartOperation += SaveOnBoardingStatusOnLeaving;` but change to subscribe on the injected instance:
  ```csharp
  // Awake() cannot use injected fields (inject runs after Awake).
  // Move GameManager subscription to Start(), where injected fields are available.
  ```

In `Start()`:
- Replace `isLeftHanded = DataManager.Instance.CurrentUser.Preferences.IsLeftHanded;` → `isLeftHanded = sessionService.CurrentUser?.Preferences?.IsLeftHanded ?? false;`
- Replace `onboardingCompleted = user?.Preferences?.IsOnboardingCompleted;` (previously read in Awake) → `onboardingCompleted = sessionService.CurrentUser?.Preferences?.IsOnboardingCompleted;`
- Add subscription: `gameManager.OnRestartOperation += SaveOnBoardingStatusOnLeaving;`

In `OnDestroy()`:
- Remove `ApplicationManager.OnSwitchToLoginOrMainMenu -= SaveOnBoardingStatusOnLeaving;`
- Replace `GameManager.OnRestartOperation -= SaveOnBoardingStatusOnLeaving;` with injected instance: `gameManager.OnRestartOperation -= SaveOnBoardingStatusOnLeaving;`
- Add `SaveOnBoardingStatusOnLeaving();` — saves state on any scene unload (replaces the ApplicationManager event)

In `UpdateOnbordingState()`, `SaveOnBoardingStatusOnLeaving()`, and `SkipOnBoarding()`:
Replace `DataManager.Instance.WriteCurrentUserPreferences()` with:
```csharp
var user = sessionService.CurrentUser;
if (user != null)
{
    try { _ = prefsRepo.SaveAsync(user.Username, user.Preferences); }
    catch (Exception ex) { UnityEngine.Debug.LogError($"[OnBoardingManager] Failed to save prefs: {ex}"); }
}
```

In `SkipOnBoarding()`: replace `GameManager.Instance.RestartOperation()` → `gameManager.RestartOperation()`

Remove `using VR_Koni.UserData;`.

### 3f.2 Verification

- VR scene loads → onboarding starts at correct lesson (reads `IsOnboardingCompleted` from session) ✓
- Completing a lesson → preference saved to DB ✓
- Skipping onboarding → restarts operation correctly ✓
- Logging out from VR room → `OnDestroy()` saves progress ✓
- Restarting operation → `SaveOnBoardingStatusOnLeaving()` fires and saves ✓

**Runnable checkpoint after 3f:** onboarding start / skip / restart / logout flows must still work before starting 3g.

---

## Phase 3g — RadialMenu Actions: Remove ApplicationManager [~30min]

### Goal

Two `RadialMenuAction` MonoBehaviours call `ApplicationManager.SwitchToLoginRegister()` and `ApplicationManager.SwitchToMainMenu()`. Both must use `INavigationService` instead.

### 3g.1 Inject into SwitchToLoginRegister

**File**: `Assets/VR_Koni/Scripts/OperationRoom/RadialMenu/Actions/SwitchToLoginRegister.cs`

`RadialMenuAction` is a MonoBehaviour (confirmed: `public abstract class RadialMenuAction : MonoBehaviour`), so `[Inject]` works.

Add to `OperationRoomScope`:
```csharp
builder.RegisterComponentInHierarchy<SwitchToLoginRegister>();
```

Replace file content:
```csharp
using VContainer;
using VR_Koni.Core.Services;

namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class SwitchToLoginRegister : RadialMenuAction
    {
        private INavigationService navigationService;

        [Inject]
        public void Construct(INavigationService navigationService)
        {
            this.navigationService = navigationService;
        }

        public override void Execute()
        {
            navigationService.NavigateToLogin();
        }
    }
}
```

### 3g.2 Inject into SwitchToMainMenu

**File**: `Assets/VR_Koni/Scripts/OperationRoom/RadialMenu/Actions/SwitchToMainMenu.cs`

Add to `OperationRoomScope`:
```csharp
builder.RegisterComponentInHierarchy<SwitchToMainMenu>();
```

Replace file content:
```csharp
using VContainer;
using VR_Koni.Core.Services;

namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class SwitchToMainMenu : RadialMenuAction
    {
        private INavigationService navigationService;

        [Inject]
        public void Construct(INavigationService navigationService)
        {
            this.navigationService = navigationService;
        }

        public override void Execute()
        {
            navigationService.NavigateToMainMenu();
        }
    }
}
```

### 3g.3 Verification

- Radial menu in VR → "Back to Login" option → navigates to ConsultationRoom login screen ✓
- Radial menu in VR → "Main Menu" option → navigates to ConsultationRoom main menu ✓
- No `ApplicationManager` reference in either file ✓

**Runnable checkpoint after 3g:** VR radial-menu exits back to Login and MainMenu must both work before starting 3h.

---
## Phase 3h — Remaining VR Operation Room Singletons [~2h]

### Goal

A comprehensive source scan found these files still using singletons, not yet covered by Phases 3e–3g:

| File | Singleton | Replacement |
|------|-----------|-------------|
| `SDF/Raymarching/Scripts/SDFSling.cs` | `GameManager.Instance` | inject `GameManager` |
| `Scripts/OperationRoom/HapticFeedback.cs` | `GameManager.Instance` | inject `GameManager` |
| `Scripts/OperationRoom/SmokeExhaustSound.cs` | `GameManager.Instance` | inject `GameManager` |
| `Scripts/OperationRoom/TeleportPlayer.cs` | `GameManager.Instance` | inject `GameManager` |
| `SDF/Raymarching/Scripts/SDFTextureGenerator.cs` | `GameManager.Instance?.PostSurgery(...)` | inject `GameManager` |
| `Scripts/Magnifier/HeadTriggerDetection.cs` | `GameManager.Instance.OnGameStateChanged` | inject `GameManager` |
| `Scripts/CancerScreenshot/ScreenshotSurgery.cs` (class: `ObjectScreenshot`) | `GameManager.Instance` + `DataManager.Instance.CurrentUser.Surgeries.Last()` | inject `GameManager` + `ISessionService`; subscribe `OnOperationCompleted` |
| `Scripts/GameManager.cs` | `public static GameManager Instance` | remove after all Phase 3h `GameManager.Instance` callers are migrated |
| `Scripts/OperationRoom/HandednessHandler.cs` | `DataManager.Instance.CurrentUser.Preferences.IsLeftHanded` | inject `ISessionService` |
| `Scripts/OperationRoom/RadialMenu/RadialMenuTrigger.cs` | `DataManager.Instance.CurrentUser.Preferences.IsLeftHanded` | inject `ISessionService` |
| `Scripts/OperationRoom/SwapInputActions.cs` | `DataManager.Instance.CurrentUser.Preferences.MirrorMovementControls` | inject `ISessionService` |
| `SDF/Raymarching/Scripts/RayMarchHelper.cs` | `DataManager.Instance.CancerText` | inject `IPatientSelectionService`; add `SetTexture()` for stats context |
| `UI/Views/MainMenu/SubViews/Statistics/.../MainMenuStatisticsSurgeryDetailsDetailsSubView.cs` | `DataManager.Instance.SetKoniTexture()` | receive `IPatientRepository` from parent chain |

**Timing note**: VContainer's `LifetimeScope` runs at `[DefaultExecutionOrder(-100)]`. Scripts with the default execution order (0) run after VContainer, so injected fields are available in `Awake()`. For `[ExecuteInEditMode]` components (`SDFSling`, `RayMarchHelper`), VContainer does NOT run in edit mode — guard with `if (gameManager != null)` or `patientService?.…`.

---

### 3h.1 Inject into SDFSling

**File**: `Assets/VR_Koni/SDF/Raymarching/Scripts/SDFSling.cs`

Add to `OperationRoomScope`: `builder.RegisterComponentInHierarchy<SDFSling>();`

```csharp
// ADD field:
private GameManager gameManager;

// ADD [Inject] (VContainer calls this before Awake() for default-order scripts):
[Inject]
public void Construct(GameManager gameManager)
{
    this.gameManager = gameManager;
}

// In Awake() — REPLACE:
// GameManager.Instance.OnGameStateChanged += CheckGamestate;
// WITH (null guard for EditMode — VContainer doesn't run there):
if (gameManager != null)
    gameManager.OnGameStateChanged += CheckGamestate;

// In OnDestroy() — REPLACE:
// GameManager.Instance.OnGameStateChanged -= CheckGamestate;
// WITH:
if (gameManager != null)
    gameManager.OnGameStateChanged -= CheckGamestate;

// In StartRecording() — REPLACE:
// GameManager.Instance.SetActiveSling(this);
// WITH:
gameManager?.SetActiveSling(this);
```

Remove `using VR_Koni;` if it was only needed for `GameManager`.

---

### 3h.2 Inject into HapticFeedback

**File**: `Assets/VR_Koni/Scripts/OperationRoom/HapticFeedback.cs`

Add to `OperationRoomScope`: `builder.RegisterComponentInHierarchy<HapticFeedback>();`

```csharp
// ADD field:
private GameManager gameManager;

[Inject]
public void Construct(GameManager gameManager)
{
    this.gameManager = gameManager;
}

// In OnEnable() — REPLACE:
// GameManager.Instance.OnGameStateChanged += OnGameStateChanged;
gameManager.OnGameStateChanged += OnGameStateChanged;

// In OnDisable() — REPLACE the entire null-guard block:
// if (GameManager.Instance != null)
//     GameManager.Instance.OnGameStateChanged -= OnGameStateChanged;
// WITH:
gameManager.OnGameStateChanged -= OnGameStateChanged;
```

---

### 3h.3 Inject into SmokeExhaustSound

**File**: `Assets/VR_Koni/Scripts/OperationRoom/SmokeExhaustSound.cs`

Add to `OperationRoomScope`: `builder.RegisterComponentInHierarchy<SmokeExhaustSound>();`

```csharp
// ADD field:
private GameManager gameManager;

[Inject]
public void Construct(GameManager gameManager)
{
    this.gameManager = gameManager;
}

// In Start() — REPLACE the null-guard if/else block:
// if (GameManager.Instance != null) { ... } else { Debug.LogError(...) }
// WITH:
gameManager.OnGameStateChanged += HandleGameStateChanged;

// In OnDestroy() — REPLACE:
// if (GameManager.Instance != null)
//     GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
// WITH:
gameManager.OnGameStateChanged -= HandleGameStateChanged;
```

Remove `using VR_Koni;` if it was only needed for `GameManager`.

---

### 3h.4 Inject into TeleportPlayer

**File**: `Assets/VR_Koni/Scripts/OperationRoom/TeleportPlayer.cs`

Add to `OperationRoomScope`: `builder.RegisterComponentInHierarchy<TeleportPlayer>();`

```csharp
// ADD field:
private GameManager gameManager;

[Inject]
public void Construct(GameManager gameManager)
{
    this.gameManager = gameManager;
}

// In Start() — REPLACE:
// GameManager.Instance.OnGameStateChanged += GameStateChange;
gameManager.OnGameStateChanged += GameStateChange;

// In OnDestroy() and OnDisable() — REPLACE the null-guard blocks:
// if (GameManager.Instance) GameManager.Instance.OnGameStateChanged -= GameStateChange;
// WITH (VContainer guarantees the field is non-null in play mode):
gameManager.OnGameStateChanged -= GameStateChange;
```

Remove `using VR_Koni;` if it was only needed for `GameManager`.

---

### 3h.5 Fix ObjectScreenshot

**File**: `Assets/VR_Koni/Scripts/CancerScreenshot/ScreenshotSurgery.cs` (class: `ObjectScreenshot`)

The current code reads `DataManager.Instance.CurrentUser.Surgeries.Last().GetImagePath()`. After Phase 4.5 removes `User.Surgeries`, this breaks. The fix uses `GameManager.OnOperationCompleted(Surgery)` (added in Phase 3e.3) to receive the surgery object directly — no stale in-memory list.

Add to `OperationRoomScope`: `builder.RegisterComponentInHierarchy<ObjectScreenshot>();`

```csharp
// REPLACE entire class body:
using System.Collections;
using System.IO;
using UnityEngine;
using VContainer;
using VR_Koni.Core.Services;
using VR_Koni.Domain;

namespace VR_Koni.CancerScreenshot
{
    public class ObjectScreenshot : MonoBehaviour
    {
        [SerializeField] private GameObject cutoutCameraPivot;
        [SerializeField] private Camera cutoutCamera;
        [SerializeField] private Camera cervixCamera;
        [SerializeField] private GameObject screenshotBackground;

        private int resolutionWidth = 1920;
        private int resolutionHeight = 1080;

        private GameManager gameManager;
        private ISessionService sessionService;

        [Inject]
        public void Construct(GameManager gameManager, ISessionService sessionService)
        {
            this.gameManager = gameManager;
            this.sessionService = sessionService;
        }

        private void Awake()
        {
            gameManager.OnOperationCompleted += HandleOperationCompleted;  // was: OnGameStateChanged
        }

        private void OnDestroy()
        {
            if (gameManager != null)
                gameManager.OnOperationCompleted -= HandleOperationCompleted;
        }

        private void HandleOperationCompleted(Surgery surgery)
        {
            if (sessionService.CurrentUser != null)
                StartCoroutine(CaptureMultipleAngles(surgery));
        }

        private IEnumerator CaptureMultipleAngles(Surgery surgery)
        {
            string folder = surgery.GetImagePath();    // was: DataManager.Instance.CurrentUser.Surgeries.Last().GetImagePath()
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            // ... rest of the method unchanged
        }

        // CaptureFromCamera() unchanged
    }
}
```

> `GameManager.OnOperationCompleted` was added in Phase 3e.3 and passes the `Surgery` directly.
> The `CancerScreenshot(GameManager.GameState)` method is removed — its logic is now in `HandleOperationCompleted(Surgery)`.
> Remove `using VR_Koni.UserData;`.

---

### 3h.5b Inject into SDFTextureGenerator

**File**: `Assets/VR_Koni/SDF/Raymarching/Scripts/SDFTextureGenerator.cs`

Add to `OperationRoomScope`: `builder.RegisterComponentInHierarchy<SDFTextureGenerator>();`

```csharp
// ADD field:
private GameManager gameManager;

[Inject]
public void Construct(GameManager gameManager)
{
    this.gameManager = gameManager;
}
```

Replace the surgery write call:

```csharp
// REMOVE:
if (write) GameManager.Instance?.PostSurgery(_recordedFrames, completeVoxelVolume, koniTransform);

// ADD:
if (write) gameManager?.PostSurgery(_recordedFrames, completeVoxelVolume, koniTransform);
```

---

### 3h.5c Inject into HeadTriggerDetection

**File**: `Assets/VR_Koni/Scripts/Magnifier/HeadTriggerDetection.cs`

Add to `OperationRoomScope`: `builder.RegisterComponentInHierarchy<HeadTriggerDetection>();`

```csharp
// ADD field:
private GameManager gameManager;

[Inject]
public void Construct(GameManager gameManager)
{
    this.gameManager = gameManager;
}
```

Replace the event subscription:

```csharp
// Start() — REPLACE:
GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;

// WITH:
gameManager.OnGameStateChanged += HandleGameStateChanged;

// OnDestroy() — REPLACE:
GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;

// WITH:
if (gameManager != null)
    gameManager.OnGameStateChanged -= HandleGameStateChanged;
```

---

### 3h.6 Inject ISessionService for preferences (HandednessHandler, RadialMenuTrigger, SwapInputActions)

All three read user preferences in `Awake()`. VContainer runs at `[DefaultExecutionOrder(-100)]` so injection completes before these scripts' `Awake()`. Simply replace `DataManager.Instance.CurrentUser…` with `sessionService.CurrentUser?…`.

Add to `OperationRoomScope`:
```csharp
builder.RegisterComponentInHierarchy<HandednessHandler>();
builder.RegisterComponentInHierarchy<SwapInputActions>();
builder.RegisterComponentInHierarchy<RadialMenuTrigger>();
```

#### HandednessHandler

**File**: `Assets/VR_Koni/Scripts/OperationRoom/HandednessHandler.cs`

```csharp
// ADD using: using VContainer; using VR_Koni.Core.Services;
// REMOVE: using VR_Koni.UserData;

// ADD field + inject:
private ISessionService sessionService;

[Inject]
public void Construct(ISessionService sessionService)
{
    this.sessionService = sessionService;
}

// In Awake() — REPLACE:
// if (DataManager.Instance.CurrentUser == null) return;
// isLeftHanded = DataManager.Instance.CurrentUser.Preferences.IsLeftHanded;
// WITH:
if (sessionService.CurrentUser == null) return;
isLeftHanded = sessionService.CurrentUser.Preferences.IsLeftHanded;
```

#### SwapInputActions

**File**: `Assets/VR_Koni/Scripts/OperationRoom/SwapInputActions.cs`

```csharp
// ADD using: using VContainer; using VR_Koni.Core.Services;
// REMOVE: using VR_Koni.UserData;

private ISessionService sessionService;

[Inject]
public void Construct(ISessionService sessionService)
{
    this.sessionService = sessionService;
}

// In Awake() — REPLACE:
// if (DataManager.Instance?.CurrentUser == null) return;
// controlMirroring = DataManager.Instance.CurrentUser.Preferences.MirrorMovementControls;
// WITH:
if (sessionService.CurrentUser == null) return;
controlMirroring = sessionService.CurrentUser.Preferences.MirrorMovementControls;
```

#### RadialMenuTrigger

**File**: `Assets/VR_Koni/Scripts/OperationRoom/RadialMenu/RadialMenuTrigger.cs`

> Also fixes a pre-existing bug: the original code subscribes with `_ => menuButtonPressed()` lambda in `Awake()` and tries to unsubscribe with a different lambda in `OnDestroy()` — unsubscription never works (different delegate instances). Fix by using a named method reference.

```csharp
// ADD using: using VContainer; using VR_Koni.Core.Services;
// REMOVE: using VR_Koni.UserData;

private ISessionService sessionService;

[Inject]
public void Construct(ISessionService sessionService)
{
    this.sessionService = sessionService;
}

// REPLACE HandleHandedness():
private void HandleHandedness()
{
    isLeftHanded = sessionService.CurrentUser?.Preferences?.IsLeftHanded ?? false;
    triggerMenu = isLeftHanded ? triggerMenuLeft : triggerMenuRight;
}

// FIX lambda subscription bug — replace Awake():
private void Awake()
{
    HandleHandedness();
    triggerMenu.action.performed += OnMenuActionPerformed;   // named method, not lambda
}

// FIX OnDestroy() and OnDisable():
private void OnDestroy()
{
    if (triggerMenu != null) triggerMenu.action.performed -= OnMenuActionPerformed;
}

private void OnDisable()
{
    if (triggerMenu != null) triggerMenu.action.performed -= OnMenuActionPerformed;
}

// ADD named handler (replaces the lambda):
private void OnMenuActionPerformed(UnityEngine.InputSystem.InputAction.CallbackContext _)
    => menuButtonPressed();
```

---

### 3h.7 Fix RayMarchHelper — remove DataManager.CancerText

**File**: `Assets/VR_Koni/SDF/Raymarching/Scripts/RayMarchHelper.cs`

`RayMarchHelper` runs in two distinct contexts:
- **Operation Room**: polls the currently selected patient's cervix texture every frame
- **Statistics screen**: receives a specific surgery's patient texture via push from `MainMenuStatisticsSurgeryDetailsDetailsSubView`

> **Prerequisite**: `IPatientData` must have `Texture2D CervixCancerTexture { get; }` added (see Phase 3e goal). `PatientSO` already implements this property.

Add to `OperationRoomScope`: `builder.RegisterComponentInHierarchy<RayMarchHelper>();`

```csharp
// ADD using: using VContainer; using VR_Koni.Core.Services;
// REMOVE: using VR_Koni.UserData;

// ADD field:
private IPatientSelectionService patientService; // null in EditMode — VContainer doesn't run there

[Inject]
public void Construct(IPatientSelectionService patientService)
{
    this.patientService = patientService;
}

// REPLACE ApplyPatientTextureIfNeeded():
public void ApplyPatientTextureIfNeeded()
{
    // patientService is null in EditMode and in the statistics scene (ConsultationRoomScope
    // does not have an OperationRoomScope — SetTexture() is used there instead)
    Texture2D tex = patientService?.SelectedPatient?.CervixCancerTexture;
    if (tex == lastTex) return;
    rayMarchMaterial.SetTexture("_CancerTex", tex);
    lastTex = tex;
}

// ADD — called by statistics view to push a texture from a past surgery:
public void SetTexture(Texture2D texture)
{
    lastTex = null; // force re-apply
    if (rayMarchMaterial != null)
    {
        rayMarchMaterial.SetTexture("_CancerTex", texture);
        lastTex = texture;
    }
}
```

No changes to `Start()`, `Update()`, or render-flag methods — they call `ApplyPatientTextureIfNeeded()` unchanged.

---

### 3h.8 Fix MainMenuStatisticsSurgeryDetailsDetailsSubView

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Details/SubViews/DetailsDetails/Scripts/MainMenuStatisticsSurgeryDetailsDetailsSubView.cs`

`DataManager.Instance.SetKoniTexture(surgery.FindingID)` sets `DataManager.CancerText` which `RayMarchHelper` reads every frame. After Phase 3h.7, `RayMarchHelper.SetTexture(Texture2D)` is the new push-based path.

This is a plain C# class (not MonoBehaviour) so it cannot receive `[Inject]`. Pass `IPatientRepository` from the parent chain.

**Step 1**: Add `IPatientRepository` field to `MainMenuStatisticsSurgeryDetailsDetailsSubView`:

```csharp
// ADD using: using VR_Koni.Core.Repositories;
// REMOVE: using VR_Koni.UserData;

private IPatientRepository patientRepository;

// ADD — called by parent during setup:
public void SetPatientRepository(IPatientRepository repo)
{
    patientRepository = repo;
}
```

**Step 2**: In `DisplaySurgeryDetails()` — replace the `DataManager` call:

```csharp
// REMOVE:
// DataManager.Instance.SetKoniTexture(surgery.FindingID);

// ADD (after RayMarchHelper helper is resolved, keep helper.SetTexture()):
Texture2D tex = patientRepository?.GetAll()
    .FirstOrDefault(p => p.ID == surgery.FindingID)?.CervixCancerTexture;
helper?.SetTexture(tex);
```

Also add `using System.Linq;` if not already present.

**Step 3**: Wire the repository from the parent chain.

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Details/Scripts/MainMenuStatisticsSurgeryDetailsSubView.cs`

`detailsSubView` is a readonly field created with `new()`. Add a `SetupVisualElements` overload that passes the repository:

```csharp
// ADD using: using VR_Koni.Core.Repositories;

// ADD overload (replaces direct call in SetupVisualElements):
public void SetupVisualElements(VisualElement rootElement, IPatientRepository patientRepository)
{
    SetupVisualElements(rootElement);
    detailsSubView.SetPatientRepository(patientRepository);
}
```

**File**: `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/Scripts/MainMenuStatisticsView.cs`

`MainMenuStatisticsView` creates `MainMenuStatisticsSurgeryDetailsSubView`. Add a method to forward the repository:

```csharp
// ADD using: using VR_Koni.Core.Repositories;

public void SetPatientRepository(IPatientRepository patientRepository)
{
    surgeryDetailsSubView.SetupVisualElements(
        RootElement.Q("MainMenuStatisticsSurgeryDetailsSubView"), patientRepository);
}
```

> Note: `SetupVisualElements()` of the details chain was already called in the original `SetupVisualElements()` pass. The overload above re-calls it with the repo — safe because `SetupVisualElements()` is idempotent (just re-queries elements and stores the ref).

**File**: `Assets/VR_Koni/UI/Views/MainMenu/Scripts/MainMenuScreenManager.cs`

Add a new `[Inject]` method for `IPatientRepository`:

```csharp
// ADD using: using VR_Koni.Core.Repositories;

private IPatientRepository patientRepository;

[Inject]
public void InjectPatientRepository(IPatientRepository patientRepository)
{
    this.patientRepository = patientRepository;
}
```

In `SetupVisualElements()` — add after `statisticsView` setup is complete:

```csharp
statisticsView.SetPatientRepository(patientRepository);  // ADD
```

> `IPatientRepository` is already registered in `RootLifetimeScope` — no new registration needed.

---

### 3h.9 Updated OperationRoomScope

**File**: `Assets/VR_Koni/Scripts/Scopes/OperationRoomScope.cs`

```csharp
public class OperationRoomScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        // Presenters
        builder.Register<ResultPresenter>(Lifetime.Scoped);
        builder.Register<PatientScreenPresenter>(Lifetime.Scoped);

        // MonoBehaviours that need injection — all must exist in the scene hierarchy
        builder.RegisterComponentInHierarchy<GameManager>();
        builder.RegisterComponentInHierarchy<HeightAdjustment>();
        builder.RegisterComponentInHierarchy<ResultScreenManager>();
        builder.RegisterComponentInHierarchy<FailureChecker>();
        builder.RegisterComponentInHierarchy<UserPreferenceLoader>();
        builder.RegisterComponentInHierarchy<OnBoardingManager>();
        builder.RegisterComponentInHierarchy<PatientScreenManager>();
        builder.RegisterComponentInHierarchy<SwitchToLoginRegister>();
        builder.RegisterComponentInHierarchy<SwitchToMainMenu>();

        // Phase 3h additions:
        builder.RegisterComponentInHierarchy<SDFSling>();
        builder.RegisterComponentInHierarchy<SDFTextureGenerator>();
        builder.RegisterComponentInHierarchy<HapticFeedback>();
        builder.RegisterComponentInHierarchy<SmokeExhaustSound>();
        builder.RegisterComponentInHierarchy<TeleportPlayer>();
        builder.RegisterComponentInHierarchy<HeadTriggerDetection>();
        builder.RegisterComponentInHierarchy<ObjectScreenshot>();
        builder.RegisterComponentInHierarchy<HandednessHandler>();
        builder.RegisterComponentInHierarchy<SwapInputActions>();
        builder.RegisterComponentInHierarchy<RadialMenuTrigger>();
        builder.RegisterComponentInHierarchy<RayMarchHelper>();
    }
}
```

> **Note**: `RegisterComponentInHierarchy<T>()` expects exactly one instance of each type in the scene. If there are multiple `HandednessHandler` GameObjects in the operation room hierarchy, use `RegisterComponentInHierarchy<T>()` only if VContainer can resolve which one to use — or register them as a collection. Check the scene for duplicates before implementing. In practice most of these are single instances.

**Implementation note**: scene/prefab scan showed multiple instances for some injectable component types (`HandednessHandler`, `RayMarchHelper`, and prefab-backed operation-room components). Prefer a build callback that calls `resolver.Inject(component)` for every loaded scene instance of these MonoBehaviours, while keeping `RegisterComponentInHierarchy<T>()` only for unique components that are resolved as dependencies (`GameManager`, `OnBoardingManager`, screen managers, presenters).

---

### 3h.10 Remove GameManager static Instance

**File**: `Assets/VR_Koni/Scripts/GameManager.cs`

After the Phase 3h steps above have replaced the remaining `GameManager.Instance` callers with injected `GameManager`, remove the singleton accessor:

```csharp
// REMOVE:
public static GameManager Instance;

// REMOVE:
public GameManager()
{
    if (Instance == null)
    {
        Instance = this;
    }
}
```

Then search the project:

```text
GameManager.Instance
```

Expected result: **0 hits**.

---

### 3h.11 Verification

- VR operation scene loads: all singletons resolved, 0 errors in console ✓
- Handedness mirroring: left-handed user → scene objects are mirrored ✓
- Mirror movement controls: preference read correctly from session ✓
- Radial menu button opens/closes on correct controller ✓
- Smoke exhaust sound plays and stops on operation state change ✓
- Haptic feedback on electrode contact ✓
- Teleporter moves player on state transitions ✓
- Screenshot taken after successful surgery → images appear in statistics details ✓
- Statistics details: past surgery's cervix texture displayed in RayMarchHelper view ✓
- Operation room: `RayMarchHelper` uses selected patient's cervix texture ✓

**Runnable checkpoint after 3h:** the full app flow must still work end-to-end: Login -> MainMenu -> Admin/Statistics/Settings -> Enter VR -> onboarding / operation / result -> return to MainMenu / Login.

## Phase 4 — Remove Static Singletons [~4h]

Do this ONLY after all features have presenters (Phases 1–3 complete, all `DataManager.Instance` callers migrated).

> **Phase 3h** (appended at end of document for discovery reasons) must be complete before Phase 4. It covers the remaining VR operation room singletons: `SDFSling`, `SDFTextureGenerator`, `HapticFeedback`, `SmokeExhaustSound`, `TeleportPlayer`, `HeadTriggerDetection`, `ObjectScreenshot`, `HandednessHandler`, `RadialMenuTrigger`, `SwapInputActions`, `RayMarchHelper`, and the statistics details texture lookup.

### 4.1 Confirm zero remaining callers

Run these searches in the project (not in `.cs.meta`, not in markdown docs):
- `DataManager.Instance` → 0 hits (except DataManager.cs itself)
- `ApplicationManager.Switch` → 0 hits (except ApplicationManager.cs itself)
- `ApplicationManager.AskToQuit` → 0 hits (or migrate this call too, see 4.4)
- `MainMenuScreenManager.NextViewToSelect` → 0 callers outside its own declaration before deleting the compatibility field
- `GameManager.Instance` → 0 hits
- `OnBoardingManager.Instance` → 0 hits (except OnBoardingManager.cs itself)
- `StatisticsService.` (old static) → 0 hits
- `DataManager.Instance.CancerText` → 0 hits
- `DataManager.Instance.SetKoniTexture` → 0 hits
- `DataManager.Instance.CurrentUser.Surgeries` → 0 hits

### 4.2 Migrate ApplicationManager.AskToQuit

`AskToQuit(VisualElement)` builds a quit-dialog and calls `Application.Quit()`. It is still called from `LoginRegisterScreenManager` and `MainMenuScreenManager` (the `QuitButtonClicked()` methods).

Options:
- **Option A**: Keep `ApplicationManager.AskToQuit` as a static helper for the quit dialog only (it has zero dependencies on DataManager — it's safe). Mark it as "to keep forever" and leave it. Simplest.
- **Option B**: Create `IAppService` with `Quit()` method, implement it, inject into the screen managers. Clean but adds ceremony for a one-liner.

**Recommendation**: Option A — leave `AskToQuit` as a static utility. Only delete the navigation methods (`SwitchTo*`) and any now-unused login-state fields/events from `ApplicationManager`.

### 4.3 Wire DatabaseMigrator and clean up RootLifetimeScope

**File**: `Assets/VR_Koni/Scripts/RootLifetimeScope.cs`

`DatabaseMigrator` already exists at `Assets/VR_Koni/Infrastructure/Database/DatabaseMigrator.cs` and is complete (TARGET_DB_VERSION = 4, all migrations 1–4 implemented). It just needs to be registered and called.

The current scope initialises `DatabaseConnection` using `DataManager.DBPath` — after DataManager is deleted that static property is gone. Replace with `Application.persistentDataPath` directly.

**Step 1** — Register `DatabaseMigrator` and run it before any repository is used:

```csharp
// Replace: builder.Register<DatabaseConnection>(Lifetime.Singleton)
//              .WithParameter("dbPath", DataManager.DBPath);
// With:
string dbPath = System.IO.Path.Combine(Application.persistentDataPath, "koni.sqlite");

builder.Register<DatabaseConnection>(Lifetime.Singleton)
       .WithParameter("dbPath", dbPath);
builder.Register<DatabaseMigrator>(Lifetime.Singleton);

builder.RegisterBuildCallback(resolver =>
{
    // Run migrations before any repository query executes.
    resolver.Resolve<DatabaseMigrator>().MigrateIfNeeded();
});

// IDatabaseService was added in Phase 3b — confirm it is present here.
// IAdminSettingsRepository was already in the original file (line 35) — no change needed.
builder.Register<IDatabaseService, DatabaseService>(Lifetime.Singleton);
```

**Step 2** — Remove the DataManager facade wiring that immediately follows:

```csharp
// DELETE:
DataManager _ = DataManager.Instance;
```
```csharp
// DELETE entire block:
builder.RegisterBuildCallback(resolver =>
{
    DataManager.Instance.InjectRepositories(...);
});
```

Remove `using VR_Koni.UserData;`.

### 4.4 Final cleanup of ConsultationRoom composition

**Files**:
- `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomScope.cs`
- `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomEntryPoint.cs`

By Phase 4, MR 438's scene-resident ConsultationRoom composition is already the baseline. Login/MainMenu activation is handled by `ConsultationRoomEntryPoint`, and scene-level registrations live in `ConsultationRoomScope`. The cleanup work here is therefore to remove any temporary compatibility code that was kept only to make earlier phases runnable.

The remaining work in Phase 4.4 is:
- Remove any temporary legacy compatibility branches that were kept in `ConsultationRoomEntryPoint` only for Phases 1-3
- Remove the temporary `DataManager.Instance.AcceptLogin(...)` compatibility bridge from `ConsultationRoomEntryPoint` once all MainMenu and VR paths read session/repositories directly
- Confirm Login/MainMenu activation no longer relies on any `ApplicationManager` login-state events
- Confirm `ConsultationRoomScope` contains only the registrations still required after the presenter migrations
- Ensure no `UILoginMainMenuLoader`-based switching path remains in the scene or in active code
- Preserve the MR 438 XR mode-switching behavior when removing `ApplicationManager.SwitchTo*`:
  - `ConsultationRoom` must be entered with XR stopped on Windows + Valve Index so Login/MainMenu stay screen-space until VR is entered again
  - Quest must still start and stay world-space
  - the XR start/stop responsibility should live in `INavigationService` or in a dedicated `IXrRuntimeService` used by it, not be dropped during cleanup
- Remove the old MainMenu deep-link compatibility path once all callers use `INavigationService`:
  - delete `MainMenuScreenManager.NextViewToSelect`
  - delete the `Start()` fallback that consumes it
  - confirm `ResultScreenManager`, radial-menu actions, and any other return paths now target `INavigationService.NavigateToMainMenu(...)`

### 4.5 Remove User.Surgeries from domain model

**File**: `Assets/VR_Koni/Domain/User.cs`

`User.Surgeries` is a `List<Surgery>` that is populated once at login and never updated when `SqliteSurgeryRepository.Insert()` writes a new row. It is stale-by-design and violates the principle that repositories are the single source of truth. After Phases 1–3 no presenter reads from it — all surgery reads go through `ISurgeryRepository.GetByUsername()`.

Remove the property:
```csharp
// DELETE:
public List<Surgery> Surgeries { get; set; }
```

Search the project for any remaining `user.Surgeries` or `CurrentUser.Surgeries` references after deletion and fix them (there should be none after Phases 1–3 complete).

### 4.6 Delete files

Delete in order. Verify 0 callers before each deletion.

| File | Action | Prerequisite |
|------|--------|-------------|
| `Assets/VR_Koni/Scripts/UserData/Export/ExportFactory.cs` | Delete | Phase 3b complete ✓ |
| `Assets/VR_Koni/Scripts/Services/StatisticsService.cs` (old static) | Delete | Phase 3c complete ✓ |
| `Assets/VR_Koni/Scripts/UserData/DataManager.cs` | Delete | All phases complete |
| `Assets/VR_Koni/Scripts/ApplicationManager.cs` | Delete `SwitchTo*` methods and stale login-state compatibility; keep `AskToQuit` as a static utility or move it | All phases complete |
| `Assets/VR_Koni/Scripts/GameManager.cs` | Keep class; remove `static Instance` field | Phase 3h complete |
| `Assets/VR_Koni/OnBoarding/Scripts/OnBoardingManager.cs` | Keep class; remove `static Instance` field | Phase 3f complete |

> Do **not** delete `GameManager.cs` or `OnBoardingManager.cs` entirely — they own significant runtime logic. Just remove the singleton accessors.

### 4.7 Verification

- Search `DataManager.Instance` project-wide → 0 results ✓
- Search `ApplicationManager.Switch` → 0 results ✓
- Search `MainMenuScreenManager.NextViewToSelect` project-wide → 0 callers/results after cleanup ✓
- Windows + Valve Index: start in ConsultationRoom with Login/MainMenu in screen-space 2D, enter VR, return to MainMenu, and confirm ConsultationRoom returns to 2D again ✓
- Meta Quest: start in ConsultationRoom with Login/MainMenu in world-space, enter VR, return to MainMenu, and confirm it stays world-space ✓
- Full play-test: Login → MainMenu → all tabs ✓ → Enter VR → Complete surgery → Result screen → Back to menu ✓
- Full play-test: logout from MainMenu ✓, logout/back from VR ✓, and repeated Login/MainMenu/VR return cycles do not reintroduce stale UI state ✓
- Export still works ✓
- No null reference exceptions in console ✓

---

## Phase 5 — Lifecycle Stabilization and Student-Safe Architecture [planning]

### Goal

Make the scene, XR, onboarding, and UI lifecycle deterministic enough that future students can change features without accidentally creating timing-dependent bugs.

The main rule for this phase:

> Do not solve lifecycle bugs by adding delays. Make ownership and readiness explicit.

This phase is intentionally architectural. It should be planned and reviewed before implementation. The work can be split into smaller sub-phases later.

### Lessons learned from the operation/main-menu/onboarding race

The hardest bugs were not caused by one broken button or one broken view. They came from unclear ownership across lifecycle boundaries:

- scene loading and unloading
- XR loader start/stop
- `UIDocument.rootVisualElement` rebuilds
- `PanelSettings` switching between screen-space and world-space UI
- async localization continuations
- static compatibility paths such as `ApplicationManager` / `GameManager.Instance`
- onboarding changing the normal operation flow
- UI managers believing they were initialized while their visual tree was stale

Logging and `yield return null` can hide these bugs by changing timing. If a bug disappears when logs are added, treat it as a lifecycle ownership problem, not as a solved problem.

Additional concrete lesson from the first Phase 5 implementation pass:

- A return path that works only for `MainMenuTarget.Statistics` is not fixed. Statistics refreshes extra presenter state and can accidentally hide a broken restore contract. `Home`, `Statistics`, `Settings`, `Admin`, `About`, and every future main-menu target must go through the same target-restore mechanism.
- Main-menu target selection must be durable state owned by `MainMenuScreenManager`, not a one-shot value consumed by `ConsultationRoomEntryPoint`. A `UIDocument` / `PanelSettings` rebuild can happen after first selection. The selected target must therefore be replayed after every successful visual-tree bind.
- `NavigateToMainMenu()` should not have an implicit default target during this phase. Every caller should state its intended target explicitly so operation exits are reviewable.
- The result-screen button and radial-menu home action are both "leave operation room" flows. If one path works and the other fails, do not patch only the failing caller. Create one shared operation-exit path and make both callers use it.
- `PanelSettings` changes can detach/rebuild the visual tree after a manager has already bound event handlers. `UIManager` must listen for root detach/attach or otherwise prove that the bound root is still the current `UIDocument.rootVisualElement`.

### 5.1 Define one UI lifecycle contract

Every `UIManager` should follow the same documented lifecycle:

1. Dependencies are injected.
2. The owning scene/entry point activates the UI object.
3. The current `UIDocument.rootVisualElement` is bound.
4. Events are subscribed exactly once for that current visual tree.
5. View state is restored after every rebuild.
6. Events are unsubscribed when the visual tree is stale or the object is disabled.

The base `UIManager` should own visual-tree validity checks. Individual screens should not guess whether their `RootElement` is still current.

The base contract should explicitly handle:

- first initialization
- reactivation after scene return
- `PanelSettings` changes
- `UIDocument` visual-tree replacement
- stale roots detached from a panel
- replaying the current screen state after rebind

Future students should not need to understand Unity UI Toolkit internals to safely add a new screen.

Implementation rule added during Phase 5:

- `UIManager` should expose a single "current visual tree is ready" signal after it has queried the current root and subscribed events.
- `UIManager` should expose a "current visual tree will detach / is stale" signal before unsubscribing events.
- Screen managers should store their desired view/state independently from the visual tree. `OnReinitialized()` should replay that desired state, not infer state from stale `VisualElement` references.
- MainMenu specifically should store `desiredView` and restore it on every successful bind/rebind. It must not reset the target to `Home` immediately after one selection.

### 5.2 Replace timing fixes with readiness events

Avoid these patterns for lifecycle correctness:

- `yield return null` as a readiness guarantee
- two-frame waits
- `Invoke("DelayedStartup", 2.0f)`
- fixing races by adding `Debug.Log`
- async methods that apply critical UI visibility only after an awaited operation

Prefer explicit readiness signals:

- `OnPanelReady`
- `OnSceneReady`
- `OnOperationReady`
- `OnXrReady`
- `OnCurrentStateReplayed`

If a class subscribes after a state transition already happened, the current state must be replayed immediately. This is especially important for result screens, onboarding screens, and main-menu target selection.

For main-menu target selection, "current state" means the desired target tab, not the last `IMainMenuView` object reference. The object reference belongs to the old visual tree after a rebuild; the enum target remains valid.

#### 5.2 Current implementation checkpoint

Status: started, not complete.

Already changed in the first Phase 5.2 pass:

- `UIManager` now exposes `VisualTreeReady` and `VisualTreeWillDetach`.
- `UIManager` tracks the currently bound visual tree and reacts to attach/detach instead of assuming the first queried root stays valid.
- `ConsultationRoomEntryPoint` no longer uses frame-settle coroutines to refresh login and main-menu UI.
- `UIPanelSettingsSwitcher` no longer owns its own frame wait for presence style application; it waits for the UI manager readiness signal.
- `MainMenuScreenManager` stores a durable desired target view and replays it after every visual-tree rebind.
- `INavigationService.NavigateToMainMenu(...)` requires an explicit `MainMenuTarget`, so callers cannot accidentally rely on an implicit default.
- `OnBoardingManager` no longer uses `Invoke("DelayedStartup", 2.0f)` to start/resume onboarding. It initializes its outline dependencies first, applies screen visibility from the saved progress, and then starts from the saved progress immediately.
- `OnBoardingView` is now explicitly initialized by `OperationRoomEntryPoint` after VContainer injection, subscribes through the shared `UIManager` lifecycle, and replays the current onboarding manager state after bind/rebind. This follows the same rule as MainMenu: late subscribers must restore from durable state instead of relying on the original event timing.

Not done yet:

- Audit all remaining lifecycle-related uses of `yield return null`, `Invoke(...)`, `StartCoroutine(...)`, and debug-log-dependent timing.
- Decide case by case which coroutines are valid gameplay/scene-loading work and which are hidden readiness waits.
- Check whether result screen, operation exit, and debug surgery flows need the same explicit ready/replay pattern as main menu and onboarding.
- Ensure result-screen exit, radial-menu home/logout, onboarding completion/skip, and debug-operation exit converge into one operation-exit pipeline.
- Add or document smoke tests for the known fragile paths.

Suggested next sequence after the Unity test:

1. Test operation result button -> main menu `Statistics`.
2. Test radial menu home -> main menu `Home`, then click `Statistics`, `Settings`, and logout/end.
3. If either path fails, add lifecycle diagnostics around `UIManager` bind/detach/ready, navigation transition start/end, and main-menu desired-view replay.
4. If both paths pass, continue the readiness audit with:

   ```bash
   rg -n "yield return null|Invoke\\(|StartCoroutine\\(|Debug\\.Log" Assets/VR_Koni --glob '*.cs'
   ```

5. Only replace timing code that controls lifecycle correctness. Scene-loading coroutines, gameplay animation coroutines, and genuinely asynchronous data loading can stay if their completion is explicitly represented.
6. The next likely extraction is a shared operation-exit service/path before splitting onboarding further.

Do not mark 5.2 done until the readiness audit is complete and the smoke paths above are stable.

### 5.3 Make navigation a real state machine

Navigation should have one owner. It should know:

- current app mode
- target scene
- pending main-menu target
- whether XR is starting or stopping
- whether a transition is already running
- whether the operation is being started fresh, repeated, debug-started, or started through onboarding

The following paths should converge into the same navigation pipeline:

- login -> main menu
- main menu -> operation
- operation failed -> repeat operation
- operation failed -> main menu
- operation done -> onboarding continuation
- onboarding skipped -> operation restart
- debug surgery -> result screen
- result screen -> main menu
- logout -> login

There should not be a static fallback path and an injected path doing the same navigation. During the transition phases this was useful, but the final architecture should have one implementation.

Short-term implementation rule:

- `INavigationService.NavigateToMainMenu(...)` should require an explicit `MainMenuTarget`.
- The navigation service may hold a pending target between scene unload/load, but the target must be transferred into `MainMenuScreenManager` as durable desired UI state. It must not be consumed and forgotten before the UI tree is stable.
- A transition already in progress should reject duplicate navigation requests with a clear diagnostic. Later, this can become a queue or cancellation policy, but silent duplicate transitions are not acceptable.

Recommended next extraction:

- Add a single operation-exit method/service, for example `IOperationExitService` or `IOperationFlowService.LeaveOperationRoom(MainMenuTarget target)`.
- Result screen "Back to main menu", radial menu "Home", onboarding exits, and debug exits should call this shared path.
- That path should own any pre-navigation cleanup that is specific to leaving the operation room, such as disabling radial input/menu interaction, saving onboarding progress, and then calling `INavigationService`.

Current Phase 5.3 implementation checkpoint:

- Added `IOperationFlowService` as the first shared operation-room flow gateway.
- Result-screen repeat/back buttons now call `IOperationFlowService` instead of directly calling `GameManager`/`INavigationService`.
- Radial menu home/logout actions now call `IOperationFlowService` instead of direct navigation.
- Onboarding skip now calls `IOperationFlowService.RepeatOperation()`.
- `GameManager.RestartOperation()` no longer performs scene navigation. It resets gameplay state and emits restart state; `OperationFlowService` owns the repeat-operation navigation decision.
- `OperationFlowService` now runs explicit operation-exit cleanup before repeat, main-menu exit, and logout. The first cleanup set covers onboarding progress/callouts/outlines/screen visibility, radial-menu visibility/input subscription, and smoke-exhaust audio.
- Added `OperationFlowContext` so logs and future Play Mode tests can distinguish result-screen repeat, result-screen back-to-main-menu, radial-menu home, radial-menu logout, and onboarding skip.
- Debug surgery currently drives the operation to a normal result state and does not own a separate exit/repeat action. Its result-screen exits therefore already go through `IOperationFlowService`.
- Important VContainer lesson: do not constructor-inject scene cleanup targets into `OperationFlowService` if those targets also depend on `IOperationFlowService`. That creates circular resolution and breaks unrelated operation-room injection. Until cleanup targets are extracted behind independent interfaces, the flow service should keep constructor dependencies stable (`GameManager`, `INavigationService`) and discover scene cleanup targets at exit time.
- Added `NavigationContext` to `INavigationService`. Navigation logs now show whether an operation load came from normal Start VR, Start VR with onboarding, continue onboarding, repeat operation, result-screen back, radial-menu home, or radial-menu logout.
- MainMenu now passes an explicit operation-start context based on the persisted and launch onboarding progress. `OperationFlowService` maps its operation-exit context into the navigation context when it calls `INavigationService`.

Still missing before Phase 5.3 is complete:

- Decide whether future debug-start behavior should be represented as an operation-start context in `INavigationService` / the future navigation state machine.
- If more operation-exit resources are found, add them to the explicit `OperationFlowService` cleanup path instead of relying on `OnDestroy()` timing.
- After the next Unity test pass, decide whether Phase 5.3 is sufficient or whether `INavigationService` should grow a real `NavigationRequest` object instead of separate method parameters.

### 5.4 Separate operation flow from onboarding flow

Onboarding currently influences operation start, operation result, repeat operation, and completion persistence. This makes it easy to miss one path.

Introduce clear responsibilities:

- `OperationFlowService`
  - starts an operation
  - restarts an operation
  - receives operation result state
  - owns the transition from ongoing -> success/failure/result

- `OnboardingFlowService`
  - decides whether onboarding should be shown
  - resolves persisted progress into a resume state
  - owns onboarding completion/skipping
  - saves onboarding progress
  - never loads scenes directly

- `INavigationService`
  - only changes scenes/app modes
  - does not decide onboarding progress
  - does not know operation result details

The operation room should be able to ask: "what mode am I in?" without directly reading magic onboarding numbers.

Current Phase 5.4 implementation checkpoint:

Status: completed and runtime-tested.

- Added `IOnboardingFlowService` / `OnboardingFlowService`.
- Registered `OnboardingFlowService` in `RootLifetimeScope` as a singleton so ConsultationRoom and OperationRoom share the same onboarding launch-progress state.
- `MainMenuScreenManager` no longer reads onboarding progress rules directly from `OnboardingProgress`; it asks `IOnboardingFlowService` whether to show the checkbox, what the default choice is, and what launch progress should be used.
- `OnBoardingManager` no longer owns preference persistence directly. It still owns scene-facing callouts, outlines, screen visibility, and tutorial state events, but persisted progress reads/writes now go through `IOnboardingFlowService`.
- Direct `OnboardingProgress` calls are now contained in `OnboardingFlowService` and `OnboardingProgress` itself for the covered paths.
- Moved onboarding lesson state out of `OnBoardingManager.OnBoardingState` into the plain `OnboardingState` enum. `IOnboardingFlowService`, `OnboardingProgress`, `OnBoardingView`, and `OnboardingScreenMover` now depend on the model enum instead of a scene-facing MonoBehaviour type.
- Made `OnboardingProgress` internal so callers outside the onboarding flow must use `IOnboardingFlowService`.
- Added `OnboardingOperationStateController` as a scoped operation-room entry point. It subscribes to `GameManager.OnGameStateChanged` and maps operation result state to onboarding scene behavior. `OnBoardingManager` no longer injects or subscribes to `GameManager`.

Runtime-tested paths:

- new user onboarding,
- existing completed user without onboarding,
- existing completed user with onboarding checked,
- continue unfinished onboarding,
- successful operation during onboarding and continuation to cutout/LLETZ,
- failed operation hiding onboarding and showing result screen,
- skip/end onboarding restarting the operation.

Remaining follow-up after 5.4:

- `OnboardingOperationStateController` still maps directly from `GameManager.GameState`. A future operation-state model could replace this dependency, but the ownership boundary is now explicit.

### 5.5 Remove static compatibility paths completely

Static compatibility helped during incremental refactoring, but it makes ownership ambiguous.

After Phase 4 is complete, the codebase should have no production callers of:

- `ApplicationManager.SwitchTo...`
- `GameManager.Instance`
- `DataManager.Instance` for current-user or operation-flow decisions
- static "pending" state for navigation, except where explicitly justified and documented

If a static bridge still exists temporarily, it must delegate to the injected service and log a warning in development builds only.

Current Phase 5.5 implementation checkpoint:

Status: implemented, Unity runtime verification pending.

- No production callers remain for `ApplicationManager.SwitchTo...`.
- No production callers remain for `GameManager.Instance`.
- No production callers remain for `DataManager.Instance`.
- Removed static onboarding pending launch state. Pending launch progress now lives on the root-scoped `OnboardingFlowService` instance.
- Removed production static calls to `ApplicationManager.StartIEnumerator(...)` and `ApplicationManager.AskToQuit(...)`. `ApplicationNavigationService`, `LoginRegisterScreenManager`, and `MainMenuScreenManager` now receive the root `ApplicationManager` through VContainer and call instance methods.
- `RootLifetimeScope` registers `ApplicationManager` as a root component dependency by concrete instance, not with `RegisterComponentInHierarchy<ApplicationManager>()`. The root scope currently moves to `DontDestroyOnLoad`, and VContainer's hierarchy lookup can otherwise search the wrong scene hierarchy during startup.

Temporary exception:

- `ApplicationManager` still has a private static `instance` field for duplicate prevention and `DontDestroyOnLoad` ownership. This should disappear with the Phase 7.5 bootstrap scene, where the persistent application root is represented by scene structure instead of duplicate-root guards.

### 5.6 Make return-to-main-menu deterministic

Every path returning from VR to the main menu should execute the same sequence:

1. Stop XR subsystems if active.
2. Load `ConsultationRoom`.
3. Build the `ConsultationRoomScope`.
4. Activate the correct UI document.
5. Initialize UI managers.
6. Bind the current visual tree.
7. Apply the pending main-menu target.
8. Restore the selected view synchronously.
9. Refresh user-dependent data.

No onboarding, debug, repeat-operation, or result-screen path should bypass this sequence.

Critical UI visibility should be synchronous. Async localization may update labels later, but it must not be required before the selected view becomes visible.

Generic target-restore rule:

- Returning to `Home` must be as reliable as returning to `Statistics`.
- Returning to a tab with no presenter refresh must still show a visible content view and clickable navigation buttons.
- `ConsultationRoomEntryPoint` should activate documents and declare intended state. `MainMenuScreenManager` should apply/replay that state when its visual tree is ready.
- `MainMenuScreenManager` should not rely on `selectedView` object references alone after a rebuild; it should restore from `desiredView`.
- If a target is invalid or hidden for the current user (for example `Admin` for a non-admin), the fallback should be explicit and logged or documented.

Current Phase 5.6 implementation checkpoint:

Status: implemented, Unity runtime verification pending.

- `ConsultationRoomEntryPoint.ShowMainMenu()` now declares the pending main-menu target before activating/initializing the `MainMenuUIDocument`, so the first visual-tree bind can restore the intended view.
- `MainMenuScreenManager` restores from stable `desiredView` and falls back explicitly to `Home` when the target is unknown or hidden for the current user, such as `Admin` for a non-admin.
- Critical view visibility remains synchronous; localized headers may still update asynchronously after the content view is already visible.
- `GameManager` now owns operation-result persistence for all terminal operation paths. Successful operations refuse to persist without SDF frame data; immediate failures persist a minimal failed surgery row; if SDF data arrives afterward for that failed operation, the minimal row is replaced by the richer cutout-backed row.
- Added a development diagnostic `DebugRuntimeDisplayMode` component. When its checkbox is enabled in the Editor or a development build, PC/Valve uses Quest-like ConsultationRoom behavior: world-space panel settings, XR startup for headset-first login, and XR kept running when returning to Login/MainMenu. This is for pre-Quest lifecycle testing only.

Follow-up decision:

- Runtime test result: failed operations are now saved once, successful operations still work, and failed operations with SDF/depth data show depth data in statistics. However, failed operations with an existing cutout do not currently show the cutout/images in statistics; the cutout is only visible directly after the operation in VR.
- Decide later whether this is desired. It may be acceptable that failed statistics focus on failure/depth data and do not persist cutout screenshots, but this should be an explicit product/training decision.
- Likely technical cause: `ObjectScreenshot` still listens to `GameManager.OnOperationCompleted`, and the statistics detail view uses `surgery.GetImagePath()` to load persisted screenshot/cutout images. The new failed-with-cutout lifecycle can persist the surgery row and SDF frame data, but cutout screenshots/assets may not be captured or may be captured before/after the row replacement in a folder that no longer matches the final surgery id.
- If failed-with-cutout statistics should show cutouts, split the event semantics: keep a result-persistence event for all saved surgeries, add a dedicated `OnCutoutAssetsReady` / `OnSurgeryCutoutReady(Surgery surgery)` event for rows that have generated SDF/cutout data, and let `ObjectScreenshot` subscribe to that event. Trigger it only after the final persisted surgery id is known, including the replacement path from minimal failed row to richer cutout-backed failed row.

### 5.7 Add lifecycle Play Mode smoke tests

Presenter unit tests are useful, but these lifecycle bugs need Play Mode coverage or a small test harness.

Add smoke tests for:

- existing user -> start operation -> fail -> back to statistics
- existing user -> start operation -> fail -> repeat -> fail -> back to statistics
- existing user -> start operation -> radial menu home -> back to home
- existing user -> start operation -> radial menu home -> then click statistics/settings/logout
- existing user -> start with onboarding -> operation -> back to statistics
- new user -> onboarding -> operation -> back to statistics
- completed onboarding user -> operation -> back to statistics
- debug surgery -> result screen -> back to statistics
- headset present/not-present panel switch while main menu is active
- logout after returning from operation

Each test should verify at least:

- the expected scene is active
- the expected main-menu view is visible
- terminal operation attempts create exactly one statistics/database row, including failed attempts
- the navigation buttons are clickable
- the selected sidebar state matches the visible view
- no duplicate event subscriptions fire

Regression signal:

- If `Statistics` works but `Home` does not, the lifecycle restore is still not generic enough. Do not close Phase 5 on that result.

### 5.8 Student implementation checklist

Before adding or changing any scene flow, answer these questions in the merge request:

- Who owns initialization?
- Who owns state restoration?
- Can the `UIDocument` visual tree rebuild?
- What happens if localization completes late?
- What happens if the scene is loaded again?
- What happens if XR is still stopping or starting?
- What happens if onboarding is active?
- What happens if the same action is triggered twice?
- Is there exactly one navigation path?
- Is the main-menu target explicit?
- If returning to MainMenu, does the target survive `UIDocument` rebuilds?
- Is there a smoke test for returning to the main menu?

Before adding or changing any UI screen, answer:

- Which class owns the view state?
- Does the view replay its current state after `UIManager.Reinitialize()`?
- Are event subscriptions removed from stale visual trees?
- Is critical visibility applied synchronously?
- Are async operations guarded against stale continuations?
- Is view state stored as stable domain/UI state instead of stale `VisualElement` references?

### 5.9 Recommended phase boundary

Stop Phase 5 when:

- return-to-main-menu behavior is identical for normal, repeated, onboarding, and debug operations
- radial menu home returns to `Home`, shows Home content, and leaves all main-menu navigation buttons clickable
- result-screen back returns to `Statistics`, shows Statistics content, and leaves all main-menu navigation buttons clickable
- every `NavigateToMainMenu` caller passes an explicit `MainMenuTarget`
- main-menu target restore is durable across `UIDocument`/`PanelSettings` rebuilds
- no lifecycle correctness depends on frame delays or logging
- static navigation/game-manager compatibility paths are removed or isolated
- at least the Play Mode smoke tests in 5.7 exist
- the student checklist in 5.8 is used for new lifecycle-related changes

Do not start broad visual redesign, folder moves, asmdef work, or platform-specific layout work inside this phase. Keep it focused on ownership, determinism, and testability.

---

## Phase 6 — Folder Structure Alignment [~2–3h]

### Goal

Move files into the folder structure described by the architecture plan before assembly definitions enforce those boundaries.

This phase is intentionally mechanical:

> Move files only. Do not change behavior.

Do this after Phase 5 lifecycle stabilization, because lifecycle ownership should be clear before files are moved. Do this before asmdefs, because assembly boundaries are much easier to enforce after files already live in the intended folders.

### 6.1 Confirm the target folder map

Use this target structure as the baseline:

```text
Assets/VR_Koni/Domain/                 Plain domain models, no Unity scene logic
Assets/VR_Koni/Core/                   Interfaces, contracts, shared presenter base, cross-feature abstractions
Assets/VR_Koni/Infrastructure/         Database, repositories, external service implementations
Assets/VR_Koni/UI/Base/                Generic UIManager / IUIView / UI lifecycle helpers
Assets/VR_Koni/UI/Components/          Shared UI Toolkit controls and reusable visual components
Assets/VR_Koni/UI/Auth/                Login/Register presenters and plain auth view contracts
Assets/VR_Koni/UI/MainMenu/            Main-menu presenters, state, and plain feature view contracts
Assets/VR_Koni/UI/Operation/           Operation/result/patient-screen presenters and contracts
Assets/VR_Koni/Features/Export/        Export feature services, presenter, state, and export-specific views
Assets/VR_Koni/Scripts/Scopes/         Scene LifetimeScopes and entry points; stay in Assembly-CSharp
Assets/VR_Koni/UI/Views/               Scene-facing UIManagers and UXML-bound view classes; stay in Assembly-CSharp unless explicitly extracted
Assets/VR_Koni/OnBoarding/             Onboarding runtime and views until a dedicated feature split is planned
```

If a file does not clearly fit this map, leave it where it is and document the reason. Do not invent new top-level folders during this phase.

### 6.2 Phase 6A — Move plain C# ownership first

Move presenter/state/contract files in small groups and compile after each group. Do this before moving UXML/USS assets.

Why split this from UI asset moves:

- C# ownership moves fail loudly at compile time when namespaces/usings are wrong.
- UXML/USS moves can fail more quietly through broken style paths, template references, or scene `UIDocument` assignments.
- If both are moved together, regressions are harder to diagnose.

Recommended order:

1. Auth presenter/contracts
2. MainMenu root presenter/contracts
3. Settings presenter/contracts
4. Statistics presenter/contracts
5. Patient selection presenter/contracts
6. Operation result / patient-screen presenter/contracts
7. Export state rename if still pending

Keep scene-facing `MonoBehaviour` classes in `Assembly-CSharp` unless they have already been split behind interfaces.

Do not start Phase 7 asmdef changes until Phase 6A compiles cleanly.

### 6.2.1 Namespace policy for Phase 6

Default rule:

> For moved plain C# files, the namespace should match the new architectural folder.

This is the normal C# convention and should be followed for Phase 6 moves. It makes files easier to find, reduces student confusion, and prepares the codebase for asmdefs.

Two practical exceptions:

- Do not include mechanical folders such as `Scripts`, `UXML`, `USS`, or `SubViews` in new namespaces unless the type is intentionally scene-facing and already lives there. Example: use `VR_Koni.UI.Auth`, not `VR_Koni.UI.Auth.Scripts`.
- Do not rename every existing `UI/Views/...` namespace in Phase 6. Those files are scene-facing, UXML-bound, and often have long historical paths. Renaming all of them would create a huge compile-churn change with little architectural value. Keep them as-is until a later dedicated namespace cleanup, unless a file is moved out of `UI/Views` into a plain-C# feature folder.

Good reasons to let namespace differ from the literal folder path:

- Unity implementation detail folders (`Scripts`, `UXML`, `Styles`) should not leak into API namespaces.
- Scene-facing view namespaces may stay historical while the project is being migrated incrementally.
- Assembly boundary matters more than perfect path mirroring during Phase 6/7. If a namespace rename would force broad unrelated using changes, defer it.

For the files listed below, use the new namespace in the table.

### 6.2.2 Concrete move plan

Use Unity Editor moves so `.meta` GUIDs stay stable. Move one group, update namespaces/usings, compile, then continue.

#### Group A — Auth presenters/state

These files are plain presenter/state code, but they still reference concrete `UI/Views/LoginRegister/...` view classes. Move them now for folder clarity, but do **not** create `VR_Koni.UI.Auth.asmdef` until Phase 7 confirms either:

- auth presenters no longer depend on concrete scene-facing views, or
- the needed auth view interfaces have been extracted into `Core/UI`.

| Current file | New file | New namespace |
|---|---|---|
| `Assets/VR_Koni/Features/Authentication/LoginPresenter.cs` | `Assets/VR_Koni/UI/Auth/LoginPresenter.cs` | `VR_Koni.UI.Auth` |
| `Assets/VR_Koni/Features/Authentication/RegisterPresenter.cs` | `Assets/VR_Koni/UI/Auth/RegisterPresenter.cs` | `VR_Koni.UI.Auth` |
| `Assets/VR_Koni/Features/Authentication/DsgvoPresenter.cs` | `Assets/VR_Koni/UI/Auth/DsgvoPresenter.cs` | `VR_Koni.UI.Auth` |
| `Assets/VR_Koni/Features/Authentication/LoginViewModel.cs` | `Assets/VR_Koni/UI/Auth/LoginState.cs` | `VR_Koni.UI.Auth` |
| `Assets/VR_Koni/Features/Authentication/RegisterViewModel.cs` | `Assets/VR_Koni/UI/Auth/RegisterState.cs` | `VR_Koni.UI.Auth` |

After moving:

- Rename type `LoginViewModel` -> `LoginState`.
- Rename type `RegisterViewModel` -> `RegisterState`.
- Rename fields/parameters named `viewModel` to `state` where they refer to auth screen state.
- Rename helper methods like `SetViewModel(...)` -> `SetState(...)` for auth views.
- Update usings in `ConsultationRoomScope`, `ConsultationRoomEntryPoint`, `LoginView`, `RegisterView`, and tests from `VR_Koni.Features.Authentication` to `VR_Koni.UI.Auth`.
- Search `LoginViewModel` and `RegisterViewModel` project-wide and require 0 remaining hits.
- Compile before Group B.

#### Group B — Main menu settings/statistics presenters

These already live under the intended `UI/MainMenu` area. Do not move them unless the folder structure is already correct in Unity.

| Current file | Action | Namespace |
|---|---|---|
| `Assets/VR_Koni/UI/MainMenu/Settings/SettingsPresenter.cs` | Keep | `VR_Koni.UI.MainMenu.Settings` |
| `Assets/VR_Koni/UI/MainMenu/Statistics/StatisticsPresenter.cs` | Keep | `VR_Koni.UI.MainMenu.Statistics` |

If these presenters later need a shared `VR_Koni.UI.MainMenu.asmdef`, keep the namespace as-is and create the asmdef at `Assets/VR_Koni/UI/MainMenu/`.

#### Group C — Patient selection presenter

Patient selection is part of the MainMenu/Admin workflow, not a standalone scene-facing view.

| Current file | New file | New namespace |
|---|---|---|
| `Assets/VR_Koni/Features/PatientSelection/PatientSelectionPresenter.cs` | `Assets/VR_Koni/UI/MainMenu/PatientSelection/PatientSelectionPresenter.cs` | `VR_Koni.UI.MainMenu.PatientSelection` |

After moving:

- Update usings in `ConsultationRoomScope`, `MainMenuScreenManager`, and `MainMenuAdminView`.
- Keep `PatientSelectionSubView`, `PatientCard`, and UXML-bound admin view classes under `UI/Views/...` for now. They are scene/UXML-facing.
- Compile before Group D.

#### Group D — Operation presenters

These are plain presenters for operation/result UI state. Move them to the intended operation UI folder.

| Current file | New file | New namespace |
|---|---|---|
| `Assets/VR_Koni/Features/Operation/ResultPresenter.cs` | `Assets/VR_Koni/UI/Operation/ResultPresenter.cs` | `VR_Koni.UI.Operation` |
| `Assets/VR_Koni/Features/Operation/PatientScreenPresenter.cs` | `Assets/VR_Koni/UI/Operation/PatientScreenPresenter.cs` | `VR_Koni.UI.Operation` |

After moving:

- Update usings in `OperationRoomScope`, `ResultScreenManager`, and `PatientScreenManager`.
- Keep `ResultScreenManager`, `PatientScreenManager`, `SuccessView`, and `LooseView` under `UI/Views/...` because they are scene-facing / UXML-bound.
- Compile before Group E.

#### Group E — Core UI contracts

These already live in the intended `Core/UI` folder and are correctly shared across features.

| Current file | Action | Namespace |
|---|---|---|
| `Assets/VR_Koni/Core/UI/PresenterBase.cs` | Keep | `VR_Koni.Core.UI` |
| `Assets/VR_Koni/Core/UI/ISettingsView.cs` | Keep | `VR_Koni.Core.UI` |
| `Assets/VR_Koni/Core/UI/IStatisticsView.cs` | Keep | `VR_Koni.Core.UI` |
| `Assets/VR_Koni/Core/UI/IPatientSelectionView.cs` | Keep | `VR_Koni.Core.UI` |
| `Assets/VR_Koni/Core/UI/IResultView.cs` | Keep | `VR_Koni.Core.UI` |

Do not move these into feature folders. Their purpose is to prevent presenter/view cycles and support future asmdefs.

#### Group F — Export state rename only

Export already has an asmdef and should remain under `Features/Export`. Do not fold it into MainMenu.

| Current file | New file | New namespace |
|---|---|---|
| `Assets/VR_Koni/Features/Export/ExportViewModel.cs` | `Assets/VR_Koni/Features/Export/ExportState.cs` | `VR_Koni.Features.Export` |

After renaming:

- Rename type `ExportViewModel` -> `ExportState`.
- Rename fields/parameters named `viewModel` to `state` where they refer to export state.
- Update tests: `ExportViewModelTests` should become `ExportStateTests` if practical.
- Search `ExportViewModel` project-wide and require 0 remaining hits.
- Compile after this rename.

### 6.2.3 Phase 6B — Move UI assets after C# compiles

Move UXML/USS assets only after Phase 6A compiles. Use Unity Editor moves only, so `.meta` GUIDs stay stable and `UIDocument` / template references have the best chance to survive.

This is still part of Phase 6, but it is a separate checkpoint from the C# moves.

#### Recommended UI asset target shape

```text
Assets/VR_Koni/UI/Auth/
  LoginPresenter.cs
  LoginState.cs
  RegisterPresenter.cs
  RegisterState.cs
  Views/
    LoginRegisterScreen.uxml
    LoginView.uxml
    RegisterView.uxml
    DsgvoView.uxml
  Styles/

Assets/VR_Koni/UI/MainMenu/
  Settings/
  Statistics/
  PatientSelection/
  Views/
    MainMenuScreen.uxml
    Home/
    Settings/
    Statistics/
    Admin/
    About/
    Guide/
    Tutorials/
  Styles/

Assets/VR_Koni/UI/Operation/
  ResultPresenter.cs
  PatientScreenPresenter.cs
  Views/
    ResultScreen.uxml
    PatientScreen.uxml
    HeightAdjustment.uxml
  Styles/
```

This target shape is guidance, not a hard requirement. If a UI asset has many nested template/style references and moving it becomes noisy, leave it in `UI/Views` and document the reason.

#### Group H — Auth UI assets

Move only if Unity preserves all references cleanly.

| Current asset group | New folder |
|---|---|
| `Assets/VR_Koni/UI/Views/LoginRegister/**/*.uxml` | `Assets/VR_Koni/UI/Auth/Views/` |
| `Assets/VR_Koni/UI/Views/LoginRegister/**/*.uss` | `Assets/VR_Koni/UI/Auth/Styles/` |

After moving:

- Open Login/Register scene UI in Unity and verify the `UIDocument` source asset is still assigned.
- Verify UXML `<Style src="...">` references.
- Verify any template includes still resolve.
- Test Login -> Register -> DSGVO -> Login.

#### Group I — MainMenu UI assets

MainMenu has many nested subviews. Move in smaller groups, not all at once.

Suggested order:

1. MainMenu root UXML/USS.
2. Home/Guide/Tutorial/About simple subviews.
3. Settings.
4. Admin + PatientSelection.
5. Statistics last, because it has the most nested subviews/charts/details.

| Current asset group | New folder |
|---|---|
| `Assets/VR_Koni/UI/Views/MainMenu/UXML/**` | `Assets/VR_Koni/UI/MainMenu/Views/` |
| `Assets/VR_Koni/UI/Views/MainMenu/Styles/**` | `Assets/VR_Koni/UI/MainMenu/Styles/` |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/**/UXML/**` | `Assets/VR_Koni/UI/MainMenu/Views/<Subview>/` |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/**/Styles/**` | `Assets/VR_Koni/UI/MainMenu/Styles/<Subview>/` |

After each subgroup:

- Open MainMenu in Unity.
- Verify the root `UIDocument` source asset.
- Verify all `<ui:Template>` references still resolve.
- Verify all `<Style src="...">` references still resolve.
- Test opening every tab once.

#### Group J — Operation UI assets

Move operation UI assets only after the MainMenu asset move is stable.

| Current asset group | New folder |
|---|---|
| `Assets/VR_Koni/UI/Views/ResultScreen/**/*.uxml` | `Assets/VR_Koni/UI/Operation/Views/ResultScreen/` |
| `Assets/VR_Koni/UI/Views/ResultScreen/**/*.uss` | `Assets/VR_Koni/UI/Operation/Styles/ResultScreen/` |
| `Assets/VR_Koni/UI/Views/Patient/**/*.uxml` | `Assets/VR_Koni/UI/Operation/Views/Patient/` |
| `Assets/VR_Koni/UI/Views/Patient/**/*.uss` | `Assets/VR_Koni/UI/Operation/Styles/Patient/` |
| `Assets/VR_Koni/UI/Views/HeightAdjustment/**/*.uxml` | `Assets/VR_Koni/UI/Operation/Views/HeightAdjustment/` |
| `Assets/VR_Koni/UI/Views/HeightAdjustment/**/*.uss` | `Assets/VR_Koni/UI/Operation/Styles/HeightAdjustment/` |

After moving:

- Open the VR scenes in Unity.
- Verify `UIDocument` source assets.
- Test operation start, patient screen, height adjustment, result screen, repeat operation, and back to main menu.

#### UI asset move verification

For every UXML/USS move:

- Move in Unity Editor, not Finder.
- Check affected `UIDocument` source asset fields.
- Search moved UXML files for stale relative paths in `<Style src="...">`.
- Search USS files for stale `url(...)` paths if any.
- Open the affected UXML in UI Builder if practical.
- Run the affected UI flow in Play Mode.
- Keep the UI asset move in a separate commit/checkpoint from C# namespace moves.

### 6.2.4 Do not move in Phase 6

Leave these where they are for now:

| Path / group | Reason |
|---|---|
| `Assets/VR_Koni/UI/Views/**/*.cs` | Scene-facing / UXML-bound C# view classes. Moving or renaming all namespaces is broad churn and not needed before asmdefs. UI assets may move in Phase 6B. |
| `Assets/VR_Koni/Scripts/Scopes/**` | Scene LifetimeScopes and entry points stay in `Assembly-CSharp`. |
| `Assets/VR_Koni/Scripts/Services/ApplicationNavigationService.cs` | Scene/XR-aware runtime navigation depends on Unity scene/coroutine behavior; keep in `Assembly-CSharp` for now. |
| `Assets/VR_Koni/Scripts/GameManager.cs` | Scene MonoBehaviour; keep in `Assembly-CSharp`. |
| `Assets/VR_Koni/OnBoarding/**` | Onboarding needs a dedicated flow refactor before folder moves. |
| `Assets/VR_Koni/SDF/**`, `Assets/VR_Koni/Scripts/OperationRoom/**`, `Assets/VR_Koni/Scripts/Magnifier/**`, `Assets/VR_Koni/Scripts/CancerScreenshot/**` | Runtime scene/operation components, not part of the presenter/contract move. |
| `Assets/VR_Koni/Scripts/UserData/**` | Legacy support utilities / file browser helpers; move only in a later cleanup once ownership is decided. |

### 6.2.5 Suggested editor workflow

For each C# move group:

1. In Unity Project window, create the target folder if missing.
2. Drag the `.cs` file(s) to the target folder.
3. Let Unity move the `.meta` file.
4. In the IDE, update namespace declarations exactly as listed above.
5. Use IDE rename/update usings, then compile.
6. Run a targeted search for the old namespace.
7. Commit or checkpoint before the next group.

For each UI asset move group:

1. In Unity Project window, create the target `Views/` or `Styles/` folder.
2. Drag UXML/USS/image assets to the target folder.
3. Let Unity move `.meta` files.
4. Inspect `UIDocument` and UXML template/style references.
5. Run the affected UI flow.
6. Commit or checkpoint separately from C# moves.

### 6.3 Preserve Unity metadata

Use Unity Editor moves when possible, or make sure `.meta` files move with their assets.

Rules:

- never delete and recreate `.meta` files for moved scripts
- keep GUIDs stable so scene references and prefab references survive
- move UXML/USS assets only with their `.meta` files
- compile after each move group
- play-test after each UI asset move group
- commit folder moves separately from behavior changes

### 6.4 Namespace policy

After moves, namespaces should reflect architectural ownership, not historical folder names.

Examples:

- `VR_Koni.UI.Auth`
- `VR_Koni.UI.MainMenu.Settings`
- `VR_Koni.UI.MainMenu.Statistics`
- `VR_Koni.UI.Operation`
- `VR_Koni.Features.Export`

Naming rule for bindable display data:

- Use `*State`, not `*ViewModel`, for observable UI state objects.
- Phase 6 should rename the existing `LoginViewModel`, `RegisterViewModel`, and `ExportViewModel` types to `LoginState`, `RegisterState`, and `ExportState`.
- Future presenters may own `*State` objects, but they should not introduce a separate MVVM-style behavior layer.

Do not rename namespaces in the same step as behavior changes. Namespace changes in this phase should be purely mechanical.

### 6.5 Verification

- Unity compiles after each move group ✓
- Affected UI screens still load after each UI asset move group ✓
- UXML template/style references still resolve ✓
- No scene or prefab references are lost ✓
- `git diff --name-status` clearly shows moves/renames instead of delete/add churn where possible ✓
- No runtime behavior changes are included ✓
- The Phase 7 asmdef plan can now be followed without contradicting file locations ✓

---

## Phase 7 — Assembly Definitions [~4h]

Only do this AFTER Phase 6 folder structure alignment is complete and the temporary compatibility paths are gone.

**Current-codebase reality:** this repo already contains app asmdefs:
- `Assets/VR_Koni/Domain/VR_Koni.Domain.asmdef`
- `Assets/VR_Koni/Core/VR_Koni.Core.asmdef`
- `Assets/VR_Koni/Infrastructure/VR_Koni.Infrastructure.asmdef`
- `Assets/VR_Koni/UI/Base/VR_Koni.UI.Base.asmdef`
- `Assets/VR_Koni/UI/Components/VR_Koni.UI.Components.asmdef`
- `Assets/VR_Koni/Features/Export/VR_Koni.Export.asmdef`

So Phase 7 is **not** "introduce asmdefs from scratch". It is:
- align the refactored code with the asmdefs that already exist
- create only the missing feature asmdefs if they still add value
- move or reference files so compile boundaries match the architecture
- keep scene MonoBehaviours / scopes in `Assembly-CSharp` unless there is a strong reason to split them further

**Recommended target after Phase 7:**
```
VR_Koni.Domain             (plain C# models, no Unity deps)
       ↑
VR_Koni.Core              (interfaces + cross-feature UI interfaces in Core/UI)
       ↑
VR_Koni.Infrastructure    (repository + service implementations)
       ↑
VR_Koni.UI.Base           (UI helpers used across features)
VR_Koni.UI.Components     (shared UI Toolkit controls/components)
       ↑
VR_Koni.UI.Auth           (login/register presenters + auth-local plain views if moved)
VR_Koni.UI.MainMenu       (main-menu presenters + plain feature-side view objects)
VR_Koni.UI.Operation      (plain operation presenters)
VR_Koni.Export            (export feature; keep existing asmdef, rename only if desired)
       ↑
Assembly-CSharp           (scene MonoBehaviours, LifetimeScopes, UIManagers, scene scripts)
```

**Important constraint:** because `ConsultationRoomScope`, `OperationRoomScope`, `MainMenuScreenManager`, `ResultScreenManager`, and many other MonoBehaviours remain scene-facing Unity scripts, `Assembly-CSharp` is still part of the final graph in this plan. Do not try to force every runtime file out of `Assembly-CSharp` in Phase 7.

### 7.1 Verify file placement before editing asmdefs

Phase 6 should already have resolved the planned file-placement mismatch. Before editing asmdefs, verify:

- keep `Core/UI/*` in `VR_Koni.Core`
- keep `Infrastructure/*` in `VR_Koni.Infrastructure`
- keep `Scripts/Scopes/*` in `Assembly-CSharp`
- keep `UI/Views/*` MonoBehaviour screen managers in `Assembly-CSharp`
- move plain presenter files out of `Features/*` into their intended long-term homes if you still want feature-specific UI asmdefs

At minimum, the following planned files should no longer be under ambiguous locations if you want clean asmdef boundaries:
- `LoginPresenter`
- `RegisterPresenter`
- `MainMenuPresenter`
- `SettingsPresenter`
- `StatisticsPresenter`
- `PatientSelectionPresenter`
- `ResultPresenter`
- `PatientScreenPresenter`
- `ExportViewModel` → `ExportState` (rename required even if the file stays in `Features/Export/`)

If Phase 6 did not move a group of files, keep that group in `Assembly-CSharp` and postpone its asmdef refinement. Half-splitting is worse than deferring.

**Phase 6/7 export rename checklist:**
1. Rename `Assets/VR_Koni/Features/Export/ExportViewModel.cs` → `Assets/VR_Koni/Features/Export/ExportState.cs`
2. Rename the type `ExportViewModel` → `ExportState`
3. Rename constructor parameters / local variables / fields like `viewModel` to `state`
4. Rename any helper method like `SetViewModel(...)` → `SetState(...)`
5. Search project-wide for `ExportViewModel` and require 0 remaining hits before closing Phase 7

### 7.2 Create only the missing feature asmdefs

Create asmdefs only for plain-C# feature code that is now sufficiently isolated.

Recommended new asmdefs:
- `Assets/VR_Koni/UI/Auth/VR_Koni.UI.Auth.asmdef`
- `Assets/VR_Koni/UI/MainMenu/VR_Koni.UI.MainMenu.asmdef`
- `Assets/VR_Koni/UI/Operation/VR_Koni.UI.Operation.asmdef`

Optional:
- keep `Assets/VR_Koni/Features/Export/VR_Koni.Export.asmdef` as-is instead of renaming it

**Export-specific recommendation:** keep the existing `VR_Koni.Export` asmdef. Do **not** fold Export into `VR_Koni.UI.MainMenu` unless you explicitly decide Export is no longer a reusable feature boundary. The lower-risk Phase 6/7 cleanup is:
- rename `ExportViewModel.cs` → `ExportState.cs`
- keep `ExportPresenter.cs` under `Features/Export/`
- keep `ExportView.uxml` and `DatabaseUploadView.uxml` under `Features/Export/Views/`
- let MainMenu depend on `VR_Koni.Export`, not the other way around

Do **not** create asmdefs for:
- `Assets/VR_Koni/Scripts/Scopes/`
- `Assets/VR_Koni/UI/Views/`
- scene folders

Those stay in `Assembly-CSharp` in this refactor plan.

### 7.3 Reference rules

Target dependency rules:
- `VR_Koni.Domain` references nobody
- `VR_Koni.Core` may reference `VR_Koni.Domain` and Unity assemblies only where already unavoidable
- `VR_Koni.Infrastructure` references `VR_Koni.Core` and `VR_Koni.Domain`
- `VR_Koni.UI.Base` references `VR_Koni.Core` and Unity/UI Toolkit assemblies
- `VR_Koni.UI.Components` references `VR_Koni.UI.Base` and Unity/UI Toolkit assemblies
- `VR_Koni.UI.Auth` references `VR_Koni.Core`, `VR_Koni.Domain`, `VR_Koni.Infrastructure` only if a direct implementation dependency still exists, plus `VR_Koni.UI.Base` / `VR_Koni.UI.Components` as needed
- `VR_Koni.UI.MainMenu` references `VR_Koni.Core`, `VR_Koni.Domain`, `VR_Koni.UI.Base`, `VR_Koni.UI.Components`, and `VR_Koni.Export` if export presenter types remain separate
- `VR_Koni.UI.Operation` references `VR_Koni.Core`, `VR_Koni.Domain`, and `VR_Koni.UI.Base` as needed
- `Assembly-CSharp` references all of the above as consumers

If Export stays in `VR_Koni.Export`, that assembly should expose `ExportPresenter`, `ExportState`, and the export data/orchestrator types without taking a reverse dependency on `VR_Koni.UI.MainMenu`.

**Rule to keep the graph SOLID:** feature asmdefs must not reference `Assembly-CSharp`. If a presenter still needs a concrete MonoBehaviour type from `Assembly-CSharp`, either:
- keep that presenter in `Assembly-CSharp` for now, or
- extract an interface into `Core/UI` and bind to that instead

### 7.4 Unity Editor steps

1. In Unity, inspect the existing asmdefs first instead of creating duplicates
2. For each existing asmdef, verify its root folder still matches the files it is supposed to own
3. If you create `VR_Koni.UI.Auth`, `VR_Koni.UI.MainMenu`, or `VR_Koni.UI.Operation`, place the `.asmdef` file at the folder root for that feature
4. In each asmdef Inspector, add only the minimal references required by the rules above
5. Let `Assembly-CSharp` consume the feature asmdefs; do not add reverse references
6. Reimport and fix compile errors one dependency layer at a time: `Domain` -> `Core` -> `Infrastructure` -> shared UI -> feature UI -> `Assembly-CSharp`

### 7.5 Verification

- Unity compiles with 0 assembly reference errors ✓
- No asmdef introduces a cycle ✓
- `Assembly-CSharp` references feature asmdefs, but no feature asmdef references `Assembly-CSharp` ✓
- Search `ExportViewModel` project-wide → 0 results after the Phase 7 rename ✓
- ConsultationRoom scene enters Play Mode successfully ✓
- VR operation room enters Play Mode successfully ✓
- Edit Mode tests still compile against `Core/UI` interfaces ✓

### 7.6 Stop conditions

Do **not** force Phase 7 to completion if either of these is still true:
- a presenter still depends on a concrete `MonoBehaviour` type in `Assembly-CSharp` with no extracted interface boundary
- file locations still contradict the intended asmdef boundaries

If either issue remains, stop after documenting the remaining blockers and keep the affected code in `Assembly-CSharp` until a later cleanup pass.

---

## Phase 7.5 — Bootstrap Scene and Root Lifetime Ownership [~1.5–2.5h]

Do this after Phase 7 compile boundaries are stable and before Phase 8 platform UI work.

### Goal

Move the persistent root container out of the reloadable `ConsultationRoom` scene.

The target lifecycle is:

```text
Bootstrap
  RootLifetimeScope              loaded once, never unloaded

ConsultationRoom
  ConsultationRoomScope          recreated when menu/login scene loads

VR_MainScene / VR_OperationRoom
  OperationRoomScope             recreated when operation scene loads
```

This removes the need for normal runtime duplicate-root behavior. `RootLifetimeScope` should not be recreated just because the app returns from an operation to the main menu.

### Why this phase exists

During Phase 5 testing, the main-menu race was eventually traced to root-scope ownership, not to a broken button or a broken sub-view.

Current transitional setup:

- `RootLifetimeScope` lives inside `ConsultationRoom`.
- `RootLifetimeScope` calls `DontDestroyOnLoad`.
- Returning from the operation room reloads `ConsultationRoom`.
- Unity instantiates the scene's `RootScope` again.
- For one frame, the duplicate root object can exist before `Destroy(gameObject)` completes.
- A reloaded `ConsultationRoomScope` can intermittently parent itself to the duplicate root that is about to be destroyed.

Visible symptom:

- `LoginRegisterUIDocument` and `MainMenuUIDocument` both stay active.
- Main-menu navigation shell is visible.
- Main-menu content is missing.
- Buttons do not work because the scene entry point did not reliably own the active documents.

Temporary compatibility fix:

- The current `RootLifetimeScope` duplicate guard disables the duplicate root immediately before destroying it.
- Keep that guard until this phase is complete.
- After the bootstrap scene is in place, duplicate roots should not occur in normal app navigation.

### 7.5.1 Create a Bootstrap scene

Unity Editor work:

1. Create a new scene, for example:

   ```text
   Assets/VR_Koni/Scenes/Bootstrap.unity
   ```

2. Add a root GameObject named `RootScope`.
3. Move or add the `RootLifetimeScope` component to this `RootScope`.
4. Keep the same root-scope registrations:

   - repositories
   - `ISessionService`
   - `INavigationService`
   - `IPatientSelectionService`
   - `IDatabaseService`
   - `DatabaseMigrator`
   - editor-only debug services

5. Keep `RootLifetimeScope` in `Assembly-CSharp` for now.

Do this scene work in the Unity Editor so the `.unity` and `.meta` references stay valid.

### 7.5.2 Remove RootLifetimeScope from ConsultationRoom

Unity Editor work:

1. Open `Assets/VR_Koni/Scenes/ConsultationRoom.unity`.
2. Remove the `RootScope` GameObject that has `RootLifetimeScope`.
3. Keep the `UI` GameObject with `ConsultationRoomScope`.
4. Set `ConsultationRoomScope`'s parent reference to the persistent `RootLifetimeScope` type, not a scene-local root object.
5. Verify that `ConsultationRoom` contains no `RootLifetimeScope` component.

`ConsultationRoom` should contain only scene-local composition:

```text
ConsultationRoom
  UI
    ConsultationRoomScope
    LoginRegisterUIDocument
    MainMenuUIDocument
  PresenceManager / scene support objects as needed
```

### 7.5.3 Ensure app startup loads ConsultationRoom

Add a small bootstrap entry point only if the project does not already start in `ConsultationRoom` through build settings.

Acceptable options:

- Put `Bootstrap` first in Build Settings and load `ConsultationRoom` from a tiny startup MonoBehaviour.
- Or keep `ConsultationRoom` first during development, but then this phase is not complete for production builds.

Recommended explicit startup component:

```csharp
public sealed class BootstrapEntryPoint : MonoBehaviour
{
    private IEnumerator Start()
    {
        if (!SceneManager.GetSceneByName("ConsultationRoom").isLoaded)
        {
            using (LifetimeScope.EnqueueParent(GetComponent<RootLifetimeScope>()))
                yield return SceneHelper.LoadScene("ConsultationRoom", LoadSceneMode.Additive);
        }
    }
}
```

Adjust the exact implementation to the final navigation API. The important rule is that `RootLifetimeScope` exists before `ConsultationRoomScope` builds.

Do not use `LoadSceneMode.Single` from the bootstrap scene unless you intentionally rely on `DontDestroyOnLoad` and accept unloading the bootstrap scene asset. The target architecture is cleaner if `Bootstrap` remains loaded and application scenes are loaded/unloaded additively.

### 7.5.4 Update navigation assumptions

After `Bootstrap` exists:

- `ApplicationNavigationService` should load/unload application scenes additively, not the root scene.
- `NavigateToMainMenu(...)` unloads operation scenes, then loads `ConsultationRoom` if needed.
- `NavigateToOperation()` unloads `ConsultationRoom` if needed, then loads `VR_MainScene` and `VR_OperationRoom`.
- No navigation path should destroy or reload `Bootstrap`.
- No scene transition should create a fresh `SessionService`.

If `ApplicationNavigationService` currently receives `LifetimeScope rootScope`, that reference should resolve to the persistent bootstrap root, not a `ConsultationRoom` scene object.

### 7.5.5 Remove or downgrade the duplicate-root workaround

After Unity tests prove the bootstrap root is unique:

1. Search:

   ```bash
   rg -n "class RootLifetimeScope|DontDestroyOnLoad|instance != null|Destroy\\(gameObject\\)" Assets/VR_Koni --glob '*.cs'
   ```

2. Remove the temporary `ApplicationManager.instance` singleton guard if the `ApplicationManager` component now lives only under the persistent `Bootstrap` root. `ApplicationManager` should no longer need to protect itself from scene reloads once no reloadable application scene owns it.
3. Keep a simple defensive duplicate check in `RootLifetimeScope` if desired, but it should no longer be part of the normal lifecycle.
4. Add a comment that duplicates indicate a scene/build-settings configuration error.

Do not remove the guard before `ConsultationRoom` no longer contains `RootLifetimeScope`.

### 7.5.6 Verification

In the Unity Editor:

- Build Settings has `Bootstrap` before application scenes.
- `Bootstrap` contains exactly one `RootLifetimeScope`.
- `ConsultationRoom` contains zero `RootLifetimeScope` components.
- Starting Play Mode creates exactly one active `RootScope`.
- Login works.
- Existing-user auto-main-menu works.
- Start VR -> fail/finish operation -> back to main menu works.
- After returning from operation, hierarchy shows:
  - one active `RootScope`
  - one active `ConsultationRoomScope`
  - exactly one of `LoginRegisterUIDocument` or `MainMenuUIDocument` active
  - no stale `ResultScreen`, `TV`, `OperationRoom`, or `VR_OperationRoom` objects
- Repeat operation twice, then back to main menu: main-menu content visible and buttons clickable.
- Radial menu home/logout paths still work.

### 7.5.7 Stop conditions

Do not close this phase if any of these are true:

- `RootLifetimeScope` still exists in `ConsultationRoom`.
- Returning from VR creates a second root scope, even briefly.
- A scene scope can parent itself to a root that is about to be destroyed.
- `SessionService.CurrentUser` is lost during operation -> main-menu navigation.
- The app only works when the Unity Editor scene is manually opened in a special order.

---

## Critical Files Reference

### Files to delete (all phases)

| File | Phase | Prerequisite |
|------|-------|-------------|
| `Assets/VR_Koni/Core/Scopes/RootLifetimeScope.cs` | 0 |  |
| `Assets/VR_Koni/Scripts/UserData/Export/ExportFactory.cs` | 3b | 0 callers remaining |
| `Assets/VR_Koni/Scripts/Services/StatisticsService.cs` (static version) | 3c | 0 callers remaining |
| `Assets/VR_Koni/Scripts/UserData/DataManager.cs` | 4 | All phases complete |
| `Assets/VR_Koni/Scripts/ApplicationManager.cs` (navigation methods) | 4 | All phases complete |

### Files to modify (all phases)

| File | Phase | Change |
|------|-------|--------|
| `Assets/VR_Koni/UI/Views/LoginRegister/SubViews/Login/Scripts/LoginView.cs` | 1 |  |
| `Assets/VR_Koni/UI/Views/LoginRegister/SubViews/Register/Scripts/RegisterView.cs` | 1 |  |
| `Assets/VR_Koni/UI/Views/LoginRegister/SubViews/Dsgvo/Scripts/DsgvoView.cs` | 1 |  |
| `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomScope.cs` | 1, 2, 3a-3d | Scene-level ConsultationRoom registrations for auth and MainMenu presenters |
| `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomEntryPoint.cs` | 1, 2, 4 | Scene composition, Login/MainMenu activation, rebinding, later compatibility cleanup |
| `Assets/VR_Koni/UI/Views/LoginRegister/Scripts/LoginRegisterScreenManager.cs` | 1 |  |
| `Assets/VR_Koni/UI/Views/MainMenu/Scripts/MainMenuScreenManager.cs` | 2, 3a–3d |  |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Settings/Scripts/MainMenuSettingsView.cs` | 3a | Add events, remove DataManager reads/writes |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Admin/Scripts/MainMenuAdminView.cs` | 3b | Remove ExportFactory.Create(); accept ExportPresenter + deps via SetupVisualElements params |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Admin/UXML/ToggleFailureCriteria.cs` | 3b | Add Initialize(settings, onSave), remove DataManager calls |
| `Assets/VR_Koni/Features/Export/Data/ExcelExportService.cs` | 3b | Constructor: replace Func<List<Surgery>> with ISurgeryRepository (no ISessionService needed) |
| `Assets/VR_Koni/Features/Export/Data/UploadOrchestrator.cs` | 3b | Constructor: replace Func<string> path delegates with string params |
| `Assets/VR_Koni/Features/Export/ExportPresenter.cs` | 3b | Fix GetSavedNextcloudUrl(); add ISessionService dependency |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/Scripts/MainMenuStatisticsView.cs` | 3c | Implement `IStatisticsView`; add `LoadData(surgeries)`, remove DataManager + StatisticsService calls |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Overview/Scripts/MainMenuStatisticsOverviewSubView.cs` | 3c | Add LoadSurgeries(list), remove DataManager |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Trend/Scripts/MainMenuStatisticsTrendSubView.cs` | 3c | Add LoadSurgeries(list), remove DataManager |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Trend/SubViews/TrendOutcome/Scripts/MainMenuStatisticsTrendOutcomeSubView.cs` | 3c | AddDataToPieCharts accepts List<Surgery> param |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Admin/SubViews/PatientSelection/Scripts/PatientSelectionSubView.cs` | 3d | Accept IPatientData, fire OnPatientSelected event, remove DataManager |
| `Assets/VR_Koni/Features/MainMenu/MainMenuPresenter.cs` | 2 | MainMenu root presenter; Phase 3d does not own patient-selection initialization anymore |
| `Assets/VR_Koni/Scripts/GameManager.cs` | 3e / 3h | 3e: [Inject] ISurgeryRepository + ISessionService + IPatientSelectionService + INavigationService; remove DataManager. 3h: remove static Instance after remaining GameManager.Instance callers are migrated |
| `Assets/VR_Koni/UI/Views/ResultScreen/Scripts/ResultScreenManager.cs` | 3e | [Inject] ResultPresenter + GameManager + INavigationService; replace GameManager.Instance and ApplicationManager calls |
| `Assets/VR_Koni/UI/Views/ResultScreen/SubViews/Success/Scripts/SuccessView.cs` | 3e | Remove GameManager.Instance subscription; add ShowResults(lletz, depth, contact) |
| `Assets/VR_Koni/UI/Views/ResultScreen/SubViews/Loose/Scripts/LooseView.cs` | 3e | Remove GameManager.Instance subscription; add ShowMistake(description) |
| `Assets/VR_Koni/UI/Views/HeightAdjustment/Scripts/HeightAdjustment.cs` | 3e | [Inject] ISessionService + IPreferencesRepository; remove DataManager |
| `Assets/VR_Koni/Scripts/OperationRoom/FailureChecker.cs` | 3e | [Inject] GameManager + IPatientSelectionService + IAdminSettingsRepository; remove Awake GameManager.Instance; remove DataManager.AdminSettings |
| `Assets/VR_Koni/Scripts/OperationRoom/UserPreferenceLoader.cs` | 3e | [Inject] ISessionService; replace DataManager.Instance.CurrentUser.Preferences.PatientHeight |
| `Assets/VR_Koni/OnBoarding/Scripts/OnBoardingManager.cs` | 3f | [Inject] ISessionService + IPreferencesRepository + GameManager; remove DataManager, ApplicationManager.OnSwitchToLoginOrMainMenu static event, remove static Instance |
| `Assets/VR_Koni/Scripts/OperationRoom/RadialMenu/Actions/SwitchToLoginRegister.cs` | 3g | [Inject] INavigationService; replace ApplicationManager.SwitchToLoginRegister() |
| `Assets/VR_Koni/Scripts/OperationRoom/RadialMenu/Actions/SwitchToMainMenu.cs` | 3g | [Inject] INavigationService; replace ApplicationManager.SwitchToMainMenu() |
| `Assets/VR_Koni/SDF/Raymarching/Scripts/SDFSling.cs` | 3h | [Inject] GameManager; replace GameManager.Instance; null-guard for [ExecuteInEditMode] |
| `Assets/VR_Koni/SDF/Raymarching/Scripts/SDFTextureGenerator.cs` | 3h | [Inject] GameManager; replace GameManager.Instance?.PostSurgery |
| `Assets/VR_Koni/Scripts/OperationRoom/HapticFeedback.cs` | 3h | [Inject] GameManager; replace GameManager.Instance |
| `Assets/VR_Koni/Scripts/OperationRoom/SmokeExhaustSound.cs` | 3h | [Inject] GameManager; replace GameManager.Instance |
| `Assets/VR_Koni/Scripts/OperationRoom/TeleportPlayer.cs` | 3h | [Inject] GameManager; replace GameManager.Instance |
| `Assets/VR_Koni/Scripts/Magnifier/HeadTriggerDetection.cs` | 3h | [Inject] GameManager; replace GameManager.Instance event subscription |
| `Assets/VR_Koni/Scripts/CancerScreenshot/ScreenshotSurgery.cs` | 3h | [Inject] GameManager + ISessionService; subscribe OnOperationCompleted; remove User.Surgeries.Last() |
| `Assets/VR_Koni/Scripts/OperationRoom/HandednessHandler.cs` | 3h | [Inject] ISessionService; replace DataManager.Instance.CurrentUser.Preferences.IsLeftHanded |
| `Assets/VR_Koni/Scripts/OperationRoom/RadialMenu/RadialMenuTrigger.cs` | 3h | [Inject] ISessionService; fix lambda-subscription bug; replace DataManager |
| `Assets/VR_Koni/Scripts/OperationRoom/SwapInputActions.cs` | 3h | [Inject] ISessionService; replace DataManager.Instance.CurrentUser.Preferences.MirrorMovementControls |
| `Assets/VR_Koni/SDF/Raymarching/Scripts/RayMarchHelper.cs` | 3h | [Inject] IPatientSelectionService; replace DataManager.CancerText; add SetTexture() |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Details/SubViews/DetailsDetails/Scripts/MainMenuStatisticsSurgeryDetailsDetailsSubView.cs` | 3h | Add SetPatientRepository(); replace DataManager.SetKoniTexture(); call helper.SetTexture() |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/SubViews/Details/Scripts/MainMenuStatisticsSurgeryDetailsSubView.cs` | 3h | Add SetupVisualElements overload forwarding IPatientRepository |
| `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Statistics/Scripts/MainMenuStatisticsView.cs` | 3h | Add SetPatientRepository() forwarding method |
| `Assets/VR_Koni/UI/Views/MainMenu/Scripts/MainMenuScreenManager.cs` | 3h | Add [Inject] InjectPatientRepository(); call statisticsView.SetPatientRepository() |
| `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomScope.cs` | 3a–3d | Add new presenter registrations per phase |
| `Assets/VR_Koni/Scripts/Scopes/OperationRoomScope.cs` | 3h | Add all Phase 3h RegisterComponentInHierarchy registrations |
| `Assets/VR_Koni/Scripts/RootLifetimeScope.cs` | 4, 7.5 | Phase 4: register DatabaseMigrator; replace DataManager.DBPath with Application.persistentDataPath; remove RegisterBuildCallback facade block. Phase 7.5: move component ownership to Bootstrap scene; duplicate guard becomes defensive only |
| `Assets/VR_Koni/Scenes/ConsultationRoom.unity` | 7.5 | Remove scene-local RootLifetimeScope/RootScope; keep ConsultationRoomScope and UI documents only |
| `Assets/VR_Koni/Core/IPatientData.cs` | 3e (pre-req) | Add `Texture2D CervixCancerTexture { get; }` — required by RayMarchHelper (3h.7) and statistics details (3h.8) |

### Files to create (all phases)

| File | Phase | Purpose |
|------|-------|---------|
| `Assets/VR_Koni/Features/Auth/ILoginView.cs` | 1 | Interface for LoginView — required for Phase 9 tests |
| `Assets/VR_Koni/Features/Auth/LoginPresenter.cs` | 1 |  |
| `Assets/VR_Koni/Features/Auth/RegisterPresenter.cs` | 1 |  |
| `Assets/VR_Koni/Features/MainMenu/MainMenuPresenter.cs` | 2 |  |
| `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomScope.cs` | 1+2 |  |
| `Assets/VR_Koni/Scripts/Scopes/ConsultationRoomEntryPoint.cs` | 1 | ConsultationRoom scene composition and presenter binding |
| `Assets/VR_Koni/Features/MainMenu/Settings/SettingsPresenter.cs` | 3a | Preferences load/save |
| `Assets/VR_Koni/Features/MainMenu/Statistics/IStatisticsView.cs` | 3c | Interface for MainMenuStatisticsView — required for Phase 9 tests |
| `Assets/VR_Koni/Features/MainMenu/Statistics/StatisticsPresenter.cs` | 3c | Reads surgeries from ISurgeryRepository, pushes into statistics views |
| `Assets/VR_Koni/Features/MainMenu/PatientSelection/PatientSelectionPresenter.cs` | 3d | Wraps IPatientSelectionService, wires patient selection sub-view |
| `Assets/VR_Koni/Features/Operation/ResultPresenter.cs` | 3e | Connects GameManager.OnOperationCompleted event to SuccessView |
| `Assets/VR_Koni/Scripts/Scopes/OperationRoomScope.cs` | 3e–3g | DI scope for VR operation scenes; extended in 3f and 3g |
| `Assets/VR_Koni/Features/Operation/PatientScreenPresenter.cs` | 3e | Drives PatientScreenManager from IPatientSelectionService |
| `Assets/VR_Koni/Scenes/Bootstrap.unity` | 7.5 | Persistent bootstrap scene containing the only RootLifetimeScope |
| `Assets/VR_Koni/Scripts/Scopes/BootstrapEntryPoint.cs` | 7.5 | Optional startup loader that loads ConsultationRoom after the root scope exists |

### Circular dependency analysis

The dependency graph after all phases — **no cycles**:

```
RootLifetimeScope (singleton, DontDestroyOnLoad)
  VR_Koni.Infrastructure.* → VR_Koni.Core.* → VR_Koni.Domain
         ↑ parent scope
ConsultationRoomScope (scoped to ConsultationRoom scene)
  Features.Auth.*      → Core.Services (session, nav)
                       → Core.Repositories (user)
                       → UI.Views.LoginRegister.* (plain C# view, no deps)
  Features.MainMenu.*  → Core.Services (session, nav, patient)
                       → UI.Views.MainMenu.* (plain C# views, no deps)
  Features.Export.*    → Core.Repositories (surgery)
         ↑ parent scope
OperationRoomScope (scoped to VR_MainScene + VR_OperationRoom)
  Features.Operation.* → Core.Services (session)
  GameManager          → Core.Services + Core.Repositories (surgery, patient, nav)
  HeightAdjustment     → Core.Services + Core.Repositories (prefs)
  FailureChecker       → Core.Services (patient) + Core.Repositories (admin settings)
  UserPreferenceLoader → Core.Services (session)
  OnBoardingManager    → Core.Services (session) + Core.Repositories (prefs)
  SwitchToLoginRegister → Core.Services (nav)
  SwitchToMainMenu      → Core.Services (nav)
  SDFSling             → GameManager (registered in same scope)
  HapticFeedback       → GameManager
  SmokeExhaustSound    → GameManager
  TeleportPlayer       → GameManager
  ObjectScreenshot     → GameManager + Core.Services (session)
  HandednessHandler    → Core.Services (session)
  RadialMenuTrigger    → Core.Services (session)
  SwapInputActions     → Core.Services (session)
  RayMarchHelper       → Core.Services (patient selection)
```

**Repositories are the single source of truth**. `User.Surgeries` (an in-memory `List<Surgery>` on the domain object) is legacy state from the DataManager era — it is populated once at login and never updated when `SqliteSurgeryRepository.Insert()` writes a new row. No new code should read from it. All surgery reads go through `ISurgeryRepository`. `User.Surgeries` is removed in Phase 4.

**Key rules that prevent cycles**:
1. Views (plain C# classes) only import `UnityEngine.UIElements` and fire `System.Action` events — no reference to presenters or services.
2. Presenters import Views (for `Bind()`) and Core interfaces — never import other presenters.
3. LifetimeScope classes import presenter types and view types — they are the wiring layer, nothing imports them back.
4. Core interfaces (`ISessionService`, etc.) have no dependency on any project-specific code.

**Known non-cycle coupling to watch**:
- `LoginPresenter` → `LoginView` type reference (same assembly until asmdef phase — fine)
- `MainMenuScreenManager` has `event Action OnEnterVRRequested` which `MainMenuPresenter` subscribes to — this is a runtime coupling via events, not a compile-time type reference. ✓

### Reference implementation

`Assets/VR_Koni/Features/Export/ExportPresenter.cs` — use as the template for all new presenters.

---

---

## Phase 8 — Multi-Platform UI: Meta Quest / PC+Valve Index / Tablet [~3h]

Do this after Phase 7.5 (bootstrap scene) so platform UI work builds on stable root-scope and scene lifecycle ownership.

### Context

Three distinct runtime contexts:

| Context | OS | XR active | UI mode | Screens used |
|---------|-----|-----------|---------|--------------|
| Meta Quest | Android | ✓ (always) | World-space VR | Login, MainMenu (no stats?), Operation, Result |
| PC + Valve Index | Windows | ✓ (operation only) | Screen-space ConsultationRoom, VR OperationRoom | Login, MainMenu, Operation, Result |
| Tablet | Android | ✗ | Screen-space 2D | Login, MainMenu (statistics focus) |

`Application.platform == RuntimePlatform.Android` alone cannot distinguish Quest from Tablet — **XR subsystem availability is the differentiator**.

The Phase 5 learning changes the platform rule: `PresenceManager` must not decide whether the PC/Valve Login/MainMenu uses screen-space or world-space panels. On PC/Valve, the headset can show a fallback image while the real ConsultationRoom UI remains on the PC screen. Panel mode is a platform/app-mode decision:

- Quest: ConsultationRoom uses world-space UI.
- PC + Valve Index: ConsultationRoom uses screen-space UI; OperationRoom uses VR.
- Tablet: ConsultationRoom uses screen-space UI.

This phase adds:
1. A project-wide `IPlatformService` that identifies the context once at startup
2. USS style variant switching (font/spacing/button sizes) driven by platform/app mode
3. Optionally: separate UXML files where layout genuinely differs (see decision point in 8.5)

---

### 8.1 Create IPlatformService

**New file**: `Assets/VR_Koni/Core/Services/IPlatformService.cs`

```csharp
namespace VR_Koni.Core.Services
{
    public enum PlatformContext
    {
        QuestVr,     // Android + XR subsystem active — always VR
        PcWithVr,    // Windows/Mac with XR available — ConsultationRoom 2D, operation VR
        Tablet        // Android/iOS/Windows without XR — always 2D
    }

    public interface IPlatformService
    {
        PlatformContext Platform { get; }
        bool IsVrCapable { get; }   // shorthand: QuestVr || PcWithVr
    }
}
```

**New file**: `Assets/VR_Koni/Infrastructure/Services/PlatformService.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using VR_Koni.Core.Services;

namespace VR_Koni.Infrastructure.Services
{
    public class PlatformService : IPlatformService
    {
        // Lazy: VContainer may construct this before XR providers have reported availability.
        // Defer detection until first access, and prefer capability/configuration checks over
        // "currently running" checks because PC ConsultationRoom intentionally runs with XR stopped.
        private PlatformContext? _platform;

        public PlatformContext Platform => _platform ??= DetectPlatform();
        public bool IsVrCapable => Platform is PlatformContext.QuestVr or PlatformContext.PcWithVr;

        private static PlatformContext DetectPlatform()
        {
            bool hasXr = HasAvailableXrSubsystem();
            bool isAndroid = Application.platform == RuntimePlatform.Android;

            return (hasXr, isAndroid) switch
            {
                (true, true)  => PlatformContext.QuestVr,
                (true, false) => PlatformContext.PcWithVr,
                _             => PlatformContext.Tablet
            };
        }

        private static bool HasAvailableXrSubsystem()
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            return displays.Count > 0;
        }
    }
}
```

**Register in RootLifetimeScope**:
```csharp
builder.Register<IPlatformService, PlatformService>(Lifetime.Singleton);
```

---

### 8.2 Extend UIPanelSettingsSwitcher to apply platform panel mode and USS variants

**File**: `Assets/VR_Koni/Scripts/GUI/UIPanelSettingsSwitcher.cs`

The component should select panel settings from `IPlatformService`, not from headset presence:

- `QuestVr` -> `worldSpacePanelSettings`
- `PcWithVr` -> `screenSpacePanelSettings`
- `Tablet` -> `screenSpacePanelSettings`

Extend it to also add/remove a USS override sheet:

```csharp
[SerializeField] private StyleSheet vrStyleOverride;      // VR-specific sizes/fonts
[SerializeField] private StyleSheet tabletStyleOverride;  // tablet-specific sizes (optional)

[Inject]
public void Construct(IPlatformService platformService)
{
    this.platformService = platformService;
}
```

After setting PanelSettings:
```csharp
VisualElement root = uiDocument.rootVisualElement;

// Remove any previously applied overrides
if (vrStyleOverride != null)     root.styleSheets.Remove(vrStyleOverride);
if (tabletStyleOverride != null) root.styleSheets.Remove(tabletStyleOverride);

if (platformService.Platform == PlatformContext.QuestVr && vrStyleOverride != null)
{
    root.styleSheets.Add(vrStyleOverride);
}
else if (platformService.Platform == PlatformContext.Tablet && tabletStyleOverride != null)
{
    root.styleSheets.Add(tabletStyleOverride);
}
```

For **Quest** (`PlatformContext.QuestVr`), apply world-space panel settings and VR style immediately in `Start()` or after `UIManager.VisualTreeReady` (**not** `Awake()` — `UIDocument.rootVisualElement` is set during `UIDocument.Awake()` and may be null if `UIPanelSettingsSwitcher.Awake()` runs first):
```csharp
private void Start()
{
    // On Quest, apply VR style immediately without waiting for headset presence.
    if (platformService?.Platform == PlatformContext.QuestVr && vrStyleOverride != null)
        uiDocument.rootVisualElement.styleSheets.Add(vrStyleOverride);
}
```

For **PC + Valve Index**, do not subscribe to `PresenceManager.OnPresenceChanged` to switch Login/MainMenu to world-space panels. The headset fallback image is separate from the PC screen-space ConsultationRoom UI.

Also register `UIPanelSettingsSwitcher` for injection in `ConsultationRoomScope`:
```csharp
builder.RegisterComponentInHierarchy<UIPanelSettingsSwitcher>();
```

---

### 8.3 Create USS override files

**Strategy**: The project's entire design token system uses CSS custom properties (`--font-size-*`, `--space-*`) throughout all USS files. **Overriding these variables at `:root` in an override sheet automatically cascades to every component** — buttons, toggles, dropdowns, labels all resize without touching their individual rules. This keeps the overrides compact.

Two shared override files (applied project-wide, not per-screen):
- `Assets/VR_Koni/UI/Styles/Platform_VR.uss`
- `Assets/VR_Koni/UI/Styles/Platform_Tablet.uss`

PC requires no override — the base USS (`Type.uss`, `Button.uss` etc.) is already PC-calibrated.

---

#### Base values for reference (from Type.uss / Spacing.uss / existing per-view USS)

| Token | PC base | What it drives |
|-------|---------|----------------|
| `--font-size-xs` | 16px | Small labels |
| `--font-size-s` | 18px | Toggles, dropdowns, tab headers |
| `--font-size-m` | 22px | Buttons, body text, input fields |
| `--font-size-l` | 30px | Section subtitles |
| `--font-size-xl` | 35px | View subtitles |
| `--font-size-2xl` | 40px | Main titles |
| `--space-s` | 12px | Button vertical padding |
| `--space-m` | 16px | Button horizontal padding, input padding |
| `.button-sidebar height` | 60px | Sidebar nav buttons |
| `#BottomActionBar height` | 100px | Enter VR / Logout / Quit bar |
| `.login__panel-background` | 900×900px | Fixed login card |
| `.dsgvo-toggle` | 24×24px | GDPR checkbox (⚠ small) |
| `.icon` (eye button) | 30×30px | Password visibility toggle (⚠ small) |

---

#### `Platform_VR.uss` — VR world-space (1920×1080 panel, ~1.5 m viewing distance)

**Rationale**: At 1920 px wide / 1 m physical width, 1 px ≈ 0.52 mm on panel. At 1.5 m distance, the minimum comfortable character height for extended reading is ~18–20 mm (≈ 35–38 px). Ray-cast button targets need a minimum of 75 px to subtend 1.5° of visual angle reliably. The existing 22 px / 60 px base is borderline — this override brings it to a comfortable level.

**New file**: `Assets/VR_Koni/UI/Styles/Platform_VR.uss`

```css
/* ═══════════════════════════════════════════════════════════════
   Platform_VR.uss — applied when PresenceManager.IsUserPresent
   World-space panel 1920×1080 px at ~1.5 m viewing distance.
   Override strategy: redefine design tokens at :root so that
   every component using var(--font-size-*) / var(--space-*) scales
   automatically. Then fix specific elements that use hard-coded px.
   ═══════════════════════════════════════════════════════════════ */

:root {
    /* ── Font scale (+35 % across the board) ────────────────────
       xs 16→22  s 18→26  m 22→30  l 30→40  xl 35→48  2xl 40→56
       Targets: ~35 px body → 0.67° visual angle at 1.5 m / 1 m panel */
    --font-size-xs:  22px;
    --font-size-s:   26px;
    --font-size-m:   30px;
    --font-size-l:   40px;
    --font-size-xl:  48px;
    --font-size-2xl: 56px;

    /* ── Spacing scale (+33 %) ───────────────────────────────────
       Keeps padding proportional to the larger text */
    --space-2xs:  6px;
    --space-xs:  10px;
    --space-s:   16px;
    --space-m:   20px;
    --space-l:   30px;
    --space-xl:  40px;
    --space-2xl: 52px;
    --space-3xl: 64px;
}

/* ── Buttons ─────────────────────────────────────────────────────
   Base .button uses var(--font-size-m) and var(--space-s/m) padding,
   so font + padding already scale from :root. Add min-height to
   guarantee the 88 px ray-cast target even if text is short. */
.button {
    min-height: 88px;
}

/* ── Sidebar navigation buttons ──────────────────────────────────
   MainMenuStyle.uss sets height: 60px explicitly → override needed */
.button-sidebar {
    height: 80px;
    min-height: 80px;
}

/* Button icons: scale with sidebar button */
.button-icon-sidebar {
    width: 40px;
    height: 40px;
}

/* ── Bottom action bar (Enter VR / Logout / Quit) ────────────────
   Fixed at 100px in MainMenuStyle.uss → needs room for 88px buttons */
#BottomActionBar {
    height: 128px;
    min-height: 128px;
}

/* ── Input fields ────────────────────────────────────────────────
   Unity default input height is too short; font already scales from
   :root but the inner input container needs an explicit min-height */
.unity-base-text-field__input {
    min-height: 72px;
    padding: 16px 20px;
}

/* ── Toggles ─────────────────────────────────────────────────────
   Toggle.uss sets padding: 16px on __input and padding: 13px on
   __checkmark. Scale both for a comfortable 64 px overall target. */
.unity-toggle__input {
    padding: 20px;
}
.unity-toggle__checkmark {
    padding: 16px;
}
/* Toggle label already scales from --font-size-s */

/* ── DSGVO checkbox (LoginRegisterScreenStyle.uss: 24×24 px) ─────
   24 px is far too small for controller ray-cast; increase to 44×44 */
.dsgvo-toggle {
    width: 44px;
    height: 44px;
}

/* ── Password eye-icon (LoginRegisterScreenStyle.uss: 30×30 px) ──
   Absolute-positioned; adjust size and vertical position to match
   taller input field (field top ≈ 0, input min-height 72px → centre ~36px) */
.icon {
    width: 44px;
    height: 44px;
    top: 14px;   /* re-centre in 72px input: (72-44)/2 = 14 */
}

/* ── Login panel ─────────────────────────────────────────────────
   Fixed 900×900 px in LoginRegisterScreenStyle.uss. With larger fonts
   the content overflows; switch to auto-height with generous min. */
.login__panel-background {
    width: 1100px;
    height: auto;
    min-height: 960px;
}

#MainPanelContent {
    height: auto;
    padding-left: 10%;
    padding-right: 10%;
}

/* ── Suppress all hover effects ──────────────────────────────────
   No mouse cursor in VR — hover states are confusing artefacts */
.button:hover:enabled {
    background-color: var(--color-button-bg);
}
.button-blue:hover:enabled {
    background-color: var(--color-button-primary-bg);
}
.button-orange:hover:enabled {
    background-color: var(--color-button-accent-bg);
}
.quit-button:hover {
    -unity-background-image-tint-color: initial;
}
.dsgvo-toggle:hover {
    border-color: var(--color-border);
}
```

---

#### `Platform_Tablet.uss` — touch screen (Android tablet, no headset)

**Rationale**: Apple HIG mandates 44 pt (≈ 44–88 px depending on DPI) and Google Material 48 dp minimum touch targets. The current base `.button` computes to ~46 px effective height (22 px font + 2×12 px padding) — already near the minimum. The critical failures are `.dsgvo-toggle` (24×24 px — far below any touch guideline) and `.icon` (30×30 px). Font sizes need a small bump for comfortable tablet reading at 40–60 cm.

**New file**: `Assets/VR_Koni/UI/Styles/Platform_Tablet.uss`

```css
/* ═══════════════════════════════════════════════════════════════
   Platform_Tablet.uss — applied on Android/iOS without XR (tablet).
   Goals: meet 44–52 px minimum touch target, slightly larger fonts
   for tablet reading distance (~50 cm), no hover cursor artefacts.
   ═══════════════════════════════════════════════════════════════ */

:root {
    /* ── Font scale (+10 %) ──────────────────────────────────────
       xs 16→18  s 18→20  m 22→24
       Larger sizes unchanged — titles already read well at tablet distance */
    --font-size-xs: 18px;
    --font-size-s:  20px;
    --font-size-m:  24px;
}

/* ── Buttons ─────────────────────────────────────────────────────
   Add min-height to guarantee Apple HIG / Material minimum.
   Padding already scales from --space-s / --space-m (unchanged). */
.button {
    min-height: 52px;
}

/* ── Sidebar navigation buttons ──────────────────────────────────
   60px base is already above 44pt minimum; nudge to 68px for comfort */
.button-sidebar {
    height: 68px;
    min-height: 68px;
}

/* ── Input fields ────────────────────────────────────────────────
   Add min-height to ensure comfortable tap target on text fields */
.unity-base-text-field__input {
    min-height: 52px;
    padding: 14px 16px;
}

/* ── DSGVO checkbox ──────────────────────────────────────────────
   24×24 px is critically small for a touch target. Expand to 40×40. */
.dsgvo-toggle {
    width: 40px;
    height: 40px;
}

/* ── Password eye-icon ───────────────────────────────────────────
   30×30 px → 40×40 px; re-centre in taller input (52px: (52-40)/2 = 6) */
.icon {
    width: 40px;
    height: 40px;
    top: 6px;
}

/* ── Remove cursor: url() overrides ─────────────────────────────
   Custom cursor PNGs do not apply on touch screens; remove to avoid
   potential runtime warnings on Android */
.button {
    cursor: initial;
}
.unity-toggle__text,
.unity-toggle__input {
    cursor: initial;
}
```

---

### 8.4 Assign USS assets in Inspector

`UIPanelSettingsSwitcher` gains two `[SerializeField]` slots (added in 8.2). Assign them on the active UI objects used by the current baseline:

| UI object / asset | `vrStyleOverride` | `tabletStyleOverride` |
|--------|------------------|-----------------------|
| Scene-resident `LoginRegister` `UIDocument` in `ConsultationRoom` | `Platform_VR.uss` | `Platform_Tablet.uss` |
| Scene-resident `MainMenu` `UIDocument` in `ConsultationRoom` | `Platform_VR.uss` | `Platform_Tablet.uss` |
| `ResultScreen.prefab` | `Platform_VR.uss` | *(leave empty — result screen not used on tablet)* |

If the scene-resident Login/MainMenu objects are prefab instances, assign the overrides in the prefab asset so the scene inherits them. If they are plain scene objects, assign them directly in the scene Inspector.

Both override files live in `Assets/VR_Koni/UI/Styles/` so they are shared across all screens. No per-screen duplication.

---

### 8.5 UXML variants — decision point

**If layout is cosmetic only** (same panel structure, just different sizes): the USS approach in 8.3 is sufficient. Stop here.

**If layout is structurally different** (e.g. Quest login has no registration link because accounts are managed on PC; or Quest main menu has no Statistics tab; or Quest shows a full-screen patient selection instead of a sidebar layout): create platform-specific UXML files.

Steps for structural UXML variants:

1. Duplicate the UXML:
   - `LoginRegisterScreen.uxml` → `LoginRegisterScreen_2D.uxml` (rename existing) + `LoginRegisterScreen_VR.uxml` (new)
   - Same for `MainMenuScreen.uxml`

2. Create VR-specific UI document variants:
   - If the scene uses prefab instances, duplicate `LoginRegisterUIDocument.prefab` → `LoginRegisterUIDocument_VR.prefab`
   - In the VR variant's `UIDocument` component, assign the VR UXML
   - Do the same for `MainMenu`
   - If the scene uses plain scene objects instead of prefab instances, duplicate the `UIDocument` GameObjects in the scene and assign the alternate UXML there

3. Extend `ConsultationRoomEntryPoint` to activate the correct Login/MainMenu variant **at scene activation time** based on `IPlatformService.Platform`:

```csharp
[SerializeField] private GameObject loginRegisterUI2D;
[SerializeField] private GameObject loginRegisterUIVr;
[SerializeField] private GameObject mainMenuUI2D;
[SerializeField] private GameObject mainMenuUIVr;

private IPlatformService platformService;

[Inject]
public void Construct(IPlatformService platformService)
{
    this.platformService = platformService;
}

private void ActivateUiVariant(bool isLoggedIn)
{
    loginRegisterUI2D.SetActive(false);
    loginRegisterUIVr.SetActive(false);
    mainMenuUI2D.SetActive(false);
    mainMenuUIVr.SetActive(false);

    // Structural UXML variant is determined when ConsultationRoom becomes active.
    // QuestVr -> always VR variant.
    // Windows PC / PC + Valve Index -> keep 2D ConsultationRoom structure.
    bool useVrVariant = platformService.Platform == PlatformContext.QuestVr;

    GameObject target = (isLoggedIn, useVrVariant) switch
    {
        (false, true)  => loginRegisterUIVr,
        (false, false) => loginRegisterUI2D,
        (true,  true)  => mainMenuUIVr,
        (true,  false) => mainMenuUI2D,
    };

    target.SetActive(true);
    RebindPresentersForActiveDocuments();
}
```

**Do NOT subscribe to `PresenceManager.OnPresenceChanged`** in `ConsultationRoomEntryPoint` just to swap structural Login/MainMenu variants. Here is why:

On **PC + Valve Index** the session flow is:
1. ConsultationRoom scene loads → `ConsultationRoomEntryPoint` activates the 2D variant ✓
2. User clicks "Enter VR" (while sitting at PC, headset not on yet) → `NavigateToOperation()` loads VR scenes
3. User puts on headset and does surgery
4. Surgery done → `NavigateToMainMenu()` → ConsultationRoom scene **fully reloads**
5. ConsultationRoom becomes active again → `ConsultationRoomEntryPoint` activates the 2D variant; `UIPanelSettingsSwitcher` applies screen-space PanelSettings for PC/Valve regardless of headset presence ✓

The scene reload on every operation→menu transition is the natural refresh point. A mid-session structural variant reload in `ConsultationRoomEntryPoint` would destroy the live main menu the moment the user puts on the headset while browsing (e.g. Statistics tab open → headset on → menu rebuilt → back to Home). That is wrong.

The headset fallback image for PC/Valve is separate from the ConsultationRoom UI. Do not use headset presence to rebuild or switch the PC main menu.

---

### 8.6 VrDeviceType extraction (housekeeping)

The `VrDeviceType` enum and controller detection logic are currently duplicated in three places:
- `MainMenuTutorialsView.cs`
- `DynamicGuideImage.cs`
- `OnBoardingView.cs`

Extend `IPlatformService` / `PlatformService` to also expose:
```csharp
VrDeviceType ConnectedHeadset { get; }  // ValveIndex, MetaQuest, MetaQuestPro, Vive, Unknown
```

And move the `InputSystem.devices` iteration into `PlatformService`. Then all three view files just call `platformService.ConnectedHeadset`. This eliminates the duplication.

**Note**: This requires `IPlatformService` to depend on Unity's InputSystem package — keep the interface in a project-specific namespace (not `VR_Koni.Core`) to avoid pulling Unity deps into Core, OR use a separate `IHeadsetService` alongside `IPlatformService`.

---

### 8.7 Hide "Enter VR" button on Tablet

**File**: `Assets/VR_Koni/UI/Views/MainMenu/Scripts/MainMenuScreenManager.cs`

`MainMenuPresenter` already has `IPlatformService` available (add it as a constructor dep if not already there). Expose it via a helper method, or pass platform info through the existing `Construct()` chain.

Simplest: inject `IPlatformService` directly into `MainMenuScreenManager` alongside the existing presenters:

```csharp
[Inject]
public void Construct(MainMenuPresenter mainMenuPresenter, ..., IPlatformService platformService)
{
    ...
    this.platformService = platformService;
}
```

Add a `SetVrButtonVisibility()` method called from `SetupVisualElements()`, following the same pattern as `SetAdminButtonVisibility()`:

```csharp
private void SetVrButtonVisibility()
{
    startVRButton.SetIsVisible(platformService?.IsVrCapable ?? true);
}
```

Call it in `SetupVisualElements()` after `startVRButton` is queried:
```csharp
SetAdminButtonVisibility();
SetStatisticsButtonVisibility();
SetVrButtonVisibility();  // ADD
```

`IsVrCapable` is `true` for `QuestVr` and `PcWithVr`, `false` for `Tablet` — the button disappears entirely on tablet. No error handling needed; the whole "Enter VR" flow simply doesn't exist on that platform.

---

### 8.8 Verification

- Build for Android (Meta Quest): App starts → login screen shows in VR style immediately ✓
- Build for Windows (PC+Valve Index): App starts → login screen shows 2D style → put on headset → VR style applies ✓
- Build for Android (tablet / no XR): App starts → login screen shows 2D/tablet style ✓
- Statistics load correctly on tablet ✓
- "Enter VR" button not visible on tablet ✓
- Font sizes, button sizes match design targets on each platform ✓

---

## Phase 9 — Tests: Presenter Unit Tests + Lifecycle Smoke Tests [~4–5h]

Add presenter unit tests now that presenters are plain C# classes, and add lifecycle smoke tests for the scene/UI flows stabilized in Phase 5.

### 9.0 Setup

Unity Editor: right-click `Assets/VR_Koni/Tests/Editor/` → **Create → Assembly Definition** named `VR_Koni.Tests.Editor`.
In its Inspector:
- Check **Test Assemblies** under Platforms
- Add references: `VR_Koni.UI.Auth`, `VR_Koni.UI.MainMenu.Statistics`, `VR_Koni.UI.MainMenu.Settings`, `VR_Koni.Core`
- Add NSubstitute (or NUnit mock) package via Package Manager if not already present

### 9.1 LoginPresenter tests

**New file**: `Assets/VR_Koni/Tests/Editor/Auth/LoginPresenterTests.cs`

```csharp
using NUnit.Framework;
using NSubstitute;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.UI.Auth;

[TestFixture]
public class LoginPresenterTests
{
    private ISessionService sessionService;
    private INavigationService navigationService;
    private LoginPresenter presenter;

    [SetUp]
    public void SetUp()
    {
        sessionService   = Substitute.For<ISessionService>();
        navigationService = Substitute.For<INavigationService>();
        presenter = new LoginPresenter(sessionService, navigationService);
    }

    [Test]
    public void WhenLoginSucceeds_NavigatesToMainMenu()
    {
        sessionService.LoginAsync("user", "pass")
                      .Returns(System.Threading.Tasks.Task.FromResult(LoginResult.Ok(new User("user", User.UserPrivileges.Participant))));

        var view = Substitute.For<ILoginView>(); // thin interface extracted from LoginView
        presenter.Bind(view);
        view.OnLoginRequested += Raise.Event<System.Action<string, string>>("user", "pass");

        navigationService.Received().NavigateToMainMenu();
    }

    [Test]
    public void WhenLoginFails_ShowsError()
    {
        sessionService.LoginAsync(Arg.Any<string>(), Arg.Any<string>())
                      .Returns(System.Threading.Tasks.Task.FromResult(LoginResult.Fail("Invalid credentials")));

        var view = Substitute.For<ILoginView>();
        presenter.Bind(view);
        view.OnLoginRequested += Raise.Event<System.Action<string, string>>("user", "wrong");

        view.Received().ShowError(Arg.Any<string>()); // localized string — don't assert exact text
        navigationService.DidNotReceive().NavigateToMainMenu();
    }
}
```

> **Note**: `ILoginView` was extracted in Phase 1.2 and `LoginView` already implements it. `LoginPresenter.Bind()` accepts `ILoginView` — use `Substitute.For<ILoginView>()` directly. No further changes needed.

### 9.2 StatisticsPresenter tests

**New file**: `Assets/VR_Koni/Tests/Editor/Statistics/StatisticsPresenterTests.cs`

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using NSubstitute;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.UI.MainMenu.Statistics;

[TestFixture]
public class StatisticsPresenterTests
{
    [Test]
    public void Bind_WithSurgeries_CallsLoadDataOnView()
    {
        var sessionService   = Substitute.For<ISessionService>();
        var surgeryRepository = Substitute.For<ISurgeryRepository>();
        var view = Substitute.For<IStatisticsView>(); // extracted in Phase 3c.2

        var user = new User("testuser", User.UserPrivileges.Participant);
        sessionService.CurrentUser.Returns(user);

        var surgeries = new List<Surgery> { /* minimal Surgery ctor */ };
        surgeryRepository.GetByUsername("testuser").Returns(surgeries);

        var presenter = new StatisticsPresenter(sessionService, surgeryRepository);
        presenter.Bind(view);

        view.Received().LoadData(surgeries);
    }

    [Test]
    public void Bind_WithNoUser_CallsLoadDataWithEmptyList()
    {
        var sessionService   = Substitute.For<ISessionService>();
        var surgeryRepository = Substitute.For<ISurgeryRepository>();
        var view = Substitute.For<IStatisticsView>();

        sessionService.CurrentUser.Returns((User)null);

        var presenter = new StatisticsPresenter(sessionService, surgeryRepository);
        presenter.Bind(view);

        view.Received().LoadData(Arg.Is<List<Surgery>>(l => l.Count == 0));
        surgeryRepository.DidNotReceive().GetByUsername(Arg.Any<string>());
    }
}
```

### 9.3 SettingsPresenter tests

**New file**: `Assets/VR_Koni/Tests/Editor/Settings/SettingsPresenterTests.cs`

Tests should cover:
- `Bind()` pushes current preferences into view (calls `SetVolume`, `SetHandedness`, `SetMirrorMovement`)
- `HandleVolumeChanged()` saves updated preferences via `IPreferencesRepository.SaveAsync()`
- `Unbind()` detaches all event handlers (verify no calls after unbind)

### 9.4 Lifecycle Play Mode smoke tests

Add Play Mode tests or a small automated smoke-test harness for the lifecycle paths identified in Phase 5:

- existing user -> start operation -> fail -> back to statistics
- existing user -> start operation -> fail -> repeat -> fail -> back to statistics
- existing user -> start with onboarding -> operation -> back to statistics
- new user -> onboarding -> operation -> back to statistics
- completed onboarding user -> operation -> back to statistics
- debug surgery -> result screen -> back to statistics
- headset present/not-present panel switch while main menu is active
- logout after returning from operation

Each smoke test should verify the active scene, visible main-menu view, clickable navigation buttons, selected sidebar state, and absence of duplicate event handling.

### 9.5 Verification

- Run presenter tests: Unity Editor → **Window → General → Test Runner** → Edit Mode → Run All
- Run lifecycle smoke tests: Unity Editor → **Window → General → Test Runner** → Play Mode → Run All
- All tests green ✓
- Presenter tests keep MonoBehaviour dependencies out of presenter code ✓

---

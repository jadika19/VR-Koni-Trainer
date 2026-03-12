# Koni Trainer - Restructuring Analysis & Plan

## Table of Contents

 1. [Current State Assessment](#1-current-state-assessment)
 2. [Identified Issues](#2-identified-issues)
 3. [Proposed Folder Structure](#3-proposed-folder-structure)
 4. [UXML/USS Referencing Strategy](#4-uxmluss-referencing-strategy)
 5. [Assembly Definitions](#5-assembly-definitions)
 6. [Component Roles](#6-component-roles)
 7. [VContainer Integration Plan](#7-vcontainer-integration-plan)
 8. [DataManager Facade Migration](#8-datamanager-facade-migration)
 9. [Data Binding & Event Strategy (UI Toolkit)](#9-data-binding--event-strategy-ui-toolkit)
10. [Repository / Service Layer Design](#10-repository--service-layer-design)
11. [Patient Selection Refactoring](#11-patient-selection-refactoring)
12. [Navigation Architecture](#12-navigation-architecture)
13. [Feature Modules](#13-feature-modules)
14. [Responsive Design Strategy (VR vs 2D)](#14-responsive-design-strategy-vr-vs-2d)
15. [Localization / String Table Strategy](#15-localization--string-table-strategy)
16. [Migration Path](#16-migration-path)

---

## 1. Current State Assessment

### Project Overview

Koni Trainer is a **VR surgical training simulator** (LLETZ/conization procedure) built with Unity 6.3, targeting Meta Quest. It uses UI Toolkit (UXML/USS) for all UI, SQLite for local persistence, and records frame-by-frame surgical motion data for analytics.

### Current Architecture

| Layer             | Pattern                                      | Key Classes                                                                   |
|-------------------|----------------------------------------------|-------------------------------------------------------------------------------|
| Presentation      | UIManager (abstract MonoBehaviour) + IUIView | LoginRegisterScreenManager, MainMenuScreenManager, ResultScreenManager        |
| Application Logic | Singletons, static events                    | ApplicationManager, GameManager, OnBoardingManager                            |
| Data Access       | God-object singleton                         | DataManager (SQLite, users, surgeries, patients, preferences, admin settings) |
| Services          | Static utility + some interfaces             | StatisticsService, IExcelExportService, IUploadOrchestrator                   |
| VR Interaction    | MonoBehaviours on scene GameObjects          | FailureChecker, SDFSling, HapticFeedback                                      |

### What Works Well

- **Export module** (`Export/`) — clean separation with `IExcelExportService`, `IUploadOrchestrator`, `IUploadProvider`, `ExportPresenter`, `ExportViewModel`. This is the most mature module and a model for restructuring.
- **ExportViewModel** already implements `INotifyBindablePropertyChanged` with `[CreateProperty]` — proof that the binding pattern works in this project.
- **ScriptableObject usage** — `PatientSO` is a good pattern for configuration data.
- **UI Toolkit adoption** — token-based design system with Primitives/Semantic layers.
- **Localization** — proper `UnityEngine.Localization` integration throughout UXML.
- **Testing** — existing test infrastructure with mocks (MockExcelExportService, MockUploadOrchestrator).
- **SDF system** — well-contained rendering subsystem.

### Current Navigation Flow

```
Scenes:                          UI Views (within scenes):

VR_WaitingRoom ──────────────── LoginRegisterScreen
  │                                ├── LoginView
  │                                ├── RegisterView
  │                                └── DsgvoView
  │ (after login)
  ├──────────────────────────── MainMenuScreen
  │                                ├── HomeView
  │                                ├── StatisticsView
  │                                │     ├── OverviewSubView
  │                                │     ├── DetailSubView
  │                                │     │     └── DetailsDetailsSubView
  │                                │     ├── TrendSubView
  │                                │     │     └── TrendOutcomeSubView
  │                                │     └── CommonSubViews
  │                                │           ├── DepthSubView
  │                                │           ├── VelocitySubView
  │                                │           └── DeviationSubView
  │                                ├── GuideView
  │                                ├── SettingsView
  │                                ├── TutorialsView
  │                                ├── AdminView
  │                                │     ├── PatientSelectionSubView
  │                                │     ├── DatabaseUploadSubView
  │                                │     └── ExportSubView
  │                                └── AboutSubView
  │                                      ├── KoniInfoView
  │                                      ├── KoniLicenseView
  │                                      └── ExternLicenseView
  │
VR_MainScene + VR_OperationRoom ── (VR surgery, no UI Toolkit screens)
  │                                  ResultScreen
  │                                    ├── SuccessView
  │                                    └── LooseView
  │
VR_HeadsetCalibration ──────── HeightAdjustmentScreen
```

### How Scene Navigation Currently Works

`ApplicationManager` is a singleton MonoBehaviour with `DontDestroyOnLoad`. Scene transitions use coroutines:

```csharp
// Single scene load (replaces everything)
SceneHelper.LoadScene("VR_WaitingRoom", mode: LoadSceneMode.Single);

// Multi-scene load for VR operation
yield return SceneHelper.LoadScene("VR_MainScene", mode: LoadSceneMode.Single);
yield return SceneHelper.LoadScene("VR_OperationRoom");  // additive

// Inter-scene data passing uses static properties:
MainMenuScreenManager.NextViewToSelect = MainMenuView.Statistics;
```

### How UI Navigation Currently Works

Within a scene, all views exist in a single UXML document. Navigation = toggling visibility:

```csharp
// MainMenuScreenManager.SwitchToView():
foreach (IMainMenuView view in allViews)
    view.RootElement.SetIsVisible(false);   // hide all
selectedView.RootElement.SetIsVisible(true); // show one
```

Views are plain C# objects (not MonoBehaviours), instantiated directly:

```csharp
private readonly MainMenuHomeView homeView = new();
private readonly MainMenuStatisticsView statisticsView = new();
```

Buttons route to views via `RegisterCallback`:

```csharp
switchHomeViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, homeView);
```

### Current Static Events Inventory

| Class                      | Event                     | Type                     | Purpose                       |
|----------------------------|---------------------------|--------------------------|-------------------------------|
| `ApplicationManager`         | `OnLoginStateChanged`       | `event LoginHandler(bool)` | Login/logout notification     |
| `ApplicationManager`         | `OnSwitchToLoginOrMainMenu` | `event Action`             | Scene transition notification |
| `LoginRegisterScreenManager` | `PrivacyPolicyIsOpen`       | `Action<bool>`             | Toggle DSGVO view visibility  |
| `LoginRegisterScreenManager` | `LoginScreenSelected`       | `Action<bool>`             | Toggle login vs register view |
| `GameManager`                | `OnRestartOperation`        | `event Action`             | Restart VR operation          |
| `PresenceManager`            | `OnPresenceChanged`         | `event Action<bool>`       | VR headset on/off             |

### Editor/Scene Dependencies (Invisible in Code)

Scripts are attached to GameObjects in scenes via the Unity Inspector. These dependencies are serialized in `.unity` scene files, not visible in C# code. This means:

- **UIDocument** references to UXML assets are set in the Inspector
- **MonoBehaviour** field references (e.g., `[SerializeField] Transform target`) are scene-wired
- **Component relationships** (FailureChecker → SDFSling) may be wired via Inspector, not `GetComponent`

VContainer handles this with `RegisterComponentInHierarchy<T>()` (auto-finds in scene) or `RegisterComponent(myRef)` (inspector-wired to the LifetimeScope MonoBehaviour). See [Section 7](#7-vcontainer-integration-plan).

---

## 2. Identified Issues

### 2.1 Architectural Issues

#### DataManager is a God Object

`DataManager.cs` handles: SQLite connection, schema migration, user CRUD, surgery CRUD, patient loading, preferences, admin settings, password hashing delegation, and session state (current user, selected patient). This violates SRP and makes testing nearly impossible.

#### Singleton Coupling Everywhere

All managers use the static `Instance` pattern. No constructor injection, no interfaces on managers — classes are tightly coupled to concrete implementations.

#### No Assembly Definitions for Core Code

Only `GraphAssembly` and `QuickOutline` have `.asmdef` files. All other code compiles into `Assembly-CSharp`, preventing compile-time dependency enforcement, parallel compilation, and clear module boundaries.

#### Mixed Responsibilities in Screen Managers

Screen managers (e.g., `MainMenuScreenManager`) handle both UI wiring **and** business logic (data fetching, navigation decisions, formatting). No ViewModel or Presenter layer between data and view for most screens.

#### Static Events for Cross-Cutting Concerns

Static events create hidden dependencies and make the event flow hard to trace. No way to scope event lifetimes to scenes.

#### Patient Selection Has No Events or Localization

`PatientSelectionSubView` writes directly to `DataManager.Instance.SetSelectedPatient()`. No event fires when the patient changes. Other systems poll `DataManager.Instance.selectedPatient`. Patient fields (Name, MedicalHistory, etc.) are hardcoded strings on the ScriptableObject — not localized.

### 2.2 UI/UX Issues

#### No Responsive Design

Same UXML/USS serves VR and 2D. No adaptive layout for hit targets, font sizes, layout density, or input feedback.

#### Deep View Hierarchy

Statistics path is 5 levels deep. In VR, deep navigation is disorienting.

#### No Panel/World-Space Abstraction

UI documents are placed in scenes directly. No abstraction layer to switch between world-space VR panels and screen-space 2D overlays.

### 2.3 Code Organization Issues

#### Inconsistent Namespace Usage

Mix of `VR_Koni`, `VR_Koni.UI.Views.MainMenu.Scripts`, and no namespace.

#### Feature Code Scattered

Example: "Export" feature touches `Export/`, `UI/Views/MainMenu/SubViews/Admin/`, `Scripts/Services/`.

---

## 3. Proposed Folder Structure

### Design Principles

1. **Feature-first** — group by domain feature, not by technical layer
2. **Assembly-definition-enforced boundaries** — each major module gets an `.asmdef`
3. **Dependency rule** — features depend on Core, never on each other directly
4. **VContainer scoping** — each feature registers its own services in a `LifetimeScope`
5. **UXML co-located with feature** — view code and UXML/USS in the same folder

### Proposed Structure

**Feature folder convention:** Each feature has `Data/` (services, repositories) and `Views/` (UXML, View.cs) sub-folders, with presenters, viewmodels, scope, and asmdef at the feature root. Exception: features with ~3 files stay flat (no sub-folders). Sub-folders are only created when 3+ files share a distinct concern.

```
Assets/KoniTrainer/
│
├── Core/                                    ← KoniTrainer.Core.asmdef
│   ├── Domain/
│   │   ├── Models/
│   │   │   ├── User.cs
│   │   │   ├── Surgery.cs
│   │   │   ├── PatientSO.cs
│   │   │   ├── UserPreferences.cs
│   │   │   └── AdminOperationSettings.cs
│   │   ├── Enums/
│   │   │   ├── GameState.cs
│   │   │   ├── UserPrivilege.cs
│   │   │   ├── LoseCriteria.cs
│   │   │   └── PatientDifficulty.cs
│   │   └── Events/                          ← MessagePipe message structs
│   │       ├── LoginStateChanged.cs
│   │       ├── GameStateChanged.cs
│   │       ├── PatientSelected.cs           ← NEW
│   │       └── OperationCompleted.cs
│   │
│   ├── Repositories/                        ← interfaces only
│   │   ├── IUserRepository.cs
│   │   ├── ISurgeryRepository.cs
│   │   ├── IPatientRepository.cs
│   │   ├── IPreferencesRepository.cs
│   │   └── IAdminSettingsRepository.cs
│   │
│   ├── Services/                            ← interfaces only
│   │   ├── ISessionService.cs
│   │   ├── INavigationService.cs
│   │   ├── IPatientSelectionService.cs      ← NEW
│   │   └── IStatisticsService.cs
│   │
│   ├── UI/
│   │   ├── Base/
│   │   │   ├── IView.cs
│   │   │   ├── ViewBase.cs                  ← see Section 9 for binding integration
│   │   │   └── IPresenter.cs
│   │   ├── Components/                      ← reusable UI components (VisualElement subclasses)
│   │   │   ├── Dialog/
│   │   │   │   ├── Dialog.cs
│   │   │   │   ├── DialogBuilder.cs
│   │   │   │   └── Dialog.uxml
│   │   │   ├── Charts/
│   │   │   │   ├── Chart.cs
│   │   │   │   ├── LineChart.cs
│   │   │   │   ├── PieChart.cs
│   │   │   │   └── Chart.uxml
│   │   │   ├── Gallery/
│   │   │   │   └── ImageGallery.cs
│   │   │   └── PatientCard/                 ← NEW: extracted, reusable
│   │   │       ├── PatientCard.cs
│   │   │       └── PatientCard.uxml
│   │   ├── Styles/                          ← shared design system
│   │   │   ├── Tokens/
│   │   │   │   ├── Primitives/
│   │   │   │   │   ├── Palette.uss
│   │   │   │   │   ├── Spacing.uss
│   │   │   │   │   └── Type.uss
│   │   │   │   ├── Semantic/
│   │   │   │   │   └── Layout.uss
│   │   │   │   ├── Dark.uss
│   │   │   │   └── Regular.uss
│   │   │   ├── Components/                  ← Button.uss, Toggle.uss, etc.
│   │   │   ├── Layout/                      ← Grid, Container
│   │   │   ├── VR/                          ← VR-specific overrides (see Section 14)
│   │   │   │   ├── VR_HitTargets.uss
│   │   │   │   ├── VR_Typography.uss
│   │   │   │   └── VR_Spacing.uss
│   │   │   ├── KoniStyles.uss               ← aggregator: @imports all tokens + VR
│   │   │   └── Screen.uss
│   │   └── Responsive/
│   │       ├── InputModeDetector.cs
│   │       └── ResponsiveStyleApplier.cs
│   │
│   ├── Localization/                        ← Common string table
│   │   └── Common.asset                     ← shared keys: OK, Cancel, Back, etc.
│   │
│   │
│   ├── Infrastructure/
│   │   ├── Database/
│   │   │   ├── SQLiteConnection.cs
│   │   │   └── DatabaseMigrator.cs
│   │   └── Constants/
│   │       └── ProjectConstants.cs
│   │
│   └── KoniTrainer.Core.asmdef
│
├── Features/
│   │
│   ├── Authentication/                       ← KoniTrainer.Authentication.asmdef
│   │   ├── Data/
│   │   │   ├── AuthenticationService.cs
│   │   │   └── SqliteUserRepository.cs
│   │   ├── Views/
│   │   │   ├── LoginView.cs
│   │   │   ├── RegisterView.cs
│   │   │   ├── DsgvoView.cs
│   │   │   ├── LoginRegisterScreen.uxml
│   │   │   ├── LoginView.uxml
│   │   │   ├── RegisterView.uxml
│   │   │   ├── DsgvoView.uxml
│   │   │   └── LoginRegister.uss            ← feature-specific styles
│   │   ├── LoginPresenter.cs                 ← at feature root
│   │   ├── RegisterPresenter.cs              ← at feature root
│   │   ├── AuthenticationScope.cs            ← LifetimeScope at feature root
│   │   └── KoniTrainer.Authentication.asmdef
│   │
│   ├── MainMenu/                             ← KoniTrainer.MainMenu.asmdef
│   │   ├── Views/
│   │   │   ├── MainMenuView.cs              ← MonoBehaviour on scene GameObject
│   │   │   └── MainMenuScreen.uxml
│   │   ├── SubFeatures/
│   │   │   ├── Home/                        ← flat: presenter + view + uxml
│   │   │   │   ├── HomePresenter.cs
│   │   │   │   ├── HomeView.cs
│   │   │   │   └── HomeView.uxml
│   │   │   ├── Settings/
│   │   │   │   ├── SettingsPresenter.cs
│   │   │   │   ├── SettingsView.cs
│   │   │   │   └── SettingsView.uxml
│   │   │   ├── Guide/
│   │   │   ├── Tutorials/
│   │   │   └── About/
│   │   ├── MainMenuPresenter.cs              ← at feature root
│   │   ├── MainMenuNavigator.cs              ← at feature root
│   │   ├── MainMenuScope.cs                  ← LifetimeScope at feature root
│   │   └── KoniTrainer.MainMenu.asmdef
│   │
│   ├── PatientSelection/                     ← KoniTrainer.PatientSelection.asmdef (NEW)
│   │   ├── Data/
│   │   │   ├── PatientSelectionService.cs    ← implements IPatientSelectionService
│   │   │   └── ResourcePatientRepository.cs  ← implements IPatientRepository
│   │   ├── Views/
│   │   │   ├── PatientSelectionView.cs
│   │   │   ├── PatientSelectionView.uxml
│   │   │   └── PatientDetailPanel.uxml
│   │   ├── PatientSelectionPresenter.cs      ← at feature root
│   │   ├── PatientSelectionViewModel.cs      ← at feature root
│   │   ├── PatientSelectionScope.cs          ← LifetimeScope at feature root
│   │   └── KoniTrainer.PatientSelection.asmdef
│   │
│   ├── Statistics/                           ← KoniTrainer.Statistics.asmdef
│   │   ├── Data/
│   │   │   └── StatisticsService.cs
│   │   ├── Views/
│   │   │   ├── StatisticsView.uxml
│   │   │   ├── OverviewView.cs / .uxml
│   │   │   ├── DetailView.cs / .uxml
│   │   │   └── TrendView.cs / .uxml
│   │   ├── StatisticsOverviewPresenter.cs    ← at feature root
│   │   ├── StatisticsDetailPresenter.cs      ← at feature root
│   │   ├── StatisticsTrendPresenter.cs       ← at feature root
│   │   ├── StatisticsNavigator.cs            ← at feature root
│   │   ├── StatisticsScope.cs                ← LifetimeScope at feature root
│   │   └── KoniTrainer.Statistics.asmdef
│   │
│   ├── Operation/                            ← KoniTrainer.Operation.asmdef
│   │   ├── Data/
│   │   │   ├── OperationService.cs
│   │   │   ├── FailureEvaluator.cs
│   │   │   ├── SqliteSurgeryRepository.cs
│   │   │   ├── SurgeryRecorder.cs
│   │   │   └── SurgeryDataSerializer.cs
│   │   ├── Views/
│   │   │   ├── ResultView.cs
│   │   │   └── ResultScreen.uxml
│   │   ├── VR/                              ← scene MonoBehaviours (3+ files, distinct concern)
│   │   │   ├── SDFSling.cs
│   │   │   ├── HoseController.cs
│   │   │   ├── HapticFeedback.cs
│   │   │   ├── FailureChecker.cs
│   │   │   ├── RadialMenu/
│   │   │   └── Clock.cs
│   │   ├── SDF/                             ← rendering subsystem (3+ files, distinct concern)
│   │   │   ├── SDFShapes.cs
│   │   │   ├── SDFTextureGenerator.cs
│   │   │   └── RayMarchHelper.cs
│   │   ├── ResultScreenPresenter.cs          ← at feature root
│   │   ├── OperationScope.cs                 ← LifetimeScope at feature root
│   │   └── KoniTrainer.Operation.asmdef
│   │
│   ├── Export/                               ← KoniTrainer.Export.asmdef
│   │   ├── Data/
│   │   │   ├── IExcelExportService.cs
│   │   │   ├── ExcelExportService.cs
│   │   │   ├── IUploadOrchestrator.cs
│   │   │   ├── UploadOrchestrator.cs
│   │   │   ├── IUploadProvider.cs
│   │   │   └── NextcloudPublicShareProvider.cs
│   │   ├── Views/
│   │   │   └── ExportView.uxml
│   │   ├── ExportPresenter.cs                ← at feature root
│   │   ├── ExportViewModel.cs                ← at feature root
│   │   ├── ExportScope.cs                    ← LifetimeScope at feature root
│   │   └── KoniTrainer.Export.asmdef
│   │
│   ├── Admin/                                ← KoniTrainer.Admin.asmdef
│   │   ├── Data/
│   │   │   ├── AdminSettingsService.cs
│   │   │   └── SqliteAdminSettingsRepository.cs
│   │   ├── Views/
│   │   │   └── AdminView.uxml
│   │   ├── AdminPresenter.cs                 ← at feature root
│   │   ├── AdminScope.cs                     ← LifetimeScope at feature root
│   │   └── KoniTrainer.Admin.asmdef
│   │
│   ├── OnBoarding/                           ← KoniTrainer.OnBoarding.asmdef
│   │   ├── Data/
│   │   │   └── OnBoardingService.cs
│   │   ├── Views/
│   │   │   ├── OnBoardingView.cs
│   │   │   ├── OnBoardingScreen.uxml
│   │   │   └── Callout.cs
│   │   ├── OnBoardingScope.cs                ← LifetimeScope at feature root
│   │   └── KoniTrainer.OnBoarding.asmdef
│   │
│   └── Calibration/                          ← KoniTrainer.Calibration.asmdef (flat: ~4 files)
│       ├── CalibrationService.cs
│       ├── HeightAdjustmentView.cs
│       ├── CalibrationScope.cs
│       └── KoniTrainer.Calibration.asmdef
│
├── Platform/                                 ← KoniTrainer.Platform.asmdef
│   ├── VR/
│   │   ├── PresenceManager.cs
│   │   ├── FoveationController.cs
│   │   ├── QuestRefreshRateController.cs
│   │   ├── SpaceWarpController.cs
│   │   ├── TeleportPlayer.cs
│   │   └── HandednessHandler.cs
│   ├── Input/
│   │   ├── OperationInputActions.cs
│   │   └── OperationInputActions.inputactions
│   └── KoniTrainer.Platform.asmdef
│
├── ThirdParty/
│   ├── QuickOutline/                         ← keeps existing QuickOutline.asmdef
│   └── EPPlus/
│
├── Scenes/
│   ├── VR_MainScene.unity
│   ├── VR_WaitingRoom.unity
│   ├── VR_OperationRoom.unity
│   ├── VR_HeadsetCalibration.unity
│   └── Debug/
│
├── Resources/
│   └── Patients/                             ← PatientSO instances
│
├── Localization/
│
├── Art/
│   ├── Shaders/
│   ├── Materials/
│   ├── Textures/
│   ├── Models/
│   ├── Audio/
│   └── Backgrounds/
│
└── Settings/
```

---

## 4. UXML/USS Referencing Strategy

### Where Do UXML Files Live?

**Rule: UXML files live in the feature's** `Views/` **folder, next to the C# view code.**

```
Features/Authentication/Views/
    ├── LoginView.cs          ← C# code
    ├── LoginView.uxml        ← UXML template (same folder)
    └── LoginRegisterScreen.uxml
```

### Use Relative Paths, Not `project://database/` URIs

The project currently has **two styles mixed** — hand-written UXML uses clean relative paths, while UI Builder-generated UXML uses verbose `project://database/` URIs with GUIDs:

```xml
<!-- Hand-written (GOOD — already used in AboutSubView.uxml, MainMenuAdminView.uxml, etc.) -->
<Style src="../Styles/AboutSubView.uss" />
<ui:Template name="exportSubView" src="../SubViews/Export/UXML/ExportSubView.uxml" />

<!-- UI Builder-generated (AVOID) -->
<ui:Template name="Lesson_Chair" src="project://database/Assets/VR_Koni/OnBoarding/UI/Views/
  OnBoardingView/SubViews/Lesson_Chair.uxml?fileID=9197481963319205126
  &guid=4d855cfececc89b449272b5bb2db736b&type=3#Lesson_Chair"/>
```

**Convention: Always use relative paths.** Reasons:

1. **Readable in code review** — relative paths are human-parsable in git diffs. The `project://database/` URIs with GUIDs are noise.
2. **Feature co-location makes paths short** — with the proposed folder structure, sibling references are just filenames.
3. **The GUID in** `project://database/` **URIs is misleading** — Unity's UXML importer resolves by the path portion, not the GUID. So you get ugly strings that still break if you move files. It's the worst of both worlds.
4. **Relative paths survive bulk moves** — moving an entire feature folder preserves all internal references. Only external references (to `Core/UI/Styles/`) need updating.

### Reference Patterns

#### Same folder — just the filename

```xml
<!-- Features/Authentication/Views/LoginRegisterScreen.uxml -->
<ui:Template name="LoginView" src="LoginView.uxml" />
<ui:Template name="RegisterView" src="RegisterView.uxml" />
<ui:Template name="DsgvoView" src="DsgvoView.uxml" />
```

#### Sibling/child folder — short relative path

```xml
<!-- Features/MainMenu/Views/MainMenuScreen.uxml -->
<ui:Template name="HomeView" src="../SubFeatures/Home/HomeView.uxml" />
<ui:Template name="SettingsView" src="../SubFeatures/Settings/SettingsView.uxml" />
```

#### Shared Core styles — use the KoniStyles.uss aggregator

Instead of referencing 10+ individual USS files from Core with deep relative paths like `../../../Core/UI/Styles/Tokens/Primitives/Palette.uss`, use a **single aggregator USS** file:

```xml
<!-- Any feature UXML — one import for all shared styles -->
<Style src="../../../Core/UI/Styles/KoniStyles.uss" />
```

Where `Core/UI/Styles/KoniStyles.uss` contains:

```css
/* KoniStyles.uss — single entry point for the entire design system */
@import url("Tokens/Primitives/Palette.uss");
@import url("Tokens/Primitives/Spacing.uss");
@import url("Tokens/Primitives/Type.uss");
@import url("Tokens/Semantic/Layout.uss");
@import url("Tokens/Dark.uss");
@import url("Tokens/Regular.uss");
@import url("Components/Button.uss");
@import url("Components/Toggle.uss");
@import url("Components/TextField.uss");
@import url("Components/Slider.uss");
@import url("Components/Dropdown.uss");
@import url("Layout/Columns.uss");
@import url("Layout/Container.uss");
@import url("VR/VR_HitTargets.uss");
@import url("VR/VR_Typography.uss");
@import url("VR/VR_Spacing.uss");
@import url("Screen.uss");
```

The `@import url()` paths inside USS are relative to the USS file itself, so they stay short and clean. Feature UXML only needs the one `<Style src="...KoniStyles.uss" />` line.

#### Feature-specific USS — in the Views/ folder

```xml
<!-- Features/Authentication/Views/LoginRegisterScreen.uxml -->
<Style src="../../../Core/UI/Styles/KoniStyles.uss" />  <!-- shared -->
<Style src="LoginRegister.uss" />                         <!-- feature-specific, same folder -->
```

### Dealing with UI Builder

UI Builder will rewrite `src` attributes to `project://database/` format when you save. Mitigations:

1. **Prefer text editor for UXML authoring** — use UI Builder for visual preview only, avoid re-saving from it.
2. **Clean up after UI Builder edits** — search-and-replace `project://database/Assets/KoniTrainer/` with the appropriate relative path before committing.
3. **Optional: Git pre-commit hook** — a script that normalizes `src` attributes back to relative paths:

```bash
#!/bin/bash
# .git/hooks/pre-commit (or husky equivalent)
# Normalize UI Builder project:// URIs to relative paths in staged UXML files
staged_uxml=$(git diff --cached --name-only --diff-filter=ACM | grep '\.uxml$')
for file in $staged_uxml; do
    if grep -q 'project://database/' "$file"; then
        echo "WARNING: $file contains project:// URIs. Please convert to relative paths."
        exit 1
    fi
done
```

This rejects commits containing `project://database/` URIs, forcing developers to clean them up.

### How UIDocument References Work (Inspector)

The `UIDocument` MonoBehaviour on scene GameObjects has a serialized `VisualTreeAsset` field (the root UXML). This is set in the Inspector by dragging the UXML asset. It uses Unity's **GUID-based asset reference system** (stored in the `.unity` scene file), which is independent of `src` attributes inside UXML.

Moving UXML files via the Unity Editor preserves the GUID, so `UIDocument` Inspector references do not break. This is separate from the `src` path convention inside UXML files.

### Replacing Resources.Load for PatientCard

`PatientCard` currently loads its UXML via `Resources.Load<VisualTreeAsset>("UI/Patients/PatientCard")`. Replace with a serialized field or VContainer injection:

```csharp
// Before:
VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>("UI/Patients/PatientCard");

// After: inject the asset via VContainer
public class PatientCard : VisualElement
{
    static VisualTreeAsset s_Template;

    // Called once from the Presenter, which gets the asset from VContainer
    public static void SetTemplate(VisualTreeAsset template) => s_Template = template;

    public PatientCard()
    {
        s_Template.CloneTree(this);
    }
}
```

Or simply pass the `VisualTreeAsset` into the constructor from the Presenter.

### Shared USS Stays in Core

Feature-specific USS is rare. Most styling uses the shared design tokens via `KoniStyles.uss`. Keep the token/component USS in `Core/UI/Styles/`. Features only have feature-specific USS if they have unique components (e.g., `LoginRegister.uss` for login-specific styling).

---

## 5. Assembly Definitions

### Complete List

| Assembly                     | Path                                                          | References                                                    | Purpose                                                       |
|------------------------------|---------------------------------------------------------------|---------------------------------------------------------------|---------------------------------------------------------------|
| `KoniTrainer.Core`             | `Core/KoniTrainer.Core.asmdef`                                  | VContainer, MessagePipe, Unity.Localization, Unity.Properties | Domain models, interfaces, base classes, shared UI components |
| `KoniTrainer.Platform`         | `Platform/KoniTrainer.Platform.asmdef`                          | Core, Unity.XR, Unity.InputSystem                             | VR/XR-specific code, input actions                            |
| `KoniTrainer.Authentication`   | `Features/Authentication/KoniTrainer.Authentication.asmdef`     | Core                                                          | Login, registration                                           |
| `KoniTrainer.MainMenu`         | `Features/MainMenu/KoniTrainer.MainMenu.asmdef`                 | Core                                                          | Main menu hub, tab navigation                                 |
| `KoniTrainer.PatientSelection` | `Features/PatientSelection/KoniTrainer.PatientSelection.asmdef` | Core                                                          | Patient browsing, selection, detail display                   |
| `KoniTrainer.Statistics`       | `Features/Statistics/KoniTrainer.Statistics.asmdef`             | Core                                                          | Surgery analytics                                             |
| `KoniTrainer.Operation`        | `Features/Operation/KoniTrainer.Operation.asmdef`               | Core, Platform                                                | VR surgery, SDF, failure checking, recording                  |
| `KoniTrainer.Export`           | `Features/Export/KoniTrainer.Export.asmdef`                     | Core, EPPlus                                                  | Excel export, upload                                          |
| `KoniTrainer.Admin`            | `Features/Admin/KoniTrainer.Admin.asmdef`                       | Core, Export, PatientSelection                                | Admin settings, DB management                                 |
| `KoniTrainer.OnBoarding`       | `Features/OnBoarding/KoniTrainer.OnBoarding.asmdef`             | Core, Operation                                               | Tutorial system                                               |
| `KoniTrainer.Calibration`      | `Features/Calibration/KoniTrainer.Calibration.asmdef`           | Core, Platform                                                | Height calibration                                            |
| `KoniTrainer.Tests`            | `Tests/KoniTrainer.Tests.asmdef`                                | Core, all feature assemblies                                  | Editor + play mode tests                                      |
|                              |                                                               |                                                               |                                                               |

### Dependency Graph

```
                    ThirdParty (QuickOutline, EPPlus)
                         ↑ (no deps on project code)

                    KoniTrainer.Core
                         ↑
         ┌───────────────┼───────────────────────────────┐
         │               │                               │
    Platform      ┌──────┴────────┐              ┌───────┴───────┐
         ↑        │               │              │               │
         │   Authentication  MainMenu      PatientSelection  Statistics
         │                                       │
         ├──── Operation                    ┌────┘
         │        ↑                         │
         │   OnBoarding               Admin ──→ Export
         │
    Calibration
```

### Example .asmdef File

```json
{
    "name": "KoniTrainer.Authentication",
    "rootNamespace": "KoniTrainer.Authentication",
    "references": [
        "KoniTrainer.Core",
        "VContainer",
        "MessagePipe"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

---

## 6. Component Roles

Each feature is composed from a small set of file types. Their roles are precisely defined to enforce separation of concerns.

| Role                                                                                                                                                                                                                                                                                                        | Type                                         | Location     | Description                                                                                                                                                                                                                                                                                                 |
|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------|--------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Scope**                                                                                                                                                                                                                                                                                                       | `LifetimeScope` (MonoBehaviour)                | Feature root | Composition root. Registers all dependencies for the feature. One per feature or scene. Attached to a GameObject in the scene.                                                                                                                                                                              |
| **Presenter**                                                                                                                                                                                                                                                                                                   | Plain C# class                               | Feature root | Mediates between View and Data layers. Wires button callbacks, sets up data bindings, calls services. Created by VContainer (`Register<T>`). Implements `IStartable` and/or `IDisposable`. Testable without GameObjects.                                                                                          |
| **View**                                                                                                                                                                                                                                                                                                        | MonoBehaviour (`ViewBase`) or plain C# (`IView`) | `Views/`       | Owns the `VisualElement` tree. **MonoBehaviour View** (`ViewBase`): used for screens that have their own `UIDocument`. **Plain C# View** (`IView`): used for sub-views that receive a `VisualElement` from a parent. Contains no business logic — only element queries and visual state. Receives its Presenter via `[Inject]`. |
| **ViewModel**                                                                                                                                                                                                                                                                                                   | Plain C# with `INotifyBindablePropertyChanged` | Feature root | Optional. Only created when a feature has complex bindable display state (multiple properties updating the UI reactively). Lives next to its Presenter. Uses `[CreateProperty]` and `Notify()` pattern.                                                                                                         |
| **Service**                                                                                                                                                                                                                                                                                                     | Plain C#                                     | `Data/`        | Business logic. Injected via its interface (defined in `Core/Services/`). Orchestrates domain operations, publishes events via MessagePipe.                                                                                                                                                                   |
| **Repository**                                                                                                                                                                                                                                                                                                  | Plain C#                                     | `Data/`        | Data access. Implements an interface from `Core/Repositories/`. Handles SQLite queries or `Resources.Load` calls. No business logic.                                                                                                                                                                            |
| Owns the `VisualElement` tree. **MonoBehaviour View** (`ViewBase`): used for screens that have their own `UIDocument`. **Plain C# View** (`IView`): used for sub-views that receive a `VisualElement` from a parent. Contains no business logic — only element queries and visual state. Receives its Presenter via `[Inject]`. |                                              |              |                                                                                                                                                                                                                                                                                                             |

### When to Use Each

```
User clicks button
    → View forwards click to Presenter (via RegisterCallback wired in Presenter)
    → Presenter calls Service method
    → Service performs business logic, updates Repository, publishes event
    → Presenter updates ViewModel (if present) or View directly
    → ViewModel notifies bound VisualElements via INotifyBindablePropertyChanged
```

### When to Skip a Layer

- **No ViewModel** — most features. Only add when you have 3+ properties that update UI reactively (e.g., PatientSelection detail panel, Export progress).
- **No Data/ folder** — if a feature has no services or repositories (e.g., MainMenu is purely navigational). Its presenters consume Core interfaces directly.
- **Flat feature** — if the entire feature is ~3 files (e.g., Calibration), skip Data/ and Views/ sub-folders entirely.

---

## 7. VContainer Integration Plan

### Where Do LifetimeScopes Live in Scenes?

A `LifetimeScope` is a **MonoBehaviour on a GameObject in the scene**. Here's exactly how to wire it up:

#### Step 1: Root Scope (DontDestroyOnLoad)

Create a **preload scene** or a prefab that's loaded first:

```
Scene: Preload (or added to VR_WaitingRoom as entry point)
  └── GameObject: "RootScope"
        └── Component: RootLifetimeScope (MonoBehaviour)
```

```csharp
// Infrastructure/Scopes/RootLifetimeScope.cs  (in Core assembly)
public class RootLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        // Infrastructure
        builder.Register<SQLiteConnection>(Lifetime.Singleton);
        builder.Register<DatabaseMigrator>(Lifetime.Singleton);

        // Repositories
        builder.Register<IUserRepository, SqliteUserRepository>(Lifetime.Singleton);
        builder.Register<ISurgeryRepository, SqliteSurgeryRepository>(Lifetime.Singleton);
        builder.Register<IPatientRepository, ResourcePatientRepository>(Lifetime.Singleton);
        builder.Register<IPreferencesRepository, SqlitePreferencesRepository>(Lifetime.Singleton);
        builder.Register<IAdminSettingsRepository, SqliteAdminSettingsRepository>(Lifetime.Singleton);

        // Services
        builder.Register<ISessionService, SessionService>(Lifetime.Singleton);
        builder.Register<INavigationService, NavigationService>(Lifetime.Singleton);
        builder.Register<IPatientSelectionService, PatientSelectionService>(Lifetime.Singleton);
        builder.Register<InputModeDetector>(Lifetime.Singleton);
        builder.Register<ResponsiveStyleApplier>(Lifetime.Singleton);

        // Messaging (replaces all static events)
        builder.RegisterMessagePipe();  // MessagePipe extension method
        builder.RegisterMessageBroker<LoginStateChanged>(MessagePipeOptions.Default);
        builder.RegisterMessageBroker<GameStateChanged>(MessagePipeOptions.Default);
        builder.RegisterMessageBroker<PatientSelected>(MessagePipeOptions.Default);
        builder.RegisterMessageBroker<OperationCompleted>(MessagePipeOptions.Default);
        builder.RegisterMessageBroker<PresenceChanged>(MessagePipeOptions.Default);
    }
}
```

#### Step 2: Scene Scopes (One Per Scene)

Each scene has exactly **one** LifetimeScope MonoBehaviour that becomes a child of the Root:

```
Scene: VR_WaitingRoom
  └── GameObject: "WaitingRoomScope"
        ├── Component: WaitingRoomScope (LifetimeScope)
        │     parentReference: RootLifetimeScope (auto-found or set in Inspector)
        │
        └── [SerializeField] references to scene MonoBehaviours if needed
```

```csharp
public class WaitingRoomScope : LifetimeScope
{
    // Inspector-wired scene MonoBehaviours
    [SerializeField] UIDocument loginDocument;
    [SerializeField] UIDocument mainMenuDocument;

    protected override void Configure(IContainerBuilder builder)
    {
        // Scene MonoBehaviours (already in scene, need injection)
        builder.RegisterComponent(loginDocument);
        builder.RegisterComponent(mainMenuDocument);

        // Presenters (plain C#, created by VContainer)
        builder.Register<LoginPresenter>(Lifetime.Scoped);
        builder.Register<RegisterPresenter>(Lifetime.Scoped);
        builder.Register<MainMenuPresenter>(Lifetime.Scoped);
        builder.Register<MainMenuNavigator>(Lifetime.Scoped);
        builder.Register<PatientSelectionPresenter>(Lifetime.Scoped);
        builder.Register<PatientSelectionViewModel>(Lifetime.Scoped);
        builder.Register<HomePresenter>(Lifetime.Scoped);
        builder.Register<SettingsPresenter>(Lifetime.Scoped);
        builder.Register<StatisticsOverviewPresenter>(Lifetime.Scoped);
        builder.Register<AdminPresenter>(Lifetime.Scoped);
        builder.Register<ExportPresenter>(Lifetime.Scoped);
        builder.Register<ExportViewModel>(Lifetime.Scoped);
        builder.Register<IExcelExportService, ExcelExportService>(Lifetime.Scoped);
        builder.Register<IUploadOrchestrator, UploadOrchestrator>(Lifetime.Scoped);

        // Entry point — kicks off after all injection
        builder.RegisterEntryPoint<WaitingRoomEntryPoint>();
    }
}
```

#### Step 3: Additive Scene Scopes

For the Operation Room (loaded additively), use `LifetimeScope.EnqueueParent` before loading:

```csharp
// Inside NavigationService.cs
public class NavigationService : INavigationService
{
    readonly LifetimeScope _currentScope;

    public NavigationService(LifetimeScope currentScope)
    {
        _currentScope = currentScope;
    }

    public async void NavigateToOperation(PatientSO patient)
    {
        // Enqueue parent so the OperationRoomScope in the loaded scene
        // automatically becomes a child of RootLifetimeScope
        using (LifetimeScope.EnqueueParent(_currentScope))
        {
            await SceneManager.LoadSceneAsync("VR_MainScene", LoadSceneMode.Single);
        }
        using (LifetimeScope.EnqueueParent(_currentScope))
        {
            await SceneManager.LoadSceneAsync("VR_OperationRoom", LoadSceneMode.Additive);
        }
    }
}
```

```
Scene: VR_OperationRoom
  └── GameObject: "OperationScope"
        ├── Component: OperationRoomScope (LifetimeScope)
        │     (parent auto-set by EnqueueParent)
        └── [SerializeField] references to VR MonoBehaviours
```

```csharp
public class OperationRoomScope : LifetimeScope
{
    // Scene-wired VR MonoBehaviours
    [SerializeField] SDFSling sdfSling;
    [SerializeField] FailureChecker failureChecker;
    [SerializeField] HapticFeedback hapticFeedback;
    [SerializeField] HoseController hoseController;

    protected override void Configure(IContainerBuilder builder)
    {
        // Register existing scene MonoBehaviours for injection
        builder.RegisterComponent(sdfSling);
        builder.RegisterComponent(failureChecker);
        builder.RegisterComponent(hapticFeedback);
        builder.RegisterComponent(hoseController);

        // Pure C# services
        builder.Register<OperationService>(Lifetime.Scoped);
        builder.Register<FailureEvaluator>(Lifetime.Scoped);
        builder.Register<SurgeryRecorder>(Lifetime.Scoped);
        builder.Register<ResultScreenPresenter>(Lifetime.Scoped);

        builder.RegisterEntryPoint<OperationEntryPoint>();
    }
}
```

#### How Injection into Existing MonoBehaviours Works

VContainer calls `[Inject]`-marked methods on MonoBehaviours that are registered via `RegisterComponent` or `RegisterComponentInHierarchy`:

```csharp
// This MonoBehaviour already exists on a scene GameObject
public class FailureChecker : MonoBehaviour
{
    // Old way: DataManager.Instance, GameManager.Instance
    // New way: VContainer injects these
    FailureEvaluator _evaluator;
    IPublisher<GameStateChanged> _gameStatePublisher;

    [Inject]
    public void Construct(
        FailureEvaluator evaluator,
        IPublisher<GameStateChanged> gameStatePublisher)
    {
        _evaluator = evaluator;
        _gameStatePublisher = gameStatePublisher;
    }
}
```

#### Scope Hierarchy Summary

```
RootLifetimeScope (DontDestroyOnLoad)
├── Repositories (Singleton) — IUserRepository, ISurgeryRepository, ...
├── Services (Singleton) — ISessionService, INavigationService, IPatientSelectionService
├── MessagePipe brokers (Singleton)
│
├── WaitingRoomScope (VR_WaitingRoom scene, Scoped)
│   ├── LoginPresenter, RegisterPresenter
│   ├── MainMenuPresenter, MainMenuNavigator
│   ├── PatientSelectionPresenter, PatientSelectionViewModel
│   ├── StatisticsOverviewPresenter, ...
│   ├── AdminPresenter
│   ├── ExportPresenter, ExportViewModel, ExcelExportService
│   └── WaitingRoomEntryPoint
│
├── OperationRoomScope (VR_OperationRoom scene, Scoped)
│   ├── OperationService, FailureEvaluator, SurgeryRecorder
│   ├── SDFSling, FailureChecker, HapticFeedback (scene MonoBehaviours)
│   ├── ResultScreenPresenter
│   └── OperationEntryPoint
│
└── CalibrationScope (VR_HeadsetCalibration scene, Scoped)
    └── CalibrationService
```

---

## 8. DataManager Facade Migration

### The Problem

DataManager is consumed by ~20+ files. We cannot replace all call sites at once. The facade pattern lets us **extract repositories behind the scenes** while `DataManager` keeps working as before.

### Step-by-Step

#### Phase 1a: Create Repository Interfaces + Implementations

Extract code from DataManager into repository classes. Example for users:

```csharp
// Core/Repositories/IUserRepository.cs
namespace KoniTrainer.Core.Repositories
{
    public interface IUserRepository
    {
        User GetById(int id);
        User GetByUsername(string username);
        IReadOnlyList<User> GetAll();
        void Insert(User user);
        void Update(User user);
        void Delete(int id);
        bool UsernameExists(string username);
    }
}

// Features/Authentication/Repositories/SqliteUserRepository.cs
namespace KoniTrainer.Authentication.Repositories
{
    public class SqliteUserRepository : IUserRepository
    {
        readonly SQLiteConnection _connection;

        public SqliteUserRepository(SQLiteConnection connection)
        {
            _connection = connection;
        }

        public User GetByUsername(string username)
        {
            // Move the exact SQL code from DataManager here
            using var con = _connection.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT * FROM users WHERE username = @username";
            // ... (same code that's currently in DataManager)
        }
    }
}
```

#### Phase 1b: DataManager Becomes a Facade

DataManager keeps its `static Instance` API, but internally delegates to repositories:

```csharp
public class DataManager
{
    private static DataManager instance;
    public static DataManager Instance => instance ??= new DataManager();

    // NEW: repository fields
    private IUserRepository _userRepo;
    private ISurgeryRepository _surgeryRepo;
    private IPatientRepository _patientRepo;
    private IPreferencesRepository _prefsRepo;
    private IAdminSettingsRepository _adminRepo;

    // Called once from RootLifetimeScope after container is built
    public void InjectRepositories(
        IUserRepository userRepo,
        ISurgeryRepository surgeryRepo,
        IPatientRepository patientRepo,
        IPreferencesRepository prefsRepo,
        IAdminSettingsRepository adminRepo)
    {
        _userRepo = userRepo;
        _surgeryRepo = surgeryRepo;
        _patientRepo = patientRepo;
        _prefsRepo = prefsRepo;
        _adminRepo = adminRepo;
    }

    // EXISTING API — unchanged signatures, delegates internally
    public User GetUser(string username)
    {
        return _userRepo.GetByUsername(username);
    }

    public void WriteSurgery(Surgery surgery)
    {
        _surgeryRepo.Insert(surgery);
    }

    // ... all other methods delegate similarly
}
```

```csharp
// In RootLifetimeScope.Configure():
builder.RegisterBuildCallback(resolver =>
{
    // Bridge: inject repositories into the legacy facade
    DataManager.Instance.InjectRepositories(
        resolver.Resolve<IUserRepository>(),
        resolver.Resolve<ISurgeryRepository>(),
        resolver.Resolve<IPatientRepository>(),
        resolver.Resolve<IPreferencesRepository>(),
        resolver.Resolve<IAdminSettingsRepository>()
    );
});
```

#### Phase 1c: Migrate Consumers Gradually

For each consumer, switch from `DataManager.Instance.GetUser(...)` to constructor-injected `IUserRepository`:

```csharp
// Before:
public class SomeView
{
    void LoadData()
    {
        var user = DataManager.Instance.GetUser(username);
    }
}

// After:
public class SomePresenter
{
    readonly IUserRepository _userRepo;

    public SomePresenter(IUserRepository userRepo)
    {
        _userRepo = userRepo;
    }

    void LoadData()
    {
        var user = _userRepo.GetByUsername(username);
    }
}
```

#### Phase 1d: Delete DataManager

Once no code references `DataManager.Instance`, delete it entirely.

---

## 9. Data Binding & Event Strategy (UI Toolkit)

### Current State of UI Toolkit Binding in Unity 6

Unity 6 UI Toolkit has **runtime data binding** support. Your `ExportViewModel` already uses it correctly. Here's what works, what doesn't, and what to use:

### What Works

#### `INotifyBindablePropertyChanged` + `[CreateProperty]`

This is the core pattern. Your `ExportViewModel` is already a good example:

```csharp
public class ExportViewModel : INotifyBindablePropertyChanged
{
    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

    [CreateProperty]
    public ExportPhase Phase
    {
        get => _phase;
        private set
        {
            if (_phase == value) return;
            _phase = value;
            Notify();
        }
    }

    void Notify([CallerMemberName] string property = "")
    {
        propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));
    }
}
```

**Requirements:**

- Add `[assembly: Unity.Properties.GeneratePropertyBagsForAssembly]` to each assembly that defines ViewModels
- Every bindable property needs `[CreateProperty]`
- Call `Notify()` in each setter

#### `SetBinding()` in C# — Connect ViewModel to VisualElements

```csharp
// In a Presenter, after setting up the view:
public void Bind(VisualElement root, PatientSelectionViewModel vm)
{
    root.dataSource = vm;

    // One-way binding: ViewModel → Label
    root.Q<Label>("patient-name").SetBinding("text", new DataBinding
    {
        dataSourcePath = new PropertyPath(nameof(vm.SelectedPatientName)),
        bindingMode = BindingMode.ToTarget
    });

    // Two-way binding: TextField ↔ ViewModel
    root.Q<TextField>("search-field").SetBinding("value", new DataBinding
    {
        dataSourcePath = new PropertyPath(nameof(vm.SearchFilter)),
        bindingMode = BindingMode.TwoWay
    });
}
```

#### UXML-Declared Bindings

Bindings can be declared in UXML using `<Bindings>` child elements. Use `data-source-type` (not `data-source`) so the actual object is assigned at runtime:

```xml
<ui:VisualElement data-source-type="KoniTrainer.PatientSelection.ViewModels.PatientSelectionViewModel, KoniTrainer.PatientSelection">
    <ui:Label name="patient-name" text="(placeholder)">
        <Bindings>
            <ui:DataBinding property="text"
                            data-source-path="SelectedPatientName"
                            binding-mode="ToTarget" />
        </Bindings>
    </ui:Label>
    <ui:Label name="patient-age" text="0">
        <Bindings>
            <ui:DataBinding property="text"
                            data-source-path="SelectedPatientAge"
                            binding-mode="ToTarget" />
        </Bindings>
    </ui:Label>
</ui:VisualElement>
```

Then in C#: `root.dataSource = viewModel;` — bindings resolve automatically.

**Note:** `data-source-type` requires the fully qualified type name including assembly. This means the UXML needs to know the assembly name from the `.asmdef`.

### What Does NOT Work (Limitations vs WPF/XAML)

| Feature                    | WPF/XAML                                | Unity 6 UI Toolkit                                     |
|----------------------------|-----------------------------------------|--------------------------------------------------------|
| **ICommand / Command binding** | Built-in, declarative                   | **Not available.** Wire button clicks manually.            |
| **DataTemplate**               | Auto-selects UI for data types          | No equivalent. Build items manually.                   |
| **MultiBinding**               | Yes                                     | No                                                     |
| **StringFormat in binding**    | `{Binding Price, StringFormat='${0:F2}'}` | No. Use a `ConverterGroup` or format in the ViewModel.   |
| **Style triggers**             | `DataTrigger`, `EventTrigger`               | No. Toggle USS classes in code.                        |
| **ObservableCollection**       | Auto-updates lists                      | No direct equivalent. Rebuild `ListView` items manually. |
| **Validation**                 | `INotifyDataErrorInfo`                    | Not built-in.                                          |
| **RelativeSource**             | Yes                                     | No                                                     |

### Recommended Strategy: Pragmatic Hybrid

Given UI Toolkit's limitations, use a **pragmatic hybrid** approach:

```
┌─────────────────────────────────────────────────────────┐
│  Data display (Labels, ProgressBars, visibility)        │
│  → Use INotifyBindablePropertyChanged + SetBinding()    │
│    ViewModel properties auto-update the UI.             │
│                                                         │
│  User actions (Button clicks, Toggle changes)           │
│  → Wire manually in the Presenter via RegisterCallback  │
│    Presenter calls service methods directly.            │
│                                                         │
│  Complex list updates (patient list, surgery list)      │
│  → Presenter rebuilds VisualElements manually           │
│    (same as current PatientCard pattern).               │
│                                                         │
│  Cross-feature communication                            │
│  → MessagePipe (replaces static events)                 │
│    Type-safe, scoped, disposable subscriptions.         │
└─────────────────────────────────────────────────────────┘
```

### Replacing Static Events with MessagePipe

MessagePipe is by the same author as VContainer and integrates natively. It replaces all static events with injectable, scoped, type-safe publishers/subscribers:

```csharp
// Publishing (e.g., in PatientSelectionService):
public class PatientSelectionService : IPatientSelectionService
{
    readonly IPublisher<PatientSelected> _publisher;
    readonly IPatientRepository _patientRepo;
    readonly IAdminSettingsRepository _adminRepo;

    public PatientSelectionService(
        IPublisher<PatientSelected> publisher,
        IPatientRepository patientRepo,
        IAdminSettingsRepository adminRepo)
    {
        _publisher = publisher;
        _patientRepo = patientRepo;
        _adminRepo = adminRepo;
    }

    public PatientSO SelectedPatient { get; private set; }

    public void SelectPatient(int patientId)
    {
        SelectedPatient = _patientRepo.GetById(patientId);
        _adminRepo.Save(currentUserId, new AdminOperationSettings { SelectedPatientId = patientId });
        _publisher.Publish(new PatientSelected(SelectedPatient));
    }
}

// Subscribing (e.g., in OperationEntryPoint):
public class OperationEntryPoint : IStartable, IDisposable
{
    readonly ISubscriber<PatientSelected> _subscriber;
    IDisposable _subscription;

    public OperationEntryPoint(ISubscriber<PatientSelected> subscriber)
    {
        _subscriber = subscriber;
    }

    void IStartable.Start()
    {
        _subscription = _subscriber.Subscribe(msg =>
        {
            // React to patient selection change
            LoadPatientTextures(msg.Patient);
        });
    }

    void IDisposable.Dispose() => _subscription?.Dispose();
}
```

### Where Button Wiring Happens

In the **Presenter**, not in the View. The Presenter is a plain C# class created by VContainer:

```csharp
public class LoginPresenter : IStartable, IDisposable
{
    readonly ISessionService _session;
    readonly INavigationService _navigation;
    readonly VisualElement _root;  // injected from ViewBase

    public LoginPresenter(ISessionService session, INavigationService navigation)
    {
        _session = session;
        _navigation = navigation;
    }

    public void Bind(VisualElement root)
    {
        var loginButton = root.Q<Button>("LoginButton");
        var usernameField = root.Q<TextField>("UsernameField");
        var passwordField = root.Q<TextField>("PasswordField");

        // Manual event wiring (no ICommand in UI Toolkit)
        loginButton.RegisterCallback<ClickEvent>(_ => OnLoginClicked(
            usernameField.value, passwordField.value));
    }

    async void OnLoginClicked(string username, string password)
    {
        var result = await _session.LoginAsync(username, password);
        if (result.Success)
            _navigation.NavigateToMainMenu();
        else
            ShowError(result.ErrorMessage);
    }
}
```

---

## 10. Repository / Service Layer Design

### Repositories (Data Access)

These replace `DataManager`'s responsibilities. Each repository owns a single aggregate root.

#### IUserRepository

```csharp
public interface IUserRepository
{
    User GetById(int id);
    User GetByUsername(string username);
    IReadOnlyList<User> GetAll();
    void Insert(User user);
    void Update(User user);
    void Delete(int id);
    bool UsernameExists(string username);
}
```

#### ISurgeryRepository

```csharp
public interface ISurgeryRepository
{
    Surgery GetById(int id);
    IReadOnlyList<Surgery> GetByUserId(int userId);
    IReadOnlyList<Surgery> GetByUserIdAndPatient(int userId, int patientId);
    void Insert(Surgery surgery);
    void Delete(int id);
    void SaveFrameData(int surgeryId, byte[] frameData);
    byte[] LoadFrameData(int surgeryId);
}
```

#### IPatientRepository

```csharp
public interface IPatientRepository
{
    IReadOnlyList<PatientSO> GetAll();
    PatientSO GetById(int id);
}
```

#### IPreferencesRepository

```csharp
public interface IPreferencesRepository
{
    UserPreferences GetForUser(int userId);
    void Save(int userId, UserPreferences prefs);
}
```

#### IAdminSettingsRepository

```csharp
public interface IAdminSettingsRepository
{
    AdminOperationSettings GetForUser(int userId);
    void Save(int userId, AdminOperationSettings settings);
}
```

### Services (Business Logic)

#### ISessionService

```csharp
public interface ISessionService
{
    User CurrentUser { get; }
    bool IsLoggedIn { get; }
    bool IsAdmin { get; }
    Task<LoginResult> LoginAsync(string username, string password);
    Task<RegisterResult> RegisterAsync(string username, string password);
    void Logout();
}
```

#### INavigationService

See [Section 12](#12-navigation-architecture) for the full design.

#### IPatientSelectionService (NEW)

```csharp
public interface IPatientSelectionService
{
    PatientSO SelectedPatient { get; }
    IReadOnlyList<PatientSO> AllPatients { get; }
    void SelectPatient(int patientId);
    // Publishes PatientSelected via MessagePipe internally
}
```

#### IStatisticsService

```csharp
public interface IStatisticsService
{
    int GetOperationCount(int userId);
    bool HasOperations(int userId);
    bool HasTrendData(int userId, int minEntries = 2);
    SurgeryStatsSummary GetSummary(int userId);
    TrendData GetTrend(int userId, int patientId);
}
```

### Base Interfaces (Core/UI/Base/)

#### IView

```csharp
/// <summary>
/// Base interface for all views. A View owns a VisualElement tree and provides
/// element queries but contains no business logic.
/// </summary>
public interface IView
{
    VisualElement RootElement { get; }
    void SetupVisualElements(VisualElement rootElement);
    void ResetViewSelections();
}
```

#### IPresenter

```csharp
/// <summary>
/// Base interface for all presenters. A Presenter mediates between View and Data,
/// wiring callbacks and bindings. Created by VContainer as a plain C# object.
/// </summary>
public interface IPresenter
{
    void Bind(VisualElement root);
}
```

### Feature Interfaces (in respective feature Data/ folders)

#### IMainMenuView

```csharp
/// <summary>
/// Interface for main menu sub-views (Home, Settings, Guide, etc.).
/// Each sub-view is a plain C# class receiving a VisualElement from the navigator.
/// </summary>
public interface IMainMenuView : IView
{
    MainMenuTarget Target { get; }
}
```

#### IExcelExportService

```csharp
public interface IExcelExportService
{
    Task<ExportResult> ExportAsync(int userId, string outputPath);
    Task<ExportResult> ExportAsync(int userId, int patientId, string outputPath);
    bool IsExporting { get; }
    void Cancel();
}
```

#### IUploadOrchestrator

```csharp
public interface IUploadOrchestrator
{
    Task<UploadResult> UploadAsync(string filePath, IProgress<float> progress = null);
    bool IsUploading { get; }
    void Cancel();
}
```

#### IUploadProvider

```csharp
public interface IUploadProvider
{
    string ProviderName { get; }
    Task<UploadResult> UploadFileAsync(string filePath, IProgress<float> progress = null);
    Task<bool> TestConnectionAsync();
}
```

---

## 11. Patient Selection Refactoring

### Current Problems

1. **No events** — `DataManager.Instance.SetSelectedPatient(id, true)` writes directly to DB. No notification to other systems.
2. **No localization** — `PatientSO.Name`, `MedicalHistory`, `CurrentMedication` are hardcoded strings.
3. **Tight coupling** — `PatientSelectionSubView` directly queries `DataManager.Instance.Patients` and updates UI inline.
4. **PatientCard loads UXML via Resources.Load** — fragile path dependency.

### Solution

#### 11.1 Localize PatientSO

Replace hardcoded strings with `LocalizedString` references:

```csharp
[CreateAssetMenu(fileName = "PatientData", menuName = "KoniTrainer/Patient Data")]
public class PatientSO : ScriptableObject
{
    [Header("Patient Identification")]
    public int ID;

    [Header("Patient Description — Localized")]
    public LocalizedString Name;             // was: public string Name
    public int Age;                          // stays int (universal)
    public bool ChildWish;
    public int CancerDiagnosis;
    public LocalizedString MedicalHistory;   // was: public string MedicalHistory
    public LocalizedString CurrentMedication;// was: public string CurrentMedication

    [Header("Textures")]
    public Texture2D CervixUIScreenshot;
    public Texture2D CervixCancerTexture;

    [Header("Difficulty")]
    public PatientDifficulty Difficulty;

    [Header("Cutting Depth Settings")]
    public Vector2Int IdealCuttingDepth;
    public float MaxDepthMm = 20;
}
```

In the Localization Tables, add entries like:

```
Key                              | EN                      | DE
patient_1_name                   | Maria S.                | Maria S.
patient_1_medical_history        | No prior surgeries      | Keine Voroperationen
patient_1_current_medication     | None                    | Keine
```

The `LocalizedString` field on the ScriptableObject references these table entries. Unity Localization auto-resolves the current locale.

#### 11.2 PatientSelected Event

```csharp
// Core/Domain/Events/PatientSelected.cs
public readonly struct PatientSelected
{
    public PatientSO Patient { get; }
    public PatientSelected(PatientSO patient) => Patient = patient;
}
```

#### 11.3 PatientSelectionService

```csharp
public class PatientSelectionService : IPatientSelectionService
{
    readonly IPatientRepository _patientRepo;
    readonly IAdminSettingsRepository _adminSettingsRepo;
    readonly ISessionService _session;
    readonly IPublisher<PatientSelected> _publisher;

    public PatientSelectionService(
        IPatientRepository patientRepo,
        IAdminSettingsRepository adminSettingsRepo,
        ISessionService session,
        IPublisher<PatientSelected> publisher)
    {
        _patientRepo = patientRepo;
        _adminSettingsRepo = adminSettingsRepo;
        _session = session;
        _publisher = publisher;
    }

    public PatientSO SelectedPatient { get; private set; }
    public IReadOnlyList<PatientSO> AllPatients => _patientRepo.GetAll();

    public void Initialize()
    {
        // Restore persisted selection
        var settings = _adminSettingsRepo.GetForUser(_session.CurrentUser.Id);
        SelectedPatient = _patientRepo.GetById(settings.SelectedPatientId)
                       ?? _patientRepo.GetAll().FirstOrDefault();
    }

    public void SelectPatient(int patientId)
    {
        var patient = _patientRepo.GetById(patientId);
        if (patient == null || patient == SelectedPatient) return;

        SelectedPatient = patient;

        // Persist
        var settings = _adminSettingsRepo.GetForUser(_session.CurrentUser.Id);
        settings.SelectedPatientId = patientId;
        _adminSettingsRepo.Save(_session.CurrentUser.Id, settings);

        // Notify all subscribers
        _publisher.Publish(new PatientSelected(patient));
    }
}
```

#### 11.4 PatientSelectionViewModel

```csharp
public class PatientSelectionViewModel : INotifyBindablePropertyChanged
{
    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

    [CreateProperty]
    public string SelectedPatientName { get; private set; }

    [CreateProperty]
    public string SelectedPatientAge { get; private set; }

    [CreateProperty]
    public string SelectedPatientDifficulty { get; private set; }

    [CreateProperty]
    public string SelectedPatientMedicalHistory { get; private set; }

    [CreateProperty]
    public string SelectedPatientMedication { get; private set; }

    [CreateProperty]
    public Texture2D SelectedPatientImage { get; private set; }

    [CreateProperty]
    public bool HasSelection { get; private set; }

    public async void UpdateFromPatient(PatientSO patient)
    {
        if (patient == null)
        {
            HasSelection = false;
            Notify(nameof(HasSelection));
            return;
        }

        HasSelection = true;

        // Resolve localized strings
        SelectedPatientName = await patient.Name.GetLocalizedStringAsync().Task;
        SelectedPatientAge = patient.Age.ToString();
        SelectedPatientDifficulty = patient.Difficulty.ToString();
        SelectedPatientMedicalHistory = await patient.MedicalHistory.GetLocalizedStringAsync().Task;
        SelectedPatientMedication = await patient.CurrentMedication.GetLocalizedStringAsync().Task;
        SelectedPatientImage = patient.CervixUIScreenshot;

        // Notify all properties changed
        Notify(nameof(HasSelection));
        Notify(nameof(SelectedPatientName));
        Notify(nameof(SelectedPatientAge));
        Notify(nameof(SelectedPatientDifficulty));
        Notify(nameof(SelectedPatientMedicalHistory));
        Notify(nameof(SelectedPatientMedication));
        Notify(nameof(SelectedPatientImage));
    }

    void Notify([CallerMemberName] string property = "")
    {
        propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));
    }
}
```

#### 11.5 PatientSelectionPresenter

```csharp
public class PatientSelectionPresenter : IStartable, IDisposable
{
    readonly IPatientSelectionService _patientService;
    readonly PatientSelectionViewModel _viewModel;
    VisualElement _root;
    VisualElement _patientList;
    IDisposable _subscription;

    public PatientSelectionPresenter(
        IPatientSelectionService patientService,
        PatientSelectionViewModel viewModel)
    {
        _patientService = patientService;
        _viewModel = viewModel;
    }

    public void Bind(VisualElement root)
    {
        _root = root;
        _patientList = root.Q<VisualElement>("PatientList");
        var detailPanel = root.Q<VisualElement>("PatientDetailPanel");

        // Data binding for detail panel
        detailPanel.dataSource = _viewModel;
        detailPanel.Q<Label>("PatientName").SetBinding("text", new DataBinding
        {
            dataSourcePath = new PropertyPath(nameof(_viewModel.SelectedPatientName)),
            bindingMode = BindingMode.ToTarget
        });
        // ... other bindings

        // Build patient cards
        BuildPatientList();

        // Show current selection
        _viewModel.UpdateFromPatient(_patientService.SelectedPatient);
    }

    void BuildPatientList()
    {
        _patientList.Clear();
        foreach (var patient in _patientService.AllPatients)
        {
            var card = new PatientCard();
            card.Bind(patient);
            card.RegisterCallback<ClickEvent>(_ => OnPatientClicked(patient));
            _patientList.Add(card);
        }
    }

    void OnPatientClicked(PatientSO patient)
    {
        _patientService.SelectPatient(patient.ID);
        _viewModel.UpdateFromPatient(patient);
        UpdateCardSelection(patient.ID);
    }

    void UpdateCardSelection(int selectedId)
    {
        foreach (var child in _patientList.Children())
        {
            child.EnableInClassList("selected", child is PatientCard card && card.PatientId == selectedId);
        }
    }

    void IStartable.Start() { }
    void IDisposable.Dispose() => _subscription?.Dispose();
}
```

---

## 12. Navigation Architecture

### Two Levels of Navigation

The app has two distinct navigation layers:

| Layer              | What Changes                            | Mechanism                   | Who Controls                                                            |
|--------------------|-----------------------------------------|-----------------------------|-------------------------------------------------------------------------|
| **Scene navigation**   | Entire Unity scene swaps                | `SceneManager.LoadSceneAsync` | `INavigationService`                                                      |
| **UI view navigation** | VisualElement visibility within a scene | `SetIsVisible(true/false)`    | `MainMenuNavigator` (for main menu), feature Presenters (within features) |

### Scene Navigation — INavigationService

```csharp
// Core/Services/INavigationService.cs
public interface INavigationService
{
    // Scene-level navigation
    void NavigateToLogin();
    void NavigateToMainMenu(MainMenuTarget? target = null);
    void NavigateToOperation();
    void NavigateToCalibration();

    // Modal dialogs (overlay on current scene)
    void ShowDialog(DialogConfig config);
    void DismissDialog();
}

// Enum for targeting a specific main menu tab after scene load
public enum MainMenuTarget
{
    Home,
    Statistics,
    Guide,
    Settings,
    Tutorials,
    Admin,
    About
}
```

Implementation:

```csharp
public class NavigationService : INavigationService
{
    readonly LifetimeScope _rootScope;
    readonly IPatientSelectionService _patientService;
    readonly IPublisher<LoginStateChanged> _loginPublisher;

    // Stores the target view for the next scene load
    MainMenuTarget? _pendingMainMenuTarget;
    public MainMenuTarget? PendingMainMenuTarget
    {
        get
        {
            var target = _pendingMainMenuTarget;
            _pendingMainMenuTarget = null;  // consume on read
            return target;
        }
    }

    public NavigationService(
        LifetimeScope rootScope,
        IPatientSelectionService patientService,
        IPublisher<LoginStateChanged> loginPublisher)
    {
        _rootScope = rootScope;
        _patientService = patientService;
        _loginPublisher = loginPublisher;
    }

    public async void NavigateToLogin()
    {
        _loginPublisher.Publish(new LoginStateChanged(false, null));
        using (LifetimeScope.EnqueueParent(_rootScope))
        {
            await SceneManager.LoadSceneAsync("VR_WaitingRoom", LoadSceneMode.Single);
        }
    }

    public async void NavigateToMainMenu(MainMenuTarget? target = null)
    {
        _pendingMainMenuTarget = target;

        // Check if already in VR_WaitingRoom — if so, just switch views (no scene load)
        if (SceneManager.GetActiveScene().name == "VR_WaitingRoom")
        {
            // Publish event so MainMenuNavigator switches to the target view
            // The navigator subscribes and handles this
            return;
        }

        using (LifetimeScope.EnqueueParent(_rootScope))
        {
            await SceneManager.LoadSceneAsync("VR_WaitingRoom", LoadSceneMode.Single);
        }
    }

    public async void NavigateToOperation()
    {
        using (LifetimeScope.EnqueueParent(_rootScope))
        {
            await SceneManager.LoadSceneAsync("VR_MainScene", LoadSceneMode.Single);
        }
        using (LifetimeScope.EnqueueParent(_rootScope))
        {
            await SceneManager.LoadSceneAsync("VR_OperationRoom", LoadSceneMode.Additive);
        }
    }

    public async void NavigateToCalibration()
    {
        using (LifetimeScope.EnqueueParent(_rootScope))
        {
            await SceneManager.LoadSceneAsync("VR_HeadsetCalibration", LoadSceneMode.Single);
        }
    }

    public void ShowDialog(DialogConfig config)
    {
        // Use the Dialog component from Core/UI/Components
        // Get the current scene's dialog layer and show
    }

    public void DismissDialog() { }
}
```

### UI View Navigation — MainMenuNavigator

Within the WaitingRoom scene, the MainMenu has multiple sub-views. Navigation is visibility-toggling:

```csharp
public class MainMenuNavigator : IStartable, IDisposable
{
    readonly INavigationService _navService;
    readonly ISessionService _session;
    readonly ISubscriber<LoginStateChanged> _loginSubscriber;

    // All sub-view presenters (injected by VContainer)
    readonly HomePresenter _home;
    readonly StatisticsOverviewPresenter _statistics;
    readonly SettingsPresenter _settings;
    readonly AdminPresenter _admin;
    // ... etc

    Dictionary<MainMenuTarget, IPresenter> _presenterMap;
    Dictionary<MainMenuTarget, VisualElement> _viewMap;
    Dictionary<MainMenuTarget, Button> _buttonMap;
    VisualElement _root;
    IDisposable _loginSub;
    MainMenuTarget _currentTarget;

    public MainMenuNavigator(
        INavigationService navService,
        ISessionService session,
        ISubscriber<LoginStateChanged> loginSubscriber,
        HomePresenter home,
        StatisticsOverviewPresenter statistics,
        SettingsPresenter settings,
        AdminPresenter admin /* ... */)
    {
        _navService = navService;
        _session = session;
        _loginSubscriber = loginSubscriber;
        _home = home;
        _statistics = statistics;
        _settings = settings;
        _admin = admin;
    }

    public void Bind(VisualElement root)
    {
        _root = root;

        // Build the target → view element map
        _viewMap = new Dictionary<MainMenuTarget, VisualElement>
        {
            [MainMenuTarget.Home] = root.Q("MainMenuHomeView"),
            [MainMenuTarget.Statistics] = root.Q("MainMenuStatisticsView"),
            [MainMenuTarget.Settings] = root.Q("MainMenuSettingsView"),
            [MainMenuTarget.Admin] = root.Q("MainMenuAdminView"),
            // ...
        };

        // Build button → target map and wire click events
        _buttonMap = new Dictionary<MainMenuTarget, Button>
        {
            [MainMenuTarget.Home] = root.Q<Button>("HomeButton"),
            [MainMenuTarget.Statistics] = root.Q<Button>("StatisticsButton"),
            [MainMenuTarget.Settings] = root.Q<Button>("SettingsButton"),
            [MainMenuTarget.Admin] = root.Q<Button>("AdminButton"),
            // ...
        };

        foreach (var (target, button) in _buttonMap)
        {
            button.RegisterCallback<ClickEvent>(_ => SwitchTo(target));
        }

        // Bind sub-presenters to their root elements
        _home.Bind(_viewMap[MainMenuTarget.Home]);
        _statistics.Bind(_viewMap[MainMenuTarget.Statistics]);
        _settings.Bind(_viewMap[MainMenuTarget.Settings]);
        _admin.Bind(_viewMap[MainMenuTarget.Admin]);

        // Navigate to pending target or default
        var initialTarget = _navService.PendingMainMenuTarget ?? MainMenuTarget.Home;
        SwitchTo(initialTarget);
    }

    public void SwitchTo(MainMenuTarget target)
    {
        // Hide all
        foreach (var (_, view) in _viewMap)
            view.style.display = DisplayStyle.None;

        // Show target
        _viewMap[target].style.display = DisplayStyle.Flex;

        // Update sidebar button styling
        foreach (var (t, button) in _buttonMap)
            button.EnableInClassList("selected", t == target);

        _currentTarget = target;
    }

    void IStartable.Start()
    {
        _loginSub = _loginSubscriber.Subscribe(msg =>
        {
            if (!msg.IsLoggedIn) { /* show login, hide menu */ }
        });
    }

    void IDisposable.Dispose() => _loginSub?.Dispose();
}
```

### Statistics Sub-Navigation

Within the Statistics feature, there are deeper sub-views (Overview, Detail, Trend, and under each the Depth/Velocity/Deviation charts). This uses the same visibility-toggling pattern, encapsulated in a `StatisticsNavigator`:

```csharp
public enum StatisticsTarget { Overview, Detail, Trend }

public class StatisticsNavigator
{
    readonly Dictionary<StatisticsTarget, VisualElement> _views;

    public void SwitchTo(StatisticsTarget target)
    {
        foreach (var (_, view) in _views)
            view.style.display = DisplayStyle.None;
        _views[target].style.display = DisplayStyle.Flex;
    }

    // Called from MainMenuNavigator when switching to Statistics tab:
    public void Reset() => SwitchTo(StatisticsTarget.Overview);
}
```

### Navigation Flow Diagram

```
User opens app
    │
    ▼
VR_WaitingRoom scene loads
    │
    ├── WaitingRoomScope creates all presenters
    │
    ├── Is user logged in? (ISessionService.IsLoggedIn)
    │     ├── No  → Show LoginRegisterScreen (LoginPresenter.Bind)
    │     │         User logs in → ISessionService.LoginAsync
    │     │         Success → Show MainMenuScreen
    │     │
    │     └── Yes → Show MainMenuScreen (MainMenuNavigator.Bind)
    │               │
    │               ├── Sidebar button click → MainMenuNavigator.SwitchTo(target)
    │               │     Toggles visibility, updates sidebar selection
    │               │
    │               ├── "Start Operation" → INavigationService.NavigateToOperation()
    │               │     Loads VR_MainScene + VR_OperationRoom
    │               │     OperationRoomScope creates operation services
    │               │     VR surgery begins
    │               │     │
    │               │     ├── Surgery ends → OperationService publishes OperationCompleted
    │               │     │   ResultScreenPresenter shows result
    │               │     │   User clicks "Back" → INavigationService.NavigateToMainMenu()
    │               │     │
    │               │     └── User restarts → OperationService resets state
    │               │
    │               ├── "Calibration" → INavigationService.NavigateToCalibration()
    │               │     Loads VR_HeadsetCalibration scene
    │               │     Done → INavigationService.NavigateToMainMenu()
    │               │
    │               └── "Logout" → ISessionService.Logout()
    │                     → INavigationService.NavigateToLogin()
    │                     → Back to LoginRegisterScreen
```

---

## 13. Feature Modules

### 13.1 Authentication

**Responsibility:** User login, registration, DSGVO consent, password management.

| Component             | Location | Type                  | Role                                               |
|-----------------------|----------|-----------------------|----------------------------------------------------|
| `AuthenticationService` | `Data/`    | Plain C#              | Login/register logic, delegates to IUserRepository |
| `SqliteUserRepository`  | `Data/`    | Plain C#              | User persistence                                   |
| `LoginPresenter`        | root     | Plain C# (VContainer) | Wires LoginView ↔ AuthenticationService            |
| `RegisterPresenter`     | root     | Plain C# (VContainer) | Wires RegisterView ↔ AuthenticationService         |
| `LoginView`             | `Views/`   | UXML + ViewBase       | UI Toolkit bindings for login form                 |
| `RegisterView`          | `Views/`   | UXML + ViewBase       | UI Toolkit bindings for register form              |
| `DsgvoView`             | `Views/`   | UXML + ViewBase       | Privacy policy display                             |
| `AuthenticationScope`   | root     | LifetimeScope         | Composition root                                   |

### 13.2 Main Menu (Hub)

**Responsibility:** Navigation hub with sidebar, hosts sub-features via visibility toggling. No Data/ folder (purely navigational).

| Component              | Location            | Type          | Role                                                          |
|------------------------|---------------------|---------------|---------------------------------------------------------------|
| `MainMenuPresenter`      | root                | Plain C#      | Manages login/menu screen toggle                              |
| `MainMenuNavigator`      | root                | Plain C#      | Tab switching, sidebar button management                      |
| `MainMenuView`           | `Views/`              | MonoBehaviour | Scene UIDocument                                              |
| `MainMenuScope`          | root                | LifetimeScope | Composition root                                              |
| Sub-feature Presenters | `SubFeatures/{Name}/` | Plain C# each | HomePresenter, SettingsPresenter, etc. (flat per sub-feature) |

### 13.3 Patient Selection (NEW — extracted feature)

**Responsibility:** Patient browsing, selection with localization, event publishing.

| Component                 | Location            | Type                                      | Role                                                    |
|---------------------------|---------------------|-------------------------------------------|---------------------------------------------------------|
| `PatientSelectionService`   | `Data/`               | Plain C#                                  | Selection logic, persistence, publishes `PatientSelected` |
| `ResourcePatientRepository` | `Data/`               | Plain C#                                  | Loads PatientSO from Resources                          |
| `PatientSelectionPresenter` | root                | Plain C#                                  | Builds patient card list, wires clicks, binds ViewModel |
| `PatientSelectionViewModel` | root                | Plain C# (INotifyBindablePropertyChanged) | Bindable state for detail panel                         |
| `PatientSelectionView`      | `Views/`              | UXML + View                               | Patient list and detail panel                           |
| `PatientCard`               | `Core/UI/Components/` | VisualElement subclass                    | Reusable card component                                 |
| `PatientSelectionScope`     | root                | LifetimeScope                             | Composition root                                        |

### 13.4 Statistics

**Responsibility:** Surgery analytics — overview, detail drilldown, trend charts.

| Component                   | Location            | Type                   | Role                                           |
|-----------------------------|---------------------|------------------------|------------------------------------------------|
| `StatisticsService`           | `Data/`               | Plain C#               | Query/aggregate surgery data                   |
| `StatisticsOverviewPresenter` | root                | Plain C#               | Summary cards, operation count, pass/fail rate |
| `StatisticsDetailPresenter`   | root                | Plain C#               | Per-surgery drilldown, image gallery           |
| `StatisticsTrendPresenter`    | root                | Plain C#               | Multi-surgery trend lines                      |
| `StatisticsNavigator`         | root                | Plain C#               | Sub-view switching within Statistics           |
| View files                  | `Views/`              | UXML + View            | OverviewView, DetailView, TrendView            |
| `Chart components`            | `Core/UI/Components/` | VisualElement subclass | LineChart, PieChart (reusable)                 |
| `StatisticsScope`             | root                | LifetimeScope          | Composition root                               |

### 13.5 Operation (VR)

**Responsibility:** Surgical simulation, real-time validation, recording.

| Component               | Location | Type          | Role                                                      |
|-------------------------|----------|---------------|-----------------------------------------------------------|
| `OperationService`        | `Data/`    | Plain C#      | State machine (ongoing/done/failed), replaces GameManager |
| `FailureEvaluator`        | `Data/`    | Plain C#      | Pure logic: evaluates criteria against frame data         |
| `SqliteSurgeryRepository` | `Data/`    | Plain C#      | Surgery data persistence                                  |
| `SurgeryRecorder`         | `Data/`    | Plain C#      | Accumulates frame transforms                              |
| `SurgeryDataSerializer`   | `Data/`    | Plain C#      | Serializes frame data                                     |
| `ResultScreenPresenter`   | root     | Plain C#      | Post-surgery result display                               |
| `ResultView`              | `Views/`   | UXML + View   | Result screen                                             |
| `FailureChecker`          | `VR/`      | MonoBehaviour | Feeds collision data to FailureEvaluator via `[Inject]`     |
| `SDFSling`                | `VR/`      | MonoBehaviour | VR tool tracking, injected via `RegisterComponent`          |
| `HapticFeedback`          | `VR/`      | MonoBehaviour | Controller vibration                                      |
| SDF classes             | `SDF/`     | Plain C#      | SDFShapes, SDFTextureGenerator, RayMarchHelper            |
| `OperationScope`          | root     | LifetimeScope | Composition root                                          |

### 13.6 Export

**Responsibility:** Excel export + file upload. Already well-structured — minimal changes needed.

| Component                    | Location | Type                                      | Role                            |
|------------------------------|----------|-------------------------------------------|---------------------------------|
| `ExcelExportService`           | `Data/`    | Plain C#                                  | Excel file generation           |
| `UploadOrchestrator`           | `Data/`    | Plain C#                                  | Upload orchestration            |
| `NextcloudPublicShareProvider` | `Data/`    | Plain C#                                  | Nextcloud upload implementation |
| `ExportPresenter`              | root     | Plain C#                                  | Wires export UI ↔ services      |
| `ExportViewModel`              | root     | Plain C# (INotifyBindablePropertyChanged) | Export progress/state           |
| `ExportView`                   | `Views/`   | UXML                                      | Export UI                       |
| `ExportScope`                  | root     | LifetimeScope                             | Composition root                |

### 13.7 Admin

**Responsibility:** Failure criteria configuration, database management. Patient selection is now a separate feature referenced here.

| Component                     | Location | Type          | Role                       |
|-------------------------------|----------|---------------|----------------------------|
| `AdminSettingsService`          | `Data/`    | Plain C#      | Admin settings logic       |
| `SqliteAdminSettingsRepository` | `Data/`    | Plain C#      | Admin settings persistence |
| `AdminPresenter`                | root     | Plain C#      | Wires admin UI ↔ services  |
| `AdminView`                     | `Views/`   | UXML          | Admin UI                   |
| `AdminScope`                    | root     | LifetimeScope | Composition root           |

### 13.8 OnBoarding

**Responsibility:** 13-lesson tutorial for new users.

| Component         | Location | Type          | Role                       |
|-------------------|----------|---------------|----------------------------|
| `OnBoardingService` | `Data/`    | Plain C#      | Tutorial progression logic |
| `OnBoardingView`    | `Views/`   | UXML + View   | Tutorial screens           |
| `Callout`           | `Views/`   | Plain C#      | Visual callout overlay     |
| `OnBoardingScope`   | root     | LifetimeScope | Composition root           |

### 13.9 Calibration

**Responsibility:** Headset height adjustment, tracking origin configuration. Flat folder (below threshold for sub-folders).

| Component            | Location    | Type          | Role                 |
|----------------------|-------------|---------------|----------------------|
| `CalibrationService`   | root (flat) | Plain C#      | Calibration logic    |
| `HeightAdjustmentView` | root (flat) | View          | Height adjustment UI |
| `CalibrationScope`     | root (flat) | LifetimeScope | Composition root     |

---

## 14. Responsive Design Strategy (VR vs 2D)

### Problem

Currently, the same UXML/USS renders identically in VR world-space panels and potential 2D screen-space overlays. VR users suffer from:

- Too-small hit targets (hard to press with ray pointer or hand tracking)
- Dense layouts that are hard to read at typical VR viewing distances
- No input-mode-aware feedback (hover states optimized for mouse, not gaze)

### Approach: USS Class-Based Responsive Modes

UI Toolkit does not have CSS media queries. Instead, use **USS class toggling** driven by a C# detector.

#### Step 1 — Input Mode Detection

```csharp
// Core/UI/Responsive/InputModeDetector.cs
namespace KoniTrainer.Core.UI.Responsive
{
    public enum InputMode { Desktop, VR }

    public class InputModeDetector
    {
        public InputMode CurrentMode { get; private set; }

        public InputModeDetector()
        {
            var xrDisplaySubsystems = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(xrDisplaySubsystems);
            CurrentMode = xrDisplaySubsystems.Any(s => s.running)
                ? InputMode.VR
                : InputMode.Desktop;
        }
    }
}
```

#### Step 2 — Responsive USS Classes

Create VR-specific USS files that override defaults when `.vr-mode` is present on the root:

`Core/UI/Styles/VR/VR_HitTargets.uss`**:**

```css
/* VR: larger hit targets for ray/hand interaction */
.vr-mode .unity-button {
    min-height: 64px;
    min-width: 64px;
    padding: 16px 24px;
    border-width: 3px;
    margin: 4px;
}

.vr-mode .unity-toggle {
    min-height: 56px;
}

.vr-mode .unity-toggle__checkmark {
    width: 40px;
    height: 40px;
}

.vr-mode .unity-base-dropdown {
    min-height: 56px;
}

.vr-mode .unity-base-slider__dragger {
    width: 40px;
    height: 40px;
}

.vr-mode .unity-text-field__input {
    min-height: 56px;
    padding: 12px 16px;
}

/* Increase spacing between interactive elements */
.vr-mode .button-row {
    gap: 16px;
}

.vr-mode .form-field {
    margin-bottom: 16px;
}
```

`Core/UI/Styles/VR/VR_Typography.uss`**:**

```css
/* VR: larger text for readability at distance */
.vr-mode .text-body {
    font-size: 22px;
    -unity-paragraph-spacing: 8px;
}

.vr-mode .text-heading {
    font-size: 32px;
}

.vr-mode .text-heading-small {
    font-size: 26px;
}

.vr-mode .text-caption {
    font-size: 18px;
}

.vr-mode .unity-label {
    font-size: 20px;
}

.vr-mode .unity-button .unity-text-element {
    font-size: 20px;
}
```

`Core/UI/Styles/VR/VR_Spacing.uss`**:**

```css
/* VR: more generous padding and spacing */
.vr-mode .panel-content {
    padding: 32px;
    gap: 20px;
}

.vr-mode .sidebar {
    width: 280px;
    padding: 24px;
}

.vr-mode .card {
    padding: 24px;
    margin: 8px;
    border-radius: 12px;
}

.vr-mode .section-header {
    margin-bottom: 20px;
}

/* VR: simplify dense layouts */
.vr-mode .stats-grid {
    flex-wrap: wrap;
}

.vr-mode .stats-grid > * {
    min-width: 45%;    /* 2 columns instead of 3+ */
}

/* VR: focus/hover indicators */
.vr-mode .unity-button:hover {
    border-width: 4px;
    border-color: var(--color-primary);
    scale: 1.02;
    transition-duration: 0.15s;
}

.vr-mode .unity-button:focus {
    border-width: 4px;
    border-color: var(--color-focus);
}
```

#### Step 3 — Style Applier (Registered in VContainer)

```csharp
public class ResponsiveStyleApplier
{
    const string VR_MODE_CLASS = "vr-mode";
    const string DESKTOP_MODE_CLASS = "desktop-mode";

    readonly InputModeDetector _detector;

    public ResponsiveStyleApplier(InputModeDetector detector)
    {
        _detector = detector;
    }

    public void Apply(VisualElement root)
    {
        root.RemoveFromClassList(VR_MODE_CLASS);
        root.RemoveFromClassList(DESKTOP_MODE_CLASS);

        var className = _detector.CurrentMode == InputMode.VR
            ? VR_MODE_CLASS
            : DESKTOP_MODE_CLASS;

        root.AddToClassList(className);
    }
}
```

#### Step 4 — ViewBase Integration

The base class automatically applies responsive classes when the view is enabled:

```csharp
[RequireComponent(typeof(UIDocument))]
public abstract class ViewBase : MonoBehaviour, IView
{
    public VisualElement RootElement { get; private set; }

    // VContainer injects these
    ResponsiveStyleApplier _responsiveStyle;

    [Inject]
    public void Construct(ResponsiveStyleApplier responsiveStyle)
    {
        _responsiveStyle = responsiveStyle;
    }

    protected virtual void OnEnable()
    {
        var doc = GetComponent<UIDocument>();
        RootElement = doc.rootVisualElement;
        _responsiveStyle.Apply(RootElement);
        SetupVisualElements(RootElement);
        SubscribeToEvents();
    }

    protected virtual void OnDisable()
    {
        UnsubscribeFromEvents();
    }

    public abstract void SetupVisualElements(VisualElement rootElement);
    public abstract void SubscribeToEvents();
    public abstract void UnsubscribeFromEvents();
    public abstract void ResetViewSelections();
}
```

#### Step 5 — Include Shared Styles via KoniStyles.uss Aggregator

Every screen UXML imports `KoniStyles.uss` which already includes the VR overrides (they have no effect without `.vr-mode` class). No need to list individual USS files:

```xml
<!-- Features/Authentication/Views/LoginRegisterScreen.uxml -->
<ui:UXML xmlns:ui="UnityEngine.UIElements">
    <!-- Single import: tokens + components + VR overrides, all via @import -->
    <Style src="../../../Core/UI/Styles/KoniStyles.uss" />
    <!-- Feature-specific styles only if needed -->
    <Style src="../Styles/LoginRegister.uss" />

    <ui:VisualElement class="screen-root">
        <!-- ... -->
    </ui:VisualElement>
</ui:UXML>
```

The VR USS rules are scoped under `.vr-mode` selectors, so they are inert on desktop. The `ResponsiveStyleApplier` adds `.vr-mode` to the root `VisualElement` at runtime when an XR display is detected (see Step 3).

#### Step 6 — UXML Audit Checklist

For each existing UXML template, verify:

- [ ] All `<ui:Button>` use USS classes (not inline `min-height` / `padding` styles)
- [ ] All `<ui:Toggle>` use USS classes
- [ ] All `<ui:TextField>` use USS classes
- [ ] All `<ui:Slider>` use USS classes
- [ ] No hardcoded `font-size` in inline styles — use `.text-body`, `.text-heading` etc.
- [ ] No hardcoded `padding`/`margin` in inline styles — use `.panel-content`, `.card` etc.
- [ ] Layout uses `flex-grow`/`flex-shrink` (not fixed pixel widths) for content areas
- [ ] `KoniStyles.uss` is included via `<Style src="...KoniStyles.uss" />` (brings in VR overrides)
- [ ] Interactive elements have sufficient spacing (no two buttons touching)

#### Step 7 — Flatten Navigation for VR

| Current (5 levels)                              | Proposed (3 levels max)                                 |
|-------------------------------------------------|---------------------------------------------------------|
| MainMenu → Statistics → Overview                | MainMenu → Statistics (shows overview inline)           |
| MainMenu → Statistics → Detail → DetailsDetails | MainMenu → Statistics → Surgery Detail (gallery inline) |
| MainMenu → Statistics → Trend → TrendOutcome    | MainMenu → Statistics → Trend (outcome inline)          |
| MainMenu → Statistics → Common → Depth          | MainMenu → Statistics → Depth Chart (direct tab)        |

Use a **segmented control / tab bar** at the top of Statistics instead of drill-down navigation:

```
┌─────────────────────────────────────────────────┐
│  [Overview] [Detail] [Trend] [Depth] [Velocity] │  ← flat tabs
├─────────────────────────────────────────────────┤
│                                                 │
│  (selected tab content here)                    │
│                                                 │
└─────────────────────────────────────────────────┘
```

---

## 15. Localization / String Table Strategy

### Principle

One string table per feature, plus one `Common` table in Core for shared strings. No feature prefix in keys — the table itself provides the namespace.

### String Table List

| Table Name       | Location                   | Contents                                                                                           |
|------------------|----------------------------|----------------------------------------------------------------------------------------------------|
| `Common`           | `Core/Localization/`         | Shared UI strings: OK, Cancel, Back, Save, Delete, Error, Loading, etc.                            |
| `Auth`             | `Features/Authentication/`   | Login, Register, PasswordHint, LoginFailed, UsernameTaken, PrivacyPolicy, AcceptTerms              |
| `MainMenu`         | `Features/MainMenu/`         | Home, Statistics, Guide, Settings, Tutorials, Admin, About, Logout, StartOperation                 |
| `PatientSelection` | `Features/PatientSelection/` | SelectPatient, PatientDetails, Difficulty, MedicalHistory, CurrentMedication, NoPatientSelected    |
| `Statistics`       | `Features/Statistics/`       | Overview, Detail, Trend, OperationCount, AverageScore, PassRate, NoData, DepthChart, VelocityChart |
| `Operation`        | `Features/Operation/`        | OperationInProgress, OperationComplete, OperationFailed, Restart, CuttingDepth, TimeElapsed        |
| `Export`           | `Features/Export/`           | ExportToExcel, Upload, ExportInProgress, ExportComplete, ExportFailed, UploadComplete              |
| `Admin`            | `Features/Admin/`            | AdminSettings, FailureCriteria, DatabaseManagement, ResetDatabase                                  |
| `OnBoarding`       | `Features/OnBoarding/`       | Welcome, NextLesson, PreviousLesson, SkipTutorial, LessonComplete                                  |
| `Calibration`      | `Features/Calibration/`      | AdjustHeight, CalibrationComplete, StandStraight                                                   |

### Key Convention

- **Format:** PascalCase, no separators
- **Style:** Content-descriptive (describe *what* the string says), not element-descriptive (not *where* it appears)
- **No feature prefix** — the table name already scopes the key

#### Examples

```
Common table:
  OK, Cancel, Back, Save, Delete, Confirm, Error, Loading, Success, Retry

Auth table:
  Login, Register, PasswordHint, LoginFailed, UsernameTaken, PasswordTooShort,
  PrivacyPolicy, AcceptTerms, ForgotPassword

PatientSelection table:
  SelectPatient, PatientDetails, Difficulty, MedicalHistory, CurrentMedication,
  NoPatientSelected, DifficultyEasy, DifficultyMedium, DifficultyHard

Statistics table:
  Overview, Detail, Trend, OperationCount, AverageScore, PassRate, NoData,
  DepthChart, VelocityChart, DeviationChart, TrendImproving, TrendDeclining
```

### UXML Usage

In UXML, reference string table entries using Unity Localization's `<engine:localize>` or the `text` attribute with a table reference:

```xml
<!-- Auth table, key "Login" -->
<ui:Button name="LoginButton" text="#Auth/Login" />

<!-- Common table, key "Cancel" -->
<ui:Button name="CancelButton" text="#Common/Cancel" />
```

### Migration Note

The existing `UIToolkitStringTableCollection` contains all current localized strings in a single table. During migration:

1. Create the per-feature tables listed above
2. Move each key from `UIToolkitStringTableCollection` to its feature table
3. Rename keys to PascalCase convention (e.g., `login_button_text` → `Login` in Auth table)
4. Update UXML `text` attributes to reference the new table/key
5. Delete the original `UIToolkitStringTableCollection` once empty

---

## 16. Migration Path

### Adding VContainer to the Project

VContainer is distributed as a UPM (Unity Package Manager) package via OpenUPM. The project uses `Packages/manifest.json` for package resolution and a GitLab CI pipeline (`.gitlab-ci.yml`) that runs `Unity.exe -batchmode -quit -buildWindows64Player` on a Windows runner. UPM packages are resolved automatically by Unity before compilation — no CI changes are needed.

#### Step 1 — Add OpenUPM scoped registry to `Packages/manifest.json`

Add a `scopedRegistries` block **before** the `dependencies` block. This tells Unity's package manager to look up `jp.hadashikick.*` and `com.cysharp.*` packages on the OpenUPM registry instead of the default Unity registry:

```json
{
  "scopedRegistries": [
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": [
        "jp.hadashikick",
        "com.cysharp"
      ]
    }
  ],
  "dependencies": {
    "jp.hadashikick.vcontainer": "1.16.8",
    "com.cysharp.messagepipe": "1.8.1",
    "com.cysharp.messagepipe.vcontainer": "1.8.1",
    ...existing dependencies...
  }
}
```

**Version pinning:** Use exact versions (not `latest`) for reproducible CI builds. Check https://openupm.com/packages/jp.hadashikick.vcontainer/ for the latest stable version.

#### Step 2 — Verify in Unity Editor

1. Open the project in Unity Editor
2. Open **Window > Package Manager**, switch to "In Project"
3. Confirm `VContainer`, `MessagePipe`, and `MessagePipe.VContainer` appear
4. Open **Edit > Project Settings > Player > Other Settings** — no assembly errors

#### Step 3 — Verify CI build

Push the `manifest.json` change to a branch and verify the CI pipeline (`create_build_main`) succeeds. Unity resolves packages before compilation, so the build will automatically download VContainer from OpenUPM on the CI runner. No changes to `.gitlab/workflows/build.bat` or `.gitlab-ci.yml` are needed.

**Offline runner caveat:** If the CI runner has no internet access, pre-download the packages into `Packages/` as embedded packages. The current runner (`hda-runner`) appears to have internet access (it uses `curl` for Discord notifications).

#### VContainer Version Updates

When updating VContainer or MessagePipe versions:

1. Change the version in `manifest.json`
2. Open Unity Editor — it resolves the new version and updates `packages-lock.json`
3. Commit both `manifest.json` and `packages-lock.json`
4. CI will automatically use the new version on next build

### Phase 0 — Preparation (non-breaking)

1. **Install VContainer + MessagePipe** — add `scopedRegistries` and dependencies to `manifest.json` (see above)
2. **Create** `KoniTrainer.Core.asmdef` — move domain models, interfaces, base classes, shared UI components
3. **Create** `RootLifetimeScope` — empty scope on a DontDestroyOnLoad GameObject in the first loaded scene
4. **Add** `[assembly: GeneratePropertyBagsForAssembly]` to Core assembly (enables `[CreateProperty]` code gen)

### Phase 1 — Extract Repositories from DataManager

See [Section 8](#8-datamanager-facade-migration) for the detailed facade approach.

1. Create `SQLiteConnection` wrapper (thin class owning the connection string)
2. Create `IUserRepository` / `SqliteUserRepository`
3. Create `ISurgeryRepository` / `SqliteSurgeryRepository`
4. Create `IPatientRepository` / `ResourcePatientRepository`
5. Create `IPreferencesRepository` / `SqlitePreferencesRepository`
6. Create `IAdminSettingsRepository` / `SqliteAdminSettingsRepository`
7. DataManager becomes a facade delegating to repositories
8. Register all repositories in `RootLifetimeScope`

### Phase 2 — Extract Services + Patient Selection

1. Create `ISessionService` / `SessionService`
2. Create `INavigationService` / `NavigationService`
3. Create `IPatientSelectionService` / `PatientSelectionService` with `PatientSelected` event
4. Localize `PatientSO` fields (replace `string` with `LocalizedString`)
5. Migrate `StatisticsService` from static to instance + interface
6. Register MessagePipe brokers for all events
7. Register all services in `RootLifetimeScope`

### Phase 3 — Migrate Features One by One

**Order (least coupled → most coupled):**

1. **Export** — already well-structured, just register in VContainer scope
2. **Calibration** — simple, isolated feature
3. **Patient Selection** — new feature extracted from Admin, with ViewModel + localization
4. **Authentication** — extract Presenters from LoginRegisterScreenManager
5. **Admin** — depends on repositories and PatientSelection
6. **Statistics** — extract presenters, add StatisticsNavigator
7. **MainMenu** — becomes thin shell with MainMenuNavigator
8. **Operation** — extract from GameManager, register scene MonoBehaviours
9. **OnBoarding** — depends on Operation, migrate last

**For each feature:**

1. Create `.asmdef` with explicit references (see [Section 5](#5-assembly-definitions))
2. Move files into feature folder (move in Unity Editor to preserve GUIDs)
3. Create `LifetimeScope` subclass, place MonoBehaviour in scene
4. Extract Presenter (plain C#) from ScreenManager
5. Create ViewModel if the feature has bindable display state
6. Wire Presenter to View in the LifetimeScope's entry point
7. Update UXML `<ui:Template>` paths if changed
8. Re-drag UIDocument UXML references in Inspector if needed
9. Test the feature in isolation

### Phase 4 — Responsive Design (Detailed)

#### 4.1 Foundation (Core changes)

1. Add `InputModeDetector` to `Core/UI/Responsive/`
2. Add `ResponsiveStyleApplier` to `Core/UI/Responsive/`
3. Register both in `RootLifetimeScope` as Singleton
4. Update `ViewBase` to call `_responsiveStyle.Apply(RootElement)` in `OnEnable`

#### 4.2 Create VR USS Files

1. Create `Core/UI/Styles/VR/VR_HitTargets.uss` — min sizes for all interactive elements
2. Create `Core/UI/Styles/VR/VR_Typography.uss` — font size overrides
3. Create `Core/UI/Styles/VR/VR_Spacing.uss` — padding, margin, gap overrides
4. All rules scoped under `.vr-mode` selector — zero impact on desktop mode

#### 4.3 Standardize USS Classes in Existing UXML

For each UXML template (do this screen by screen, starting with the most-used):

1. **Audit** — open in UI Builder, identify inline styles that should be class-based
2. **Extract** — replace inline `style="font-size: 14px; padding: 8px"` with USS classes like `class="text-body panel-content"`
3. **Verify** — desktop mode still looks identical (no visual regression)
4. **Add VR USS imports** — include the three VR USS files as `<Style>` elements
5. **Test VR mode** — toggle `InputModeDetector` to VR, verify enlarged hit targets

#### 4.4 UXML Audit — Screen by Screen

| Screen                 | Priority | Key Changes                                           |
|------------------------|----------|-------------------------------------------------------|
| **LoginRegisterScreen**    | High     | Enlarge login button, text fields, DSGVO checkbox     |
| **MainMenuScreen**         | High     | Enlarge sidebar buttons, increase sidebar width in VR |
| **PatientSelectionView**   | High     | Larger patient cards, more spacing                    |
| **ResultScreen**           | Medium   | Larger "Restart" / "Back" buttons                     |
| **StatisticsView**         | Medium   | Simplify chart density, larger axis labels            |
| **HeightAdjustmentScreen** | Low      | Already simple layout                                 |
| **OnBoardingScreen**       | Low      | Enlarge "Next" / "Back" buttons, callout text         |

#### 4.5 Navigation Flattening

1. Restructure Statistics to use tab bar instead of drill-down
2. Ensure every screen has a visible "Back" button (minimum 64px in VR mode)
3. Map VR controller B-button to "Back" action globally

#### 4.6 VR-Specific Interaction Polish

1. Add `:hover` / `:focus` states with thicker borders in VR mode
2. Increase scroll speed for VR ray interaction (ScrollView sensitivity)
3. Add visual feedback for "press" state (scale down 0.98 on `:active`)
4. Test with both ray pointer and hand tracking

### Phase 5 — Cleanup

1. Delete `DataManager` facade once all consumers use repositories
2. Delete `ApplicationManager` singleton once replaced by services
3. Delete `GameManager` singleton once replaced by `OperationService`
4. Delete `OnBoardingManager` singleton
5. Remove all `static Instance` patterns
6. Remove all `static event` / `static Action` declarations
7. Remove old namespace `VR_Koni` — replace with `KoniTrainer.{Feature}`
8. Verify all assembly references follow the dependency graph (no cycles)
9. Run full test suite

---

## Appendix: Naming Conventions

### C# Naming

| Element              | Convention                    | Example                                         |
|----------------------|-------------------------------|-------------------------------------------------|
| Namespace            | `KoniTrainer.{Feature}`         | `KoniTrainer.Operation`, `KoniTrainer.Core.Domain`  |
| Interface            | `I{Name}`                       | `IUserRepository`, `ISessionService`                |
| Repository           | `{Storage}{Entity}Repository`   | `SqliteUserRepository`, `ResourcePatientRepository` |
| Service              | `{Name}Service`                 | `SessionService`, `StatisticsService`               |
| Presenter            | `{View}Presenter`               | `LoginPresenter`, `OverviewPresenter`               |
| View (MonoBehaviour) | `{Name}View`                    | `LoginView`, `HomeView`                             |
| ViewModel            | `{Feature}ViewModel`            | `ExportViewModel`, `PatientSelectionViewModel`      |
| LifetimeScope        | `{Feature}Scope` / `{Scene}Scope` | `AuthenticationScope`, `OperationRoomScope`         |
| Navigator            | `{Feature}Navigator`            | `MainMenuNavigator`, `StatisticsNavigator`          |
| Event/Message        | `{PastTenseEvent}`              | `LoginStateChanged`, `PatientSelected`              |
| Assembly             | `KoniTrainer.{Feature}`         | `KoniTrainer.Core`, `KoniTrainer.Operation`         |

### UXML / USS Naming

| Element                     | Convention                          | Example                                                      |
|-----------------------------|-------------------------------------|--------------------------------------------------------------|
| UXML `name` attribute         | PascalCase, matches element purpose | `LoginButton`, `PatientList`, `SideBar`, `UsernameField`             |
| UXML file name              | PascalCase, matches view name       | `LoginView.uxml`, `MainMenuScreen.uxml`, `PatientDetailPanel.uxml` |
| USS file name (feature)     | PascalCase, matches feature/view    | `LoginRegister.uss`, `Statistics.uss`                            |
| USS file name (VR override) | `VR_{Purpose}.uss`                    | `VR_HitTargets.uss`, `VR_Typography.uss`, `VR_Spacing.uss`         |

### String Table Naming

| Element    | Convention                                               | Example                                                                  |
|------------|----------------------------------------------------------|--------------------------------------------------------------------------|
| Table name | PascalCase feature name                                  | `Auth`, `MainMenu`, `Common`, `PatientSelection`                                 |
| Key format | PascalCase, no separators                                | `Login`, `PasswordHint`, `LoginFailed`, `NoPatientSelected`                      |
| Key style  | Content-descriptive (what it says, not where it appears) | `Login` (not `LoginButtonText`), `PasswordHint` (not `PasswordFieldPlaceholder`) |

---

## Appendix: Key Decisions Summary

| Decision                | Recommendation                                                                  | Rationale                                                                        |
|-------------------------|---------------------------------------------------------------------------------|----------------------------------------------------------------------------------|
| **Messaging**               | MessagePipe                                                                     | Same author as VContainer, native integration, type-safe, scoped                 |
| **Presenter type**          | Plain C# (not MonoBehaviour)                                                    | Testable without GameObject, VContainer creates via `Register<T>`                  |
| **Data binding**            | `INotifyBindablePropertyChanged` for display, manual `RegisterCallback` for actions | UI Toolkit has no ICommand; hybrid is most pragmatic                             |
| **UXML placement**          | Co-located with feature C# code                                                 | Feature cohesion, easy to find related files                                     |
| **UXML** `src` **paths**          | Relative paths (not `project://database/`)                                        | Readable diffs, human-editable, survives bulk moves                              |
| **Shared styles**           | Single `KoniStyles.uss` aggregator with `@import`                                   | One `<Style>` line per UXML instead of 10+; `@import` paths are relative to USS file |
| **UIDocument in Inspector** | GUID-based asset reference (existing pattern)                                   | GUIDs survive moves; no code changes needed                                      |
| **Responsive design**       | USS class toggling (`.vr-mode`)                                                   | No media queries in UI Toolkit; class toggling is the standard approach          |
| **Database threading**      | Keep synchronous initially                                                      | Migrate to async later if frame drops observed                                   |
| **Patient localization**    | `LocalizedString` on PatientSO                                                    | Unity Localization native, works with existing table infrastructure              |
| **Patient events**          | `PatientSelected` via MessagePipe                                                 | Decouples selection UI from operation setup                                      |

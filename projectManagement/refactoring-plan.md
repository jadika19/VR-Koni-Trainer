# VR Koni Trainer - Forward Refactoring Plan

This document is now the active forward plan only. Historical implementation details for completed Phases 0-5.4 were removed because the important architectural rules live in `architecture.md`.

Keep this document focused on work that is still useful for future contributors:

- Phase 6: folder, namespace, state-name, UXML/USS moves, and localization-table cleanup
- Phase 7: assembly definition alignment
- Phase 7.5: Bootstrap scene and root lifetime ownership
- Phase 8: platform UI work
- Phase 9: tests, after the refactoring is structurally stable

## Current Status

| Phase / Task | Status | Notes |
|---|---|---|
| Phase 6 - Folder structure and localization alignment | Pending | Use Unity Editor moves for `.meta` stability; split remaining generic localization keys by feature |
| Phase 7 - Assembly definitions | Pending | Do after Phase 6 |
| Phase 7.5 - Bootstrap scene | Pending | Do before Phase 8 platform UI work |
| Phase 8 - Multi-platform UI | Pending | Quest / PC+Valve / Tablet |
| Phase 9 - Tests | Pending | Deferred until after refactoring |

## Implemented Baseline

A significant portion of the refactoring work to eliminate the God Class DatabaseManager and its numerous dependencies has been completed.
Future phases may rely on these baseline properties:

- production callers of `ApplicationManager.SwitchTo...`, `GameManager.Instance`, and `DataManager.Instance` for flow decisions have been removed
- pending onboarding launch state now lives on the root-scoped `OnboardingFlowService`
- return-to-main-menu paths use the same deterministic ConsultationRoom reload and target-restore flow
- `MainMenuScreenManager` restores from stable target state instead of stale view object references
- result-screen back, radial-menu home, radial-menu logout, repeat operation, onboarding return, and failed-operation persistence have been runtime-tested on PC/Valve paths
- `GameManager` owns operation-result persistence for terminal operation paths
- failed operations create exactly one database/statistics row; successful operations still require SDF frame data
- `DebugRuntimeDisplayMode` exists as an Editor/development-build diagnostic for Quest-like world-space ConsultationRoom behavior on PC/Valve

## Still-Relevant Follow-Ups

These follow-ups were collected from the old plan and recent runtime testing:

- Phase 6: rename current bindable `*ViewModel` classes to `*State`: `LoginState`, `RegisterState`, and `ExportState`.
- Phase 6B: move UXML/USS assets to feature folders through the Unity Editor, not Finder, so `.meta` references survive.
- Phase 6C: split remaining `UIToolkitStringTableCollection` keys into feature-specific string tables, including UXML `table` / `entry` updates.
- Phase 6C: verify unclear/legacy localization keys, especially `LoginViewPopupHeaderText`.
- Phase 7.5: remove or downgrade `ApplicationManager.instance` and the `RootLifetimeScope` duplicate guard after Bootstrap owns the persistent root.
- Phase 8: integrate the current `RuntimeDisplayMode` / `DebugRuntimeDisplayMode` diagnostic path with the final `IPlatformService`; do not duplicate platform checks again.
- Phase 9 or product decision: failed-with-cutout operations currently persist the row and depth data, but cutout/images may not appear later in statistics. Decide whether this is desired; if not, add a dedicated cutout-assets-ready event after the final persisted `Surgery.Id` is known.
- Later operation-flow cleanup: `OnboardingOperationStateController` still maps from `GameManager.GameState`. This is acceptable for now, but a future operation-state model would make the boundary clearer.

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

### 6.2.4 Phase 6C — Split localization tables and rename keys

Do this after Phase 6A/6B move checkpoints are stable. Unlike the folder moves, this phase changes references inside C# and UXML, so it should be a separate checkpoint.

Current problem:

- many UI strings still live in the generic `UIToolkitStringTableCollection`
- several UXML files reference localization entries by table GUID or entry id
- key names mix old screen-path naming with newer feature-oriented names
- the same feature may read localization from C#, UXML, and custom UXML attributes such as `InfoHover table="..." tableentry="..."`

Target table split:

| Current / legacy source | Target table | Scope |
|---|---|---|
| `Common` | `Common` | shared actions and generic labels: `Ok`, `Cancel`, `Save`, `Delete`, `Back`, `Continue`, `Yes`, `No` |
| `Auth` and login/register keys from `UIToolkitStringTableCollection` | `Auth` | login, register, DSGVO, auth validation messages |
| main-menu navigation/home/settings/admin/guide/tutorial/about keys from `UIToolkitStringTableCollection` | `MainMenu` | main-menu shell and non-statistics tabs |
| statistics keys from `UIToolkitStringTableCollection` | `Statistics` | statistics overview, details, charts, filters, graph labels, explanations |
| `ResultScreen` and operation result keys from `UIToolkitStringTableCollection` | `Operation` | result screen, patient screen, height adjustment, operation-room UI |
| `Patients` | `Patients` | patient medical-history and medication text |
| `OnBoarding` plus onboarding GUID/id UXML references | `OnBoarding` | onboarding lessons, buttons, step labels |
| `Export` | `Export` | export and database-upload UI |
| `UIAboutStringTable` / `UIAboutTable` | `About` or `MainMenu` | prefer `MainMenu` if these strings are only used inside the About tab; otherwise use `About` |
| `Tutorials` | `Tutorials` | tutorial lesson UI if it remains separate from onboarding |

Naming convention:

- Use semantic dot-separated keys: `<Feature>.<ViewOrArea>.<Element>.<Property>`.
- Use PascalCase segments after the table name.
- Do not include implementation folders such as `UXML`, `SubViews`, `Scripts`, or `UIToolkit` in keys.
- Do not include the word `Text` unless the property really needs to distinguish multiple textual values on the same element.
- Prefer stable UI meaning over current class/file names.
- Shared actions belong in `Common`, not in feature tables.

Examples:

| Old style | New table | New key |
|---|---|---|
| `MainMenuScreenHomeButtonLabelText` | `MainMenu` | `Navigation.Home.Label` |
| `MainMenuScreenLogoutButtonLabelText` | `MainMenu` | `Navigation.Logout.Label` |
| `LoginViewPopupHeaderText` | `Auth` | decide exact meaning; likely `Login.Error.Header` or remove if unused |
| `MainMenuStatisticsGraphsSubViewDepthGraphXAxisLabel` | `Statistics` | `Graphs.Depth.XAxisLabel` |
| `DepthGraphExplanation` | `Statistics` | `Graphs.Depth.Explanation` |
| `MainMenuAdminSubViewPatientSelectionTabPatientsTitle` | `MainMenu` | `Admin.PatientSelection.Patients.Title` |
| `OnBoardingContinue` | `OnBoarding` | `Navigation.Continue.Label` |
| `CutoutViewer` | `Operation` | `CutoutViewer.Open.Label` |

C# update rules:

- Add explicit constants to `ProjectConstants` for every target table, for example `StringTableMainMenu`, `StringTableStatistics`, `StringTableOperation`, and `StringTableOnBoarding`.
- Replace hardcoded `"UIToolkitStringTableCollection"` in C# with the target `ProjectConstants` table constant.
- Replace old key strings with the new semantic keys.
- Keep `LocalizationHelper.L(key, table)` as the simple creation helper unless a richer typed localization wrapper is introduced later.
- Do not move or rename localization tables from code-only changes. Create/rename tables in Unity's Localization window so shared table data and locale assets stay consistent.

UXML update rules:

- Update all `<localize:LocalizedString ... table="..." entry="..."/>` references.
- Replace table GUID references with explicit table names.
- Replace `entry="Id(...)"` references with semantic key names.
- Update custom localized controls, especially `InfoHover table="..." tableentry="..."`.
- After changing UXML localization references, open the affected UXML in UI Builder if practical and check that no missing-entry warnings are shown in Play Mode.

Recommended migration order:

1. Create any missing target tables in Unity Localization: `MainMenu`, `Statistics`, `Operation`, and optionally `About`.
2. Move/copy entries from `UIToolkitStringTableCollection` into the target table with the new key.
3. Update C# constants and C# `LocalizedString` references for one feature.
4. Update UXML and custom UXML attributes for the same feature.
5. Run the affected UI flow.
6. Repeat feature by feature.
7. When all references are migrated, run the localization cleanup tool and remove unused entries from `UIToolkitStringTableCollection`.

Verification:

- `rg "UIToolkitStringTableCollection" Assets/VR_Koni` only finds intentionally deferred legacy references.
- `rg "table=\"GUID:|entry=\"Id\\(" Assets/VR_Koni/**/*.uxml` finds 0 references, unless a specific third-party/tutorial asset is intentionally deferred and documented.
- Login/Register, MainMenu tabs, Statistics, Operation result screen, Onboarding, Export, and About render localized labels in English and German.
- Switching locale at runtime still updates labels that previously supported runtime updates.
- Missing-key warnings are treated as migration failures.

### 6.2.5 Do not move in Phase 6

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

### 6.2.6 Suggested editor workflow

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

### 6.5 Additional follow-ups to carry into Phase 6

These items were discovered during the earlier phases and are still reasonable, but not yet fully implemented:

- Rename bindable display data types from `*ViewModel` to `*State`: `LoginViewModel` -> `LoginState`, `RegisterViewModel` -> `RegisterState`, and `ExportViewModel` -> `ExportState`.
- Rename related view methods/variables from `SetViewModel(...)` / `viewModel` to `SetState(...)` / `state` where they refer to bindable display state.
- Update `ExportPhase` comments and export tests to use `ExportState` terminology.
- Move UXML/USS assets into feature folders only through the Unity Editor so `.meta` GUIDs and `UIDocument` references survive.
- Split old `UIToolkitStringTableCollection` entries into feature-specific localization tables and update C# plus UXML references.
- Verify old localization keys during the Phase 6 cleanup, especially `LoginViewPopupHeaderText`, whose purpose was unclear in the older plan.
- Keep scene-facing `UI/Views/**/*.cs`, scopes, operation-room components, SDF components, and onboarding runtime code in place unless there is a dedicated follow-up plan for those areas.

### 6.6 Verification

- Unity compiles after each move group ✓
- Affected UI screens still load after each UI asset move group ✓
- UXML template/style references still resolve ✓
- UXML localization table/key references resolve ✓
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

### 7.5.6 Follow-ups to decide after bootstrap

- Remove or downgrade the temporary `ApplicationManager.instance` guard once `ApplicationManager` lives only under the persistent Bootstrap root.
- Remove the normal-runtime `RootLifetimeScope` duplicate guard once `ConsultationRoom` no longer contains a root scope.
- Consider introducing a small operation result/state model so `OnboardingOperationStateController` no longer maps directly from `GameManager.GameState`. This is not urgent because the current ownership boundary is explicit, but a model would make future students less dependent on `GameManager` details.

### 7.5.7 Verification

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

### 7.5.8 Stop conditions

Do not close this phase if any of these are true:

- `RootLifetimeScope` still exists in `ConsultationRoom`.
- Returning from VR creates a second root scope, even briefly.
- A scene scope can parent itself to a root that is about to be destroyed.
- `SessionService.CurrentUser` is lost during operation -> main-menu navigation.
- The app only works when the Unity Editor scene is manually opened in a special order.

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
4. A decision on how the existing `RuntimeDisplayMode` / `DebugRuntimeDisplayMode` diagnostic toggle should be integrated with the final platform service

---

### 8.0 Current diagnostic mode to preserve

Current code already has a development diagnostic path:

- `RuntimeDisplayMode.UseWorldSpaceConsultationRoom` is the shared decision used by `ApplicationNavigationService` and `UIPanelSettingsSwitcher`.
- Quest/Android returns world-space automatically.
- `DebugRuntimeDisplayMode` can force world-space ConsultationRoom mode in the Editor/development builds and start XR for PC/Valve Quest-simulation testing.

Phase 8 should either keep this as a dev-only override around `IPlatformService`, or replace it with an equivalent platform-service override. Do not go back to separate platform checks in navigation and panel switching.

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
4. Surgery done -> `NavigateToMainMenu(MainMenuTarget.Statistics, NavigationContext.ResultScreenBackToMainMenu)` -> ConsultationRoom scene **fully reloads**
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

Tests are deliberately deferred until after the structural refactoring is stable. Do not add broad test infrastructure while Phase 6/7 moves are still changing namespaces and assembly references.

### 9.0 Setup

Unity Editor: create or update an Editor test assembly under `Assets/VR_Koni/Tests/Editor/`.

Recommended assembly references after Phase 7:

- `VR_Koni.Core`
- `VR_Koni.Domain`
- `VR_Koni.Infrastructure` only where repository implementations are tested
- feature UI asmdefs for presenter tests, such as `VR_Koni.UI.Auth`, `VR_Koni.UI.MainMenu`, or `VR_Koni.UI.Operation`
- NSubstitute or another Unity-compatible mocking package, if not already present

### 9.1 Presenter unit tests

Add focused Edit Mode tests around the plain C# presenter/state classes after Phase 6 has finished the `*ViewModel` -> `*State` renames.

Recommended coverage:

- auth presenter: successful login updates state and invokes the injected success/navigation callback
- auth presenter: failed login clears loading state and exposes an error through `LoginState`
- register presenter: validation errors update `RegisterState` without navigating
- settings presenter: bind pushes preferences into the view contract; changes save through the preference repository/service
- statistics presenter: current user loads only that user's surgeries; no user produces an empty state and no repository query
- patient-selection presenter: selecting a patient refreshes the selected patient/detail state
- operation/result presenter: success, failure, and failed-with-cutout rows render deterministic result state
- export presenter: export progress and validation use `ExportState` terminology

Avoid asserting localized display strings exactly. Assert state transitions, repository/service calls, and visible/hidden flags.

### 9.2 Lifecycle Play Mode smoke tests

Tests were deliberately removed from Phase 5 and deferred here. Add Play Mode tests or a small automated smoke-test harness for the lifecycle paths identified during Phase 5:

- existing user -> start operation -> fail -> back to statistics
- existing user -> start operation -> fail -> repeat -> fail -> back to statistics
- existing user -> start with onboarding -> operation -> back to statistics
- new user -> onboarding -> operation -> back to statistics
- completed onboarding user -> operation -> back to statistics
- debug surgery -> result screen -> back to statistics
- `DebugRuntimeDisplayMode` Quest-simulation path on PC/Valve: headset-first Login/MainMenu, operation, return to MainMenu
- headset present/not-present panel behavior while main menu is active
- logout after returning from operation

Each smoke test should verify the active scene, visible main-menu view, clickable navigation buttons, selected sidebar state, terminal operation row count, and absence of duplicate event handling.

### 9.3 Verification

- Run presenter tests: Unity Editor -> **Window -> General -> Test Runner** -> Edit Mode -> Run All
- Run lifecycle smoke tests: Unity Editor -> **Window -> General -> Test Runner** -> Play Mode -> Run All
- All tests green
- Presenter tests keep MonoBehaviour dependencies out of presenter code
- Lifecycle smoke tests cover result-screen back, radial-menu home, radial-menu logout, repeat operation, onboarding entry, and `DebugRuntimeDisplayMode`

---

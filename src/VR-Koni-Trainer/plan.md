# Plan For Issue 897: Split Export Dialog Coordination From ExportPresenter

## Planning Status

This is a planning document only. Do not implement until the plan is accepted.

Issue source: `issue897.md`.

Architecture source: `architecture.md`.

Epic source: `epic.md`.

## Epic Alignment And Challenge To The Issue

The epic changes the tradeoff. Export/upload is not just a standalone admin action:
it is the existing "send operation-data package out" side of a broader
multi-device review workflow. The complementary side will list/download/register
read-only review packages on PC/tablet.

That means some separation of UI ceremony from workflow has real value, but only if
the extraction stays small and concrete.

Useful gain:

- future admin review-source flows will likely need the same dialog pattern:
  confirmation, progress, cancellation, success/failure
- keeping package workflow decisions in presenters while centralizing dialog
  attach/dismiss/progress UI avoids duplicating visual-tree ceremony
- progress localization is UI presentation work, not export/upload workflow
- the presenter remains focused on state transitions and service calls, matching
  the MVP guidance in `architecture.md`

Not useful:

- creating a generic dialog framework
- introducing interfaces without tests that use them
- moving export/upload workflow decisions into a UI helper
- changing provider boundaries in this issue
- changing Nextcloud upload behavior while the review-source provider model is still
  being designed

Conclusion:

- Keep issue897 only if it is a minimal `ExportDialogController` extraction.
- If implementation starts growing beyond active-dialog lifecycle and progress UI,
  stop and discuss again.
- The real epic-facing provider split belongs to a later issue, where upload and
  review package providers can be designed together.

Accepted refinements for this plan:

- `ProgressContent` must be fully encapsulated inside `ExportDialogController`.
  `ShowProgress(...)` must not return it, and `ExportPresenter` must not hold or
  pass a `ProgressContent` reference.
- Avoid `ShowResult(..., bool isUpload, ...)`. Use explicit methods:
  `ShowExportResult(...)` and `ShowUploadResult(...)`.
- Fix the existing `RunExportAsync` button-state defect while touching the method:
  export should call `SetButtonsEnabled(false)` while running, matching the upload
  flow.
- Remove `ExportPresenter.GetSavedNextcloudUrl()`. It is a layering smell because
  another class asks the presenter for stored preference data. The saved URL should
  come from the existing session state in the admin view/provider setup, not from
  the export workflow presenter. Do not add a direct repository read in the view for
  this; `architecture.md` says views should not call repositories, and
  `SessionService` already loads the current user's preferences at login.

## Goal

Reduce `ExportPresenter` responsibility by moving export/upload dialog lifecycle and
progress-dialog mutation into a small UI coordination boundary.

The presenter should remain responsible for workflow decisions:

- reacting to export/upload button clicks
- checking `ExportState.IsRunning`
- starting export/upload tasks
- updating `ExportState`
- calling `IExcelExportService` and `IUploadOrchestrator`
- owning cancellation-token lifecycle unless we explicitly decide otherwise
- enabling/disabling export and upload buttons

The new controller should own UI ceremony:

- adding/removing the current dialog from the dialog layer
- creating/showing export/upload confirmation dialogs
- creating/showing the progress dialog
- owning the active `ProgressContent`
- updating progress content text and percent without exposing `ProgressContent` to
  `ExportPresenter`
- creating/showing success/cancelled/failed result dialogs
- dismissing active dialogs during disposal or cancelled folder selection

## Architecture Alignment

This follows the project rules:

- Presenters remain plain C# behavior objects.
- State remains passive; `ExportState` does not own workflow.
- Views do not call repositories or services.
- No new static singleton access.
- No service or data class gains a UI Toolkit dependency.
- UI Toolkit dependencies stay in the feature/UI coordination layer.
- No Unity Editor work is required for this issue because this is C# code only.

This issue should not change provider boundaries. `IUploadProvider` still depends on
UI Toolkit for now; that is a later issue.

## Current Code Findings

Relevant files:

- `Assets/VR_Koni/Features/Export/ExportPresenter.cs`
- `Assets/VR_Koni/Features/Export/ExportDialogFactory.cs`
- `Assets/VR_Koni/Features/Export/ExportState.cs`
- `Assets/VR_Koni/Features/Export/Data/ExportProgress.cs`
- `Assets/VR_Koni/Features/Export/Data/ExportResult.cs`
- `Assets/VR_Koni/UI/Components/Dialog/ProgressContent.cs`
- `Assets/VR_Koni/UI/Views/MainMenu/SubViews/Admin/Scripts/MainMenuAdminView.cs`

Current `ExportPresenter` responsibilities that should move:

- `dialogLayer`
- `currentDialog`
- `ShowDialog(Dialog dialog)`
- `DismissDialog()`
- direct creation of `ProgressContent`
- direct `ExportDialogFactory.CreateProgressDialog(...)` calls
- direct progress-content mutation in `CreateProgressHandler`
- any `ProgressContent` local variable or field in `ExportPresenter`
- direct result-dialog selection in `HandleResult`
- direct confirmation-dialog creation in `OnExportClicked` and `OnUploadClicked`
- `ResolveStatusMessage(...)`, unless we choose to keep localization in the presenter
- `GetSavedNextcloudUrl()`

Current nearby dependency note:

- `MainMenuAdminView` already has `ISessionService` and `IPreferencesRepository`.
- `SessionService` loads `CurrentUser.Preferences` from `IPreferencesRepository`
  during login.
- `MainMenuAdminView.SaveNextcloudUrl(...)` already updates
  `CurrentUser.Preferences.NextcloudUrl` and persists it through
  `IPreferencesRepository.SaveAsync(...)`.
- Therefore the initial Nextcloud URL can be read from
  `sessionService.CurrentUser?.Preferences?.NextcloudUrl ?? ""` in the existing
  provider setup, without querying `ExportPresenter`.
- Do not replace this with `prefsRepo.GetForUser(...)` in `MainMenuAdminView` in
  this issue. That would work around `SessionService` and deepen an existing view to
  repository dependency.
- If later provider settings become their own presenter/controller, this preference
  access should move there. That is part of the later provider-boundary issue, not
  this dialog-coordination issue.

Current `ExportPresenter` responsibilities that should stay:

- `exportService`
- `uploadOrchestrator`
- `ExportState`
- `IFolderPicker`
- `ISessionService`
- current upload provider state
- button lookup and event subscription for this issue
- cancellation token setup/disposal
- calling export/upload services
- interpreting `ExportResult` into state transitions
- provider readiness and upload button state

## Proposed Design

Add a small class in `Assets/VR_Koni/Features/Export`, for example:

```csharp
public class ExportDialogController
{
    public void Attach(VisualElement dialogLayer);

    public void ShowExportConfirmation(Action onConfirm, Action onCancel);
    public void ShowUploadConfirmation(Action onConfirm, Action onCancel);

    public void ShowProgress(Action onCancel);
    public void UpdateProgress(ExportProgress progress);

    public void ShowExportResult(ExportResult result, Action onDismiss);
    public void ShowUploadResult(ExportResult result, Action onDismiss);
    public void Dismiss();
}
```

The exact method names can be adjusted during implementation, but the boundary
should stay clear:

- `ExportPresenter` decides *when* to show a dialog.
- `ExportDialogController` knows *how* to create, attach, update, and dismiss it.

The controller can keep using `ExportDialogFactory` internally. That avoids
changing dialog construction and localization keys.

`ProgressContent` should be completely encapsulated in the controller. The presenter
must not hold or pass a `ProgressContent` reference. The controller should keep a
private `currentProgressContent` field after `ShowProgress(...)` and update that
field from `UpdateProgress(...)`.

No interface should be added unless tests require one.

## Progress Localization

Current progress localization is inside `ExportPresenter.ResolveStatusMessage`.

Preferred move:

- Move status-message resolution into `ExportDialogController`.
- `ExportPresenter.CreateProgressHandler` becomes mostly:

```csharp
return new Progress<ExportProgress>(progress =>
{
    if (ct.IsCancellationRequested) return;
    exportState.SetProgress(progress);
    dialogController.UpdateProgress(progress);
});
```

Reason:

- Resolving localized text is UI presentation work.
- Services already report localization keys, not localized strings.
- This keeps service/data classes free of localization/UI dependencies.

## Implementation Steps

1. Add `ExportDialogController`.
   - Store the attached `VisualElement dialogLayer`.
   - Store the current `Dialog`.
   - Store the current `ProgressContent`.
   - Move `ShowDialog` / `DismissDialog` behavior into it.
   - Wrap `ExportDialogFactory` calls.
   - Move progress status localization into it.

2. Update `ExportPresenter`.
   - Construct the controller directly in `ExportPresenter`.
   - Do not register the controller in VContainer for this issue.
   - If tests later need replacement, extract an interface at that point instead of
     adding a concrete VContainer registration now.
   - Pass `dialogLayer` to the controller in `Setup(...)`.
   - Replace direct `ShowDialog(...)` calls with controller methods.
   - Replace direct `DismissDialog()` calls with `dialogController.Dismiss()`.
   - Replace direct progress-content creation and updates with
     `dialogController.ShowProgress(...)` and `dialogController.UpdateProgress(...)`.
   - Keep state transitions and export/upload service calls in the presenter.
   - Fix the existing `RunExportAsync` button-state defect by disabling buttons while
     export is running, matching upload behavior.
   - Remove `GetSavedNextcloudUrl()` from `ExportPresenter`.

3. Update disposal.
   - `ExportPresenter.Dispose()` should still unsubscribe button handlers, clean up
     the current provider, cancel/dispose CTS, and dismiss the active dialog through
     the controller.

4. Update `MainMenuAdminView` minimally.
   - Replace `exportPresenter.GetSavedNextcloudUrl()` with the existing
     `sessionService.CurrentUser?.Preferences?.NextcloudUrl ?? ""`.
   - Keep `SaveNextcloudUrl(...)` behavior unchanged.
   - Do not redesign provider setup in this issue.

5. Update comments.
   - `ExportPresenter` XML summary should no longer say it owns dialog lifecycle.
   - `ExportDialogFactory` summary should no longer say dialogs are shown/removed by
     `ExportPresenter`; use "dialog controller/presenter layer" wording.
   - Clean up stale `ViewModel` wording in `ExportState` comments.

6. Validate behavior.
   - Run export tests if possible.
   - Do not add new presenter/controller tests in this issue.
   - Use the manual verification checklist below for dialog behavior.

## Registration Decision

Recommended option:

- Construct `ExportDialogController` directly inside `ExportPresenter`.

Pros:

- Avoids VContainer registration ceremony for a small UI helper.
- Keeps the issue focused on reducing presenter UI mechanics, not expanding the
  composition graph.
- The controller has no service dependencies and no persistent app state.

Cons:

- Harder to mock directly.

Rejected alternative:

- Register `ExportDialogController` in `ConsultationRoomScope` and inject it.

Pros:

- More consistent with dependency injection.
- Easier to replace/mock if presenter tests are added.

Cons:

- Adds composition noise for a small view helper.

Recommendation:

- Use direct construction for this issue.
- If tests later need replacement, extract an interface then. Do not add a concrete
  VContainer registration now just for consistency.

## Acceptance Criteria Mapping

- A small dialog/progress coordinator owns adding/removing export dialogs and
  updating progress content.
  - `ExportDialogController` owns dialog layer, active dialog, progress-content
    updates, and dialog dismissal.
  - `ExportPresenter` does not hold a `ProgressContent` reference.

- `ExportPresenter` still decides the export/upload flow but no longer embeds all
  dialog construction and progress-content mutation details.
  - Presenter keeps `RunExportAsync`, `RunUploadAsync`, `HandleResult` or equivalent
    workflow logic.
  - Presenter delegates dialog creation/display/update to the coordinator.
  - Presenter no longer exposes `GetSavedNextcloudUrl()` or other preference data
    accessors.

- Export confirmation, progress, success, failure, and cancellation dialogs behave
  as before.
  - Existing factory methods and localization keys are reused.
  - Existing defect fixed: export buttons are disabled during export and re-enabled
    afterwards, matching upload's running-state behavior.

- Upload confirmation, progress, success, failure, and cancellation dialogs behave
  as before.
  - Existing factory methods and localization keys are reused.
  - Saved Nextcloud URL still pre-populates the provider UI.
  - Nextcloud URL changes still persist through `IPreferencesRepository`.

- No service or data class gains a UI Toolkit dependency.
  - Only feature/UI classes use `VisualElement`, `Dialog`, and `ProgressContent`.

- Existing export tests pass.
  - Existing export service/state tests should still pass.
  - No new presenter/controller tests are required for this issue.
  - Dialog behavior is covered by manual verification.

- Modified files have no new Rider warnings.
  - Follow explicit types, camelCase private fields, block-scoped namespaces, and no
    broad style-only rewrites.

## Manual Verification Checklist

Because current tests mostly cover export state/service contracts rather than dialog
UI behavior, manual checks are likely needed after implementation:

- Export button opens confirmation dialog.
- Export cancel closes confirmation without starting export.
- Export confirm opens progress dialog.
- Export buttons are disabled while export is running and re-enabled afterwards.
- Export folder picker cancel closes progress and resets state.
- Export success shows success dialog.
- Export failure shows failure dialog with error text.
- Export cancellation shows cancelled dialog.
- Upload button is disabled until provider is ready.
- Upload confirmation appears when provider is ready.
- Upload progress updates percent and localized status.
- Upload success/cancel/failure result dialogs behave as before.
- Disabling/unloading the admin view disposes presenter and removes active dialog.

## Out Of Scope

- Splitting upload provider UI from upload transport.
- Refactoring `NextcloudPublicShareProvider`.
- Refactoring `ExcelExportService`.
- Adding a generic reusable dialog framework for all features.
- Adding an interface for the dialog controller unless tests require it.
- Changing UXML, USS, localization string tables, scenes, prefabs, or assets.
- Changing export/upload user-facing text.
- Changing operation/navigation lifecycle.

## Resolved Decisions

- Construct `ExportDialogController` directly in `ExportPresenter`.
- Do not register the concrete controller in VContainer.
- If tests later require replacement, extract an interface then.
- Do not add new presenter/controller tests in this issue.
- Clean up stale `ViewModel` wording in `ExportState` comments.

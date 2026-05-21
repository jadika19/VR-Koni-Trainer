# Issue Plan: Split Upload Provider UI From Upload Transport

## Reasonableness Check

The issue is reasonable and should be done before the review-source epic builds more
provider-style behavior.

Current findings:

- `IUploadProvider` depends on `UnityEngine.UIElements.VisualElement`, so the
  provider contract is both a transport strategy and a UI composition contract.
- `NextcloudPublicShareProvider` currently owns URL field binding, validation label
  updates, localization lookups, persisted URL callbacks, Nextcloud public-share URL
  parsing, WebDAV request construction, and upload execution.
- `UploadOrchestrator` only needs a transport-capable provider, but it receives the
  coupled UI provider.
- `MainMenuAdminView` currently creates the concrete provider and lets the provider
  initialize UI into `ProviderFieldsContainer`.

This coupling conflicts with the epic because review-source package
listing/downloading will likely need the same Nextcloud public-share URL and WebDAV
logic without upload UI Toolkit elements. Separating the transport now reduces the
risk of duplicating Nextcloud parsing and WebDAV behavior later.

The issue is also appropriately scoped: it preserves the existing public-share URL
workflow and upload packaging flow while changing ownership boundaries.

The updated formulation of issue `#856` does not change this conclusion. It makes
the conclusion stronger: `#856` explicitly keeps the application database local for
preferences/settings and introduces a first-class, source-aware boundary only for
operation/statistics review data. This upload issue should follow the same style of
boundary: keep UI state and persistence callbacks local to the admin upload UI, and
make the Nextcloud/WebDAV transport a UI-free service that can later be reused by
review-package listing/downloading.

## Options

### Option A: Minimal Interface Split

Keep `NextcloudPublicShareProvider` mostly intact but remove
`Initialize(VisualElement)` from `IUploadProvider`. Add a separate UI controller that
sets properties on the provider.

Pros:

- Smallest diff.
- Lower immediate regression risk.
- `UploadOrchestrator` can be tested without constructing UI Toolkit elements.

Cons:

- `NextcloudPublicShareProvider` may still retain too much UI-adjacent state unless
  carefully cleaned up.
- URL validation and localized UI messages can remain entangled with transport
  concerns.
- Less useful for future download/list providers because parsing and WebDAV helpers
  may still be embedded in an upload-specific class.

### Option B: Transport Service Plus UI Adapter

Create a UI-free Nextcloud upload transport and a separate UI adapter/controller for
provider settings.

Expected shape:

- `IUploadProvider`: transport-only upload contract.
- `NextcloudPublicShareProvider`: UI-free upload provider.
- `NextcloudPublicShareSettings` or equivalent state object: stores the current URL
  and parsed readiness state.
- `NextcloudPublicShareProviderUiController`: binds the UXML field, validates input,
  updates localized validation labels, persists URL changes, and raises readiness.
- Optional small parser/helper such as `NextcloudPublicShareUrlParser`.

Pros:

- Cleanly satisfies the acceptance criteria.
- Preserves MVP boundaries: UI controller handles elements; transport handles upload.
- Makes Nextcloud URL parsing reusable for later package list/download work.
- Transport-level tests can cover URL parsing and upload readiness without UI
  Toolkit.
- Keeps future review-source providers from inheriting upload UI coupling.

Cons:

- Medium diff across `IUploadProvider`, `NextcloudPublicShareProvider`,
  `MainMenuAdminView`, `ExportPresenter`, tests, and possibly names.
- Requires careful event ownership so upload button readiness is still updated.
- Some localization remains in the UI adapter and upload result messages unless a
  separate message service is introduced.
- Needs discipline to avoid copying a mutable global "current provider" pattern too
  widely. The current selection can exist in UI/workflow state, but transport should
  receive plain settings and should not query UI objects.

### Option C: General Provider Framework

Introduce generic provider descriptors, provider factories, settings adapters, and
transport factories for upload and future review-source operations.

Pros:

- Strong long-term extensibility if many provider types are expected.
- Could create a unified provider registration model for upload, list, and download.

Cons:

- Too much abstraction for this issue.
- Higher risk of changing behavior in admin upload UI.
- The review-source provider needs are not concrete enough yet to justify the
  framework.
- More likely to create lifecycle or composition complexity in Unity.

## Recommended Direction

Use Option B, but keep it intentionally small. Split the concrete Nextcloud upload
provider into transport, settings/state, parser, and UI adapter only where those
parts already exist implicitly.

Do not build a generic provider framework in this issue. The goal is a clean
transport/UI boundary and reusable Nextcloud URL parsing, not a final provider
platform for the whole epic.

This aligns best with branch `origin/856-switchable-data-source-infrastructure` and
the current `#856` issue wording. The started branch already moves toward explicit
infrastructure boundaries by separating live and review database connections. The
important lesson for this upload issue is the boundary shape, not the exact
implementation:

- local app state remains local and writable
- review/operation transport concerns are accessed through explicit services
- code resolves the active source at the boundary where it is needed
- UI lifecycle and service/transport contracts are kept separate

For upload providers, the equivalent shape is:

- `MainMenuAdminView` and the provider UI controller own UI Toolkit elements,
  validation labels, and preference persistence
- `IUploadProvider` and the Nextcloud transport own only upload readiness and upload
  execution
- a small Nextcloud URL parser/settings object is reusable by later review-package
  list/download providers
- `UploadOrchestrator` continues to receive only transport, just as review
  repositories in `#856` should receive only source-aware database access rather
  than scene/UI state

Avoid Option C for now. The `#856` issue asks for concrete source-aware
infrastructure, not a broad generic data-source framework, and this upload issue
should use the same conservative level of abstraction.

Before the C# refactor starts, rename the current `Features/Export` feature to
`Features/DataTransfer` in the Unity Editor. The existing feature already contains
Excel export, upload packaging, upload provider code, dialogs, and upload views; the
name `Export` is too narrow once review-source package download/import work arrives.

`DataTransfer` is a better boundary than adding a generic `Core.Transport` layer now:

- it covers export, upload, download, and import/review-package transfer workflows
- it keeps transfer-specific result types out of Domain, where they do not belong
- it avoids creating a cross-feature abstraction before the review-source download
  and list contracts are concrete
- it keeps the folder structure shallow while giving upload/import/export code one
  coherent feature home

Because this rename touches Unity assets, `.meta` files, UXML assets, and the asmdef,
it must be done in the Unity Editor by a developer before implementation continues.
After the Editor move, the code namespace can be updated from
`VR_Koni.Features.Export` to `VR_Koni.Features.DataTransfer`, and the asmdef can be
renamed from `VR_Koni.Export` to `VR_Koni.DataTransfer`.

## Decisions

The following questions from the Options and Open Questions sections were answered
before implementation:

- **Feature boundary**: rename the current `Export` feature to `DataTransfer` in the
  Unity Editor before code implementation continues. The feature should own export,
  upload, future download/import package-transfer code, and their shared transfer
  contracts. Do not create a generic `Core.Transport` abstraction for this issue.
- **`TransferResult` placement**: move to a standalone top-level class under
  `Features/DataTransfer/Shared`. It is shared by upload now and future
  upload/download transfer workflows, but it is not a Domain model and should not be
  placed under `Domain`. It is also not specific to the interface contract and should
  not be nested inside `IUploadProvider`.
- **Concrete class name**: keep `NextcloudPublicShareProvider`. The class is named
  after the service it connects to, not the operation it performs. It implements
  `IUploadProvider` now and can implement additional transport interfaces (package
  list, download) for the review-source epic without renaming or duplicating the
  URL/auth logic.
- **`Unbind()` ownership**: `MainMenuAdminView.OnProviderChanged` is responsible for
  calling the outgoing UI controller's `Unbind()` when the user switches provider.
  `ExportPresenter` must not touch the UI controller; it only receives and releases
  the transport.

## Proposed Architecture

### `TransferResult`

Move the nested `TransferResult` class out of `IUploadProvider` and into its own file
under `Features/DataTransfer/Shared`, using
`VR_Koni.Features.DataTransfer.Shared`. The type is reused by upload now and can
later be reused by review-source download/list work inside the same feature. Do not
put it in `Domain`, because it describes transfer workflow outcome rather than
clinical or business domain data.

Replace any localized string message field with a typed `TransferResultCode` enum so
the transport carries no localization dependency. Update all references in
`IUploadProvider`, `NextcloudPublicShareProvider`, `ExportPresenter`,
`UploadOrchestrator`, tests, and mocks.

The `TransferResultCode` enum should cover the existing result states:

- `Success`
- `Failed`
- `Error`
- `ProviderNotReady`
- `FileNotFound`

The layer that displays the result (dialog controller or presenter) maps the code to
a localized string using the existing Export string table keys
(`NextcloudUploadSuccess`, `NextcloudUploadFailed`, etc.).

### Transport Contract

Change `IUploadProvider` so it has no UI Toolkit dependency:

- `bool IsReady { get; }`
- `event Action<bool> OnReadyStateChanged`
- `Task<TransferResult> UploadAsync(string zipFilePath, IProgress<float> progress,
  CancellationToken ct = default)`

Remove from `IUploadProvider`:

- `Initialize(VisualElement container)`
- `Cleanup()` if cleanup only exists for UI event unsubscription

If a provider still has transport cleanup later, use `IDisposable` or a dedicated
transport lifecycle contract, but this issue should not invent one without a current
need.

### Nextcloud URL Settings And Parser

Introduce two focused pieces:

- `NextcloudPublicShareUrlParser`: a static class with pure parsing methods.
- `ParsedNextcloudUrl`: an immutable record or readonly struct returned by the
  parser, carrying the validated URL, extracted share token, and computed WebDAV
  base URL. Invalid or empty input produces a `ParsedNextcloudUrl` that reports
  `IsValid = false`; the transport and UI controller check this flag instead of
  re-parsing.

The UI controller holds the current URL string, calls the parser on each field
change, and passes the resulting `ParsedNextcloudUrl` to the transport. The
transport receives a `ParsedNextcloudUrl` and does not re-parse.

This shape is:

- trivially testable (pure static methods, immutable value)
- reusable for download/list providers in the review-source epic
- consistent with the architecture's preference for passive data objects

Keep parsing independent from `VisualElement`, labels, and localized strings.

### Nextcloud Upload Transport

Refactor `NextcloudPublicShareProvider` into a UI-free transport. Keep the existing
name — the class represents the Nextcloud public share transport and will grow to
implement additional interfaces (list, download) in the review-source epic.

Responsibilities:

- Accept a `ParsedNextcloudUrl` and store it as the current configured URL.
- Expose `IsReady` based on `ParsedNextcloudUrl.IsValid`.
- Check that the zip file exists before upload.
- Perform the WebDAV `PUT` upload using token and base URL from the parsed value.
- Report upload progress.
- Return `TransferResult`.

It should not:

- query UI Toolkit elements
- load UXML from `Resources`
- update validation labels
- persist user preferences directly
- hold `LocalizedString` instances or perform any localization lookup

### Provider Settings UI Adapter

Create a separate UI-facing adapter/controller for the existing admin upload UI.

Responsibilities:

- Load or bind the existing Nextcloud provider UXML.
- Query `nextcloud-url` and the four per-state validation labels (see UXML section
  below).
- Register and unregister UI callbacks.
- Prepopulate the saved URL.
- Persist URL changes through `IPreferencesRepository`.
- Show the correct pre-localized validation label; hide the others.
- Update transport settings/readiness so `ExportPresenter` can enable/disable the
  upload button.

This controller may depend on `UnityEngine.UIElements`. It must not depend on
`LocalizedString` for validation text — that is owned by the UXML bindings.

Suggested name: `NextcloudPublicShareProviderUiController`.

### UXML Changes: `NextcloudPublicShare.uxml`

The current `validation-message` label has no localization binding. The Export
string table already contains all four validation state keys
(`NextcloudValidationEmptyUrl`, `NextcloudValidationInvalidFormat`,
`NextcloudValidationInvalidScheme`, `NextcloudValidationValidUrl`), so no new string
table work is needed.

Replace the single `validation-message` label with four named, pre-localized labels,
hidden by default:

```xml
<ui:Label name="validation-empty-url"    class="validation-message" style="display: none">
    <Bindings>
        <localize:LocalizedString property="text" table="Export" entry="NextcloudValidationEmptyUrl"/>
    </Bindings>
</ui:Label>
<ui:Label name="validation-invalid-format" class="validation-message" style="display: none">
    <Bindings>
        <localize:LocalizedString property="text" table="Export" entry="NextcloudValidationInvalidFormat"/>
    </Bindings>
</ui:Label>
<ui:Label name="validation-invalid-scheme" class="validation-message" style="display: none">
    <Bindings>
        <localize:LocalizedString property="text" table="Export" entry="NextcloudValidationInvalidScheme"/>
    </Bindings>
</ui:Label>
<ui:Label name="validation-valid-url"    class="validation-message" style="display: none">
    <Bindings>
        <localize:LocalizedString property="text" table="Export" entry="NextcloudValidationValidUrl"/>
    </Bindings>
</ui:Label>
```

The UI controller queries all four by name, sets `DisplayStyle.Flex` on exactly one
based on the parser result, and `DisplayStyle.None` on the others. No `LocalizedString`
in C# for validation state messages.

### MainMenuAdminView Ownership

`MainMenuAdminView` should no longer treat `IUploadProvider` as a UI factory.

It should:

- define a private named type (e.g., a private `record` or struct) `ProviderEntry`
  containing a display label, transport (`IUploadProvider`), and UI controller
  (`NextcloudPublicShareProviderUiController`)
- populate `ProviderDropdown` from the registered entries
- on `OnProviderChanged`: call `Unbind()` on the outgoing UI controller, clear
  `ProviderFieldsContainer`, call `Bind(container)` on the incoming UI controller,
  and call `exportPresenter.OnProviderChanged(selected.Transport)`
- on scene teardown or view cleanup: call `Unbind()` on the currently active UI
  controller — this is a separate path from `OnProviderChanged` and must not be
  omitted, or the controller's event handlers will fire against a destroyed visual
  tree

`ExportPresenter` must not reference or call the UI controller. Unbind ownership
belongs exclusively to `MainMenuAdminView`.

This keeps scene-facing UI lifecycle in the view/controller layer and keeps
`ExportPresenter` focused on workflow.

### ExportPresenter

`ExportPresenter` should continue to depend on `IUploadProvider`, but only as
transport.

Changes:

- remove calls to `currentProvider.Cleanup()` if cleanup is no longer in the
  transport contract
- keep ready-state subscription and upload-button state logic
- ensure provider-switch unsubscription remains correct

### `IUploadOrchestrator`

No changes required. `IUploadOrchestrator.UploadAsync` already receives
`IUploadProvider` as a parameter. Removing UI methods from `IUploadProvider` does
not affect the orchestrator interface or implementation.

### Localization

Keep existing string table keys and assets — no Unity Editor string table work is
needed because all required keys already exist.

Localization ownership after this issue:

| What | Where | How |
|---|---|---|
| Helper text, URL field label | UXML binding (already done) | `localize:LocalizedString` |
| Validation state messages | UXML binding (this issue) | 4 named labels, UI controller toggles visibility |
| Upload result messages | Dialog/presenter layer (this issue) | Map `TransferResultCode` to existing string table keys |
| Transport | No localization dependency | Returns typed `TransferResultCode` only |

Do not move or rename localization assets — that is Unity Editor-sensitive work.

## Implementation Steps

0. Unity Editor rename prerequisite
   - In the Unity Editor, rename `Assets/VR_Koni/Features/Export` to
     `Assets/VR_Koni/Features/DataTransfer`.
   - In the Unity Editor, rename the asmdef from `VR_Koni.Export` to
     `VR_Koni.DataTransfer`.
   - Let Unity update `.meta` files and serialized references. Do not perform this
     folder or asmdef move with an external text tool.
   - After this step compiles or Unity has refreshed successfully, update namespaces
     and usings in C# from `VR_Koni.Features.Export` to
     `VR_Koni.Features.DataTransfer`.

1. Extract `TransferResult` and introduce `TransferResultCode`
   - Move the nested `TransferResult` class into its own file in the DataTransfer
     feature namespace so upload and future review-source download/list code can
     reference it without a Domain or Core transport dependency.
   - Replace any localized string message field with a typed `TransferResultCode` enum
     (`Success`, `Failed`, `Error`, `ProviderNotReady`, `FileNotFound`).
   - Update all references: `IUploadProvider`, `NextcloudPublicShareProvider`,
     `ExportPresenter`, `UploadOrchestrator`, mocks, and tests.
   - `IUploadOrchestrator` requires no interface or implementation changes — its
     signature already passes `IUploadProvider` as a parameter.
   - In `ExportPresenter` or the dialog controller, map `TransferResultCode` values to
     the existing Export string table keys for display.

2. Update `IUploadProvider`
   - Remove `UnityEngine.UIElements` using.
   - Remove `Initialize(VisualElement container)` from the interface.
   - Remove `Cleanup()` — it existed only for UI event unsubscription.

3. Extract `NextcloudPublicShareUrlParser` and `ParsedNextcloudUrl`
   - Create `NextcloudPublicShareUrlParser` as a static class with pure parsing
     methods.
   - Create `ParsedNextcloudUrl` as an immutable record or readonly struct with
     `IsValid`, share token, and WebDAV base URL.
   - Move token extraction and base URL construction out of
     `NextcloudPublicShareProvider` into the parser.
   - Add tests for empty URL, invalid URL, non-HTTP scheme, `/s/{token}`,
     `/index.php/s/{token}`, trailing slash, and fallback last-segment behavior if
     kept.

4. Refactor `NextcloudPublicShareProvider` into a UI-free transport
   - Remove `TextField`, `Label`, `VisualElement`, `VisualTreeAsset`, and UXML
     loading from the transport.
   - Accept and store a `ParsedNextcloudUrl`; derive `IsReady` from
     `ParsedNextcloudUrl.IsValid`.
   - Preserve `OnReadyStateChanged`.
   - Preserve WebDAV `PUT` behavior and progress reporting.
   - Preserve existing upload result behavior using `TransferResult`.

5. Update `NextcloudPublicShare.uxml`
   - Replace the single `validation-message` label with four named, pre-localized
     labels as specified in the UXML section above.
   - All four labels start hidden (`style="display: none"`).
   - No changes to the string table are needed — all four entry keys already exist.

6. Add `NextcloudPublicShareProviderUiController`
   - Move UXML loading, element queries, URL field callbacks, and URL persistence
     into this controller.
   - Constructor receives `IPreferencesRepository` for URL persistence.
   - Exposes `Bind(VisualElement container)` and `Unbind()`.
   - On URL field change: call `NextcloudPublicShareUrlParser`, pass the resulting
     `ParsedNextcloudUrl` to the transport, then show the matching validation label.
   - Queries all four validation labels by name; sets exactly one to
     `DisplayStyle.Flex` and the others to `DisplayStyle.None`. No `LocalizedString`
     in C#.

7. Update `MainMenuAdminView`
   - Define a private `ProviderEntry` type (record or struct) with display name,
     transport (`IUploadProvider`), and UI controller
     (`NextcloudPublicShareProviderUiController`).
   - Register a `ProviderEntry` for Nextcloud in `RegisterProviders()`.
   - On `OnProviderChanged`: call `Unbind()` on the outgoing controller, clear
     `ProviderFieldsContainer`, call `Bind(container)` on the incoming controller,
     and pass only the transport to `exportPresenter.OnProviderChanged(transport)`.
   - On scene teardown or view cleanup: call `Unbind()` on the active controller.
     This is a separate explicit path — not covered by `OnProviderChanged` — and
     must be present to prevent controller event handlers firing against a destroyed
     visual tree.
   - Preserve persisted `CurrentUser.Preferences.NextcloudUrl` behavior (now handled
     inside the UI controller via the injected `IPreferencesRepository`).

8. Update `ExportPresenter`
   - Remove any calls to `currentProvider.Cleanup()` — the UI controller's `Unbind()`
     is owned by `MainMenuAdminView`, not `ExportPresenter`.
   - Keep ready-state subscription and upload-button state logic.
   - Verify upload button is disabled when no provider is selected or URL is invalid,
     and enabled when the selected transport reports ready.

9. Update tests
   - Adjust mocks to the new `IUploadProvider` contract (remove `Initialize`/`Cleanup`
     from `MockUploadOrchestrator` and any mock providers).
   - Add parser/readiness tests covering all URL cases (step 3 above).
   - Add a transport-level readiness test for `NextcloudPublicShareProvider`
     without constructing any `VisualElement`.
   - Keep existing `UploadOrchestratorContractTests` passing.

10. Manual Unity verification
   - Open admin upload UI.
   - Select Nextcloud provider.
   - Confirm saved URL prepopulates.
   - Confirm invalid/empty URL disables upload and shows validation.
   - Confirm valid URL enables upload.
   - Confirm URL changes persist to user preferences.
   - Confirm upload packages the same Excel, database, and surgery data folder as
     before.

## Acceptance Criteria Mapping

- The current Export feature has a name that can also own upload and future
  import/download transfer workflows:
  satisfied by the Unity Editor rename to `Features/DataTransfer` and
  `VR_Koni.DataTransfer`.
- Upload transport contract has no `UnityEngine.UIElements` dependency:
  satisfied by the updated `IUploadProvider`.
- Provider settings UI/validation is represented by a separate UI adapter or
  controller:
  satisfied by `NextcloudPublicShareProviderUiController`.
- Nextcloud upload still supports the existing public-share URL workflow:
  preserved through the parser and WebDAV upload transport in
  `NextcloudPublicShareProvider`.
- Provider readiness still enables/disables upload correctly:
  preserved through `IsReady` and `OnReadyStateChanged`.
- Existing Nextcloud URL persistence behavior is preserved:
  handled by `NextcloudPublicShareProviderUiController` via `IPreferencesRepository`.
- Upload flow still packages and uploads the same files as before:
  `UploadOrchestrator` packaging steps remain unchanged.
- Transport-level provider behavior can be tested without constructing
  `VisualElement`:
  parser/readiness/transport tests depend only on plain C# transport state.
- Modified files have no new Rider warnings:
  check touched files for unused usings, stale cleanup methods, and style issues.

## Risks And Mitigations

- Risk: Renaming the Export feature outside the Unity Editor breaks `.meta` files,
  UXML references, or asmdef references.
  Mitigation: stop implementation and let a developer perform the folder and asmdef
  rename in the Unity Editor before continuing with C# namespace updates.

- Risk: Upload button readiness stops updating after provider selection changes.
  Mitigation: keep `ExportPresenter` subscription ownership explicit and test valid
  and invalid URL transitions.

- Risk: URL persistence saves too frequently while typing.
  Mitigation: preserve current behavior for this issue; optimize later only if it is
  a product problem.

- Risk: Localization access in transport remains undesirable.
  Mitigation: remove UI Toolkit dependency now. Moving all localized result messages
  behind a message service can be a later cleanup if needed.

- Risk: Unity asset references break if UXML is moved.
  Mitigation: do not move UXML or localization assets in this issue.

- Risk: Future review-source code needs more than upload parsing.
  Mitigation: keep parser reusable but do not over-generalize provider registration
  until list/download requirements are concrete.

- Risk: The provider split mirrors the early `#856` branch too literally and creates
  mutable shared state that writes accidentally follow.
  Mitigation: mirror the architectural intent instead: use explicit contracts and
  source/settings objects at the boundary, and keep write paths constrained to the
  services that are allowed to write.

## Non-Goals

- Do not implement review-source listing or downloading in this issue.
- Do not introduce a central REST backend.
- Do not change the upload package contents.
- Do not move Unity assets, UXML, USS, or string tables outside the Unity Editor.
- Do not add platform-specific branches for Quest, PC, or tablet behavior.
- Do not redesign export dialogs or admin layout.

## Open Questions

No open questions remain. All architectural decisions are recorded in the
`## Decisions` section above.

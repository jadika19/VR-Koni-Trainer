# Epic: Multi-Device Operation Data Review
The VR Koni Trainer is deployed on multiple devices that operate independently:

- standalone Meta Quest headsets perform operations and persist results locally
- PC + Valve Index setups perform operations and persist results locally
- administrators may already export aggregated Excel data that includes all users and
  their usernames

The existing Nextcloud upload feature already allows a device, including Quest, to
upload its local operation data after a session. This epic adds the complementary
admin-facing review workflow for PC/tablet:

- list uploaded operation-data packages on Nextcloud
- download one package to the local device
- register it as a read-only review source
- switch the statistics view to read from that review source; all other views
  except admin review-source selection remain local-app views
- allow admins to inspect all users in that selected review source and filter by user

Important product rules for this epic:

- there is no merge between review sources
- exactly one review source is active for operation/statistics review at a time
- downloaded review sources are always read-only
- Quest is primarily a live surgery, local statistics, and upload device. Downloading
  and selecting other devices' review sources is not required on Quest.
- the local application database may remain writable for app state such as
  preferences and settings, see what works best while implementing
- on PC + Valve Index, the local live operation database remains writable
- on tablet, the app is read-only with respect to downloaded operation data
- admin permissions already allow cross-user statistics visibility because the
  existing Excel export exposes all users and usernames

## Architectural clarification

This epic should treat the downloaded database as a **statistics / review data
source**, not as a full replacement for the application's own local database.
Make that boundary explicit in naming: use `ReviewDataSource`,
`IReviewDataSourceService`, and related `Review*` names instead of generic
`DataSource` names.

Reason:

- the current app uses a local SQLite database for more than surgery statistics
- preferences, admin settings, and other app-state data should not become
  unavailable just because the user selected a downloaded review source
- tablet support is much easier if the tablet keeps its own app-state storage while
  treating downloaded operation data as read-only review data

Therefore the design target for this epic is:

- keep the local app database for app state
- make the operation/statistics repository layer switchable between live local
  surgery data and downloaded surgery-review data
- treat patient settings used to calculate or explain operation results as part of
  the operation-review source, because every surgery belongs to a specific
  patient and the LLETZ score depends on that patient's configured ideal cut-depth
  range
- never write operation data into a downloaded review source

### Patient-settings clarification

There are two different meanings of patient settings in this epic and they must not
be mixed:

- **Local editable patient settings** remain app state. They are used by the admin
  patient-selection screen and by new live operations on this device.
- **Review patient settings** are a read-only snapshot from the selected operation
  review source. They are used only in statistics/detail views, for example to show
  which min/max cut values belonged to a stored surgery's `PatientId`.

Review patient settings are not shown or edited in the admin patient-selection
screen. That screen always reads and writes only the local app database, because it
configures future live operations on the current device.

Current code note: `Surgery.FindingID` is currently used as the selected patient
identifier when persisting an operation. This should be cleaned up in a separate
schema issue before the review-source work: rename it to `Surgery.PatientId`, add
a database migration, and keep imported legacy review databases with `finding_id`
readable.

For already persisted surgeries, the stored `surgery.lletz` value is canonical and
statistics should not silently recalculate it with the current local patient
settings. If a future statistics view needs to recalculate or explain the score, it
must use the patient settings from the same selected review source as the surgery.

Implementation consequence:

- `IPatientSettingsRepository` stays the local writable repository used by the
  admin patient-selection / operation setup workflow.
- Add `IReviewPatientSettingsRepository` as a separate read-only repository used by
  statistics/detail views only. It follows
  `IReviewDataSourceService.CurrentReviewSource` and must not expose write methods.
- This does not require duplicate presenters. Inject each screen with the contract
  that matches its workflow: admin patient selection continues to use
  `IPatientSelectionService` / `IPatientSettingsRepository`, while
  statistics/detail presenters use `IReviewPatientSettingsRepository`.
- Switching the active review source must switch surgery/statistics reads and
  review patient-settings reads together. It must not switch local preferences,
  login, admin settings, the patient-selection editor, or local patient-settings
  writes.

## Runtime contexts

| Device | Local app DB | Live local operation data | Downloaded review sources |
|---|---|---|---|
| Meta Quest (standalone) | Yes | Yes | Optional / not required |
| PC + Valve Index | Yes | Yes | Yes, read-only |
| Tablet | Yes, for app state only | No | Yes, read-only |

Quest behavior:

- Quest users perform surgeries, inspect their own local charts/statistics, and
  upload local operation packages.
- Quest does not need the Nextcloud review-package listing/download workflow.
- Quest does not need an admin review-source selector.
- If shared code makes review-source selection available on Quest at low cost, that
  is acceptable, but it is not required acceptance scope and must not disturb the
  live surgery/upload workflow.

### Platform capability guidance

Do not implement the platform differences by scattering `if (Quest)`,
`if (Tablet)`, or large `switch` statements through presenters, repositories, and
views. Prefer one explicit platform/capability boundary near composition:

- expose platform capabilities through a small service such as
  `IPlatformCapabilities`
- examples: `CanPerformOperations`, `CanDownloadReviewSources`,
  `CanSelectReviewSources`, `CanUploadOperationPackages`
- register one capability implementation per platform in the lifetime scope or
  platform composition layer
- presenters and views should ask for capabilities such as
  `CanDownloadReviewSources`, not compare platform names
- if a feature is absent on a platform, hide or do not compose that feature's
  presenter/view at the scene boundary instead of leaving dead buttons in the UI
- repositories should remain capability-agnostic except for read-only review-source
  enforcement; platform behavior belongs in services/composition, not SQL classes

This keeps Quest as a live operation/upload device without adding many platform
branches to the review-source implementation.

## Admin/user visibility rules

- admin users may view statistics for all users in the currently selected review source
- admin users may filter statistics to a selected user
- normal users may only view statistics for their own username
- review-source selection and statistics visibility are separate concerns:
  review-source mode controls operation-review read/write behavior, user role
  controls what data is visible. 
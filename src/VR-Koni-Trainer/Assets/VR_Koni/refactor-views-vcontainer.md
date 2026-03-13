# Refactor Views — VContainer Migration Plan

waitingroom -> conferenceroom or meetingroom

## Context

This plan picks up where `persist-upload-plan.md` left off. Export is fully migrated (Phases A–C complete). Now we migrate the remaining screens: Authentication, MainMenu and its sub-views, Admin, PatientSelection, Statistics, and the Result screen.

The architecture design is documented in `koni-restructure.md`. This document is the concrete, step-by-step execution plan.

## Decisions

| Decision            | Choice                                                                                      | Rationale                                                                                                      |
|---------------------|---------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------|
| Core asmdef first   | Yes — Phase 0 creates it                                                                    | Features need shared interfaces; without Core asmdef, every feature asmdef would reference Assembly-CSharp     |
| DataManager removal | Via facade (Phase 1), deleted last (Phase 5)                                                | ~20 call sites can't be migrated at once; facade lets them coexist                                             |
| Static events       | Replaced with plain C# events on services                                                   | Zero extra dependencies; subscribers inject the service and wire `+=`/`-=` in `IStartable.Start`/`IDisposable.Dispose` |
| Feature order       | Authentication → MainMenu → PatientSelection → Admin → Statistics → Operation | Least-coupled first; each phase leaves the app fully functional                                                |
| ViewBase            | MonoBehaviour for screen-level views only                                                   | Sub-views (IView, plain C#) receive VisualElement from parent — no MonoBehaviour needed                        |

---

## Phases Overview

| Phase                 | Scope                                                              | VContainer?                   | Testable after?   |
|-----------------------|--------------------------------------------------------------------|-------------------------------|-------------------|
| **0 — Foundation**        | Core asmdef, RootLifetimeScope                                     | Yes — root scope created      | Yes               |
| **1 — Data Layer**        | DataManager → Facade + 5 Repositories                              | Yes — repositories registered | Yes               |
| **2 — Services**          | ISessionService, INavigationService, IPatientSelectionService      | Yes — services registered     | Yes               |
| **3a — Authentication**   | LoginPresenter, RegisterPresenter, AuthenticationScope             | Yes                           | Yes               |
| **3b — MainMenu**         | MainMenuTabController, sub-feature presenters, ConsultationRoomScope    | Yes                           | Yes               |
| **3d — PatientSelection** | PatientSelectionPresenter, ViewModel, localization                 | Yes                           | Yes               |
| **3e — Admin**            | AdminPresenter, AdminScope                                         | Yes                           | Yes               |
| **3f — Statistics**       | 3 Presenters, StatisticsTabController, flattened nav               | Yes                           | Yes               |
| **3g — Operation**        | ResultScreenPresenter, OperationScope, MonoBehaviour wiring        | Yes                           | Yes               |
| **3h — Onboarding**       | OnboardingService, OnboardingScope, OnBoardingManager wiring       | Yes                           | Yes               |
| **4 — Responsive Design** | InputModeDetector, VR USS files, UXML audit                        | No additional scopes          | Yes               |
| **5 — Cleanup**           | Delete DataManager, ApplicationManager, GameManager, static events | n/a                           | Yes — final state |

Each phase ends with a verification checklist and can be merged as an independent PR.

---

# Phase 0 — Foundation

> **Status (2026-03-06):** Assembly-Struktur und Domain-Migration abgeschlossen. Kleine UI-Compile-Fehler offen. RootLifetimeScope noch nicht in Szene gesetzt.
>
> **Abweichungen vom Plan:** Namespace `VR_Koni.*` statt `KoniTrainer.*`. Zusätzliche Assemblies `VR_Koni.UI.Base` + `VR_Koni.UI.Components` (nicht im Plan) statt `Core/UI/`. `IFolderPicker` in `VR_Koni.Core` eingeführt, `SimpleFileBrowserFolderPicker` in Assembly-CSharp. `ExportFactory` vorerst in Assembly-CSharp belassen (TODO Phase 1). `CompilerFix` entfernt — Unity 6 braucht den Polyfill noch pro Assembly, `init` daher durch Konstruktoren ersetzt.

## Step 0.1 — Verify VContainer Is Installed

VContainer was already added in `persist-upload-plan.md` Phase C. Confirm `Packages/manifest.json` contains:

```json
{
  "scopedRegistries": [
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["jp.hadashikick"]
    }
  ],
  "dependencies": {
    "jp.hadashikick.vcontainer": "1.16.8",
    ...existing...
  }
}
```

No additional packages are needed. Plain C# events on services replace the static event pattern — zero extra dependencies.

**Verification:** Window > Package Manager > "In Project" — VContainer appears.

---

## Step 0.2 — Create KoniTrainer.Domain.asmdef

An asmdef **cannot** reference `Assembly-CSharp`. So `KoniTrainer.Core.asmdef` (which defines `IUserRepository`, `ISessionService`, etc.) would be unable to see `User`, `Surgery`, `UserPreferences` and other domain types — they live in `Assembly-CSharp` today.

**Solution:** Create `KoniTrainer.Domain.asmdef` first and move the plain-C# domain models there. Because `autoReferenced: true`, all existing Assembly-CSharp code automatically sees the moved types with zero other changes.

### Assembly dependency order

```
KoniTrainer.Domain          plain C# models — no Unity, no VContainer
       ↑
KoniTrainer.Core            interfaces + services — references Domain
       ↑
KoniTrainer.{Feature}       presenters, ViewModels — references Core + Domain
       ↑
Assembly-CSharp             MonoBehaviours, Scenes
                            migrated last in Phase 5 (PatientSO moves earlier in Phase 3d)
```

### What moves into KoniTrainer.Domain

| Class                  | Current namespace         | New namespace                                                                                                                                       |
|------------------------|---------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------|
| `User`                   | `VR_Koni.UserData`          | `KoniTrainer.Domain`                                                                                                                                  |
| `Surgery`                | `VR_Koni.UserData`          | `KoniTrainer.Domain`                                                                                                                                  |
| `UserPreferences`        | `VR_Koni.UserData`          | `KoniTrainer.Domain`                                                                                                                                  |
| `AdminOperationSettings` | `VR_Koni.UserData`          | `KoniTrainer.Domain`                                                                                                                                  |
| `PatientSettings`        | *(new)*                     | `KoniTrainer.Domain`                                                                                                                                  |
| `LoginResult`            | *(new)*                     | `KoniTrainer.Domain`                                                                                                                                  |
| `PatientSO`              | `VR_Koni.ScriptableObjects` | **rename namespace to** `KoniTrainer.PatientSelection` **now** (Phase 0); physically moves to feature folder in Phase 3d — no further code changes after that |

> **Migration tip — domain models:** rename namespace with Find & Replace across the solution: `VR_Koni.UserData` → `KoniTrainer.Domain`. Unity will recompile; no logic changes needed.

> **Migration tip — PatientSO:** rename namespace with Find & Replace: `VR_Koni.ScriptableObjects` → `KoniTrainer.PatientSelection`. The file stays in Assembly-CSharp for now (Unity auto-references it). In Phase 3d the file is physically moved to `Assets/KoniTrainer/Features/PatientSelection/` — because the namespace is already correct, **no code changes are needed at move time**.

**New file:** `Assets/KoniTrainer/Domain/KoniTrainer.Domain.asmdef`

```json
{
    "name": "KoniTrainer.Domain",
    "rootNamespace": "",
    "references": ["Unity.Mathematics"],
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

> `autoReferenced: true` means Assembly-CSharp and all other assemblies automatically see `KoniTrainer.Domain` types — gradual migration without touching every call site.

### Folder structure

`Domain/` is a sibling of `Core/`, not nested inside it. This keeps the dependency arrow clean: `Core` points **into** `Domain`, never the other way around.

```
Assets/
└── KoniTrainer/
    ├── Domain/                  ← NEW: plain C# models, zero infrastructure deps
    │   ├── KoniTrainer.Domain.asmdef
    │   ├── LoseCriteria.cs      ← extracted from FailureChecker (nested enum → standalone)
    │   ├── FrameData.cs         ← replaces SDFShapes.TransformData for domain use
    │   ├── User.cs
    │   ├── Surgery.cs
    │   ├── UserPreferences.cs
    │   ├── AdminOperationSettings.cs
    │   ├── PatientSettings.cs   ← new
    │   └── LoginResult.cs       ← new
    ├── Core/                    ← interfaces + services
    └── {Feature}/               ← presenters + ViewModels
```

### Pre-requisite: extract LoseCriteria and FrameData

`Surgery` and `AdminOperationSettings` both reference types that currently live in Assembly-CSharp. Extract these two types first so Domain has no inward references:

| Type                                      | Current location                    | New location                       | Action                                                                         |
|-------------------------------------------|-------------------------------------|------------------------------------|--------------------------------------------------------------------------------|
| `FailureChecker.LoseCriteria` (nested enum) | `FailureChecker.cs` (Assembly-CSharp) | `KoniTrainer.Domain/LoseCriteria.cs` | Extract to standalone file; add `using KoniTrainer.Domain;` in `FailureChecker.cs` |
| `SDFShapes.TransformData` (struct)          | SDF rendering assembly              | `KoniTrainer.Domain/FrameData.cs`    | New Domain struct; convert in Assembly-CSharp call site                        |

### `LoseCriteria.cs`

```csharp
namespace KoniTrainer.Domain
{
    /// <summary>
    /// Failure criteria that end the operation.
    /// Negative int values match the SQLite failure_reason column.
    /// </summary>
    public enum LoseCriteria
    {
        SURGERY_TOOK_TOO_LONG                   = -1,
        TOOL_TOO_DEEP                           = -2,
        TOOL_HANDLE_CONTACT_WITH_DONUT          = -3,
        TOOL_TURNED_ON_INSIDE                   = -4,
        TOOL_TURNED_OFF_INSIDE                  = -5,
        TOOL_DROPPED_INSIDE                     = -6,
        TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE = -7,
        TOOL_DROPPED_WHILE_ACTIVE               = -8,
        WIRE_HIT_WRONG_OBJECT                   = -9,
        TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE = -10
    }
}
```

After creating this file, remove the nested `LoseCriteria` enum from `FailureChecker.cs` and add `using KoniTrainer.Domain;` at the top. All existing `FailureChecker.LoseCriteria.XXX` references continue to compile — C# resolves the unqualified name via the `using` directive.

### `FrameData.cs`

```csharp
using UnityEngine;

namespace KoniTrainer.Domain
{
    /// <summary>
    /// Per-frame recording snapshot of the surgical tool.
    /// Domain equivalent of SDFShapes.TransformData; has no dependency on the SDF rendering assembly.
    /// </summary>
    public struct FrameData
    {
        public float     timestamp;
        public Vector3   position;
        public Quaternion rotation;
        public float     depth;
        public float     mainDirectionCoordinate;
        public float     velocity;
    }
}
```

In Assembly-CSharp, where `SDFSling` produces `SDFShapes.TransformData`, convert to `FrameData` before passing to the `Surgery` constructor:

```csharp
List<FrameData> frames = rawFrames
    .Select(x => new FrameData
    {
        timestamp = x.timestamp,
        position  = x.position,
        rotation  = x.rotation,
        depth     = x.depth,
        // mainDirectionCoordinate and velocity are computed inside the Surgery constructor
    })
    .ToList();
```

### `LoginResult.cs`

```csharp
namespace KoniTrainer.Domain
{
    /// <summary>Immutable result of a login attempt. Use the static factory methods.</summary>
    public class LoginResult
    {
        public bool   Success { get; }
        public string Error   { get; }
        public User   User    { get; }

        private LoginResult(bool success, string error, User user)
        {
            Success = success;
            Error   = error;
            User    = user;
        }

        public static LoginResult Ok(User user)      => new(true,  null,  user);
        public static LoginResult Fail(string error) => new(false, error, null);
    }
}
```

### `PatientSettings.cs`

```csharp
namespace KoniTrainer.Domain
{
    /// <summary>
    /// Per-patient training parameters. Admin-editable overrides for PatientSO defaults.
    /// Loaded by IPatientSettingsRepository; value 0 means "no override set".
    /// SQL mapping lives in SqlitePatientSettingsRepository.
    /// </summary>
    public class PatientSettings
    {
        public int PatientId         { get; set; }
        public int IdealCutDepthMin  { get; set; }
        public int IdealCutDepthMax  { get; set; }
    }
}
```

### `UserPreferences.cs`

```csharp
using System;

namespace KoniTrainer.Domain
{
    [Serializable]
    public class UserPreferences
    {
        public float  PersonHeight           { get; set; }
        public float  PatientHeight          { get; set; }
        public int    MagnifierZoom          { get; set; }
        public double PreferredVolume        { get; set; }
        public string PreferredLanguage      { get; set; }
        public bool   IsLeftHanded           { get; set; }
        public bool   MirrorMovementControls { get; set; }
        public int    IsOnboardingCompleted  { get; set; }
        public string NextcloudUrl           { get; set; }

        public UserPreferences()
        {
            PreferredVolume   = 1.0;
            PreferredLanguage = "en";
        }
    }
}
```

### `User.cs`

```csharp
using System;
using System.Collections.Generic;

namespace KoniTrainer.Domain
{
    [Serializable]
    public class User
    {
        public enum UserPrivileges { Participant, Admin }

        public UserPrivileges  Privileges  { get; private set; }
        public string          Username    { get; private set; }
        public List<Surgery>   Surgeries   { get; } = new();
        public UserPreferences Preferences { get; set; }

        public User(string username, UserPrivileges privilege, UserPreferences preferences = null)
        {
            Username    = username;
            Privileges  = privilege;
            Preferences = preferences ?? new UserPreferences();
        }

        public void AddSurgery(Surgery surgery)
        {
            surgery.Username = Username;
            Surgeries.Add(surgery);
        }

        public bool IsAdmin() => Privileges == UserPrivileges.Admin;
        public bool IsUser()  => Privileges == UserPrivileges.Participant;
    }
}
```

### `AdminOperationSettings.cs`

```csharp
using System;
using System.Collections.Generic;

namespace KoniTrainer.Domain
{
    [Serializable]
    public class AdminOperationSettings
    {
        public const int SINGLETON_ID = 1;

        public static readonly LoseCriteria[] ConfigurableLoseCriteria =
        {
            LoseCriteria.SURGERY_TOOK_TOO_LONG,
            LoseCriteria.TOOL_TOO_DEEP,
            LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT,
            LoseCriteria.TOOL_TURNED_ON_INSIDE,
            LoseCriteria.TOOL_TURNED_OFF_INSIDE,
            LoseCriteria.TOOL_DROPPED_INSIDE,
            LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE,
            LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE,
            LoseCriteria.WIRE_HIT_WRONG_OBJECT,
            LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE
        };

        public bool ToolTooDeep                        { get; set; } = true;
        public bool ToolHandleContactWithDonut         { get; set; } = true;
        public bool ToolTurnedOnInside                 { get; set; } = true;
        public bool ToolTurnedOffInside                { get; set; } = true;
        public bool ToolDroppedInside                  { get; set; } = true;
        public bool ToolContactWithCylinderWhileActive { get; set; } = true;
        public bool ToolDroppedWhileActive             { get; set; } = true;
        public bool WireHitWrongObject                 { get; set; } = true;
        public bool SurgeryTookTooLong                 { get; set; } = true;
        public bool ToolContactWithSpeculumWhileActive { get; set; } = true;

        public bool IsLoseCriteriaEnabled(LoseCriteria criteria) => criteria switch
        {
            LoseCriteria.SURGERY_TOOK_TOO_LONG                   => SurgeryTookTooLong,
            LoseCriteria.TOOL_TOO_DEEP                           => ToolTooDeep,
            LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT          => ToolHandleContactWithDonut,
            LoseCriteria.TOOL_TURNED_ON_INSIDE                   => ToolTurnedOnInside,
            LoseCriteria.TOOL_TURNED_OFF_INSIDE                  => ToolTurnedOffInside,
            LoseCriteria.TOOL_DROPPED_INSIDE                     => ToolDroppedInside,
            LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE => ToolContactWithCylinderWhileActive,
            LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE               => ToolDroppedWhileActive,
            LoseCriteria.WIRE_HIT_WRONG_OBJECT                   => WireHitWrongObject,
            LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE => ToolContactWithSpeculumWhileActive,
            _                                                    => true
        };

        public void SetLoseCriteriaEnabled(LoseCriteria criteria, bool enabled)
        {
            switch (criteria)
            {
                case LoseCriteria.SURGERY_TOOK_TOO_LONG:                   SurgeryTookTooLong = enabled;                 break;
                case LoseCriteria.TOOL_TOO_DEEP:                           ToolTooDeep = enabled;                        break;
                case LoseCriteria.TOOL_HANDLE_CONTACT_WITH_DONUT:          ToolHandleContactWithDonut = enabled;         break;
                case LoseCriteria.TOOL_TURNED_ON_INSIDE:                   ToolTurnedOnInside = enabled;                 break;
                case LoseCriteria.TOOL_TURNED_OFF_INSIDE:                  ToolTurnedOffInside = enabled;                break;
                case LoseCriteria.TOOL_DROPPED_INSIDE:                     ToolDroppedInside = enabled;                  break;
                case LoseCriteria.TOOL_CONTACT_WITH_CYLINDER_WHILE_ACTIVE: ToolContactWithCylinderWhileActive = enabled; break;
                case LoseCriteria.TOOL_DROPPED_WHILE_ACTIVE:               ToolDroppedWhileActive = enabled;             break;
                case LoseCriteria.WIRE_HIT_WRONG_OBJECT:                   WireHitWrongObject = enabled;                 break;
                case LoseCriteria.TOOL_CONTACT_WITH_SPECULUM_WHILE_ACTIVE: ToolContactWithSpeculumWhileActive = enabled; break;
            }
        }
    }
}
```

### `Surgery.cs`

Key changes from the original:

- `List<SDFShapes.TransformData>` → `List<FrameData>` (new Domain struct)
- `FailureChecker.LoseCriteria` → `LoseCriteria` (now in Domain)
- Constructor no longer reads `DataManager.Instance` — `username`, `findingId`, `idealDepthMin`, `idealDepthMax` are explicit parameters
- `GetFailureReasons()` returns raw enum names; localization is a presenter concern (see Phase 3f)
- New `IsSuccess` property for clean success/failure checks

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

namespace KoniTrainer.Domain
{
    [Serializable]
    public class Surgery
    {
        public int      Id                   { get; set; }
        public string   Username             { get; set; }
        public DateTime Timestamp            { get; private set; }
        public int      LLETZ                { get; private set; }
        public float    SlingOnTimeInSeconds { get; private set; }
        public float    ContactTimeInSeconds { get; private set; }
        public float    MaxDepthInMM         { get; private set; }
        public double   VolumeInMM           { get; private set; }
        public int      FindingID            { get; private set; }

        public List<FrameData>     frameData    = new();
        private List<LoseCriteria> loseCriteria = new();

        public Vector3    KoniPosition { get; private set; }
        public Quaternion KoniRotation { get; private set; }
        public Vector3    KoniScale    { get; private set; }

        private const int    WindowSize        = 8;
        private const float  THOUSANDFLOAT     = 1000f;
        private const int    THOUSAND          = 1000;
        private const float  VELOCITY_SMOOTHING = 0.4f;
        private const float  DIRECTION_EPSILON = 1e-5f;
        private const string FLOAT_FORMAT      = "F7";
        private const string MAX_DEPTH_FORMAT  = "F1";
        private const string TIMESTAMP_FORMAT  = "dd.MM.yyyy HH:mm:ss";

        private readonly Queue<float> velocityWindow = new();
        private float lastVelocity;

        /// <summary>
        /// Constructor for recording a new surgery.
        /// All context values previously read from DataManager are now explicit parameters.
        /// </summary>
        public Surgery(
            List<FrameData>    frameData,
            float              volume,
            float              slingOnTime,
            float              contactTime,
            List<LoseCriteria> loseCriteria,
            string             username,
            int                findingId,
            int                idealDepthMin,
            int                idealDepthMax,
            Vector3            koniPosition = default,
            Quaternion         koniRotation = default)
        {
            Username      = username;
            Id            = -1;
            Timestamp     = DateTime.Now;
            FindingID     = findingId;
            this.loseCriteria = loseCriteria;

            this.frameData = frameData
                .Select((x, i) =>
                {
                    var f = x;
                    f.depth                   = x.depth * -THOUSAND;
                    f.mainDirectionCoordinate = CalculateMainDirection(i, frameData);
                    f.velocity                = CalculateVelocity(i, frameData);
                    return f;
                })
                .ToList();

            MaxDepthInMM = this.frameData.Any()
                ? this.frameData.Max(f => f.depth * -THOUSANDFLOAT)
                : 0f;

            LLETZ = MaxDepthInMM switch
            {
                float d when d < idealDepthMin => math.abs(idealDepthMin - (int)MaxDepthInMM),
                float d when d > idealDepthMax => math.abs(idealDepthMax - ((int)MaxDepthInMM + 1)),
                _                              => 0
            };

            VolumeInMM           = volume      * THOUSAND;
            SlingOnTimeInSeconds = slingOnTime / THOUSAND;
            ContactTimeInSeconds = contactTime / THOUSAND;
            KoniPosition         = koniPosition;
            KoniRotation         = koniRotation;
            KoniScale            = new Vector3(5, 5, 5);
        }

        // --- public helpers ---

        /// <summary>True when the surgery had no failure criteria.</summary>
        public bool IsSuccess => loseCriteria.Count == 0;

        /// <summary>
        /// Returns raw failure criterion enum names joined by "; ".
        /// Localization is handled by presenters via FailureChecker.GetLoseCriteriaAsString().
        /// Returns empty string on success — compatible with existing IsNullOrEmpty checks.
        /// </summary>
        public string GetFailureReasons()
        {
            if (loseCriteria.Count == 0) return "";
            return string.Join("; ", loseCriteria.Select(c => c.ToString()));
        }

        public static List<LoseCriteria> ParseLoseCriteria(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return new();
            return input.Split(',').Select(s => (LoseCriteria)int.Parse(s)).ToList();
        }

        public List<Tuple<float, float>> GetDepthData()
        {
            if (frameData == null || frameData.Count == 0) return new();
            float t0 = frameData[0].timestamp;
            return frameData.Select(x => Tuple.Create(x.timestamp - t0, x.depth)).ToList();
        }

        public List<Tuple<float, float>> GetVelocityData()
        {
            if (frameData == null || frameData.Count == 0) return new();
            float t0 = frameData[0].timestamp;
            return frameData.Select(x => Tuple.Create(x.timestamp - t0, x.velocity)).ToList();
        }

        public List<Tuple<float, float>> GetMainDirectionData() =>
            frameData.Select(x => Tuple.Create(x.mainDirectionCoordinate, x.depth)).ToList();

        public string GetImagePath() =>
            Path.Combine(Application.persistentDataPath, "surgeries", $"{Id}");

        // --- note ---
        // SQL column list, INSERT query, and parameter building live in SqliteSurgeryRepository.
        // Surgery is a pure domain model. The internal constructor below is the only entry
        // point for loading from the database — no IDataReader dependency.

        /// <summary>
        /// Internal constructor used by SqliteSurgeryRepository when loading from the database.
        /// All string-encoded fields (frame data, loss criteria, transform) are pre-parsed by the repository.
        /// </summary>
        internal Surgery(
            int             id,
            string          username,
            DateTime        timestamp,
            float           maxDepthInMm,
            int             lletz,
            float           contactTimeInSeconds,
            float           slingOnTimeInSeconds,
            double          volumeInMm,
            List<SurgeryFrame>     surgeryFrame,
            List<LoseCriteria>     loseCriteria,
            Vector3         koniPosition,
            Quaternion      koniRotation,
            int             findingId)
        {
            Id                   = id;
            Username             = username;
            Timestamp            = timestamp;
            MaxDepthInMm         = maxDepthInMm;
            LLETZ                = lletz;
            ContactTimeInSeconds = contactTimeInSeconds;
            SlingOnTimeInSeconds = slingOnTimeInSeconds;
            VolumeInMm           = volumeInMm;
            SurgeryFrame         = surgeryFrame;
            this.loseCriteria    = loseCriteria;
            KoniPosition         = koniPosition;
            KoniRotation         = koniRotation;
            KoniScale            = new Vector3(5, 5, 5);
            FindingID            = findingId;
        }

        // --- private parsing --- (changed to internal static so SqliteSurgeryRepository can call them)

        internal static List<SurgeryFrame> ParseSurgeryFrame(string input)
        {
            var list = new List<FrameData>();
            foreach (string entry in input.Split(';'))
            {
                string t = entry.Trim().Trim('<', '>');
                if (string.IsNullOrEmpty(t)) continue;
                var p = SplitTopLevel(t);
                list.Add(new FrameData
                {
                    timestamp               = float.Parse(p[0], CultureInfo.InvariantCulture),
                    position                = ParseVector3(p[1]),
                    rotation                = ParseQuaternion(p[2]),
                    depth                   = float.Parse(p[3], CultureInfo.InvariantCulture),
                    mainDirectionCoordinate = float.Parse(p[4], CultureInfo.InvariantCulture),
                    velocity                = float.Parse(p[5], CultureInfo.InvariantCulture)
                });
            }
            return list;
        }

        internal static Vector3 ParseVector3(string s)
        {
            string[] n = s.Trim('(', ')').Split(',');
            return new Vector3(
                float.Parse(n[0], CultureInfo.InvariantCulture),
                float.Parse(n[1], CultureInfo.InvariantCulture),
                float.Parse(n[2], CultureInfo.InvariantCulture));
        }

        internal static Quaternion ParseQuaternion(string s)
        {
            string[] n = s.Trim('(', ')').Split(',');
            return new Quaternion(
                float.Parse(n[0], CultureInfo.InvariantCulture),
                float.Parse(n[1], CultureInfo.InvariantCulture),
                float.Parse(n[2], CultureInfo.InvariantCulture),
                float.Parse(n[3], CultureInfo.InvariantCulture));
        }

        internal static List<string> SplitTopLevel(string s)
        {
            var result = new List<string>();
            int depth = 0, start = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if      (s[i] == '(') depth++;
                else if (s[i] == ')') depth--;
                else if (s[i] == ',' && depth == 0)
                {
                    result.Add(s.Substring(start, i - start));
                    start = i + 1;
                }
            }
            result.Add(s.Substring(start));
            return result;
        }

        private float CalculateMainDirection(int index, List<FrameData> frames)
        {
            if (frames == null || frames.Count < 2 || index < 0 || index >= frames.Count)
                return 0f;
            Vector3 axis = frames[frames.Count - 1].position - frames[0].position;
            if (axis.magnitude < DIRECTION_EPSILON) return 0f;
            axis.Normalize();
            return Vector3.Dot(frames[index].position - frames[0].position, axis) * THOUSANDFLOAT;
        }

        private float CalculateVelocity(int index, List<FrameData> frames)
        {
            if (index <= 0 || index >= frames.Count) return 0f;
            float dt = frames[index].timestamp - frames[index - 1].timestamp;
            if (dt <= 0f) return lastVelocity;
            float v = Vector3.Distance(frames[index].position, frames[index - 1].position)
                      / dt * THOUSANDFLOAT;
            velocityWindow.Enqueue(v);
            if (velocityWindow.Count > WindowSize) velocityWindow.Dequeue();
            float avg = velocityWindow.Sum() / velocityWindow.Count;
            lastVelocity = Mathf.Lerp(lastVelocity, avg, VELOCITY_SMOOTHING);
            return lastVelocity;
        }
    }
}
```

---

## Step 0.2b — Create KoniTrainer.Core.asmdef

**New file:** `Assets/KoniTrainer/Core/KoniTrainer.Core.asmdef`

```json
{
    "name": "KoniTrainer.Core",
    "rootNamespace": "",
    "references": [
        "KoniTrainer.Domain",
        "VContainer",
        "Unity.Localization",
        "Unity.Properties",
        "Unity.Properties.UI"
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

`KoniTrainer.Domain` is now in the references list — this is what lets `IUserRepository` reference `User`, `ISessionService` reference `LoginResult`, and so on.

---

## Step 0.2c — Feature asmdef template

Every feature gets its own asmdef. ViewModels live **inside the feature asmdef**, not in Core.

**Template:** `Assets/KoniTrainer/Features/{Feature}/KoniTrainer.{Feature}.asmdef`

```json
{
    "name": "KoniTrainer.Authentication",
    "rootNamespace": "KoniTrainer.Authentication",
    "references": [
        "KoniTrainer.Domain",
        "KoniTrainer.Core",
        "VContainer",
        "Unity.Properties",
        "Unity.Localization"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": false,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

> `autoReferenced: false` for feature assemblies — they must be explicitly referenced. This prevents accidental coupling between features.

### Where `[assembly: GeneratePropertyBag]` goes in a feature

The attribute belongs in the ViewModel file of the **same assembly** that declares the type. One attribute per ViewModel type, placed above the `namespace` block:

```csharp
// PatientSelectionViewModel.cs  (inside KoniTrainer.PatientSelection.asmdef)
using Unity.Properties;

// Registers this type with Unity's Source Generator for IL2CPP/AOT compatibility.
// Must be in the same assembly as the ViewModel class.
[assembly: GeneratePropertyBag(typeof(KoniTrainer.PatientSelection.PatientSelectionViewModel))]

namespace KoniTrainer.PatientSelection
{
    public partial class PatientSelectionViewModel : INotifyBindablePropertyChanged
    {
        // ...
    }
}
```

If a feature assembly has **multiple ViewModels**, repeat the attribute once per type — all in the top-most ViewModel file of that assembly:

```csharp
// Top of PatientSelectionViewModel.cs (or a dedicated ViewModels.cs per assembly)
[assembly: GeneratePropertyBag(typeof(KoniTrainer.PatientSelection.PatientSelectionViewModel))]
[assembly: GeneratePropertyBag(typeof(KoniTrainer.PatientSelection.PatientCardViewModel))]
```

### Feature asmdefs to create (one per Phase)

| Phase | asmdef name                  | ViewModels inside         |
|-------|------------------------------|---------------------------|
| 3a    | `KoniTrainer.Authentication`   | —                         |
| 3b    | `KoniTrainer.MainMenu`         | —                         |
| 3d    | `KoniTrainer.PatientSelection` | `PatientSelectionViewModel` |
| 3e    | `KoniTrainer.Admin`            | `PatientSettingsViewModel`  |
| 3f    | `KoniTrainer.Statistics`       | —                         |
| 3g    | `KoniTrainer.Operation`        | —                         |
| 3h    | `KoniTrainer.Onboarding`       | —                         |

---

### Why `GeneratePropertyBag` is needed

Unity's runtime data binding (`SetBinding()`, UXML `data-source-path`) does not use reflection at runtime. Instead it uses **PropertyBags** — generated type descriptors that describe which properties a type exposes to the binding system. This is necessary for IL2CPP/AOT compatibility on Meta Quest, where runtime reflection over arbitrary types is unreliable.

`[assembly: GeneratePropertyBag(typeof(T))]` enables the Source Generator selectively for a single type — more explicit than the assembly-wide variant and requires no separate file. The attribute is placed directly in the ViewModel file, above the `namespace` block.

Without `GeneratePropertyBag`:

- `SetBinding()` calls compile fine but silently do nothing at runtime
- UXML `data-source-path` bindings fail to resolve
- No error is thrown — bindings just never update the UI

### `partial class` is required

The source generator adds a nested `PropertyBag` class *inside* your ViewModel class. C# only allows a generator to add code to a class if it is declared `partial`. Every class that uses `[CreateProperty]` must therefore be `partial`:

```csharp
// WRONG — source generator cannot add code to this class
public class ExportViewModel : INotifyBindablePropertyChanged { ... }

// CORRECT
public partial class ExportViewModel : INotifyBindablePropertyChanged { ... }
```

The generated code (invisible, in `obj/`) looks roughly like:

```csharp
// Generated — do not edit
public partial class ExportViewModel
{
    internal sealed class PropertyBag : ContainerPropertyBag<ExportViewModel>
    {
        public PropertyBag()
        {
            AddProperty(new ReflectedMemberProperty<ExportViewModel, ExportPhase>(
                nameof(Phase), x => x.Phase, null));
            // one entry per [CreateProperty] member
        }
    }
}
```

### What to do

No separate `AssemblyInfo.cs` file. The attribute goes directly into the ViewModel file, above the `namespace` block:

```csharp
using Unity.Properties;

// Enables Unity's Source Generator for this type.
// Required for SetBinding() and UXML data-source-path on Meta Quest (IL2CPP/AOT).
[assembly: GeneratePropertyBag(typeof(KoniTrainer.PatientSelection.PatientSelectionViewModel))]

namespace KoniTrainer.PatientSelection { ... }
```

Every `.asmdef` that defines its own ViewModels needs the attribute at least once — it does not propagate across assembly boundaries. With multiple ViewModels in one assembly: one attribute per type, all in the same file (the ViewModel file itself).

> **InternalsVisibleTo** is only created once a test assembly actually exists — not preemptively.

**Every ViewModel class must be** `partial`**:**

```csharp
public partial class ExportViewModel : INotifyBindablePropertyChanged { ... }
public partial class PatientSelectionViewModel : INotifyBindablePropertyChanged { ... }
```

No other changes to the class are needed — the `partial` keyword is purely a signal to the compiler that the source generator is allowed to contribute additional code to the same class.

---

## Step 0.2d — Create KoniTrainer.Infrastructure.asmdef

`KoniTrainer.Infrastructure` owns all concrete implementations that touch external systems: SQLite repositories, database migration, and resource loading. Keeping these out of `KoniTrainer.Core` means Core never needs a reference to `Mono.Data.Sqlite` — Core stays a pure interface/service assembly.

**Assembly dependency order (complete):**

```
KoniTrainer.Domain          plain C# models — no Unity, no VContainer   (autoReferenced: true)
       ↑
KoniTrainer.Core            interfaces + service contracts               (autoReferenced: true)
       ↑
KoniTrainer.Infrastructure  SQLite repos, DatabaseConnection, migrator   (autoReferenced: false)
       ↑
Assembly-CSharp             MonoBehaviours, RootLifetimeScope, DataManager
```

> `autoReferenced: false` for Infrastructure — only `Assembly-CSharp` (and eventually test assemblies) reference it. Feature assemblies depend only on `KoniTrainer.Core` interfaces, never on concrete Infrastructure types.

**New file:** `Assets/VR_Koni/Infrastructure/KoniTrainer.Infrastructure.asmdef`

```json
{
    "name": "KoniTrainer.Infrastructure",
    "rootNamespace": "KoniTrainer.Infrastructure",
    "references": [
        "KoniTrainer.Domain",
        "KoniTrainer.Core",
        "VContainer"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": [
        "Mono.Data.Sqlite.dll"
    ],
    "autoReferenced": false,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

**Folder structure for Infrastructure:**

```
Assets/VR_Koni/Infrastructure/
├── KoniTrainer.Infrastructure.asmdef
├── Database/
│   ├── DatabaseConnection.cs        ← Step 1.1
│   ├── DatabaseMigrator.cs          ← Step 1.0 (new)
│   └── Sqlite/
│       ├── SqliteUserRepository.cs
│       ├── SqliteSurgeryRepository.cs
│       ├── SqlitePreferencesRepository.cs
│       ├── SqliteAdminSettingsRepository.cs
│       └── SqlitePatientSettingsRepository.cs
└── Resources/
    └── ResourcePatientRepository.cs
```

> **`RootLifetimeScope` stays in `Assembly-CSharp`** (at `Assets/VR_Koni/Scripts/Infrastructure/Scopes/RootLifetimeScope.cs`). It must reference `DataManager` which lives in `Assembly-CSharp`, and custom assemblies cannot reference `Assembly-CSharp`. `Assembly-CSharp` auto-references all assemblies with `autoReferenced: true` plus `KoniTrainer.Infrastructure` via explicit reference, so `RootLifetimeScope` can see all types.

---

## Step 0.3 — Create Core Domain Interfaces

Move or create the following files under `Assets/KoniTrainer/Core/`. These are **interfaces only** — no implementations yet.

`Core/Repositories/IUserRepository.cs`

```csharp
namespace KoniTrainer.Core.Repositories
{
    /// <summary>
    /// Defines access to the user table in SQLite.
    /// </summary>
    public interface IUserRepository
    {
        /// <summary>Returns the user with the given username, or null if not found.</summary>
        User GetByUsername(string username);

        /// <summary>Returns all stored users.</summary>
        IReadOnlyList<User> GetAll();

        /// <summary>
        /// Looks up stored credentials for login. Tries the hashed form of the username first
        /// (legacy migration), then plain text. Returns null if no matching user exists.
        /// </summary>
        (string storedUsername, string hashedPassword, User.UserPrivileges privilege)? FindCredentials(string plainUsername);

        /// <summary>Inserts a new user and creates a default user_preferences row.</summary>
        void Insert(User user, string hashedPassword);

        /// <summary>Updates the privilege of an existing user.</summary>
        void Update(User user);

        /// <summary>Deletes the user with the given username.</summary>
        void Delete(string username);

        /// <summary>Returns true if the username is already taken.</summary>
        bool UsernameExists(string username);

        /// <summary>
        /// Renames all rows that reference the old hashed username to the plain-text username.
        /// Used once during login when a legacy hashed-username account is detected.
        /// </summary>
        void MigrateHashedUsername(string hashedUsername, string plainUsername);
    }
}
```

`Core/Repositories/ISurgeryRepository.cs`

```csharp
namespace KoniTrainer.Core.Repositories
{
    /// <summary>
    /// Defines access to surgery data and associated frame data in SQLite.
    /// </summary>
    public interface ISurgeryRepository
    {
        /// <summary>Returns the surgery with the given ID.</summary>
        Surgery GetById(int id);

        /// <summary>Returns all surgeries for the given user.</summary>
        IReadOnlyList<Surgery> GetByUsername(string username);

        /// <summary>Saves a new surgery to the database.</summary>
        void Insert(Surgery surgery);

        /// <summary>Deletes the surgery with the given ID.</summary>
        void Delete(int id);

        /// <summary>Saves the binary frame data of a surgery to the file system.</summary>
        void SaveFrameData(int surgeryId, byte[] frameData);

        /// <summary>Loads the stored frame data of a surgery.</summary>
        byte[] LoadFrameData(int surgeryId);
    }
}
```

`Core/IPatientData.cs`

```csharp
using System;
using UnityEngine;

namespace KoniTrainer.Core
{
    /// <summary>
    /// Difficulty level of a patient case.
    /// Defined in Core (not in KoniTrainer.PatientSelection) so IPatientData can reference it
    /// without creating a dependency from Core into a feature assembly.
    /// </summary>
    public enum PatientDifficulty { Easy = 1, Medium = 2, Difficult = 3 }

    /// <summary>
    /// Read-only view of a patient asset. Implemented by PatientSO (KoniTrainer.PatientSelection).
    /// Allows Core services and interfaces to work with patient data without depending on ScriptableObject.
    /// </summary>
    public interface IPatientData
    {
        int               ID                 { get; }
        string            Name               { get; }
        int               Age                { get; }
        bool              ChildWish          { get; }
        int               CancerDiagnosis    { get; }
        string            MedicalHistory     { get; }
        string            CurrentMedication  { get; }
        Texture2D         CervixUIScreenshot { get; }
        PatientDifficulty Difficulty         { get; }
        Vector2Int        IdealCuttingDepth  { get; }
        float             MaxDepthMm         { get; }
        DateTime          GetBirthDate();
    }
}
```

`Core/Repositories/IPatientRepository.cs`

```csharp
namespace KoniTrainer.Core.Repositories
{
    /// <summary>
    /// Defines read-only access to the patient catalog (ScriptableObjects at runtime).
    /// Returns IPatientData so Core has no dependency on KoniTrainer.PatientSelection.
    /// </summary>
    public interface IPatientRepository
    {
        /// <summary>Returns all available patients.</summary>
        IReadOnlyList<IPatientData> GetAll();

        /// <summary>Returns the patient with the given ID, or null if not found.</summary>
        IPatientData GetById(int id);
    }
}
```

> `IPatientRepository`**,** `IPatientSettingsRepository`**, and selection persistence — three separate concerns**
>
> There is no single "PatientSelectionRepository" because patient data actually splits into three distinct responsibilities:
>
> |                | `IPatientRepository`                    | `IPatientSettingsRepository`                                    | Selection persistence                 |
> |----------------|---------------------------------------|---------------------------------------------------------------|---------------------------------------|
> | **What**           | Base patient catalog                  | Editable per-patient parameters (optimal cutting depth, etc.) | Which patient is currently selected   |
> | **Implemented by** | `ResourcePatientRepository`             | `SqlitePatientSettingsRepository`                               | `IAdminSettingsRepository`              |
> | **Storage**        | `Resources/Patients/` ScriptableObjects | SQLite `patient_settings` table                                 | SQLite `admin_operation_settings` table |
> | **Who writes**     | Developers (never at runtime)         | Admins, via the patient config UI                             | Admins, on patient selection          |
>
> `IPatientRepository` is read-only — ScriptableObject changes made at runtime are not persisted. Anything an admin can edit (cutting depth, failure thresholds, etc.) must live in SQLite via `IPatientSettingsRepository`.
>
> `PatientSelectionService` uses all three: it loads the SO catalog via `IPatientRepository`, merges in the editable parameters via `IPatientSettingsRepository`, and persists the selected patient ID via `IAdminSettingsRepository`.
>
> Add `IPatientSettingsRepository` to the repository interface list in Core:
>
> ```csharp
> /// <summary>
> /// Defines access to editable admin overrides for per-patient parameters in SQLite.
> /// </summary>
> public interface IPatientSettingsRepository
> {
>     /// <summary>Returns the stored settings for the given patient.</summary>
>     PatientSettings GetForPatient(int patientId);
> 
>     /// <summary>Saves or overwrites the settings for the given patient.</summary>
>     void Save(int patientId, PatientSettings settings);
> }
> 
> // PatientSO.IdealCuttingDepth is a ScriptableObject field — read-only at runtime.
> // PatientSettings mirrors the editable admin overrides in SQLite.
> // At operation start, OperationEntryPoint merges both sources:
> //   SO value serves as default, SQLite override takes precedence when != 0.
> /// <summary>
> /// Contains admin-editable cutting depth parameters for a single patient. Value 0 means "no override".
> /// </summary>
> public class PatientSettings
> {
>     /// <summary>Database key of the associated patient.</summary>
>     public int PatientId { get; set; }
> 
>     /// <summary>Minimum cutting depth in millimeters. Override for PatientSO.IdealCuttingDepth.x</summary>
>     public int IdealCutDepthMin { get; set; }   // Override for PatientSO.IdealCuttingDepth.x
> 
>     /// <summary>Maximum cutting depth in millimeters. Override for PatientSO.IdealCuttingDepth.y</summary>
>     public int IdealCutDepthMax { get; set; }   // Override for PatientSO.IdealCuttingDepth.y
> }
> ```
>
> Register alongside the other repositories in `RootLifetimeScope`:
>
> ```csharp
> builder.Register<IPatientSettingsRepository, SqlitePatientSettingsRepository>(Lifetime.Singleton);
> ```

`Core/Repositories/IPreferencesRepository.cs`

```csharp
namespace KoniTrainer.Core.Repositories
{
    /// <summary>
    /// Defines access to user-specific settings (language, volume, handedness, Nextcloud URL) in SQLite.
    /// </summary>
    public interface IPreferencesRepository
    {
        /// <summary>Returns the settings for the given user.</summary>
        UserPreferences GetForUser(string username);

        /// <summary>Saves the settings for the given user asynchronously.</summary>
        Task SaveAsync(string username, UserPreferences prefs);
    }
}
```

`Core/Repositories/IAdminSettingsRepository.cs`

```csharp
namespace KoniTrainer.Core.Repositories
{
    /// <summary>
    /// Defines access to admin-specific operation settings (selected patient, failure thresholds) in SQLite.
    /// </summary>
    public interface IAdminSettingsRepository
    {
        /// <summary>Returns the admin operation settings for the given user.</summary>
        AdminOperationSettings GetForUser(string username);

        /// <summary>Saves the admin operation settings for the given user.</summary>
        void Save(string username, AdminOperationSettings settings);
    }
}
```

`Core/Repositories/IPatientSettingsRepository.cs`

```csharp
namespace KoniTrainer.Core.Repositories
{
    // Why this repository exists:
    // PatientSO ScriptableObjects are read-only at runtime — fields like IdealCuttingDepth
    // can only be changed in the Unity Editor, not by an admin in the app.
    // IPatientSettingsRepository stores admin overrides for per-patient parameters in SQLite.
    // At operation start, OperationEntryPoint merges SO defaults with SQLite overrides:
    //   int minDepth = settings.IdealCutDepthMin != 0 ? settings.IdealCutDepthMin : patient.IdealCuttingDepth.x;
    //   int maxDepth = settings.IdealCutDepthMax != 0 ? settings.IdealCutDepthMax : patient.IdealCuttingDepth.y;
    /// <summary>
    /// Defines access to admin-editable per-patient parameters (cutting depth overrides) in SQLite.
    /// </summary>
    public interface IPatientSettingsRepository
    {
        /// <summary>Returns the stored settings for the given patient. Returns an empty object with value 0 if no override exists.</summary>
        PatientSettings GetForPatient(int patientId);

        /// <summary>Saves or overwrites the settings for the given patient.</summary>
        void Save(int patientId, PatientSettings settings);
    }

}
// PatientSettings lives in KoniTrainer.Domain — no duplicate definition here.
```

> **PatientSettingsViewModel, PatientSettingsView.uxml, and AdminPresenter wiring** are documented in **Phase 3e — Admin**. They do not belong in Phase 0.

`Core/Services/ISessionService.cs`

```csharp
namespace KoniTrainer.Core.Services
{
    /// <summary>
    /// Defines login/logout operations and holds the state of the currently logged-in user.
    /// </summary>
    public interface ISessionService
    {
        /// <summary>The currently logged-in user. Null when not logged in.</summary>
        User CurrentUser { get; }

        /// <summary>Returns true if a user is currently logged in.</summary>
        bool IsLoggedIn { get; }

        /// <summary>Validates the credentials and logs the user in on success.</summary>
        Task<LoginResult> LoginAsync(string username, string password);

        /// <summary>Logs out the current user and fires the LoggedOut event.</summary>
        void Logout();
    }

    /// <summary>
    /// Carries the result of a login attempt: success flag and optional error message.
    /// </summary>
    public class LoginResult
    {
        public bool   Success      { get; }
        public string ErrorMessage { get; }

        public LoginResult(bool success, string errorMessage = null)
        {
            Success      = success;
            ErrorMessage = errorMessage;
        }

        public static LoginResult Ok()                   => new LoginResult(true);
        public static LoginResult Fail(string message)   => new LoginResult(false, message);
    }
}
```

`Core/Services/INavigationService.cs`

```csharp
namespace KoniTrainer.Core.Services
{
    /// <summary>
    /// Defines scene transition operations and holds a pending MainMenu tab target.
    /// </summary>
    public interface INavigationService
    {
        /// <summary>Pending tab target for the next MainMenu load. Consumed once on read (null afterwards).</summary>
        MainMenuTarget? PendingMainMenuTarget { get; }

        /// <summary>Loads the ConsultationRoom scene and shows the login screen.</summary>
        void NavigateToLogin();

        /// <summary>Loads the ConsultationRoom scene and optionally opens a specific tab directly.</summary>
        void NavigateToMainMenu(MainMenuTarget? target = null);

        /// <summary>Loads the operation scenes (MainScene + OperationRoom additive).</summary>
        void NavigateToOperation();

    }

    public enum MainMenuTarget { Home, Statistics, Guide, Settings, Tutorials, Admin, About }
}
```

`Core/Services/IPatientSelectionService.cs`

```csharp
namespace KoniTrainer.Core.Services
{
    /// <summary>
    /// Defines access to the patient selection and the associated PatientSelected event.
    /// </summary>
    public interface IPatientSelectionService
    {
        /// <summary>The currently selected patient. Null until Initialize() has been called.</summary>
        IPatientData SelectedPatient { get; }

        /// <summary>All available patients from the SO catalog.</summary>
        IReadOnlyList<IPatientData> AllPatients { get; }

        /// <summary>Loads the last selected patient from the admin settings of the given user.</summary>
        void Initialize(string username);

        /// <summary>Selects the patient with the given ID and fires PatientSelected when the selection changes.</summary>
        void SelectPatient(int patientId);
    }
}
```

**Events are plain C# events declared on the service interfaces** — no separate event type files needed.

Add events directly to the relevant interfaces:

```csharp
// ISessionService.cs — add events:
/// <summary>
/// Defines login/logout operations, holds the current user state, and fires events on state changes.
/// </summary>
public interface ISessionService
{
    /// <summary>Fired after a user has successfully logged in.</summary>
    event Action<User> LoggedIn;

    /// <summary>Fired after a user has logged out.</summary>
    event Action LoggedOut;

    /// <summary>The currently logged-in user. Null when not logged in.</summary>
    User CurrentUser { get; }

    /// <summary>Returns true if a user is currently logged in.</summary>
    bool IsLoggedIn { get; }

    /// <summary>Validates the credentials and logs the user in on success.</summary>
    Task<LoginResult> LoginAsync(string username, string password);

    /// <summary>Logs out the current user and fires the LoggedOut event.</summary>
    void Logout();
}

// IPatientSelectionService.cs — add event:
/// <summary>
/// Defines access to the patient selection and fires PatientSelected on changes.
/// </summary>
public interface IPatientSelectionService
{
    /// <summary>Fired when the admin selects a different patient.</summary>
    event Action<IPatientData> PatientSelected;

    /// <summary>The currently selected patient. Null until Initialize() has been called.</summary>
    IPatientData SelectedPatient { get; }

    /// <summary>All available patients from the SO catalog.</summary>
    IReadOnlyList<IPatientData> AllPatients { get; }

    /// <summary>Loads the last selected patient from the admin settings of the given user.</summary>
    void Initialize(string username);

    /// <summary>Selects the patient with the given ID and fires PatientSelected when the selection changes.</summary>
    void SelectPatient(int patientId);
}

// OperationService (concrete, no interface needed for events):
// event Action<bool, Surgery> OperationCompleted; — declared in Phase 3g
```

---

## Repository & Service Reference

All repositories and services are registered as **Singleton** in `RootLifetimeScope` — one instance shared across all scene scopes and features.

### Repositories

| Interface                  | Implementation                  | Purpose                                                         | Storage                               | Injected into                                                            |
|----------------------------|---------------------------------|-----------------------------------------------------------------|---------------------------------------|--------------------------------------------------------------------------|
| `IUserRepository`            | `SqliteUserRepository`            | User CRUD, login lookup                                         | SQLite `user`                           | `SessionService`, DataManager facade                                       |
| `ISurgeryRepository`         | `SqliteSurgeryRepository`         | Read/write surgery data, frame data                             | SQLite `surgery` + file system          | `OperationService`, `SurgeryRecorder`, `StatisticsService`, DataManager facade |
| `IPatientRepository`         | `ResourcePatientRepository`       | Load patient catalog (immutable)                                | `Resources/Patients/` ScriptableObjects | `PatientSelectionService`                                                  |
| `IPatientSettingsRepository` | `SqlitePatientSettingsRepository` | Editable parameters per patient (cutting depth etc.)            | SQLite `patient_settings`               | `PatientSelectionService`, `AdminPresenter`                                  |
| `IPreferencesRepository`     | `SqlitePreferencesRepository`     | User settings (language, volume, handedness, Nextcloud URL)     | SQLite `user_preferences`               | `SettingsPresenter`, `SessionService` (load on login)                        |
| `IAdminSettingsRepository`   | `SqliteAdminSettingsRepository`   | Admin operation settings (selected patient, failure thresholds) | SQLite `admin_operation_settings`       | `PatientSelectionService`, `AdminPresenter`                                  |

### Services

| Interface                | Implementation          | Purpose                                                                  | Holds State?                                   | Injected into                                                                                    |
|--------------------------|-------------------------|--------------------------------------------------------------------------|------------------------------------------------|--------------------------------------------------------------------------------------------------|
| `ISessionService`          | `SessionService`          | Login/logout, current user, events `LoggedIn`/`LoggedOut`                    | Yes — `CurrentUser`                              | `LoginPresenter`, `RegisterPresenter`, `MainMenuTabController`, `HomePresenter`, `PatientSelectionService` |
| `INavigationService`       | `NavigationService`       | Scene navigation (`LoadSceneAsync` + `EnqueueParent`), pending tab selection | Yes — `PendingMainMenuTarget`                    | `LoginPresenter`, `MainMenuTabController`, `ConsultationRoomEntryPoint`, `ResultScreenPresenter`              |
| `IPatientSelectionService` | `PatientSelectionService` | Patient selection, merge SO + SQLite settings, event `PatientSelected`     | Yes — `SelectedPatient`, `SelectedPatientSettings` | `PatientSelectionPresenter`, `AdminPresenter`, `OperationEntryPoint`                                   |

### Where things live

```
RootLifetimeScope  (DontDestroyOnLoad — survives scene changes)
├── DatabaseConnection           — connection string, opens IDbConnection on demand
├── IUserRepository              ┐
├── ISurgeryRepository           │
├── IPatientRepository           │  all registered as Singleton
├── IPatientSettingsRepository   │  Phase 1 + RootLifetimeScope.RegisterBuildCallback
├── IPreferencesRepository       │  → DataManager facade receives all 6 injected
├── IAdminSettingsRepository     ┘
├── ISessionService              ┐
├── INavigationService           │  Phase 2, Singleton
└── IPatientSelectionService     ┘

ConsultationRoomScope  (VR_ConsultationRoom scene, Scoped — child of Root)
├── LoginPresenter, RegisterPresenter, DsgvoPresenter
├── MainMenuTabController
├── HomePresenter, SettingsPresenter, GuidePresenter, TutorialsPresenter, AboutPresenter
├── PatientSelectionPresenter, PatientSelectionViewModel
├── AdminPresenter
├── ExportPresenter, ExportViewModel, IExcelExportService, IUploadOrchestrator
├── StatisticsTabController, StatisticsOverviewPresenter, StatisticsDetailPresenter, StatisticsTrendPresenter
└── ConsultationRoomEntryPoint

OperationRoomScope  (VR_OperationRoom scene, Scoped — child of Root)
├── OperationService, FailureEvaluator, SurgeryRecorder
├── SDFSling, FailureChecker, HapticFeedback  (MonoBehaviours via RegisterComponent)
├── ResultScreenPresenter
└── OperationEntryPoint

```

> **Rule of thumb:** Repositories and services have no knowledge of Unity types (`MonoBehaviour`, `VisualElement`, `SceneManager`) — they are plain C# and fully testable without a running Unity instance. Everything Unity-specific lives in presenters, entry points, and MonoBehaviours, which receive what they need via VContainer injection.

---

## Step 0.4 — Create RootLifetimeScope

**New file:** `Assets/KoniTrainer/Core/Infrastructure/Scopes/RootLifetimeScope.cs`

This is the DontDestroyOnLoad scope. Leave service registrations empty for now — they are filled in as Phases 1 and 2 proceed.

```csharp
using VContainer;
using VContainer.Unity;

namespace KoniTrainer.Core.Infrastructure
{
    /// <summary>
    /// Application-wide composition root. Lives on a DontDestroyOnLoad GameObject.
    /// Add this MonoBehaviour to a "RootScope" GameObject in VR_ConsultationRoom.
    /// In VContainer Inspector, set "Don't Destroy On Load" to true.
    /// </summary>
    public class RootLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            // ── Phase 1: Infrastructure ──────────────────────────────────────────
            builder.Register<DatabaseConnection>(Lifetime.Singleton)
                .WithParameter("dbPath", DataManager.dbPath);

            // ── Phase 1: Repositories (Singleton — outlive all scenes) ──────────
            builder.Register<IUserRepository,           SqliteUserRepository>(Lifetime.Singleton);
            builder.Register<ISurgeryRepository,        SqliteSurgeryRepository>(Lifetime.Singleton);
            builder.Register<IPatientRepository,        ResourcePatientRepository>(Lifetime.Singleton);
            builder.Register<IPatientSettingsRepository,SqlitePatientSettingsRepository>(Lifetime.Singleton);
            builder.Register<IAdminSettingsRepository,  SqliteAdminSettingsRepository>(Lifetime.Singleton);
            builder.Register<IPreferencesRepository,    SqlitePreferencesRepository>(Lifetime.Singleton);

            // ── Phase 1: DataManager facade ──────────────────────────────────────
            builder.RegisterComponent(DataManager.Instance); // facade until Phase 5

            // ── Phase 2: Services (Singleton) ────────────────────────────────────
            builder.Register<ISessionService,          SessionService>(Lifetime.Singleton);
            builder.Register<INavigationService,       NavigationService>(Lifetime.Singleton);
            builder.Register<IPatientSelectionService, PatientSelectionService>(Lifetime.Singleton);

            // ── Phase 4: Responsive design (Singleton) ───────────────────────────
            builder.Register<InputModeDetector>(Lifetime.Singleton);
            builder.Register<ResponsiveStyleApplier>(Lifetime.Singleton);
        }
    }
}
```

### Scene setup

1. Open `VR_ConsultationRoom.unity`
2. Create empty GameObject named `RootScope`
3. Add `RootLifetimeScope` component
4. In the Inspector, enable **"Don't Destroy On Load"** (VContainer LifetimeScope option)

### Phase 0 verification

- [ ] Project compiles with zero errors (kleine UI-Fehler offen)
- [x] Package Manager shows VContainer
- [ ] `RootLifetimeScope` appears in VR_ConsultationRoom scene
- [ ] Play mode: no VContainer errors in console
- [x] Domain-Assembly `VR_Koni.Domain` erstellt, alte Duplikate in `Scripts/UserData/` gelöscht
- [x] `VR_Koni.UI.Base` + `VR_Koni.UI.Components` Assemblies erstellt
- [x] `VR_Koni.Export` Assembly mit `IFolderPicker` Interface
- [x] `GameManager.PostSurgery` auf neuen Surgery-Konstruktor migriert
- [ ] Existing Export feature still works — `ExportFactory` is still in use, `ExportScope` is not introduced yet

---

# Phase 1 — Data Layer (DataManager → Facade)

The goal is to extract SQLite logic out of `DataManager` into repository classes, then make `DataManager` a facade delegating to them. All existing call sites continue to work unchanged.

---

## Step 1.0 — DatabaseMigrator

The migration logic currently buried in `DataManager` (private methods `RunMigrations`, `MigrateDB`, `GetUserVersion`, `SetUserVersion`, `ExecuteNonQueryScript`) moves to a dedicated `DatabaseMigrator` class in `KoniTrainer.Infrastructure`. This keeps all versioning knowledge in one place and makes it independently testable.

**New file:** `Assets/VR_Koni/Infrastructure/Database/DatabaseMigrator.cs`

```csharp
using System.Data;
using System.IO;
using Mono.Data.Sqlite;
using UnityEngine;
using KoniTrainer.Infrastructure.Database;

namespace KoniTrainer.Infrastructure.Database
{
    /// <summary>
    /// Owns all SQLite schema versioning. Called once at application startup via
    /// RootLifetimeScope.RegisterBuildCallback, before any repository is used.
    /// </summary>
    public class DatabaseMigrator
    {
        /// <summary>
        /// Increment this constant whenever a new migration case is added.
        /// Current migrations:
        ///   1 → admin_operation_settings, user_operation_settings, selected_patient_so, onboarding_completed
        ///   2 → surgery.koni_transform column
        ///   3 → user_preferences.nextcloud_url column
        ///   4 → patient_settings table
        /// </summary>
        public const int TARGET_DB_VERSION = 4;

        private readonly DatabaseConnection _db;

        public DatabaseMigrator(DatabaseConnection db) => _db = db;

        /// <summary>
        /// Runs on startup. Creates the schema from crebas.sql for a fresh database,
        /// or runs missing migrations for an existing one.
        /// </summary>
        public void MigrateIfNeeded()
        {
            using IDbConnection con = _db.OpenConnection();

            if (File.Exists(_db.DbPath))
            {
                RunMigrations(con);
            }
            else
            {
                // Fresh install: load schema from embedded SQL resource and stamp the version.
                string crebas = Resources.Load<TextAsset>("crebas.sql").text;
                ExecuteNonQueryScript(con, crebas);
                SetUserVersion(con, TARGET_DB_VERSION);
            }
        }

        private void RunMigrations(IDbConnection con)
        {
            int userVersion = GetUserVersion(con);
            while (userVersion < TARGET_DB_VERSION)
            {
                int nextVersion = userVersion + 1;
                MigrateDB(con, nextVersion);
                SetUserVersion(con, nextVersion);
                userVersion = nextVersion;
            }
        }

        private static int GetUserVersion(IDbConnection con)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "PRAGMA user_version;";
            return System.Convert.ToInt32(cmd.ExecuteScalar());
        }

        private static void SetUserVersion(IDbConnection con, int version)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = $"PRAGMA user_version = {version};";
            cmd.ExecuteNonQuery();
        }

        private static void MigrateDB(IDbConnection con, int versionNumber)
        {
            switch (versionNumber)
            {
                case 1:
                    // V1 → V2: admin_operation_settings, user_operation_settings,
                    //           selected_patient_so, onboarding_completed column.
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                            CREATE TABLE IF NOT EXISTS admin_operation_settings (
                                id INTEGER PRIMARY KEY CHECK (id = 1),
                                tool_too_deep                            BOOLEAN NOT NULL DEFAULT 1,
                                tool_handle_contact_with_donut           BOOLEAN NOT NULL DEFAULT 1,
                                tool_turned_on_inside                    BOOLEAN NOT NULL DEFAULT 1,
                                tool_turned_off_inside                   BOOLEAN NOT NULL DEFAULT 1,
                                tool_dropped_inside                      BOOLEAN NOT NULL DEFAULT 1,
                                tool_contact_with_cylinder_while_active  BOOLEAN NOT NULL DEFAULT 1,
                                tool_dropped_while_active                BOOLEAN NOT NULL DEFAULT 1,
                                wire_hit_wrong_object                    BOOLEAN NOT NULL DEFAULT 1,
                                surgery_took_too_long                    BOOLEAN NOT NULL DEFAULT 1,
                                tool_contact_with_speculum_while_active  BOOLEAN NOT NULL DEFAULT 1
                            );";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            CREATE TABLE IF NOT EXISTS user_operation_settings (
                                username                                 VARCHAR(256) PRIMARY KEY,
                                surgery_took_too_long                    BOOLEAN NOT NULL DEFAULT 1,
                                tool_too_deep                            BOOLEAN NOT NULL DEFAULT 1,
                                tool_handle_contact_with_donut           BOOLEAN NOT NULL DEFAULT 1,
                                tool_turned_on_inside                    BOOLEAN NOT NULL DEFAULT 1,
                                tool_turned_off_inside                   BOOLEAN NOT NULL DEFAULT 1,
                                tool_dropped_inside                      BOOLEAN NOT NULL DEFAULT 1,
                                tool_contact_with_cylinder_while_active  BOOLEAN NOT NULL DEFAULT 1,
                                tool_dropped_while_active                BOOLEAN NOT NULL DEFAULT 1,
                                wire_hit_wrong_object                    BOOLEAN NOT NULL DEFAULT 1,
                                CONSTRAINT fk_uops_user
                                    FOREIGN KEY (username) REFERENCES user(username) ON DELETE CASCADE
                            );
                            INSERT OR IGNORE INTO admin_operation_settings (id) VALUES (1);";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            ALTER TABLE admin_operation_settings
                            ADD COLUMN selected_patient_so INTEGER NOT NULL DEFAULT 1;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            ALTER TABLE user_operation_settings
                            ADD COLUMN selected_patient_so INTEGER NOT NULL DEFAULT 1;";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = @"
                            ALTER TABLE user_preferences
                            ADD COLUMN onboarding_completed INTEGER DEFAULT 0;";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                case 2:
                    // V2 → V3: surgery.koni_transform column.
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                            ALTER TABLE surgery
                            ADD COLUMN koni_transform BLOB DEFAULT '(0.7816359,0.79655,0.0);(0.3535534,-0.6123724,0.3535534,0.6123724);(5.0,5.0,5.0)';";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                case 3:
                    // V3 → V4: user_preferences.nextcloud_url column.
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                            ALTER TABLE user_preferences
                            ADD COLUMN nextcloud_url TEXT DEFAULT '';";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                case 4:
                    // V4 → V5: patient_settings table for admin-editable per-patient parameters.
                    // 0 = no override set; PatientSO default applies at operation start.
                    using (IDbCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                            CREATE TABLE IF NOT EXISTS patient_settings (
                                patient_id            INTEGER PRIMARY KEY,
                                ideal_cut_depth_min   INTEGER NOT NULL DEFAULT 0,
                                ideal_cut_depth_max   INTEGER NOT NULL DEFAULT 0
                            );";
                        cmd.ExecuteNonQuery();
                    }
                    break;

                default:
                    Debug.LogWarning($"[DatabaseMigrator] No migration defined for version {versionNumber}");
                    break;
            }
        }

        private static void ExecuteNonQueryScript(IDbConnection con, string script)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = script;
            cmd.ExecuteNonQuery();
        }
    }
}
```

> **Adding future migrations:** increment `TARGET_DB_VERSION` and add a new `case` to `MigrateDB`. Never modify existing cases — they represent deployed database states.

## Step 1.1 — SQLiteConnection Wrapper

**New file:** `Assets/VR_Koni/Infrastructure/Database/DatabaseConnection.cs`

```csharp
using System.Data;
using Mono.Data.Sqlite;

namespace KoniTrainer.Infrastructure.Database
{
    /// <summary>
    /// Thin injectable wrapper around a SQLite connection string.
    /// Repositories call OpenConnection() to get a short-lived IDbConnection.
    /// DatabaseMigrator uses DbPath for the File.Exists fresh-install check.
    /// </summary>
    public class DatabaseConnection
    {
        private readonly string _connectionString;

        /// <summary>Absolute file-system path to the SQLite database file.</summary>
        public string DbPath { get; }

        public DatabaseConnection(string dbPath)
        {
            DbPath            = dbPath;
            _connectionString = $"URI=file:{dbPath}";
        }

        /// <summary>Opens a new SQLite connection. The caller is responsible for disposing it (using statement).</summary>
        public IDbConnection OpenConnection()
        {
            var con = new SqliteConnection(_connectionString);
            con.Open();
            return con;
        }
    }
}
```

Register in `RootLifetimeScope` and run migration before any repository is used:

```csharp
// In RootLifetimeScope.Configure():
builder.Register<DatabaseConnection>(Lifetime.Singleton)
    .WithParameter("dbPath", DataManager.dbPath);
builder.Register<DatabaseMigrator>(Lifetime.Singleton);

// In RootLifetimeScope.RegisterBuildCallback (see Step 0.4):
resolver.Resolve<DatabaseMigrator>().MigrateIfNeeded();   // ← must run before DataManager.Instance
```

---

## Step 1.2 — Create Repository Implementations

All implementations live under `Assets/VR_Koni/Infrastructure/` inside `KoniTrainer.Infrastructure.asmdef` (see Step 0.2d):

- SQLite repositories → `Infrastructure/Database/Sqlite/`
- Resource-based repositories → `Infrastructure/Resources/`

> **Namespace note:** Phase 1 repositories use `VR_Koni.Domain` types (current source) and `VR_Koni.Core.Repositories` interfaces. When Phase 0 domain migration to `KoniTrainer.Domain` is complete, update only the `using` directives — the SQL and mapping logic is identical.

> **AddParam helper:** Every repository uses the same private static helper to build parameters without `SqliteParameter` constructor overload issues:
> ```csharp
> private static void AddParam(IDbCommand cmd, string name, object value)
> {
>     var p = cmd.CreateParameter();
>     p.ParameterName = name;
>     p.Value = value ?? DBNull.Value;
>     cmd.Parameters.Add(p);
> }
> ```

---

### SqliteUserRepository.cs

```csharp
using System;
using System.Collections.Generic;
using System.Data;
using Mono.Data.Sqlite;
using VR_Koni.Core.Infrastructure.Database;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;
using VR_Koni.UserData;

namespace VR_Koni.Core.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of IUserRepository. Extracts user CRUD from DataManager.
    /// </summary>
    public class SqliteUserRepository : IUserRepository
    {
        readonly DatabaseConnection _db;

        public SqliteUserRepository(DatabaseConnection db) => _db = db;

        /// <inheritdoc/>
        public User GetByUsername(string username)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT username, privilege FROM user WHERE username = @u;";
            AddParam(cmd, "@u", username);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;
            return new User(reader.GetString(0), (User.UserPrivileges)reader.GetInt16(1));
        }

        /// <inheritdoc/>
        public IReadOnlyList<User> GetAll()
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT username, privilege FROM user;";
            var list = new List<User>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                list.Add(new User(reader.GetString(0), (User.UserPrivileges)reader.GetInt16(1)));
            return list;
        }

        /// <inheritdoc/>
        public (string storedUsername, string hashedPassword, User.UserPrivileges privilege)? FindCredentials(string plainUsername)
        {
            // Try hashed username first (legacy migration), then plain text.
            string hashedName = new SecureString(plainUsername).Hashed;
            var row = TryGetCredentialsRow(hashedName);
            return row ?? TryGetCredentialsRow(plainUsername);
        }

        private (string, string, User.UserPrivileges)? TryGetCredentialsRow(string username)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT username, password, privilege FROM user WHERE username = @u;";
            AddParam(cmd, "@u", username);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;
            return (reader.GetString(0), reader.GetString(1), (User.UserPrivileges)reader.GetInt16(2));
        }

        /// <inheritdoc/>
        public void Insert(User user, string hashedPassword)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();

            // Insert user row
            cmd.CommandText = "INSERT INTO user (username, password, privilege) VALUES (@username, @password, @privilege);";
            AddParam(cmd, "@username", user.Username);
            AddParam(cmd, "@password", hashedPassword);
            AddParam(cmd, "@privilege", (int)user.Privileges);
            cmd.ExecuteNonQuery();

            // Create default user_preferences row (language only; other columns have DB defaults)
            cmd.Parameters.Clear();
            cmd.CommandText = "INSERT INTO user_preferences (username, language) VALUES (@username, @language);";
            AddParam(cmd, "@username", user.Username);
            AddParam(cmd, "@language", user.Preferences.PreferredLanguage);
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc/>
        public void Update(User user)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE user SET privilege = @privilege WHERE username = @username;";
            AddParam(cmd, "@username", user.Username);
            AddParam(cmd, "@privilege", (int)user.Privileges);
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc/>
        public void Delete(string username)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "DELETE FROM user WHERE username = @u;";
            AddParam(cmd, "@u", username);
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc/>
        public bool UsernameExists(string username)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM user WHERE username = @u;";
            AddParam(cmd, "@u", username);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        /// <inheritdoc/>
        public void MigrateHashedUsername(string hashedUsername, string plainUsername)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            // Three tables reference username — all must be updated atomically.
            cmd.CommandText = @"
                UPDATE user             SET username = @new WHERE username = @old;
                UPDATE user_preferences SET username = @new WHERE username = @old;
                UPDATE surgery          SET username = @new WHERE username = @old;";
            AddParam(cmd, "@new", plainUsername);
            AddParam(cmd, "@old", hashedUsername);
            cmd.ExecuteNonQuery();
        }

        private static void AddParam(IDbCommand cmd, string name, object value)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }
}
```

---

### SqliteSurgeryRepository.cs

```csharp
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using Mono.Data.Sqlite;
using VR_Koni.Core.Infrastructure.Database;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;

namespace VR_Koni.Core.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of ISurgeryRepository. Extracts surgery read/write from DataManager.
    /// SQL and serialization that previously lived in Surgery.cs now lives here.
    /// </summary>
    public class SqliteSurgeryRepository : ISurgeryRepository
    {
        readonly DatabaseConnection _db;

        public SqliteSurgeryRepository(DatabaseConnection db) => _db = db;

        // Column order must match MapSurgery's reader.GetXxx(index) calls.
        private const string SelectColumns =
            "id, username, Timestamp, max_depth, lletz, contact_time, sling_on_time, " +
            "volume, data, failure_reason, koni_transform, finding_id";

        private const string InsertSql = @"
            INSERT INTO surgery (
                username, Timestamp, max_depth, lletz, contact_time, sling_on_time,
                volume, data, failure_reason, finding_id, koni_transform
            ) VALUES (
                @username, @Timestamp, @max_depth, @lletz, @contact_time,
                @sling_on_time, @volume, @data, @failure_reason, @finding_id, @koni_transform
            );";

        private const string FLOAT_FORMAT      = "F7";
        private const string MAX_DEPTH_FORMAT  = "F1";
        private const string TIMESTAMP_FORMAT  = "dd.MM.yyyy HH:mm:ss";

        /// <inheritdoc/>
        public Surgery GetById(int id)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT {SelectColumns} FROM surgery WHERE id = @id;";
            AddParam(cmd, "@id", id);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapSurgery(reader) : null;
        }

        /// <inheritdoc/>
        public IReadOnlyList<Surgery> GetByUsername(string username)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT {SelectColumns} FROM surgery WHERE username = @u ORDER BY Timestamp ASC;";
            AddParam(cmd, "@u", username);
            using var reader = cmd.ExecuteReader();
            var list = new List<Surgery>();
            while (reader.Read()) list.Add(MapSurgery(reader));
            return list;
        }

        /// <inheritdoc/>
        public IReadOnlyList<Surgery> GetAllExcludingAdmin()
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT {SelectColumns} FROM surgery WHERE username != 'admin' ORDER BY username;";
            using var reader = cmd.ExecuteReader();
            var list = new List<Surgery>();
            while (reader.Read()) list.Add(MapSurgery(reader));
            return list;
        }

        /// <inheritdoc/>
        public void Insert(Surgery surgery)
        {
            CultureInfo us = CultureInfo.InvariantCulture;
            CultureInfo de = new CultureInfo("de-DE");

            string frames = string.Join(";", surgery.SurgeryFrame.Select(x =>
                $"<{x.Timestamp.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Position.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Rotation.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Depth.ToString(FLOAT_FORMAT, us)}," +
                $"{x.MainDirectionCoordinate.ToString(FLOAT_FORMAT, us)}," +
                $"{x.Velocity.ToString(FLOAT_FORMAT, us)}>"));

            string koni =
                $"{surgery.KoniPosition.ToString(FLOAT_FORMAT, us)};" +
                $"{surgery.KoniRotation.ToString(FLOAT_FORMAT, us)};" +
                $"{surgery.KoniScale.ToString(FLOAT_FORMAT, us)}";

            string failureReasons = string.Join(',', surgery.GetLoseCriteriaIds());

            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = InsertSql;
            AddParam(cmd, "@username",       surgery.Username);
            AddParam(cmd, "@Timestamp",      surgery.Timestamp.ToString(TIMESTAMP_FORMAT, de));
            AddParam(cmd, "@max_depth",      surgery.MaxDepthInMm.ToString(MAX_DEPTH_FORMAT, us));
            AddParam(cmd, "@lletz",          surgery.LLETZ);
            AddParam(cmd, "@contact_time",   surgery.ContactTimeInSeconds.ToString(FLOAT_FORMAT, us));
            AddParam(cmd, "@sling_on_time",  surgery.SlingOnTimeInSeconds.ToString(FLOAT_FORMAT, us));
            AddParam(cmd, "@volume",         surgery.VolumeInMm.ToString(FLOAT_FORMAT, us));
            AddParam(cmd, "@data",           frames);
            AddParam(cmd, "@failure_reason", failureReasons);
            AddParam(cmd, "@finding_id",     surgery.FindingID);
            AddParam(cmd, "@koni_transform", koni);
            cmd.ExecuteNonQuery();

            // Retrieve the auto-assigned row ID and write it back to the domain object.
            cmd.Parameters.Clear();
            cmd.CommandText = "SELECT last_insert_rowid();";
            surgery.Id = Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <inheritdoc/>
        public void Delete(int id)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "DELETE FROM surgery WHERE id = @id;";
            AddParam(cmd, "@id", id);
            cmd.ExecuteNonQuery();
        }

        // Frame data is stored inline in the surgery row (the `data` TEXT column).
        // SaveFrameData / LoadFrameData are reserved for future binary frame storage.
        /// <inheritdoc/>
        public void SaveFrameData(int surgeryId, byte[] frameData) =>
            throw new NotImplementedException("Binary frame storage not yet implemented.");

        /// <inheritdoc/>
        public byte[] LoadFrameData(int surgeryId) =>
            throw new NotImplementedException("Binary frame storage not yet implemented.");

        // --- mapping ---

        private static Surgery MapSurgery(IDataReader r)
        {
            // Column index order matches SelectColumns exactly.
            int      id          = r.GetInt16(0);
            string   username    = r.GetString(1);
            DateTime timestamp   = DateTime.ParseExact(r.GetString(2), TIMESTAMP_FORMAT, CultureInfo.InvariantCulture);
            float    maxDepth    = r.GetFloat(3);
            int      lletz       = r.GetInt32(4);
            float    contactTime = r.GetFloat(5);
            float    slingTime   = r.GetFloat(6);
            double   volume      = r.GetFloat(7);
            var      frames      = Surgery.ParseSurgeryFrame(r.GetString(8));
            var      criteria    = Surgery.ParseLoseCriteria(r.GetString(9));
            string[] parts       = r.GetString(10).Split(';');
            Vector3    koniPos   = Surgery.ParseVector3(parts[0]);
            Quaternion koniRot   = Surgery.ParseQuaternion(parts[1]);
            int      findingId   = r.GetInt16(11);

            return new Surgery(id, username, timestamp, maxDepth, lletz,
                contactTime, slingTime, volume, frames, criteria,
                koniPos, koniRot, findingId);
        }

        private static void AddParam(IDbCommand cmd, string name, object value)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }
}
```

> **`GetLoseCriteriaIds()`** is a helper that must be added to `Surgery` in the domain model, returning the raw integer values of the loss criteria list:
> ```csharp
> // Surgery.cs — add alongside GetFailureReasons()
> /// <summary>Returns the integer values of all loss criteria for DB serialization.</summary>
> public IReadOnlyList<int> GetLoseCriteriaIds() =>
>     loseCriteria.Select(c => (int)c).ToList();
> ```

> **`GetAllExcludingAdmin()`** must also be added to `ISurgeryRepository`:
> ```csharp
> /// <summary>Returns all surgeries, excluding entries from the admin/debug user, ordered by username.</summary>
> IReadOnlyList<Surgery> GetAllExcludingAdmin();
> ```

---

### SqlitePreferencesRepository.cs

```csharp
using System;
using System.Data;
using System.Threading.Tasks;
using Mono.Data.Sqlite;
using VR_Koni.Core.Infrastructure.Database;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;

namespace VR_Koni.Core.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of IPreferencesRepository. Extracts user_preferences read/write from DataManager.
    /// </summary>
    public class SqlitePreferencesRepository : IPreferencesRepository
    {
        readonly DatabaseConnection _db;

        public SqlitePreferencesRepository(DatabaseConnection db) => _db = db;

        // Column order must match MapPreferences's reader.GetXxx(index) calls.
        private const string SelectColumns =
            "language, volume, is_left_handed, mirror_movement_controls, " +
            "patient_height, person_height, magnifier_zoom, onboarding_completed, nextcloud_url";

        private const string UpsertSql = @"
            INSERT INTO user_preferences (
                username, language, volume, is_left_handed,
                mirror_movement_controls, patient_height, person_height,
                magnifier_zoom, onboarding_completed, nextcloud_url
            ) VALUES (
                @username, @language, @volume, @is_left_handed,
                @mirror_movement_controls, @patient_height, @person_height,
                @magnifier_zoom, @onboarding_completed, @nextcloud_url
            )
            ON CONFLICT(username) DO UPDATE SET
                language                 = excluded.language,
                volume                   = excluded.volume,
                is_left_handed           = excluded.is_left_handed,
                mirror_movement_controls = excluded.mirror_movement_controls,
                patient_height           = excluded.patient_height,
                person_height            = excluded.person_height,
                magnifier_zoom           = excluded.magnifier_zoom,
                onboarding_completed     = excluded.onboarding_completed,
                nextcloud_url            = excluded.nextcloud_url;";

        /// <inheritdoc/>
        public UserPreferences GetForUser(string username)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT {SelectColumns} FROM user_preferences WHERE username = @u;";
            AddParam(cmd, "@u", username);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapPreferences(reader) : new UserPreferences();
        }

        /// <inheritdoc/>
        public Task SaveAsync(string username, UserPreferences prefs)
        {
            return Task.Run(() =>
            {
                using var con = _db.OpenConnection();
                using var cmd = con.CreateCommand();
                cmd.CommandText = UpsertSql;
                AddParam(cmd, "@username",                username);
                AddParam(cmd, "@language",                prefs.PreferredLanguage);
                AddParam(cmd, "@volume",                  prefs.PreferredVolume);
                AddParam(cmd, "@is_left_handed",          prefs.IsLeftHanded);
                AddParam(cmd, "@mirror_movement_controls", prefs.MirrorMovementControls);
                AddParam(cmd, "@patient_height",          prefs.PatientHeight);
                AddParam(cmd, "@person_height",           prefs.PersonHeight);
                AddParam(cmd, "@magnifier_zoom",          prefs.MagnifierZoom);
                AddParam(cmd, "@onboarding_completed",    prefs.IsOnboardingCompleted);
                AddParam(cmd, "@nextcloud_url",           prefs.NextcloudUrl);
                cmd.ExecuteNonQuery();
            });
        }

        private static UserPreferences MapPreferences(IDataReader r) => new UserPreferences
        {
            // Column index order matches SelectColumns exactly.
            PreferredLanguage      = r.GetString(0),
            PreferredVolume        = r.GetFloat(1),
            IsLeftHanded           = r.GetBoolean(2),
            MirrorMovementControls = r.GetBoolean(3),
            PatientHeight          = r.GetFloat(4),
            PersonHeight           = r.GetFloat(5),
            MagnifierZoom          = r.GetInt32(6),
            IsOnboardingCompleted  = r.GetInt32(7),
            NextcloudUrl           = r.IsDBNull(8) ? "" : r.GetString(8),
        };

        private static void AddParam(IDbCommand cmd, string name, object value)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }
}
```

---

### SqliteAdminSettingsRepository.cs

```csharp
using System.Collections.Generic;
using System.Data;
using Mono.Data.Sqlite;
using VR_Koni.Core.Infrastructure.Database;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;

namespace VR_Koni.Core.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of IAdminSettingsRepository. Extracts admin_operation_settings from DataManager.
    /// There is always exactly one row (id = AdminOperationSettings.SINGLETON_ID = 1).
    /// </summary>
    public class SqliteAdminSettingsRepository : IAdminSettingsRepository
    {
        readonly DatabaseConnection _db;

        public SqliteAdminSettingsRepository(DatabaseConnection db) => _db = db;

        // Column order must match MapSettings's reader.GetValue(index) calls.
        private const string SelectColumns =
            "id, tool_too_deep, tool_handle_contact_with_donut, " +
            "tool_turned_on_inside, tool_turned_off_inside, tool_dropped_inside, " +
            "tool_contact_with_cylinder_while_active, tool_dropped_while_active, " +
            "wire_hit_wrong_object, surgery_took_too_long, " +
            "tool_contact_with_speculum_while_active";

        private const string UpdateSql = @"
            UPDATE admin_operation_settings SET
                tool_too_deep                           = @tool_too_deep,
                tool_handle_contact_with_donut          = @tool_handle_contact_with_donut,
                tool_turned_on_inside                   = @tool_turned_on_inside,
                tool_turned_off_inside                  = @tool_turned_off_inside,
                tool_dropped_inside                     = @tool_dropped_inside,
                tool_contact_with_cylinder_while_active = @tool_contact_with_cylinder_while_active,
                tool_dropped_while_active               = @tool_dropped_while_active,
                wire_hit_wrong_object                   = @wire_hit_wrong_object,
                surgery_took_too_long                   = @surgery_took_too_long,
                tool_contact_with_speculum_while_active = @tool_contact_with_speculum_while_active
            WHERE id = @id;";

        /// <inheritdoc/>
        public AdminOperationSettings GetForUser(string username)
        {
            // admin_operation_settings is a singleton table (always id = 1, not per-user).
            // The username parameter is accepted to satisfy the interface but is unused here.
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT {SelectColumns} FROM admin_operation_settings WHERE id = @id;";
            AddParam(cmd, "@id", AdminOperationSettings.SINGLETON_ID);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
            {
                UnityEngine.Debug.LogError("admin_operation_settings row is missing!");
                return new AdminOperationSettings();
            }
            return MapSettings(reader);
        }

        /// <inheritdoc/>
        public void Save(string username, AdminOperationSettings settings)
        {
            using var con = _db.OpenConnection();
            using var cmd = con.CreateCommand();
            cmd.CommandText = UpdateSql;
            AddParam(cmd, "@id",                                      AdminOperationSettings.SINGLETON_ID);
            AddParam(cmd, "@tool_too_deep",                           settings.ToolTooDeep);
            AddParam(cmd, "@tool_handle_contact_with_donut",          settings.ToolHandleContactWithDonut);
            AddParam(cmd, "@tool_turned_on_inside",                   settings.ToolTurnedOnInside);
            AddParam(cmd, "@tool_turned_off_inside",                  settings.ToolTurnedOffInside);
            AddParam(cmd, "@tool_dropped_inside",                     settings.ToolDroppedInside);
            AddParam(cmd, "@tool_contact_with_cylinder_while_active", settings.ToolContactWithCylinderWhileActive);
            AddParam(cmd, "@tool_dropped_while_active",               settings.ToolDroppedWhileActive);
            AddParam(cmd, "@wire_hit_wrong_object",                   settings.WireHitWrongObject);
            AddParam(cmd, "@surgery_took_too_long",                   settings.SurgeryTookTooLong);
            AddParam(cmd, "@tool_contact_with_speculum_while_active", settings.ToolContactWithSpeculumWhileActive);
            cmd.ExecuteNonQuery();
        }

        private static AdminOperationSettings MapSettings(IDataReader r)
        {
            // id at index 0 is read but not stored on the domain object (it is always SINGLETON_ID).
            // ToBool handles SQLite's integer representation of BOOLEAN columns.
            return new AdminOperationSettings
            {
                ToolTooDeep                        = ToBool(r.GetValue(1)),
                ToolHandleContactWithDonut         = ToBool(r.GetValue(2)),
                ToolTurnedOnInside                 = ToBool(r.GetValue(3)),
                ToolTurnedOffInside                = ToBool(r.GetValue(4)),
                ToolDroppedInside                  = ToBool(r.GetValue(5)),
                ToolContactWithCylinderWhileActive = ToBool(r.GetValue(6)),
                ToolDroppedWhileActive             = ToBool(r.GetValue(7)),
                WireHitWrongObject                 = ToBool(r.GetValue(8)),
                SurgeryTookTooLong                 = ToBool(r.GetValue(9)),
                ToolContactWithSpeculumWhileActive = ToBool(r.GetValue(10)),
            };
        }

        // SQLite stores BOOLEAN as INTEGER (0/1) or LONG. Accept all three representations.
        private static bool ToBool(object value) => value switch
        {
            bool b => b,
            long l => l != 0,
            int  i => i != 0,
            _      => value != null && value.ToString() != "0"
        };

        private static void AddParam(IDbCommand cmd, string name, object value)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }
}
```

---

### ResourcePatientRepository.cs

```csharp
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.ScriptableObjects;

namespace VR_Koni.Core.Infrastructure.Repositories
{
    /// <summary>
    /// Read-only implementation of IPatientRepository backed by ScriptableObject assets.
    /// Loads from Resources/UI/Patients/ at construction time — no SQLite access.
    /// </summary>
    public class ResourcePatientRepository : IPatientRepository
    {
        private readonly IReadOnlyList<IPatientData> _patients;

        public ResourcePatientRepository()
        {
            // Matches DataManager.Instance getter: Resources.LoadAll<PatientSO>("UI/Patients")
            _patients = Resources.LoadAll<PatientSO>("UI/Patients")
                .Cast<IPatientData>()
                .ToList();
        }

        /// <inheritdoc/>
        public IReadOnlyList<IPatientData> GetAll() => _patients;

        /// <inheritdoc/>
        public IPatientData GetById(int id) =>
            _patients.FirstOrDefault(p => p.ID == id);
    }
}
```

> **Note:** `PatientSO` must implement `IPatientData` (defined in `KoniTrainer.Core` / `VR_Koni.Core`). Add `IPatientData` to the `PatientSO` class declaration:
> ```csharp
> public class PatientSO : ScriptableObject, IPatientData { ... }
> ```
> The interface properties (`ID`, `Name`, `Age`, etc.) already exist as public fields on `PatientSO` — add the interface declaration only, no other changes needed.

---

---

## Step 1.3 — DataManager Becomes a Facade

**File:** `Assets/VR_Koni/Scripts/UserData/DataManager.cs`

Add private repository fields and `InjectRepositories` method. Keep all existing public methods — they now delegate:

```csharp
// ── NEW: repository fields ────────────────────────────────────────────────
private IUserRepository            _userRepo;
private ISurgeryRepository         _surgeryRepo;
private IPatientRepository         _patientRepo;
private IPatientSettingsRepository _patientSettingsRepo;
private IPreferencesRepository     _prefsRepo;
private IAdminSettingsRepository   _adminRepo;

// Called once from RootLifetimeScope.RegisterBuildCallback after container build.
public void InjectRepositories(
    IUserRepository            userRepo,
    ISurgeryRepository         surgeryRepo,
    IPatientRepository         patientRepo,
    IPatientSettingsRepository patientSettingsRepo,
    IPreferencesRepository     prefsRepo,
    IAdminSettingsRepository   adminRepo)
{
    _userRepo            = userRepo;
    _surgeryRepo         = surgeryRepo;
    _patientRepo         = patientRepo;
    _patientSettingsRepo = patientSettingsRepo;
    _prefsRepo           = prefsRepo;
    _adminRepo           = adminRepo;

    // Reload Patients from repository so DataManager.Patients stays in sync.
    Patients = _patientRepo.GetAll().OfType<PatientSO>().ToList();
}

// ── EXISTING public methods — bodies replaced with repository delegation ──

// SetSelectedPatient: local state update + optional DB persistence via adminRepo.
// The SQL in the body is REMOVED and replaced:
public void SetSelectedPatient(int id, bool updateDB = false)
{
    selectedPatient = Patients.FirstOrDefault(p => p.ID == id) ?? selectedPatient;
    cancerText = selectedPatient.CervixCancerTexture;
    if (updateDB)
    {
        var settings = _adminRepo.GetForUser(CurrentUser?.Username);
        // selected_patient_so is persisted as part of admin settings save
        // (or keep the direct SQL here until AdminSettings gains a SelectedPatientId property in Phase 3e)
        using IDbConnection con = OpenConnection();
        using IDbCommand cmd = con.CreateCommand();
        cmd.CommandText = "UPDATE admin_operation_settings SET selected_patient_so = @id;";
        var p = cmd.CreateParameter(); p.ParameterName = "@id"; p.Value = selectedPatient.ID;
        cmd.Parameters.Add(p);
        cmd.ExecuteNonQuery();
    }
}

// SetKoniTexture: pure local state — no DB, no change needed.
// public void SetKoniTexture(int id) { ... } — unchanged

// FetchSelectedPatientID is now private and reads from admin_operation_settings.
// It is called from InitializeDatabase() before repositories are injected,
// so it still uses OpenConnection() directly. No change required.

// InitializeDatabase: no change — still owns migration and initial admin settings load.
// RunMigrations / MigrateDB / GetUserVersion / SetUserVersion: no change.

// LoadAdminOperationSettings → delegate to _adminRepo
private void LoadAdminOperationSettings()
{
    AdminSettings = _adminRepo?.GetForUser(CurrentUser?.Username)
                   ?? LoadAdminOperationSettingsDirect(); // fallback before repo is injected
}
private AdminOperationSettings LoadAdminOperationSettingsDirect()
{
    using IDbConnection con = OpenConnection();
    using IDbCommand cmd = con.CreateCommand();
    cmd.CommandText = AdminOperationSettings.SqlSelectByIdQuery();
    var p = cmd.CreateParameter(); p.ParameterName = "@id"; p.Value = AdminOperationSettings.SINGLETON_ID;
    cmd.Parameters.Add(p);
    using IDataReader reader = cmd.ExecuteReader();
    return reader.Read() ? new AdminOperationSettings(reader) : new AdminOperationSettings();
}

// SaveAdminOperationSettings → delegate to _adminRepo
public void SaveAdminOperationSettings()
{
    if (AdminSettings == null) return;
    _adminRepo.Save(CurrentUser?.Username, AdminSettings);
}

// CreateUser → delegate to _userRepo
public bool CreateUser(string username, string password)
{
    try
    {
        var user = new User(username, User.UserPrivileges.Participant);
        _userRepo.Insert(user, new SecureString(password).Hashed);
        return true;
    }
    catch (Exception ex)
    {
        Debug.LogWarning($"Failed to create user {username}: {ex.Message}");
        return false;
    }
}

// LogInUser → delegate to _userRepo, _prefsRepo, _surgeryRepo
public bool LogInUser(string clearname, string password)
{
    try
    {
        var creds = _userRepo.FindCredentials(clearname);
        if (creds == null) return false;

        var (storedUsername, hashedPw, privilege) = creds.Value;
        if (!new SecureString(hashedPw, true).CheckString(password)) return false;

        UserPreferences preferences = _prefsRepo.GetForUser(storedUsername);
        CurrentUser = new User(clearname, privilege, preferences);

        var surgeries = _surgeryRepo.GetByUsername(storedUsername);
        foreach (var s in surgeries) CurrentUser.AddSurgery(s);

        UpdatePreferencesInGame(preferences);

        bool isHashed = storedUsername == new SecureString(clearname).Hashed;
        if (isHashed) _userRepo.MigrateHashedUsername(storedUsername, clearname);

        return true;
    }
    catch (Exception ex)
    {
        Debug.LogError($"Error during login: {ex.Message}");
        return false;
    }
}

// LogOutCurrentUser: pure local state — no change.
// public void LogOutCurrentUser() { CurrentUser = null; }

// SortSurgeries: pure in-memory sort — no change.

// WriteCurrentUserPreferences → delegate to _prefsRepo
public bool WriteCurrentUserPreferences()
{
    if (CurrentUser == null) return false;
    try
    {
        _prefsRepo.SaveAsync(CurrentUser.Username, CurrentUser.Preferences).GetAwaiter().GetResult();
        return true;
    }
    catch (Exception ex) when (ex is SqliteException)
    {
        return false;
    }
}

// GetAllSurgeriesExceptAdmin → delegate to _surgeryRepo
public List<Surgery> GetAllSurgeriesExceptAdmin() =>
    _surgeryRepo.GetAllExcludingAdmin().ToList();

// WriteSurgery → delegate to _surgeryRepo (repo also writes back the new Id)
public void WriteSurgery(Surgery s)
{
    _surgeryRepo.Insert(s);          // sets s.Id from last_insert_rowid()
    CurrentUser?.AddSurgery(s);
}

// PrepareForUpload: closes connections — no change (no repository delegation needed).
```

Wire the facade in `RootLifetimeScope`:

```csharp
builder.Register<IUserRepository, SqliteUserRepository>(Lifetime.Singleton);
builder.Register<ISurgeryRepository, SqliteSurgeryRepository>(Lifetime.Singleton);
builder.Register<IPatientRepository, ResourcePatientRepository>(Lifetime.Singleton);
builder.Register<IPatientSettingsRepository, SqlitePatientSettingsRepository>(Lifetime.Singleton);
builder.Register<IPreferencesRepository, SqlitePreferencesRepository>(Lifetime.Singleton);
builder.Register<IAdminSettingsRepository, SqliteAdminSettingsRepository>(Lifetime.Singleton);

builder.RegisterBuildCallback(resolver =>
{
    DataManager.Instance.InjectRepositories(
        resolver.Resolve<IUserRepository>(),
        resolver.Resolve<ISurgeryRepository>(),
        resolver.Resolve<IPatientRepository>(),
        resolver.Resolve<IPatientSettingsRepository>(),
        resolver.Resolve<IPreferencesRepository>(),
        resolver.Resolve<IAdminSettingsRepository>());
});
```

### Phase 1 verification

- [ ] Project compiles with zero errors after adding all 6 repository classes
- [ ] `TARGET_DB_VERSION` changed from 3 to 4; migration case 4 creates `patient_settings` table
- [ ] Existing migration cases 1–3 are untouched
- [ ] Play mode: login (including legacy hashed-username accounts), view statistics, export — all work
- [ ] `DataManager` public API unchanged — no existing call sites require modification
- [ ] `WriteSurgery` correctly writes back the DB-assigned `Id` to the `Surgery` object
- [ ] `WriteCurrentUserPreferences` persists all 9 preference columns including `nextcloud_url`
- [ ] `LoadAdminOperationSettings` falls back to direct SQL when called before repo injection
- [ ] `git diff --stat` shows only `DataManager.cs` + 6 new repository files; no logic regressions
- [ ] `PatientSO` implements `IPatientData` — Unity project still compiles after adding the interface

---

# Phase 2 — Services

---

## Step 2.1 — SessionService

**New file:** `Assets/KoniTrainer/Core/Services/SessionService.cs`

```csharp
using KoniTrainer.Core.Repositories;

namespace KoniTrainer.Core.Services
{
    /// <summary>
    /// Manages the login state of the current user and fires events on state changes.
    /// </summary>
    public class SessionService : ISessionService
    {
        readonly IUserRepository _userRepo;

        /// <summary>Fired after a user has successfully logged in.</summary>
        public event Action<User> LoggedIn;

        /// <summary>Fired after a user has logged out.</summary>
        public event Action LoggedOut;

        /// <summary>The currently logged-in user. Null when not logged in.</summary>
        public User CurrentUser { get; private set; }

        /// <summary>Returns true if a user is currently logged in.</summary>
        public bool IsLoggedIn => CurrentUser != null;

        public SessionService(IUserRepository userRepo) => _userRepo = userRepo;

        /// <summary>
        /// Validates the credentials against the database and sets CurrentUser on success.
        /// Fires the LoggedIn event when login was successful.
        /// </summary>
        public async Task<LoginResult> LoginAsync(string username, string password)
        {
            try
            {
                User user = _userRepo.GetByUsername(username);
                if (user == null || !VerifyPassword(password, user.PasswordHash))
                    return new LoginResult(false, "InvalidCredentials");

                CurrentUser = user;
                LoggedIn?.Invoke(user);
                return new LoginResult(true);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SessionService] Login error: {ex.Message}");
                return new LoginResult(false, "ServerError");
            }
        }

        /// <summary>Sets CurrentUser to null and fires the LoggedOut event.</summary>
        public void Logout()
        {
            CurrentUser = null;
            LoggedOut?.Invoke();
        }

        static bool VerifyPassword(string plain, string hash) =>
            BCrypt.Net.BCrypt.Verify(plain, hash);   // same as current DataManager
    }
}
```

Register in `RootLifetimeScope`:

```csharp
builder.Register<ISessionService, SessionService>(Lifetime.Singleton);
```

---

## Step 2.2 — NavigationService

**New file:** `Assets/KoniTrainer/Core/Services/NavigationService.cs`

```csharp
using VContainer.Unity;
using UnityEngine.SceneManagement;

namespace KoniTrainer.Core.Services
{
    /// <summary>
    /// Implements scene transitions via Unity SceneManager and holds the pending MainMenu tab target between scene changes.
    /// </summary>
    public class NavigationService : INavigationService
    {
        readonly LifetimeScope _rootScope;
        MainMenuTarget? _pending;

        /// <summary>Pending tab target for the next MainMenu load. Consumed once on read (null afterwards).</summary>
        public MainMenuTarget? PendingMainMenuTarget
        {
            get { var t = _pending; _pending = null; return t; }
        }

        public NavigationService(LifetimeScope rootScope) => _rootScope = rootScope;

        /// <summary>Loads VR_ConsultationRoom and shows the login screen.</summary>
        public async void NavigateToLogin()
        {
            using (LifetimeScope.EnqueueParent(_rootScope))
                await SceneManager.LoadSceneAsync("VR_ConsultationRoom", LoadSceneMode.Single);
        }

        /// <summary>Loads VR_ConsultationRoom and optionally stores a tab target for ConsultationRoomEntryPoint.</summary>
        public async void NavigateToMainMenu(MainMenuTarget? target = null)
        {
            _pending = target;
            if (SceneManager.GetActiveScene().name == "VR_ConsultationRoom") return;
            using (LifetimeScope.EnqueueParent(_rootScope))
                await SceneManager.LoadSceneAsync("VR_ConsultationRoom", LoadSceneMode.Single);
        }

        /// <summary>Loads VR_MainScene and then VR_OperationRoom additively.</summary>
        public async void NavigateToOperation()
        {
            using (LifetimeScope.EnqueueParent(_rootScope))
                await SceneManager.LoadSceneAsync("VR_MainScene", LoadSceneMode.Single);
            using (LifetimeScope.EnqueueParent(_rootScope))
                await SceneManager.LoadSceneAsync("VR_OperationRoom", LoadSceneMode.Additive);
        }

    }
}
```

Register in `RootLifetimeScope`:

```csharp
builder.Register<INavigationService, NavigationService>(Lifetime.Singleton);
```

---

## Step 2.3 — PatientSelectionService

**New file:** `Assets/KoniTrainer/Core/Services/PatientSelectionService.cs`

```csharp
namespace KoniTrainer.Core.Services
{
    /// <summary>
    /// Manages the active patient selection, merges the SO catalog with SQLite overrides, and fires PatientSelected on changes.
    /// </summary>
    public class PatientSelectionService : IPatientSelectionService
    {
        readonly IPatientRepository _patientRepo;
        readonly IPatientSettingsRepository _patientSettingsRepo;
        readonly IAdminSettingsRepository _adminRepo;

        /// <summary>Fired when the admin selects a different patient.</summary>
        public event Action<PatientSO> PatientSelected;

        /// <summary>The currently selected patient. Null until Initialize() has been called.</summary>
        public PatientSO SelectedPatient { get; private set; }

        /// <summary>The SQLite cutting depth overrides of the currently selected patient.</summary>
        public PatientSettings SelectedPatientSettings { get; private set; }

        /// <summary>All available patients from the SO catalog.</summary>
        public IReadOnlyList<PatientSO> AllPatients => _patientRepo.GetAll();

        public PatientSelectionService(
            IPatientRepository patientRepo,
            IPatientSettingsRepository patientSettingsRepo,
            IAdminSettingsRepository adminRepo)
        {
            _patientRepo = patientRepo;
            _patientSettingsRepo = patientSettingsRepo;
            _adminRepo = adminRepo;
        }

        /// <summary>Loads the last selected patient from the admin settings of the given user. Falls back to the first patient if no stored patient is found.</summary>
        public void Initialize(string username)
        {
            AdminOperationSettings settings = _adminRepo.GetForUser(username);
            int patientId = settings?.SelectedPatientId ?? 0;

            SelectedPatient = (patientId > 0 ? _patientRepo.GetById(patientId) : null)
                           ?? _patientRepo.GetAll().FirstOrDefault();

            if (SelectedPatient != null)
                SelectedPatientSettings = _patientSettingsRepo.GetForPatient(SelectedPatient.ID)
                                       ?? new PatientSettings { PatientId = SelectedPatient.ID };
        }

        /// <summary>Selects the patient with the given ID and fires PatientSelected when the selection changes.</summary>
        public void SelectPatient(int patientId)
        {
            var patient = _patientRepo.GetById(patientId);
            if (patient == null || patient == SelectedPatient) return;
            SelectedPatient = patient;
            SelectedPatientSettings = _patientSettingsRepo.GetForPatient(patientId);
            PatientSelected?.Invoke(patient);
        }

        /// <summary>Saves updated cutting depth overrides to SQLite and updates SelectedPatientSettings.</summary>
        public void SavePatientSettings(PatientSettings settings)
        {
            _patientSettingsRepo.Save(settings.PatientId, settings);
            SelectedPatientSettings = settings;
        }
    }
}
```

Register in `RootLifetimeScope`:

```csharp
builder.Register<IPatientSelectionService, PatientSelectionService>(Lifetime.Singleton);
```

### Phase 2 verification

- [ ] All 3 service classes compile
- [ ] `LoginAsync` works end-to-end (login button in running app)
- [ ] Logout navigates back to login screen
- [ ] DataManager still runs in parallel (facade not yet removed)

---

# Phase 3 — Overall Architecture and Event Overview

Before the individual phases begin, this chapter shows how all parts work together — which components exist, which events they fire, and who subscribes to them.

---

## Scope Hierarchy and Component Landscape

```
RootLifetimeScope  (DontDestroyOnLoad — survives scene changes)
│
│  Singletons:
│  ├── DatabaseConnection
│  ├── IUserRepository, ISurgeryRepository, IPatientRepository
│  ├── IPatientSettingsRepository, IPreferencesRepository, IAdminSettingsRepository
│  ├── ISessionService          (events: LoggedIn, LoggedOut)
│  ├── INavigationService       (state: PendingMainMenuTarget)
│  └── IPatientSelectionService (events: PatientSelected)
│
├── ConsultationRoomScope  (VR_ConsultationRoom — Scoped, child of Root)
│   │
│   ├── ConsultationRoomEntryPoint [IStartable]
│   │   └─ decides at start: show Login OR show MainMenu
│   │
│   ├── LoginPresenter          ──calls──► ISessionService.LoginAsync()
│   ├── RegisterPresenter       ──calls──► IUserRepository.Insert()
│   ├── DsgvoPresenter
│   │
│   ├── MainMenuTabController [IStartable, IDisposable]
│   │   ├─ subscribes: ISessionService.LoggedOut
│   │   ├─ SwitchTo(target)
│   │   ├── HomePresenter
│   │   ├── SettingsPresenter   ──calls──► IPreferencesRepository.Save()
│   │   ├── GuidePresenter
│   │   ├── TutorialsPresenter
│   │   ├── AboutPresenter
│   │   ├── AdminPresenter
│   │   │   ├── PatientSelectionPresenter ──calls──► IPatientSelectionService.SelectPatient()
│   │   │   └── ExportPresenter ──calls──► IUploadOrchestrator, IExcelExportService
│   │   └── StatisticsTabController
│   │       ├── StatisticsOverviewPresenter  ──reads──► ISurgeryRepository
│   │       ├── StatisticsDetailPresenter    ──reads──► ISurgeryRepository
│   │       └── StatisticsTrendPresenter     ──reads──► ISurgeryRepository
│   │
│   └── ExportViewModel, PatientSelectionViewModel  (UXML data-source)
│
├── OperationRoomScope  (VR_OperationRoom — Scoped, child of Root)
│   │
│   ├── OperationEntryPoint [IStartable]
│   │   └─ reads SelectedPatient from IPatientSelectionService
│   │
│   ├── OperationService        (event: OperationCompleted)
│   ├── FailureEvaluator        ──calls──► OperationService.ReportCompletion()
│   ├── SurgeryRecorder         ──subscribes──► OperationService.OperationCompleted
│   ├── ResultScreenPresenter   ──subscribes──► OperationService.OperationCompleted
│   └── MonoBehaviours: SDFSling, FailureChecker, HapticFeedback, HoseController
│
```

---

## Event Overview: Who fires what, who listens?

| Event              | Declared on                 | Fired by                                | Subscribed by                                   | When                         |
|--------------------|-----------------------------|-----------------------------------------|-------------------------------------------------|------------------------------|
| `LoggedIn`           | `ISessionService`             | `SessionService.LoginAsync()`             | *(optional) MainMenuTabController, HomePresenter* | After successful login       |
| `LoggedOut`          | `ISessionService`             | `SessionService.Logout()`                 | `MainMenuTabController.OnLoggedOut()`             | After logout click           |
| `PatientSelected`    | `IPatientSelectionService`    | `PatientSelectionService.SelectPatient()` | `AdminPresenter`, `OperationEntryPoint`             | When admin selects a patient |
| `OperationCompleted` | `OperationService` (concrete) | `OperationService.ReportCompletion()`     | `SurgeryRecorder`, `ResultScreenPresenter`          | FailureChecker signals end   |

**Subscription pattern** — All events follow the same schema:

```csharp
// In IStartable.Start() — subscribe when scope starts
void IStartable.Start() => _service.SomeEvent += OnSomeEvent;

// In IDisposable.Dispose() — unsubscribe when scope ends (scene change)
void IDisposable.Dispose() => _service.SomeEvent -= OnSomeEvent;
```

Without `IDisposable.Dispose()` the presenter remains in memory (memory leak), because the service as a root singleton outlives the scene scope.

---

## Data Flow Overview: Who reads/writes which data?

```
                        ┌─────────────────────────────────────────────┐
                        │              SQLite-Datenbank                │
                        │  user │ surgery │ patient_settings │ prefs  │
                        └───────┬──────────────┬────────────────┬─────┘
                                │              │                │
                    IUserRepo   │  ISurgeryRepo│  IPatientSettings   IPrefsRepo
                        │              │          Repo               │
                    SessionService    SurgeryRecorder        SettingsPresenter
                    RegisterPresenter StatisticsPresenter
                                                       PatientSelectionService
                                                              │
                                              ┌───────────────┴──────────────┐
                                     IPatientRepo                  IAdminSettingsRepo
                                  (ScriptableObjects)               (admin_operation_settings)
                                              │
                                       PatientSO-Katalog
```

---

# Phase 3a — Authentication Feature

---

## Sequenzdiagramm: Login-Flow

```
User        LoginView(UXML)   LoginPresenter    SessionService    NavigationService
 │               │                 │                 │                  │
 │  types u/p    │                 │                 │                  │
 │──────────────►│                 │                 │                  │
 │               │                 │                 │                  │
 │  clicks Login │                 │                 │                  │
 │──────────────►│                 │                 │                  │
 │               │  ClickEvent     │                 │                  │
 │               │────────────────►│                 │                  │
 │               │                 │ _loginButton    │                  │
 │               │                 │ .SetEnabled(false)                 │
 │               │                 │                 │                  │
 │               │                 │ LoginAsync(u,p) │                  │
 │               │                 │────────────────►│                  │
 │               │                 │                 │ IUserRepo        │
 │               │                 │                 │ .GetByUsername() │
 │               │                 │                 │ VerifyPassword() │
 │               │                 │                 │                  │
 │               │           [Error]                 │                  │
 │               │◄─ ─ ─ ─ ─ ─ ─ ─│◄────────────────│                  │
 │               │  ErrorLabel     │ LoginResult     │                  │
 │               │  .style.display │ (false, msg)    │                  │
 │               │  = Flex         │                 │                  │
 │               │                 │                 │                  │
 │               │           [Success]               │                  │
 │               │                 │◄────────────────│                  │
 │               │                 │  LoginResult    │                  │
 │               │                 │  (true)         │ fires LoggedIn   │
 │               │                 │                 │──event──────────►│ (optional)
 │               │                 │                 │                  │
 │               │                 │ NavigateToMainMenu()               │
 │               │                 │───────────────────────────────────►│
 │               │                 │                 │ EnqueueParent    │
 │               │                 │                 │ + LoadSceneAsync │
 │               │                 │                 │ "VR_ConsultationRoom" │
```

**What happens after the scene loads?**

```
VR_ConsultationRoom reloads
       │
       └─► ConsultationRoomScope.Configure() — registers all presenters
               │
               └─► ConsultationRoomEntryPoint.Start()
                         │
                         ├─ _session.IsLoggedIn == true
                         │
                         └─► MainMenuTabController.Bind(menuRoot)
                                   │
                                   └─► SwitchTo(PendingMainMenuTarget ?? Home)
```

`PendingMainMenuTarget` is the mechanism by which a presenter from another scene can say "navigate to the MainMenu and open tab X directly". `NavigationService` stores the value, `MainMenuTabController` reads it once during Bind.

---

## Step 3a.1 — Create ViewBase

**New file:** `Assets/KoniTrainer/Core/UI/Base/ViewBase.cs`

```csharp
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace KoniTrainer.Core.UI.Base
{
    /// <summary>
    /// Abstract base class for all screen-level views. Provides the rootVisualElement of the UIDocument and delegates initialization to SetupVisualElements.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public abstract class ViewBase : MonoBehaviour
    {
        /// <summary>The rootVisualElement of this view's UIDocument. Available after OnEnable.</summary>
        public VisualElement RootElement { get; private set; }

        protected virtual void OnEnable()
        {
            RootElement = GetComponent<UIDocument>().rootVisualElement;
            SetupVisualElements(RootElement);
        }

        protected virtual void OnDisable() { }

        /// <summary>Called after OnEnable. Subclasses register their VisualElement references and event callbacks here.</summary>
        public abstract void SetupVisualElements(VisualElement root);
    }
}
```

---

## Step 3a.2 — LoginPresenter

**New file:** `Assets/KoniTrainer/Features/Authentication/LoginPresenter.cs`

```csharp
using KoniTrainer.Core.Services;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.Authentication
{
    /// <summary>
    /// Connects the login UXML with ISessionService and INavigationService. Displays error messages and navigates on success.
    /// </summary>
    public class LoginPresenter : IStartable
    {
        readonly ISessionService _session;
        readonly INavigationService _navigation;

        VisualElement _root;
        TextField _usernameField;
        TextField _passwordField;
        Button _loginButton;
        Label _errorLabel;

        public LoginPresenter(ISessionService session, INavigationService navigation)
        {
            _session = session;
            _navigation = navigation;
        }

        // Called from ConsultationRoomEntryPoint (or Scene startup)
        /// <summary>Wires all UXML elements and registers the login button callback. Must be called by ConsultationRoomEntryPoint.</summary>
        public void Bind(VisualElement root)
        {
            _root = root;
            _usernameField = root.Q<TextField>("UsernameField");
            _passwordField = root.Q<TextField>("PasswordField");
            _loginButton = root.Q<Button>("LoginButton");
            _errorLabel = root.Q<Label>("ErrorLabel");

            _errorLabel.style.display = DisplayStyle.None;
            _loginButton.RegisterCallback<ClickEvent>(_ => OnLoginClicked());
        }

        async void OnLoginClicked()
        {
            _loginButton.SetEnabled(false);
            var result = await _session.LoginAsync(_usernameField.value.Trim(), _passwordField.value);
            _loginButton.SetEnabled(true);

            if (result.Success)
                _navigation.NavigateToMainMenu();
            else
            {
                _errorLabel.text = result.ErrorMessage;
                _errorLabel.style.display = DisplayStyle.Flex;
            }
        }

        void IStartable.Start() { }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/Authentication/DsgvoPresenter.cs`

```csharp
using System;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.Authentication
{
    /// <summary>
    /// Displays the DSGVO/privacy policy and allows the user to navigate
    /// back to the registration form via the "Back" link.
    /// Replaces <c>DsgvoView.cs</c> and its direct call to
    /// <c>LoginRegisterScreenManager.PrivacyPolicyIsOpen</c>.
    /// </summary>
    public class DsgvoPresenter : IStartable, IDisposable
    {
        readonly INavigationService _navigation;

        VisualElement _root;
        Label _goBackLabel;

        public DsgvoPresenter(INavigationService navigation)
        {
            _navigation = navigation;
        }

        /// <summary>
        /// Binds the presenter to the DSGVO panel subtree.
        /// Must be called by ConsultationRoomEntryPoint before the panel is visible.
        /// </summary>
        public void Bind(VisualElement root)
        {
            _root = root;
            _goBackLabel = root.Q<Label>("GoBackToRegisterScreenLabel");
            _goBackLabel.RegisterCallback<ClickEvent>(OnGoBack);
            _root.style.display = DisplayStyle.None;
        }

        void OnGoBack(ClickEvent _) => _navigation.NavigateToRegister();

        void IStartable.Start() { }

        void IDisposable.Dispose()
        {
            _goBackLabel?.UnregisterCallback<ClickEvent>(OnGoBack);
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/Authentication/RegisterPresenter.cs`

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.Authentication
{
    /// <summary>
    /// Manages the registration form and creates a new user in the database
    /// after successful validation.
    /// </summary>
    public class RegisterPresenter : IStartable, IDisposable
    {
        readonly IUserRepository _userRepo;
        readonly ISessionService _session;
        readonly INavigationService _navigation;

        VisualElement _root;
        TextField _usernameField;
        TextField _passwordField;
        TextField _passwordConfirmField;
        Button _registerButton;
        Button _backToLoginButton;
        Label _errorLabel;

        public RegisterPresenter(
            IUserRepository userRepo,
            ISessionService session,
            INavigationService navigation)
        {
            _userRepo = userRepo;
            _session = session;
            _navigation = navigation;
        }

        /// <summary>
        /// Binds the presenter to the given VisualElement subtree.
        /// Must be called by ConsultationRoomEntryPoint before the panel is visible.
        /// </summary>
        public void Bind(VisualElement root)
        {
            _root = root;
            _usernameField       = root.Q<TextField>("RegisterUsernameField");
            _passwordField       = root.Q<TextField>("RegisterPasswordField");
            _passwordConfirmField = root.Q<TextField>("RegisterPasswordConfirmField");
            _registerButton      = root.Q<Button>("RegisterButton");
            _backToLoginButton   = root.Q<Button>("BackToLoginButton");
            _errorLabel          = root.Q<Label>("RegisterErrorLabel");

            _errorLabel.style.display = DisplayStyle.None;
            // Named methods instead of lambdas — required for clean Dispose/Unregister
            _registerButton.RegisterCallback<ClickEvent>(OnRegisterClick);
            _backToLoginButton.RegisterCallback<ClickEvent>(OnBackToLoginClick);
        }

        void OnRegisterClick(ClickEvent _) => OnRegisterClicked();
        void OnBackToLoginClick(ClickEvent _) => ShowLogin();

        async void OnRegisterClicked()
        {
            _errorLabel.style.display = DisplayStyle.None;
            string username = _usernameField.value.Trim();
            string password = _passwordField.value;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Username and password must not be empty.");
                return;
            }

            if (password != _passwordConfirmField.value)
            {
                ShowError("Passwords do not match.");
                return;
            }

            if (_userRepo.UsernameExists(username))
            {
                ShowError("Username already taken.");
                return;
            }

            _registerButton.SetEnabled(false);
            var newUser = new User { Username = username, PasswordHash = BCrypt.Net.BCrypt.HashPassword(password) };
            _userRepo.Insert(newUser);

            // Log in directly after registration
            await _session.LoginAsync(username, password);
            _navigation.NavigateToMainMenu();
        }

        void ShowLogin() => _navigation.NavigateToLogin();

        void ShowError(string msg)
        {
            _errorLabel.text = msg;
            _errorLabel.style.display = DisplayStyle.Flex;
            _registerButton.SetEnabled(true);
        }

        void IStartable.Start() { }

        void IDisposable.Dispose()
        {
            _registerButton?.UnregisterCallback<ClickEvent>(OnRegisterClick);
            _backToLoginButton?.UnregisterCallback<ClickEvent>(OnBackToLoginClick);
        }
    }
}
```

---

## Step 3a.3 — ConsultationRoomScope

All ConsultationRoom presenters (Authentication + MainMenu) live in one scene scope, as shown in koni-restructure.md. Authentication gets its own scope only if it's in a separate scene; here both screens share `VR_ConsultationRoom`.

**New file:** `Assets/KoniTrainer/Core/Infrastructure/Scopes/ConsultationRoomScope.cs`

```csharp
using KoniTrainer.Authentication;
using VContainer;
using VContainer.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace KoniTrainer.Core.Infrastructure
{
    /// <summary>
    /// VContainer scope for the VR_ConsultationRoom scene. Registers all authentication and MainMenu presenters as scoped dependencies.
    /// </summary>
    public class ConsultationRoomScope : LifetimeScope
    {
        // Inspector-wired UIDocuments from the scene
        [SerializeField] UIDocument loginDocument;
        [SerializeField] UIDocument mainMenuDocument;

        protected override void Configure(IContainerBuilder builder)
        {
            // Register UIDocuments so presenters can receive the root VisualElement
            builder.RegisterComponent(loginDocument);
            builder.RegisterComponent(mainMenuDocument);

            // Authentication presenters
            builder.Register<LoginPresenter>(Lifetime.Scoped);
            builder.Register<RegisterPresenter>(Lifetime.Scoped);
            builder.Register<DsgvoPresenter>(Lifetime.Scoped);

            // Remaining presenters added in Phase 3c (MainMenu)

            builder.RegisterEntryPoint<ConsultationRoomEntryPoint>();
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Core/Infrastructure/Scopes/ConsultationRoomEntryPoint.cs`

```csharp
using KoniTrainer.Authentication;
using KoniTrainer.Core.Services;
using KoniTrainer.MainMenu;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.Core.Infrastructure
{
    /// <summary>
    /// Entry point for the ConsultationRoom scene. Decides at startup whether to show Login or
    /// MainMenu and binds the corresponding presenters to their
    /// VisualElement subtrees. Called by VContainer as <c>IStartable</c>.
    /// </summary>
    public class ConsultationRoomEntryPoint : IStartable
    {
        readonly LoginPresenter        _login;
        readonly RegisterPresenter     _register;
        readonly DsgvoPresenter        _dsgvo;
        readonly MainMenuTabController _mainMenu;
        readonly UIDocument            _loginDoc;
        readonly UIDocument            _mainMenuDoc;
        readonly ISessionService       _session;

        public ConsultationRoomEntryPoint(
            LoginPresenter        login,
            RegisterPresenter     register,
            DsgvoPresenter        dsgvo,
            MainMenuTabController mainMenu,
            UIDocument            loginDoc,
            UIDocument            mainMenuDoc,
            ISessionService       session)
        {
            _login       = login;
            _register    = register;
            _dsgvo       = dsgvo;
            _mainMenu    = mainMenu;
            _loginDoc    = loginDoc;
            _mainMenuDoc = mainMenuDoc;
            _session     = session;
        }

        /// <summary>
        /// Shows the login or MainMenu document depending on the login state
        /// and binds all presenters to their respective VisualElement roots.
        /// </summary>
        public void Start()
        {
            VisualElement loginRoot = _loginDoc.rootVisualElement;
            VisualElement menuRoot  = _mainMenuDoc.rootVisualElement;

            if (_session.IsLoggedIn)
            {
                loginRoot.style.display = DisplayStyle.None;
                _mainMenu.Bind(menuRoot);
            }
            else
            {
                menuRoot.style.display = DisplayStyle.None;

                // Bind all auth presenters to their sub-panels within the login document
                _login.Bind(loginRoot.Q("LoginView"));
                _register.Bind(loginRoot.Q("RegisterView"));
                _dsgvo.Bind(loginRoot.Q("DsgvoView"));
            }
        }
    }
}
```

### Scene setup for Phase 3a

1. Open `VR_ConsultationRoom.unity`
2. Remove `LoginRegisterScreenManager` MonoBehaviour (or disable it)
3. Create empty GameObject `ConsultationRoomScope`, add `ConsultationRoomScope` component
4. Set `parentReference` to `RootLifetimeScope`
5. Wire `loginDocument` and `mainMenuDocument` Inspector fields to the existing `UIDocument` components in the scene

### Phase 3a verification

- [ ] Login form appears on app start
- [ ] Valid login navigates to main menu
- [ ] Invalid login shows error label
- [ ] DSGVO view shows/dismisses correctly
- [ ] Register flow creates a user and returns to login
- [ ] `LoginRegisterScreenManager` static events no longer called — no null ref errors

---

# ~~Phase 3b — Calibration Feature~~ DELETED

> Calibration scene and all related code removed from the project (2026-03-06). Phase 3b is skipped; former 3c–3h renumber to 3b–3g below.

---

# Phase 3b — MainMenu Feature

**New file:** `Assets/KoniTrainer/Features/MainMenu/ConsultationRoomScope.cs`

```csharp
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;

namespace KoniTrainer.MainMenu
{
    public class ConsultationRoomScope : LifetimeScope
    {
        // see Phase 3b — MainMenu Feature below
    }
}
```

This is the most extensive migration. `MainMenuScreenManager` is replaced by `MainMenuTabController` + independent sub-presenters. The TabController knows all sub-views, but the sub-presenters know nothing about each other.

---

## Component Diagram: MainMenu

```
ConsultationRoomEntryPoint.Start()
        │
        ├─ IsLoggedIn? No ──► LoginPresenter.Bind(loginRoot)
        │
        └─ Yes ─────────────► MainMenuTabController.Bind(menuRoot)
                                      │
                         ┌────────────┴────────────────────────────────┐
                         │                                             │
               Builds _viewMap + _buttonMap                Binds sub-presenters:
               (7 VisualElements, 7 Buttons)                │
                         │                         ┌─────────┴──────────┐
               Registers ClickEvents               │                    │
               on all buttons                      │            AdminPresenter.Bind()
                                          HomePresenter.Bind()         │
                                          SettingsPresenter.Bind()     ├─ PatientSelectionPresenter.Bind()
                                          GuidePresenter.Bind()        └─ ExportPresenter.Setup()
                                          TutorialsPresenter.Bind()
                                          AboutPresenter.Bind()
                                          StatisticsTabController.Bind()

Click on tab button
        │
        └─► MainMenuTabController.SwitchTo(target)
                    │
                    ├─ foreach view → display = None
                    ├─ _viewMap[target].display = Flex
                    └─ foreach button → set/remove CSS class "selected"
```

**Why sub-presenters know nothing about each other:**

Each presenter only receives its own `VisualElement` slice from `MainMenuTabController.Bind()`. `HomePresenter` sees, for example, only `root.Q("MainMenuHomeView")` — not the rest of the UXML tree. This makes each presenter independently testable.

---

## Sequenzdiagramm: Logout-Flow

```
User    MainMenuTabController    SessionService    NavigationService
 │            │                   │                  │
 │  clicks    │                   │                  │
 │──Logout───►│                   │                  │
 │            │ _session.Logout() │                  │
 │            │──────────────────►│                  │
 │            │                   │ CurrentUser=null  │
 │            │                   │ fires LoggedOut   │
 │            │                   │──event──────────► │ (subscribed in IStartable.Start)
 │            │ OnLoggedOut()      │                  │
 │            │◄──────────────────│                  │
 │            │ (no redirect —    │                  │
 │            │  NavigateToLogin  │                  │
 │            │  comes directly   │                  │
 │            │  from LogoutButton)│                 │
 │            │                   │                  │
 │            │ NavigateToLogin() │                  │
 │            │─────────────────────────────────────►│
 │            │                   │                  │ LoadSceneAsync("VR_ConsultationRoom")
 │            │                   │                  │
 │            │ IDisposable.Dispose()                │
 │            │ LoggedOut -= OnLoggedOut  ◄───────────┘
 │            │ (Scope is destroyed on scene change)
```

---

## Step 3c.1 — MainMenuTabController

**New file:** `Assets/KoniTrainer/Features/MainMenu/MainMenuTabController.cs`

```csharp
using KoniTrainer.Core.Services;
using VContainer.Unity;
using UnityEngine.UIElements;

namespace KoniTrainer.MainMenu
{
    /// <summary>
    /// Coordinates the tab navigation of the main menu, binds all sub-presenters to their VisualElement areas, and subscribes to session events for cleanup.
    /// </summary>
    public class MainMenuTabController : IStartable, IDisposable
    {
        readonly INavigationService _navService;
        readonly ISessionService _session;

        // Sub-view presenters (injected by VContainer)
        readonly HomePresenter           _home;
        readonly SettingsPresenter       _settings;
        readonly GuidePresenter          _guide;
        readonly TutorialsPresenter      _tutorials;
        readonly AboutPresenter          _about;
        readonly AdminPresenter          _admin;        // Phase 3e
        readonly StatisticsTabController _statistics;  // Phase 3f

        Dictionary<MainMenuTarget, VisualElement> _viewMap;
        Dictionary<MainMenuTarget, Button> _buttonMap;

        public MainMenuTabController(
            INavigationService     navService,
            ISessionService        session,
            HomePresenter          home,
            SettingsPresenter      settings,
            GuidePresenter         guide,
            TutorialsPresenter     tutorials,
            AboutPresenter         about,
            AdminPresenter         admin,
            StatisticsTabController statistics)
        {
            _navService  = navService;
            _session     = session;
            _home        = home;
            _settings    = settings;
            _guide       = guide;
            _tutorials   = tutorials;
            _about       = about;
            _admin       = admin;
            _statistics  = statistics;
        }

        /// <summary>
        /// Wires all tab buttons and sub-presenters to the given UXML root and activates the initial tab.
        /// Must be called by ConsultationRoomEntryPoint when the user is logged in.
        /// </summary>
        public void Bind(VisualElement root)
        {
            _viewMap = new Dictionary<MainMenuTarget, VisualElement>
            {
                [MainMenuTarget.Home]       = root.Q("MainMenuHomeView"),
                [MainMenuTarget.Statistics] = root.Q("MainMenuStatisticsView"),
                [MainMenuTarget.Guide]      = root.Q("MainMenuGuideView"),
                [MainMenuTarget.Settings]   = root.Q("MainMenuSettingsView"),
                [MainMenuTarget.Tutorials]  = root.Q("MainMenuTutorialsView"),
                [MainMenuTarget.Admin]      = root.Q("MainMenuAdminView"),
                [MainMenuTarget.About]      = root.Q("MainMenuAboutView"),
            };

            _buttonMap = new Dictionary<MainMenuTarget, Button>
            {
                [MainMenuTarget.Home]       = root.Q<Button>("HomeButton"),
                [MainMenuTarget.Statistics] = root.Q<Button>("StatisticsButton"),
                [MainMenuTarget.Guide]      = root.Q<Button>("GuideButton"),
                [MainMenuTarget.Settings]   = root.Q<Button>("SettingsButton"),
                [MainMenuTarget.Tutorials]  = root.Q<Button>("TutorialsButton"),
                [MainMenuTarget.Admin]      = root.Q<Button>("AdminButton"),
                [MainMenuTarget.About]      = root.Q<Button>("AboutButton"),
            };

            foreach (var (target, button) in _buttonMap)
                button.RegisterCallback<ClickEvent>(_ => SwitchTo(target));

            // Bind "Start Operation" and "Logout" buttons
            root.Q<Button>("StartOperationButton")
                .RegisterCallback<ClickEvent>(_ => _navService.NavigateToOperation());
            root.Q<Button>("LogoutButton")
                .RegisterCallback<ClickEvent>(_ => { _session.Logout(); _navService.NavigateToLogin(); });

            // Bind sub-presenters to their root views
            _home.Bind(_viewMap[MainMenuTarget.Home]);
            _settings.Bind(_viewMap[MainMenuTarget.Settings]);
            _guide.Bind(_viewMap[MainMenuTarget.Guide]);
            _tutorials.Bind(_viewMap[MainMenuTarget.Tutorials]);
            _about.Bind(_viewMap[MainMenuTarget.About]);
            _admin.Bind(_viewMap[MainMenuTarget.Admin]);                        // Phase 3e
            _statistics.Bind(_viewMap[MainMenuTarget.Statistics]);              // Phase 3f

            SwitchTo(_navService.PendingMainMenuTarget ?? MainMenuTarget.Home);
        }

        /// <summary>Hides all tabs and shows only the specified tab. Updates the "selected" CSS state of all buttons.</summary>
        public void SwitchTo(MainMenuTarget target)
        {
            foreach (var (_, view) in _viewMap)
                view.style.display = DisplayStyle.None;
            _viewMap[target].style.display = DisplayStyle.Flex;

            foreach (var (t, button) in _buttonMap)
                button.EnableInClassList("selected", t == target);
        }

        void IStartable.Start()
        {
            // Subscribe to session events — EntryPoint handles the actual redirect,
            // Navigator just needs to know if it should hide the menu.
            _session.LoggedOut += OnLoggedOut;
        }

        void OnLoggedOut() { /* EntryPoint handles navigation; no action needed here */ }

        void IDisposable.Dispose() => _session.LoggedOut -= OnLoggedOut;
    }
}
```

---

## Step 3c.2 — Sub-View Presenters (Flat)

For each sub-view that has no data dependencies (Home, Guide, Tutorials, About), create a minimal presenter:

```csharp
// Features/MainMenu/SubFeatures/Home/HomePresenter.cs
namespace KoniTrainer.MainMenu
{
    /// <summary>
    /// Presenter for the Home tab of the main menu. Displays the welcome text with the username of the logged-in user.
    /// </summary>
    public class HomePresenter
    {
        readonly ISessionService _session;

        public HomePresenter(ISessionService session) => _session = session;

        /// <summary>Wires the Home tab area and populates the WelcomeLabel with the current username.</summary>
        public void Bind(VisualElement root)
        {
            root.Q<Label>("WelcomeLabel").text = $"Welcome, {_session.CurrentUser?.Username}";
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/MainMenu/SubFeatures/Guide/GuidePresenter.cs`

```csharp
using UnityEngine.UIElements;

namespace KoniTrainer.MainMenu
{
    /// <summary>
    /// Presenter for the Guide tab of the main menu. Shows controller-specific instruction images.
    /// The device-specific image selection (Valve Index vs. Meta Quest etc.) is handled by
    /// <c>DynamicGuideImage.cs</c>, which remains as a MonoBehaviour in the scene GameObject.
    /// This presenter is limited to binding the tab subtree.
    /// </summary>
    public class GuidePresenter
    {
        VisualElement _root;

        /// <summary>
        /// Binds the presenter to the Guide tab subtree.
        /// Called by <c>MainMenuTabController</c>.
        /// </summary>
        public void Bind(VisualElement root)
        {
            _root = root;
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/MainMenu/SubFeatures/Tutorials/TutorialsPresenter.cs`

```csharp
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;
using UnityEngine.XR.OpenXR.Features.Interactions;
using VContainer.Unity;
using VR_Koni.GUI; // ProjectConstants

namespace KoniTrainer.MainMenu
{
    /// <summary>
    /// Presenter for the Tutorial tab. Detects the active VR device (Valve Index,
    /// Meta Quest, Oculus, Vive) and populates all labels and clickable links with
    /// device-specific localization texts from the UIToolkitStringTableCollection.
    /// Replaces <c>MainMenuTutorialsView.cs</c> including the static
    /// locale-changed subscription.
    /// </summary>
    public class TutorialsPresenter : IDisposable
    {
        VisualElement _root;

        /// <summary>Binds the presenter to the Tutorial tab subtree and immediately applies content.</summary>
        public void Bind(VisualElement root)
        {
            _root = root;
            ApplyContent(DetectVrDevice());
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        public void Unbind()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        void OnLocaleChanged(Locale _) => ApplyContent(DetectVrDevice());

        static VrDeviceType DetectVrDevice()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                switch (device)
                {
                    case ValveIndexControllerProfile.ValveIndexController:                return VrDeviceType.ValveIndex;
                    case MetaQuestTouchPlusControllerProfile.QuestTouchPlusController:    return VrDeviceType.MetaQuest;
                    case MetaQuestTouchProControllerProfile.QuestProTouchController:      return VrDeviceType.MetaQuestPro;
                    case OculusTouchControllerProfile.OculusTouchController:              return VrDeviceType.Oculus;
                    case HTCViveControllerProfile.ViveController:                         return VrDeviceType.Vive;
                }
            }
            return VrDeviceType.Unknown;
        }

        void ApplyContent(VrDeviceType device)
        {
            string table = ProjectConstants.UiToolKitLocalizationTableName;
            string prefix = device switch
            {
                VrDeviceType.ValveIndex   => "MainMenuTutorialValveIndex",
                VrDeviceType.MetaQuest    => "MainMenuTutorialMetaQuest",
                VrDeviceType.MetaQuestPro => "MainMenuTutorialMetaQuest",
                VrDeviceType.Oculus       => "MainMenuTutorialOculus",
                VrDeviceType.Vive         => "MainMenuTutorialVive",
                _                         => "MainMenuTutorialValveIndex"
            };

            SetLabel("MainTitle",       table, $"{prefix}MainTitle");
            SetLabel("MainDescription", table, $"{prefix}Description");
            SetLabel("TutorialTitle",   table, $"{prefix}Title");
            SetLabel("IntroText",       table, $"{prefix}IntroText");
            SetLabel("HardwareText",    table, $"{prefix}HardwareText");
            SetLabel("FitGuideText",    table, $"{prefix}FitTitle");
            SetLabel("FurtherTitle",    table, $"{prefix}FurtherTitle");
            SetLabel("FurtherText",     table, $"{prefix}FurtherText");

            SetLink("SetupLink",     table, $"{prefix}LinkSetupText",    $"{prefix}LinkSetupUrl");
            SetLink("HardwareLink",  table, $"{prefix}LinkHardwareText", $"{prefix}LinkHardwareUrl");
            SetLink("FitGuideLink",  table, $"{prefix}FitGuideText",     $"{prefix}FitGuideUrl");
            SetLink("LabLink",       table, $"{prefix}LinkLabText",      $"{prefix}LinkLabUrl");
            SetLink("LabLink2",      table, $"{prefix}LinkLab2Text",     $"{prefix}LinkLab2Url");
            SetLink("HalfLifeLink",  table, $"{prefix}HalfLifeText",     $"{prefix}HalfLifeURL");
            SetLink("CommunityLink", table, $"{prefix}CommunityText",    $"{prefix}CommunityURL");
        }

        void SetLabel(string elementName, string table, string key)
        {
            Label label = _root.Q<Label>(elementName);
            if (label == null) return;

            StringTable stringTable = LocalizationSettings.StringDatabase.GetTable(table);
            StringTableEntry entry  = stringTable?.GetEntry(key);

            if (entry == null) { label.style.display = DisplayStyle.None; return; }

            label.style.display = DisplayStyle.Flex;
            label.text = entry.GetLocalizedString();
        }

        void SetLink(string elementName, string table, string textKey, string urlKey)
        {
            Label label = _root.Q<Label>(elementName);
            if (label == null) return;

            StringTable  st        = LocalizationSettings.StringDatabase.GetTable(table);
            StringTableEntry textE = st?.GetEntry(textKey);
            StringTableEntry urlE  = st?.GetEntry(urlKey);

            if (textE == null || urlE == null) { label.style.display = DisplayStyle.None; return; }

            label.style.display = DisplayStyle.Flex;
            label.text          = textE.GetLocalizedString();

            // Re-register to avoid duplicate handlers on locale change
            label.UnregisterCallback<ClickEvent>(OnClick);
            label.RegisterCallback<ClickEvent>(OnClick);

            void OnClick(ClickEvent _)
            {
                string url = urlE.GetLocalizedString();
                if (!string.IsNullOrEmpty(url)) Application.OpenURL(url);
            }
        }

        public void Dispose() => Unbind();
    }
}
```

> `VrDeviceType` enum (copy unchanged from `MainMenuTutorialsView.cs` or move to `KoniTrainer.Core`):
>
> ```csharp
> namespace KoniTrainer.MainMenu
> {
>     public enum VrDeviceType { Unknown, ValveIndex, MetaQuest, MetaQuestPro, Oculus, Vive }
> }
> ```

**New file:** `Assets/KoniTrainer/Features/MainMenu/SubFeatures/About/AboutPresenter.cs`

```csharp
using UnityEngine.UIElements;

namespace KoniTrainer.MainMenu
{
    /// <summary>
    /// Presenter for the About tab. Manages the three sub-tabs
    /// "Koni Info", "Koni License", and "External Licenses" via Unity UI Toolkit
    /// <c>TabView</c> (UXML-native — no manual switching required).
    /// Replaces <c>AboutSubView.cs</c> along with <c>KoniInfoSubView</c>,
    /// <c>KoniLicenseSubView</c>, and <c>ExternLicenseSubView</c>.
    /// </summary>
    public class AboutPresenter
    {
        VisualElement _root;

        /// <summary>
        /// Binds the presenter to the About tab subtree.
        /// Tab switching is handled by Unity UI Toolkit itself via <c>TabView</c>
        /// — only external link labels are wired here, if present.
        /// </summary>
        public void Bind(VisualElement root)
        {
            _root = root;
            // Native TabView handles switching between KoniInfo / KoniLicense / ExternalLicenses.
            // External URL links in ExternLicenseSubView are wired via UXML <Bindings> where possible;
            // any remaining ClickEvent registrations follow the same SetLink pattern as TutorialsPresenter.
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/MainMenu/SubFeatures/Settings/SettingsPresenter.cs`

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;
using System.Linq;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.MainMenu
{
    /// <summary>
    /// Manages the settings view: volume, language, handedness, and
    /// movement controls. Reads stored preferences on bind and
    /// writes changes immediately to the database.
    /// </summary>
    public class SettingsPresenter : IStartable, IDisposable
    {
        readonly IPreferencesRepository _prefs;
        readonly ISessionService _session;
        readonly INavigationService _navigation;

        Slider _volumeSlider;
        DropdownField _languageSelector;
        Button _leftHandedButton;
        Button _rightHandedButton;
        Toggle _mirrorMovementToggle;

        public SettingsPresenter(
            IPreferencesRepository prefs,
            ISessionService session,
            INavigationService navigation)
        {
            _prefs = prefs;
            _session = session;
            _navigation = navigation;
        }

        /// <summary>
        /// Binds the presenter to the Settings VisualElement subtree and
        /// loads the current user settings from the database.
        /// </summary>
        public void Bind(VisualElement root)
        {
            var userPrefs = _prefs.GetForUser(_session.CurrentUser.Username);

            _volumeSlider        = root.Q<Slider>("VolumeSlider");
            _languageSelector    = root.Q<DropdownField>("LanguageDropdownSelector");
            _leftHandedButton    = root.Q<Button>("LeftHandedButton");
            _rightHandedButton   = root.Q<Button>("RightHandedButton");
            _mirrorMovementToggle = root.Q<Toggle>("MirrorMovementControlsToggle");

            // Initial values from stored preferences
            _volumeSlider.value = userPrefs.PreferredVolume;
            _languageSelector.choices = LocalizationSettings.AvailableLocales.Locales
                .Select(l => l.LocaleName).ToList();
            _languageSelector.value = LocalizationSettings.SelectedLocale.LocaleName;
            _mirrorMovementToggle.value = userPrefs.MirrorMovementControls;
            UpdateHandednessUI(userPrefs.IsLeftHanded);

            // Events
            _volumeSlider.RegisterValueChangedCallback(OnVolumeChanged);
            _languageSelector.RegisterValueChangedCallback(OnLanguageChanged);
            _leftHandedButton.RegisterCallback<ClickEvent>(_ => OnHandednessClicked(true));
            _rightHandedButton.RegisterCallback<ClickEvent>(_ => OnHandednessClicked(false));
            _mirrorMovementToggle.RegisterValueChangedCallback(OnMirrorMovementChanged);
        }

        void OnVolumeChanged(ChangeEvent<float> evt)
        {
            UnityEngine.AudioListener.volume = evt.newValue;
            SavePrefs(p => p.PreferredVolume = evt.newValue);
        }

        void OnLanguageChanged(ChangeEvent<string> _)
        {
            var locale = LocalizationSettings.AvailableLocales.Locales[_languageSelector.index];
            LocalizationSettings.SelectedLocale = locale;
            SavePrefs(p => p.PreferredLanguage = locale.Identifier.Code);
        }

        void OnHandednessClicked(bool isLeft)
        {
            UpdateHandednessUI(isLeft);
            SavePrefs(p => p.IsLeftHanded = isLeft);
        }

        void OnMirrorMovementChanged(ChangeEvent<bool> evt) =>
            SavePrefs(p => p.MirrorMovementControls = evt.newValue);

        void UpdateHandednessUI(bool isLeft)
        {
            _leftHandedButton.EnableInClassList("selected", isLeft);
            _rightHandedButton.EnableInClassList("selected", !isLeft);
        }

        void SavePrefs(System.Action<UserPreferences> mutate)
        {
            var p = _prefs.GetForUser(_session.CurrentUser.Username);
            mutate(p);
            _prefs.SaveAsync(_session.CurrentUser.Username, p);
        }

        void IStartable.Start() { }
        void IDisposable.Dispose() { }
    }
}
```

---

## Step 3c.3 — Final ConsultationRoomScope (complete Configure)

`ConsultationRoomScope` accumulates registrations across Phases 3a → 3c → 3d → 3e → 3f.
Below is the **final consolidated** version after all ConsultationRoom phases are complete:

```csharp
using KoniTrainer.Admin;
using KoniTrainer.Authentication;
using KoniTrainer.MainMenu;
using KoniTrainer.Statistics;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;

namespace KoniTrainer.Core.Infrastructure
{
    /// <summary>
    /// Final VContainer scope for VR_ConsultationRoom after all migration phases.
    /// Registers authentication, MainMenu, admin, statistics, and export presenters.
    /// </summary>
    public class ConsultationRoomScope : LifetimeScope
    {
        [SerializeField] UIDocument loginDocument;
        [SerializeField] UIDocument mainMenuDocument;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(loginDocument);
            builder.RegisterComponent(mainMenuDocument);

            // ── Authentication (Phase 3a) ────────────────────────────────────────
            builder.Register<LoginPresenter>(Lifetime.Scoped);
            builder.Register<RegisterPresenter>(Lifetime.Scoped);
            builder.Register<DsgvoPresenter>(Lifetime.Scoped);

            // ── MainMenu (Phase 3c) ──────────────────────────────────────────────
            builder.Register<HomePresenter>(Lifetime.Scoped);
            builder.Register<SettingsPresenter>(Lifetime.Scoped);
            builder.Register<GuidePresenter>(Lifetime.Scoped);
            builder.Register<TutorialsPresenter>(Lifetime.Scoped);
            builder.Register<AboutPresenter>(Lifetime.Scoped);
            builder.Register<MainMenuTabController>(Lifetime.Scoped);

            // ── PatientSelection (Phase 3d) ──────────────────────────────────────
            builder.Register<PatientSelectionPresenter>(Lifetime.Scoped);

            // ── Export services (Phase 3e) ───────────────────────────────────────
            builder.Register<IExcelExportService, ExcelExportService>(Lifetime.Scoped);
            builder.Register<UploadManager>(Lifetime.Scoped);
            builder.Register<IUploadOrchestrator, UploadOrchestrator>(Lifetime.Scoped)
                .WithParameter<Func<string>>(() => DataManager.dbPath)
                .WithParameter<Func<string>>(() => DataManager.surgeryDataPath)
                .WithParameter<Func<Task>>(() => DataManager.Instance.PrepareForUpload())
                .WithParameter<Action>(() => DataManager.Instance.ResumeAfterUpload());
            builder.Register<ExportViewModel>(Lifetime.Scoped);
            builder.Register<ExportPresenter>(Lifetime.Scoped);

            // ── Admin (Phase 3e) ─────────────────────────────────────────────────
            builder.Register<PatientSettingsPresenter>(Lifetime.Scoped);
            builder.Register<AdminPresenter>(Lifetime.Scoped);

            // ── Statistics (Phase 3f) ────────────────────────────────────────────
            builder.Register<StatisticsTabController>(Lifetime.Scoped);
            builder.Register<StatisticsOverviewPresenter>(Lifetime.Scoped);
            builder.Register<StatisticsDetailPresenter>(Lifetime.Scoped);
            builder.Register<StatisticsTrendPresenter>(Lifetime.Scoped);

            builder.RegisterEntryPoint<ConsultationRoomEntryPoint>();
        }
    }
}
```

### Phase 3c verification

- [ ] All MainMenu tabs navigate correctly
- [ ] Settings save/load (volume, language, handedness)
- [ ] "Start Operation" navigates to VR scenes
- [ ] "Logout" returns to login screen
- [ ] Login → shown MainMenu (or specific tab from `PendingMainMenuTarget`)
- [ ] No references to `MainMenuScreenManager` static events or `Instance`

---

# Phase 3d — PatientSelection Feature

PatientSelection is the only sub-feature with a ViewModel and UXML data binding. The data flow is three-stage: Service → Presenter → ViewModel → UXML.

---

## Data Flow Diagram: Patient Selection

```
PatientSelectionPresenter.Bind(root)
        │
        ├─ For each patient in _service.AllPatients:
        │   └─ Clone PatientCard template → register button
        │
        └─ root.Q("PatientDetailPanel").dataSource = _viewModel
           (once — UXML binding runs automatically from now on)

─────────────────────────────────────────────────────────────────

User clicks patient card
        │
        └─► OnPatientClicked(patientId)
                    │
                    ├─► _service.SelectPatient(patientId)
                    │           │
                    │           ├─ _patientRepo.GetById(id)
                    │           ├─ _patientSettingsRepo.GetForPatient(id)
                    │           └─ fires PatientSelected event
                    │                       │
                    │           ┌───────────┴────────────────────┐
                    │           ▼                                ▼
                    │    AdminPresenter               OperationEntryPoint
                    │    (updates admin UI            (reads at the next
                    │     elements if applicable)      operation start)
                    │
                    └─► _viewModel.UpdateFromPatient(patient)
                                    │
                                    ├─ HasSelection = true
                                    ├─ SelectedPatientName = await localizedName
                                    ├─ SelectedPatientAge  = patient.Age.ToString()
                                    └─ SelectedPatientDifficulty = ...
                                                    │
                                    [CreateProperty] setter calls Notify()
                                                    │
                                    PropertyChanged event fires
                                                    │
                                    UXML binding system receives event
                                                    │
                                    Updates all bound labels/fields
                                    without the presenter knowing the VisualElements
```

**Why ViewModel instead of direct label manipulation?**

Without ViewModel: `root.Q<Label>("NameLabel").text = patient.Name` — one line of code per property, every UXML rename breaks the presenter.

With ViewModel: UXML attributes `data-source-path="SelectedPatientName"` connect automatically. The presenter does not know the label names and does not need to.

---

## Step 3d.0 — Move PatientSO into the feature assembly and implement IPatientData

The namespace was already renamed in Phase 0 (`KoniTrainer.PatientSelection`). Two things happen here: implement `IPatientData` and move the file.

### Part 1 — Implement `IPatientData`

Add `IPatientData` to the `PatientSO` declaration and implement the explicit properties. The existing public fields satisfy the interface implicitly where types match; only `GetBirthDate()` and `PatientDifficulty` need attention (the enum value is identical — just the namespace changes).

```csharp
using System;
using KoniTrainer.Core;   // IPatientData, PatientDifficulty
using UnityEngine;

namespace KoniTrainer.PatientSelection
{
    [CreateAssetMenu(fileName = "PatientData", menuName = "KoniTrainer/Patient Data", order = 1)]
    public class PatientSO : ScriptableObject, IPatientData
    {
        [Header("Patient Identification")]
        public int    ID;
        public string Name;

        [Header("Patient Description")]
        [Range(18, 99)] public int  Age;
        public bool ChildWish;
        [Range(1, 3)]   public int  CancerDiagnosis;
        [TextArea(2, 10)] public string MedicalHistory;
        [TextArea(2, 8)]  public string CurrentMedication;

        [Header("Textures")]
        public Texture2D CervixUIScreenshot;
        public Texture2D CervixCancerTexture;

        [Header("Patient Difficulty Level")]
        public PatientDifficulty Difficulty = PatientDifficulty.Easy;

        [Header("Cutting Depth Settings (in mm)")]
        public Vector2Int IdealCuttingDepth;
        public float      MaxDepthMm = 20;

        // IPatientData explicit interface — Unity serialized fields already match the property names,
        // so C# auto-implements them via the public fields.
        int               IPatientData.ID                 => ID;
        string            IPatientData.Name               => Name;
        int               IPatientData.Age                => Age;
        bool              IPatientData.ChildWish          => ChildWish;
        int               IPatientData.CancerDiagnosis    => CancerDiagnosis;
        string            IPatientData.MedicalHistory     => MedicalHistory;
        string            IPatientData.CurrentMedication  => CurrentMedication;
        Texture2D         IPatientData.CervixUIScreenshot => CervixUIScreenshot;
        PatientDifficulty IPatientData.Difficulty         => Difficulty;
        Vector2Int        IPatientData.IdealCuttingDepth  => IdealCuttingDepth;
        float             IPatientData.MaxDepthMm         => MaxDepthMm;

        public DateTime GetBirthDate()
        {
            DateTime refDate = System.Diagnostics.Process.GetCurrentProcess().StartTime.Date;
            int baseYear = refDate.Year - Age;
            var rng = new System.Random(HashCode.Combine(463036, runSalt));
            return refDate.AddYears(-Age).AddDays(-rng.Next(0, 365));
        }

        private static readonly int runSalt = Guid.NewGuid().GetHashCode();
    }
}
```

> `PatientDifficulty` is now defined in `KoniTrainer.Core` — remove the local enum declaration that previously lived next to `PatientSO`. Replace all `VR_Koni.ScriptableObjects.PatientDifficulty` usages with `KoniTrainer.Core.PatientDifficulty`.

### Part 2 — Move the file

1. Move `PatientSO.cs` to:

   ```
   Assets/KoniTrainer/Features/PatientSelection/PatientSO.cs
   ```
2. Unity detects it is now inside `KoniTrainer.PatientSelection.asmdef` and recompiles automatically.
3. Assembly-CSharp code that used `PatientSO` continues to compile because Assembly-CSharp auto-references all asmdefs. No explicit reference change needed.

> **Why no further code changes:** Namespace was set to `KoniTrainer.PatientSelection` in Phase 0. `IPatientData` was implemented above. From this point, all Core interfaces and services use `IPatientData` — `PatientSO` is only referenced directly inside `KoniTrainer.PatientSelection` itself.

### Verification

- [ ] `PatientSO : IPatientData` compiles without errors
- [ ] `IPatientRepository.GetAll()` returns `IReadOnlyList<IPatientData>` resolved by `ResourcePatientRepository`
- [ ] `IPatientSelectionService.PatientSelected` fires with `IPatientData`
- [ ] No remaining `using VR_Koni.ScriptableObjects;` in any file
- [ ] No remaining `PatientDifficulty` reference to the old namespace

---

## Step 3d.1 — PatientSelectionViewModel

**New file:** `Assets/KoniTrainer/Features/PatientSelection/PatientSelectionViewModel.cs`

```csharp
using System.Runtime.CompilerServices;
using Unity.Properties;

// PropertyBag for IL2CPP/Quest compatibility
[assembly: GeneratePropertyBag(typeof(KoniTrainer.PatientSelection.PatientSelectionViewModel))]

namespace KoniTrainer.PatientSelection
{
    /// <summary>
    /// Bindable ViewModel for the patient selection detail panel. Set by PatientSelectionPresenter as the UXML data source and updated when the patient changes.
    /// </summary>
    public partial class PatientSelectionViewModel : INotifyBindablePropertyChanged
    {
        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        string _selectedPatientName;
        string _selectedPatientAge;
        string _selectedPatientDifficulty;
        string _selectedPatientMedicalHistory;
        bool _hasSelection;

        /// <summary>Localized name of the currently selected patient.</summary>
        [CreateProperty] public string SelectedPatientName
        {
            get => _selectedPatientName;
            private set { _selectedPatientName = value; Notify(); }
        }

        /// <summary>Age of the currently selected patient as a formatted string.</summary>
        [CreateProperty] public string SelectedPatientAge
        {
            get => _selectedPatientAge;
            private set { _selectedPatientAge = value; Notify(); }
        }

        /// <summary>Difficulty level of the currently selected patient as a string.</summary>
        [CreateProperty] public string SelectedPatientDifficulty
        {
            get => _selectedPatientDifficulty;
            private set { _selectedPatientDifficulty = value; Notify(); }
        }

        /// <summary>Localized medical history of the currently selected patient.</summary>
        [CreateProperty] public string SelectedPatientMedicalHistory
        {
            get => _selectedPatientMedicalHistory;
            private set { _selectedPatientMedicalHistory = value; Notify(); }
        }

        /// <summary>Returns true if a patient is selected and the detail panel should be shown.</summary>
        [CreateProperty] public bool HasSelection
        {
            get => _hasSelection;
            private set { _hasSelection = value; Notify(); }
        }

        /// <summary>
        /// Populates all bindable properties asynchronously from the given PatientSO.
        /// Sets HasSelection to false if patient is null.
        /// </summary>
        public async void UpdateFromPatient(PatientSO patient)
        {
            if (patient == null) { HasSelection = false; return; }

            HasSelection = true;
            SelectedPatientName = await patient.Name.GetLocalizedStringAsync().Task;
            SelectedPatientAge = patient.Age.ToString();
            SelectedPatientDifficulty = patient.Difficulty.ToString();
            SelectedPatientMedicalHistory = await patient.MedicalHistory.GetLocalizedStringAsync().Task;
        }

        void Notify([CallerMemberName] string prop = "") =>
            propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(prop));
    }
}
```

---

## Step 3d.2 — PatientSelectionPresenter

**New file:** `Assets/KoniTrainer/Features/PatientSelection/PatientSelectionPresenter.cs`

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.PatientSelection
{
    /// <summary>
    /// Builds the patient list UI, manages card selection, and updates
    /// the PatientSelectionViewModel for UXML binding of the detail panel.
    /// </summary>
    public class PatientSelectionPresenter : IStartable, IDisposable
    {
        readonly IPatientSelectionService _service;
        readonly PatientSelectionViewModel _viewModel;

        ScrollView _patientList;
        VisualElement _detailPanel;

        public PatientSelectionPresenter(
            IPatientSelectionService service,
            PatientSelectionViewModel viewModel)
        {
            _service   = service;
            _viewModel = viewModel;
        }

        /// <summary>
        /// Binds the presenter to the PatientSelection VisualElement subtree,
        /// builds the card list, and sets the dataSource for the detail panel.
        /// </summary>
        public void Bind(VisualElement root)
        {
            _patientList  = root.Q<ScrollView>("PatientList");
            _detailPanel  = root.Q("PatientDetailPanel");

            // UXML binding: detail panel reads properties from ViewModel
            _detailPanel.dataSource = _viewModel;

            BuildPatientList();

            // Show the currently selected patient immediately
            if (_service.SelectedPatient != null)
                _viewModel.UpdateFromPatient(_service.SelectedPatient);
        }

        void BuildPatientList()
        {
            _patientList.Clear();
            foreach (var patient in _service.AllPatients)
            {
                var card = new PatientCard();
                card.Bind(patient);
                card.RegisterCallback<ClickEvent>(evt =>
                {
                    evt.StopPropagation();
                    OnPatientCardClicked(patient, card);
                });

                // Set CSS class on selected card
                if (_service.SelectedPatient?.ID == patient.ID)
                    card.AddToClassList("selected");

                _patientList.Add(card);
            }
        }

        void OnPatientCardClicked(PatientSO patient, PatientCard card)
        {
            // Update CSS selection
            foreach (var child in _patientList.Children())
                child.RemoveFromClassList("selected");
            card.AddToClassList("selected");

            // Inform service → fires PatientSelected event
            _service.SelectPatient(patient.ID);

            // Update ViewModel → UXML binding updates labels
            _viewModel.UpdateFromPatient(patient);
        }

        /// <summary>Subscribes to PatientSelected for external triggers (e.g. programmatic selection).</summary>
        void IStartable.Start() => _service.PatientSelected += OnPatientSelectedExternally;

        void OnPatientSelectedExternally(PatientSO patient)
        {
            _viewModel.UpdateFromPatient(patient);
            // Synchronize card selection
            foreach (var child in _patientList.Children())
            {
                bool match = child is PatientCard c && c.PatientId == patient.ID;
                child.EnableInClassList("selected", match);
            }
        }

        void IDisposable.Dispose() => _service.PatientSelected -= OnPatientSelectedExternally;
    }
}
```

Register in `ConsultationRoomScope`:

```csharp
builder.Register<PatientSelectionPresenter>(Lifetime.Scoped);
builder.Register<PatientSelectionViewModel>(Lifetime.Scoped);
```

Bind in `AdminPresenter.Bind()` (Phase 3e) since PatientSelection lives inside the Admin tab:

```csharp
_patientSelectionPresenter.Bind(root.Q("PatientSelectionView"));
```

### Phase 3d verification

- [ ] Patient list renders all patients
- [ ] Clicking a patient updates detail panel via ViewModel binding
- [ ] Selected patient persists across app restart
- [ ] Localized patient name and medical history display correctly
- [ ] `IPatientSelectionService.PatientSelected` event fires when selection changes

---

# Phase 3e — Admin Feature

---

## Step 3e.1 — PatientSettingsPresenter

**New file:** `Assets/KoniTrainer/Features/Admin/PatientSettingsPresenter.cs`

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;
using UnityEngine.UIElements;
using KoniTrainer.PatientSelection; // PatientSO (namespace renamed in Phase 0, file moved in Phase 3d)

namespace KoniTrainer.Admin
{
    /// <summary>
    /// Presenter for the PatientSettings panel in the Admin tab.
    /// Sets the <c>PatientSettingsViewModel</c> instance as the UXML <c>dataSource</c>,
    /// loads the SQLite overrides (or SO defaults) when a patient is selected,
    /// and persists changes on save.
    /// </summary>
    public class PatientSettingsPresenter
    {
        readonly IPatientSettingsRepository _settingsRepo;
        readonly IPatientSelectionService   _selection;

        VisualElement             _root;
        PatientSettingsViewModel  _viewModel;
        Button                    _saveButton;

        public PatientSettingsPresenter(
            IPatientSettingsRepository settingsRepo,
            IPatientSelectionService   selection)
        {
            _settingsRepo = settingsRepo;
            _selection    = selection;
        }

        /// <summary>
        /// Binds the presenter to the PatientSettings panel.
        /// Sets the ViewModel as <c>dataSource</c> and subscribes to the patient selection event.
        /// </summary>
        public void Bind(VisualElement root)
        {
            _root      = root;
            _viewModel = new PatientSettingsViewModel();

            // UXML TwoWay binding runs via dataSource
            root.dataSource = _viewModel;

            _saveButton = root.Q<Button>("SavePatientSettingsButton");
            _saveButton?.RegisterCallback<ClickEvent>(_ => OnSave());

            _selection.PatientSelected += OnPatientSelected;

            // Load immediately if a patient is already selected
            if (_selection.SelectedPatient != null)
                Load(_selection.SelectedPatient);
        }

        /// <summary>Loads the SQLite override (or SO default) for the newly selected patient.</summary>
        void OnPatientSelected(PatientSO patient) => Load(patient);

        void Load(PatientSO patient)
        {
            PatientSettings settings = _settingsRepo.GetByPatientId(patient.Id)
                                       ?? new PatientSettings { PatientId = patient.Id };
            _viewModel.LoadFrom(settings, patient);
        }

        /// <summary>Persists the current ViewModel values as a SQLite override for the selected patient.</summary>
        void OnSave()
        {
            if (_selection.SelectedPatient == null) return;
            PatientSettings model = _viewModel.ToModel(_selection.SelectedPatient.Id);
            _settingsRepo.Upsert(model);
        }
    }
}
```

---

## Step 3e.2 — AdminPresenter

**New file:** `Assets/KoniTrainer/Features/Admin/AdminPresenter.cs`

Replaces `MainMenuAdminView`. This is also the point where `ExportFactory` is finally deleted — `AdminPresenter` is created by VContainer, so `ExportPresenter` arrives via constructor injection with no factory needed.

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;
using KoniTrainer.PatientSelection;
using System;
using UnityEngine.UIElements;
using VR_Koni.OperationRoom; // FailureChecker.LoseCriteria

namespace KoniTrainer.Admin
{
    /// <summary>
    /// Presenter for the Admin tab. Coordinates patient selection, export,
    /// failure threshold configuration, and PatientSettings management.
    /// Replaces <c>MainMenuAdminView.cs</c>. Receives <c>ExportPresenter</c> via
    /// constructor injection — no <c>ExportFactory</c> needed anymore.
    /// </summary>
    public class AdminPresenter
    {
        readonly IAdminSettingsRepository  _adminRepo;
        readonly PatientSelectionPresenter _patientSelection;
        readonly PatientSettingsPresenter  _patientSettings;
        readonly ExportPresenter           _export;

        VisualElement _root;

        public AdminPresenter(
            IAdminSettingsRepository  adminRepo,
            PatientSelectionPresenter patientSelection,
            PatientSettingsPresenter  patientSettings,
            ExportPresenter           export)
        {
            _adminRepo        = adminRepo;
            _patientSelection = patientSelection;
            _patientSettings  = patientSettings;
            _export           = export;
        }

        /// <summary>
        /// Wires the Admin tab area: PatientSelection, PatientSettings,
        /// export dialog, and all failure threshold toggles.
        /// </summary>
        public void Bind(VisualElement root)
        {
            _root = root;

            _patientSelection.Bind(root.Q("PatientSelectionView"));
            _patientSettings.Bind(root.Q("PatientSettingsPanel"));
            _export.Setup(root, root.Q("DialogLayer"), () => GetSelectedProvider(root));

            BindFailureCriteriaToggles(root);
        }

        /// <summary>
        /// Wires the 10 failure threshold toggles with <c>IAdminSettingsRepository</c>.
        /// A toggle click persists the new value immediately to the database.
        /// </summary>
        void BindFailureCriteriaToggles(VisualElement root)
        {
            AdminOperationSettings settings = _adminRepo.Get();

            foreach (FailureChecker.LoseCriteria criteria in Enum.GetValues(typeof(FailureChecker.LoseCriteria)))
            {
                // Toggle name convention: e.g. "ToggleToolTooDeep" for TOOL_TOO_DEEP (-2)
                string toggleName = $"Toggle{criteria}";
                Toggle toggle = root.Q<Toggle>(toggleName);
                if (toggle == null) continue;

                toggle.value = settings.IsLoseCriteriaEnabled(criteria);
                toggle.RegisterValueChangedCallback(evt =>
                {
                    settings.SetLoseCriteriaEnabled(criteria, evt.newValue);
                    _adminRepo.Save(settings);
                });
            }
        }

        /// <summary>
        /// Returns the <c>IUploadProvider</c> currently selected in the export dropdown.
        /// Corresponds to the logic from <c>MainMenuAdminView.GetSelectedProvider()</c>.
        /// </summary>
        IUploadProvider GetSelectedProvider(VisualElement root)
        {
            DropdownField dropdown = root.Q<DropdownField>("UploadProviderDropdown");
            return dropdown?.index switch
            {
                0 => new HttpUploadProvider(),
                1 => new UsbUploadProvider(),
                _ => new HttpUploadProvider()
            };
        }
    }
}
```

Register Export services and `AdminPresenter` together in `ConsultationRoomScope`. There is no separate `ExportScope`:

```csharp
// Export services — registered here for the first time with VContainer
builder.Register<IExcelExportService, ExcelExportService>(Lifetime.Scoped);
builder.Register<UploadManager>(Lifetime.Scoped);
builder.Register<IUploadOrchestrator, UploadOrchestrator>(Lifetime.Scoped)
    .WithParameter<Func<string>>(() => DataManager.dbPath)
    .WithParameter<Func<string>>(() => DataManager.surgeryDataPath)
    .WithParameter<Func<Task>>(() => DataManager.Instance.PrepareForUpload())
    .WithParameter<Action>(() => DataManager.Instance.ResumeAfterUpload());
// ExportViewModel.cs must contain [assembly: GeneratePropertyBag(typeof(ExportViewModel))]
builder.Register<ExportViewModel>(Lifetime.Scoped);
builder.Register<ExportPresenter>(Lifetime.Scoped);

// Admin
builder.Register<AdminPresenter>(Lifetime.Scoped);
```

**Delete** `ExportFactory.cs` — it is no longer needed. `AdminPresenter` receives `ExportPresenter` directly from VContainer.

Bind in `MainMenuTabController.Bind()`:

```csharp
_admin.Bind(_viewMap[MainMenuTarget.Admin]);
```

**Delete** `MainMenuAdminView.cs` after wiring is confirmed.

### Phase 3e verification

- [ ] Failure criteria sliders load persisted values
- [ ] Failure criteria save on change
- [ ] Patient selection works from Admin tab
- [ ] Export works from Admin tab (delegated to ExportPresenter)
- [ ] Upload works end-to-end from Admin tab
- [ ] URL persistence still works (from persist-upload-plan.md Phase A)
- [ ] Consecutive upload bug fix still works (from persist-upload-plan.md Phase A)
- [ ] `ExportFactory.cs` deleted, no compilation errors

---

# Phase 3f — Statistics Feature

---

## Step 3f.1 — StatisticsTabController

**New file:** `Assets/KoniTrainer/Features/Statistics/StatisticsTabController.cs`

Flat tab bar (Overview, Detail, Trend, Depth, Velocity, Deviation) replacing the 5-level drill-down:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using VR_Koni.UserData; // Surgery

namespace KoniTrainer.Statistics
{
    public enum StatisticsTarget { Overview, Detail, Trend, Depth, Velocity, Deviation }

    /// <summary>
    /// Coordinates the flat tab navigation of the statistics view (Overview, Detail, Trend,
    /// Depth, Velocity, Deviation). Binds the three sub-presenters to their VisualElement areas
    /// and provides <c>ShowDetail()</c> so that <c>StatisticsOverviewPresenter</c> can
    /// navigate directly to the detail view on row click.
    /// Replaces the 5-level drill-down navigation.
    /// </summary>
    public class StatisticsTabController
    {
        readonly StatisticsOverviewPresenter _overview;
        readonly StatisticsDetailPresenter   _detail;
        readonly StatisticsTrendPresenter    _trend;

        readonly Dictionary<StatisticsTarget, VisualElement> _views = new();

        public StatisticsTabController(
            StatisticsOverviewPresenter overview,
            StatisticsDetailPresenter   detail,
            StatisticsTrendPresenter    trend)
        {
            _overview = overview;
            _detail   = detail;
            _trend    = trend;
        }

        /// <summary>
        /// Wires all statistics tab buttons, binds the sub-presenters to their
        /// VisualElement areas, and activates Overview as the initial state.
        /// Called by <c>MainMenuTabController.Bind()</c>.
        /// </summary>
        public void Bind(VisualElement root)
        {
            _views[StatisticsTarget.Overview]  = root.Q("StatisticsOverviewView");
            _views[StatisticsTarget.Detail]    = root.Q("StatisticsDetailView");
            _views[StatisticsTarget.Trend]     = root.Q("StatisticsTrendView");
            _views[StatisticsTarget.Depth]     = root.Q("StatisticsDepthView");
            _views[StatisticsTarget.Velocity]  = root.Q("StatisticsVelocityView");
            _views[StatisticsTarget.Deviation] = root.Q("StatisticsDeviationView");

            foreach (StatisticsTarget target in Enum.GetValues(typeof(StatisticsTarget)).Cast<StatisticsTarget>())
            {
                root.Q<Button>($"{target}Tab")
                    ?.RegisterCallback<ClickEvent>(_ => SwitchTo(target));
            }

            // Bind sub-presenters to their sub-trees
            _overview.Bind(_views[StatisticsTarget.Overview]);
            _detail.Bind(_views[StatisticsTarget.Detail]);
            _trend.Bind(_views[StatisticsTarget.Trend]);

            SwitchTo(StatisticsTarget.Overview);
        }

        /// <summary>Hides all statistics views and shows only the specified view.</summary>
        public void SwitchTo(StatisticsTarget target)
        {
            foreach (var (_, view) in _views)
                view.style.display = DisplayStyle.None;
            _views[target].style.display = DisplayStyle.Flex;
        }

        /// <summary>
        /// Navigates to the detail view and passes the selected surgery to
        /// <c>StatisticsDetailPresenter</c>. Called by <c>StatisticsOverviewPresenter</c>
        /// on row click.
        /// </summary>
        public void ShowDetail(Surgery surgery)
        {
            _detail.Show(surgery);
            SwitchTo(StatisticsTarget.Detail);
        }

        /// <summary>Resets the navigation to the Overview view.</summary>
        public void Reset() => SwitchTo(StatisticsTarget.Overview);
    }
}
```

---

## Step 3f.2 — Statistics Presenters

Create three presenters (Overview, Detail, Trend) — each receives `ISurgeryRepository`, `ISessionService`, and optionally a data‐display ViewModel. Wire them from `StatisticsTabController`.

**New file:** `Assets/KoniTrainer/Features/Statistics/StatisticsOverviewPresenter.cs`

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;
using System.Globalization;
using System.Linq;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.Statistics
{
    /// <summary>
    /// Shows a sortable and filterable list of all surgeries for the current user.
    /// Each row contains date, time, LLETZ value, maximum depth, and pass/fail.
    /// Clicking a row switches to StatisticsDetailPresenter.
    /// </summary>
    public class StatisticsOverviewPresenter : IStartable
    {
        readonly ISurgeryRepository _surgeryRepo;
        readonly ISessionService _session;
        readonly StatisticsTabController _tabController;

        ScrollView _scrollView;
        DropdownField _filterDropdown;
        bool _sortDescending = true;
        List<Surgery> _allSurgeries = new();

        public StatisticsOverviewPresenter(
            ISurgeryRepository surgeryRepo,
            ISessionService session,
            StatisticsTabController tabController)
        {
            _surgeryRepo   = surgeryRepo;
            _session       = session;
            _tabController = tabController;
        }

        /// <summary>Binds the presenter to the Overview subtree and loads the surgery list.</summary>
        public void Bind(VisualElement root)
        {
            _scrollView      = root.Q<ScrollView>("OverviewListView");
            _filterDropdown  = root.Q<DropdownField>("SurgeryDropdownSelector");
            var sortButton   = root.Q("DateLabel");

            _filterDropdown?.RegisterValueChangedCallback(_ => Refresh());
            sortButton?.RegisterCallback<ClickEvent>(_ => { _sortDescending = !_sortDescending; Refresh(); });

            Refresh();
        }

        /// <summary>Reloads surgeries from the database and renders the list.</summary>
        public void Refresh()
        {
            var surgeries = _surgeryRepo.GetByUsername(_session.CurrentUser.Username);
            var filtered  = ApplyFilter(surgeries.ToList());
            var sorted    = _sortDescending
                ? filtered.OrderByDescending(s => s.Timestamp).ToList()
                : filtered.OrderBy(s => s.Timestamp).ToList();

            _scrollView.Clear();
            foreach (var surgery in sorted)
            {
                var entry = BuildRow(surgery);
                entry.RegisterCallback<ClickEvent>(_ =>
                    _tabController.ShowDetail(surgery));
                _scrollView.Add(entry);
            }
        }

        IReadOnlyList<Surgery> ApplyFilter(IReadOnlyList<Surgery> all)
        {
            return _filterDropdown?.index switch
            {
                1 => all.Where(s => s.FailureReasons?.Length > 0).ToList(),  // Failed
                2 => all.Where(s => s.FailureReasons?.Length == 0).ToList(), // Successful
                _ => all.ToList()
            };
        }

        VisualElement BuildRow(Surgery surgery)
        {
            bool passed = surgery.FailureReasons?.Length == 0;
            var row = new VisualElement();
            row.AddToClassList("all-statistics-entry");
            row.AddToClassList("clickable-entry");

            row.Add(MakeLabel(surgery.Timestamp.ToString("dd.MM.yyyy"), "DateField", 150));
            row.Add(MakeLabel(surgery.Timestamp.ToString("HH:mm:ss"), "TimeField", 75));
            row.Add(MakeLabel(surgery.LLETZ.ToString(), "LLETZField", 75));
            row.Add(MakeLabel(surgery.MaxDepthInMM.ToString("F1", CultureInfo.CurrentCulture), "MaxDepthField", 150));

            var successLabel = MakeLabel(passed ? "✓" : "x", "SuccessField", 75);
            successLabel.style.color = passed ? ChartColors.Lime : ChartColors.Orange;
            row.Add(successLabel);
            return row;
        }

        static Label MakeLabel(string text, string name, float width)
        {
            var l = new Label(text) { name = name };
            l.AddToClassList("table-entry");
            l.style.width = width;
            return l;
        }

        void IStartable.Start() { }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/Statistics/StatisticsDetailPresenter.cs`

```csharp
using KoniTrainer.Core.Repositories;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.Statistics
{
    /// <summary>
    /// Shows the detail view of a single surgery: timestamp, maximum depth,
    /// LLETZ status, failure reasons, and image gallery of the recorded frames.
    /// </summary>
    public class StatisticsDetailPresenter : IStartable
    {
        readonly ISurgeryRepository _surgeryRepo;

        Label _timestampLabel;
        Label _maxDepthLabel;
        Label _lletzLabel;
        Label _failureReasonsLabel;
        VisualElement _galleryContainer;

        public StatisticsDetailPresenter(ISurgeryRepository surgeryRepo)
        {
            _surgeryRepo = surgeryRepo;
        }

        /// <summary>Binds the presenter to the Detail subtree.</summary>
        public void Bind(VisualElement root)
        {
            _timestampLabel      = root.Q<Label>("DetailTimestampLabel");
            _maxDepthLabel       = root.Q<Label>("DetailMaxDepthLabel");
            _lletzLabel          = root.Q<Label>("DetailLletzLabel");
            _failureReasonsLabel = root.Q<Label>("DetailFailureReasonsLabel");
            _galleryContainer    = root.Q("DetailGalleryContainer");
        }

        /// <summary>
        /// Fills the detail view with the data of the given surgery.
        /// Called by StatisticsTabController when the user clicks a row in the overview.
        /// </summary>
        public void Show(Surgery surgery)
        {
            _timestampLabel.text      = surgery.Timestamp.ToString("dd.MM.yyyy HH:mm:ss");
            _maxDepthLabel.text       = $"{surgery.MaxDepthInMM:F1} mm";
            _lletzLabel.text          = surgery.LLETZ.ToString();
            _failureReasonsLabel.text = surgery.FailureReasons?.Length > 0
                ? string.Join("\n", FailureChecker.GetLoseCriteriaListAsString(surgery.FailureReasons))
                : "—";

            // Load frame data for gallery
            _galleryContainer?.Clear();
            var frameData = _surgeryRepo.LoadFrameData(surgery.Id);
            if (frameData != null && _galleryContainer != null)
            {
                // Populate existing ImageGallery component with frame data
                var gallery = _galleryContainer.Q<ImageGallery>();
                gallery?.LoadFrames(frameData);
            }
        }

        void IStartable.Start() { }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/Statistics/StatisticsTrendPresenter.cs`

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;
using System.Linq;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.Statistics
{
    /// <summary>
    /// Shows the trend view: line charts for maximum depth and surgery duration
    /// across all surgeries of the user, to visualize learning progress.
    /// </summary>
    public class StatisticsTrendPresenter : IStartable
    {
        readonly ISurgeryRepository _surgeryRepo;
        readonly ISessionService _session;

        VisualElement _depthChartContainer;
        VisualElement _durationChartContainer;

        public StatisticsTrendPresenter(ISurgeryRepository surgeryRepo, ISessionService session)
        {
            _surgeryRepo = surgeryRepo;
            _session     = session;
        }

        /// <summary>Binds the presenter to the Trend subtree and renders the charts.</summary>
        public void Bind(VisualElement root)
        {
            _depthChartContainer    = root.Q("TrendDepthChart");
            _durationChartContainer = root.Q("TrendDurationChart");
            Refresh();
        }

        /// <summary>Reloads surgery data and updates both line charts.</summary>
        public void Refresh()
        {
            var surgeries = _surgeryRepo.GetByUsername(_session.CurrentUser.Username)
                                        .OrderBy(s => s.Timestamp)
                                        .ToList();

            var depthChart    = _depthChartContainer?.Q<LineChart>();
            var durationChart = _durationChartContainer?.Q<LineChart>();

            depthChart?.SetData(surgeries.Select(s =>
                new DataPoint(s.Timestamp, (double)s.MaxDepthInMM)).ToList());

            durationChart?.SetData(surgeries.Select(s =>
                new DataPoint(s.Timestamp, (s.EndTime - s.StartTime).TotalSeconds)).ToList());
        }

        void IStartable.Start() { }
    }
}
```

Register in `ConsultationRoomScope`:

```csharp
builder.Register<StatisticsTabController>(Lifetime.Scoped);
builder.Register<StatisticsOverviewPresenter>(Lifetime.Scoped);
builder.Register<StatisticsDetailPresenter>(Lifetime.Scoped);
builder.Register<StatisticsTrendPresenter>(Lifetime.Scoped);
```

Bind in `MainMenuTabController.Bind()`:

```csharp
_statisticsTabController.Bind(_viewMap[MainMenuTarget.Statistics]);
```

### Phase 3f verification

- [ ] Statistics tab shows flat tab bar (Overview/Detail/Trend/Depth/Velocity/Deviation)
- [ ] Overview shows operation count and pass/fail rate
- [ ] Detail shows per-surgery drilldown with gallery
- [ ] Trend shows multi-surgery line charts
- [ ] Back button from any statistics view returns to Statistics tab
- [ ] `MainMenuStatisticsView` old code removed

---

# Phase 3g — Operation Feature

The operation scene differs from all other scopes: it contains MonoBehaviours (SDFSling, FailureChecker) that Unity instantiates per scene and wires via the Inspector. VContainer receives them via `RegisterComponent` — the MonoBehaviours themselves declare `[Inject]` for their C# dependencies.

---

## Sequenzdiagramm: Operationsablauf

```
OperationEntryPoint.Start()
        │
        ├─ reads: _patientSelection.SelectedPatient
        ├─ reads: _patientSelection.SelectedPatientSettings
        └─ configures SDFSling + FailureChecker with patient-specific values
               (cutting depth, failure thresholds)

─────────────────────────── During the operation ────────────────────────────────

SDFSling (MonoBehaviour)           FailureChecker (MonoBehaviour)
    │ (physics events)                     │ (collision/trigger events)
    │                                      │
    └──────────────────────────────────────┘
                         │
                         ▼ Continuously evaluates cutting guidance
              FailureEvaluator.Evaluate(data)
                         │
                         ├─ No critical error: continue
                         └─ Abort condition met:
                                    │
                                    ▼
                     OperationService.ReportCompletion(passed, surgery)
                                    │
                                    ├─ CurrentSurgery.EndTime = now
                                    └─ fires OperationCompleted event
                                               │
                        ┌──────────────────────┼──────────────────────┐
                        ▼                      ▼                      ▼
               SurgeryRecorder       ResultScreenPresenter    (future:
               .OnOperationCompleted .OnOperationCompleted     StatisticsService)
                        │                      │
                 _surgeryRepo                  ├─ Show result UI
                 .Insert(surgery)              ├─ Set result label
                 _surgeryRepo                  └─ Register "Back to Menu" button
                 .SaveFrameData(...)
                                                       │
                                                       ▼
                                          _navigation.NavigateToMainMenu(
                                              MainMenuTarget.Statistics)
                                              (opens Statistics tab directly)
```

## Component Responsibilities in the Operation Scene

```
┌─────────────────────────────────────────────────────────────────┐
│  VR_OperationRoom scene                                         │
│                                                                 │
│  MonoBehaviours (Unity lifecycle, Inspector-wired):             │
│  ┌─────────┐  ┌───────────────┐  ┌──────────────┐             │
│  │SDFSling │  │FailureChecker │  │HapticFeedback│             │
│  └────┬────┘  └───────┬───────┘  └──────┬───────┘             │
│       │               │                  │                      │
│       └───────────────┴──────────────────┘                      │
│                       │ [Inject]                                 │
│  Plain C# services (VContainer):                                │
│  ┌──────────────────┐  ┌────────────────┐  ┌────────────────┐  │
│  │OperationService  │  │FailureEvaluator│  │SurgeryRecorder │  │
│  │(event: Completed)│  │(pure logic)    │  │(writes DB)     │  │
│  └──────────────────┘  └────────────────┘  └────────────────┘  │
│                                                                 │
│  UI (UIDocument, Presenter):                                    │
│  ┌──────────────────────────┐                                   │
│  │ResultScreenPresenter     │                                   │
│  │(shows result, button)    │                                   │
│  └──────────────────────────┘                                   │
└─────────────────────────────────────────────────────────────────┘
```

**Why** `RegisterComponent` **instead of** `new`**?**

`SDFSling` etc. are `MonoBehaviour` — Unity creates them at scene load, not VContainer. With `builder.RegisterComponent(sdfSling)` the scope passes the instance to the container so that other services can receive it via constructor injection. Conversely, VContainer can call `[Inject]` methods on MonoBehaviours to give them services.

The Operation scene uses scene MonoBehaviours (SDFSling, FailureChecker, etc.) wired via Inspector and injected with `RegisterComponent`.

---

## Step 3g.0 — OperationService, FailureEvaluator, SurgeryRecorder

**New file:** `Assets/KoniTrainer/Features/Operation/OperationService.cs`

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;

namespace KoniTrainer.Operation
{
    /// <summary>
    /// Coordinates the operation workflow: manages the running surgery record,
    /// receives failure reports from FailureChecker, and fires OperationCompleted
    /// when the operation ends (success or abort).
    /// </summary>
    public class OperationService
    {
        readonly ISurgeryRepository _surgeryRepo;
        readonly IPatientSelectionService _patientSelection;

        /// <summary>Fired when the operation has ended. Parameters: success (bool), surgery data (Surgery).</summary>
        public event Action<bool, Surgery> OperationCompleted;

        /// <summary>The currently running surgery. Null while no operation is active.</summary>
        public Surgery CurrentSurgery { get; private set; }

        /// <summary>Indicates whether an operation is currently running.</summary>
        public bool IsOperationActive => CurrentSurgery != null;

        public OperationService(ISurgeryRepository surgeryRepo, IPatientSelectionService patientSelection)
        {
            _surgeryRepo      = surgeryRepo;
            _patientSelection = patientSelection;
        }

        /// <summary>
        /// Starts a new operation for the currently selected patient.
        /// Creates a new surgery record with start time.
        /// </summary>
        public void BeginOperation()
        {
            CurrentSurgery = new Surgery
            {
                PatientId = _patientSelection.SelectedPatient.ID,
                StartTime = DateTime.UtcNow,
            };
        }

        /// <summary>
        /// Ends the active operation, sets EndTime, and fires OperationCompleted.
        /// Called by FailureChecker.
        /// </summary>
        /// <param name="passed">True if the operation was completed without critical errors.</param>
        /// <param name="loseCriteria">List of failure criteria that occurred (empty on success).</param>
        public void ReportCompletion(bool passed, FailureChecker.LoseCriteria[] loseCriteria)
        {
            if (CurrentSurgery == null) return;
            CurrentSurgery.EndTime        = DateTime.UtcNow;
            CurrentSurgery.FailureReasons = loseCriteria;
            OperationCompleted?.Invoke(passed, CurrentSurgery);
            CurrentSurgery = null;
        }

        /// <summary>Restart the operation — ends the current one and immediately starts a new one.</summary>
        public void RestartOperation()
        {
            if (IsOperationActive)
                ReportCompletion(false, System.Array.Empty<FailureChecker.LoseCriteria>());
            BeginOperation();
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/Operation/FailureEvaluator.cs`

```csharp
using KoniTrainer.Core.Repositories;

namespace KoniTrainer.Operation
{
    /// <summary>
    /// Evaluates failure conditions against the configured AdminOperationSettings.
    /// Returns true if a criterion should be counted as a failure (i.e. it is enabled).
    /// </summary>
    public class FailureEvaluator
    {
        readonly IAdminSettingsRepository _adminRepo;
        readonly ISessionService _session;

        AdminOperationSettings _cachedSettings;

        public FailureEvaluator(IAdminSettingsRepository adminRepo, ISessionService session)
        {
            _adminRepo = adminRepo;
            _session   = session;
        }

        /// <summary>
        /// Loads the current admin settings into the cache. Must be called before operation start.
        /// </summary>
        public void RefreshSettings()
        {
            _cachedSettings = _adminRepo.GetForUser(_session.CurrentUser.Username);
        }

        /// <summary>
        /// Checks whether the given failure criterion is active according to the admin configuration.
        /// </summary>
        /// <param name="criteria">The failure criterion to check.</param>
        /// <returns>True if the criterion is enabled and counts as a failure.</returns>
        public bool IsEnabled(FailureChecker.LoseCriteria criteria)
        {
            if (_cachedSettings == null) return true; // safe default: everything active
            return _cachedSettings.IsLoseCriteriaEnabled(criteria);
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/Operation/SurgeryRecorder.cs`

```csharp
using KoniTrainer.Core.Repositories;
using VContainer.Unity;

namespace KoniTrainer.Operation
{
    /// <summary>
    /// Subscribes to OperationCompleted and persists the completed surgery
    /// to the SQLite database via ISurgeryRepository.
    /// </summary>
    public class SurgeryRecorder : IStartable, IDisposable
    {
        readonly OperationService _operationService;
        readonly ISurgeryRepository _surgeryRepo;

        public SurgeryRecorder(OperationService operationService, ISurgeryRepository surgeryRepo)
        {
            _operationService = operationService;
            _surgeryRepo      = surgeryRepo;
        }

        /// <summary>Subscribes to the OperationCompleted event at scope start.</summary>
        void IStartable.Start() =>
            _operationService.OperationCompleted += OnOperationCompleted;

        void OnOperationCompleted(bool passed, Surgery surgery)
        {
            // Always save the surgery — even on failure
            _surgeryRepo.Insert(surgery);
        }

        /// <summary>Unsubscribes from the event when the scope ends (scene change).</summary>
        void IDisposable.Dispose() =>
            _operationService.OperationCompleted -= OnOperationCompleted;
    }
}
```

---

**New file:** `Assets/KoniTrainer/Features/Operation/OperationRoomScope.cs`

```csharp
namespace KoniTrainer.Operation
{
    /// <summary>
    /// VContainer scope for the VR_OperationRoom scene. Passes scene-instantiated MonoBehaviours to the container and registers all plain C# services.
    /// </summary>
    public class OperationRoomScope : LifetimeScope
    {
        [SerializeField] SDFSling sdfSling;
        [SerializeField] FailureChecker failureChecker;
        [SerializeField] HapticFeedback hapticFeedback;
        [SerializeField] HoseController hoseController;
        [SerializeField] UIDocument resultDocument;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(sdfSling);
            builder.RegisterComponent(failureChecker);
            builder.RegisterComponent(hapticFeedback);
            builder.RegisterComponent(hoseController);
            builder.RegisterComponent(resultDocument);

            builder.Register<OperationService>(Lifetime.Scoped);
            builder.Register<FailureEvaluator>(Lifetime.Scoped);
            builder.Register<SurgeryRecorder>(Lifetime.Scoped);
            builder.Register<ResultScreenPresenter>(Lifetime.Scoped);

            builder.RegisterEntryPoint<OperationEntryPoint>();
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/Operation/OperationEntryPoint.cs`

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;
using VContainer.Unity;

namespace KoniTrainer.Operation
{
    /// <summary>
    /// Initializes the operation scene: reads the selected patient,
    /// merges SO default values with SQLite overrides, and configures SDFSling
    /// and FailureChecker before the first frame.
    /// </summary>
    public class OperationEntryPoint : IStartable
    {
        readonly OperationService _operationService;
        readonly FailureEvaluator _failureEvaluator;
        readonly IPatientSelectionService _patientSelection;
        readonly IPatientSettingsRepository _patientSettingsRepo;
        readonly SDFSling _sdfSling;
        readonly FailureChecker _failureChecker;

        public OperationEntryPoint(
            OperationService operationService,
            FailureEvaluator failureEvaluator,
            IPatientSelectionService patientSelection,
            IPatientSettingsRepository patientSettingsRepo,
            SDFSling sdfSling,
            FailureChecker failureChecker)
        {
            _operationService    = operationService;
            _failureEvaluator    = failureEvaluator;
            _patientSelection    = patientSelection;
            _patientSettingsRepo = patientSettingsRepo;
            _sdfSling            = sdfSling;
            _failureChecker      = failureChecker;
        }

        /// <summary>
        /// Called by VContainer at scene start.
        /// Merges patient data, configures the simulation, and starts the operation.
        /// </summary>
        public void Start()
        {
            var patient  = _patientSelection.SelectedPatient;
            var settings = _patientSettingsRepo.GetForPatient(patient.ID);

            // Merge SO default with SQLite override: 0 = no override set
            int minDepth = settings.IdealCutDepthMin != 0 ? settings.IdealCutDepthMin : patient.IdealCuttingDepth.x;
            int maxDepth = settings.IdealCutDepthMax != 0 ? settings.IdealCutDepthMax : patient.IdealCuttingDepth.y;

            // Initialize SDFSling with patient geometry
            _sdfSling.Initialize(patient);

            // Load FailureEvaluator with current admin settings
            _failureEvaluator.RefreshSettings();

            // Start the operation
            _operationService.BeginOperation();
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/Operation/ResultScreenPresenter.cs`

```csharp
using KoniTrainer.Core.Services;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace KoniTrainer.Operation
{
    /// <summary>
    /// Shows the result screen (success or failure) after the operation ends,
    /// plays audio feedback, and offers navigation back to the MainMenu or
    /// restarting the operation.
    /// </summary>
    public class ResultScreenPresenter : IStartable, IDisposable
    {
        readonly OperationService _operationService;
        readonly INavigationService _navigation;
        readonly UIDocument _resultDocument;

        VisualElement _root;
        VisualElement _successView;
        VisualElement _looseView;
        Button _repeatButton;
        Button _backToMenuButton;

        public ResultScreenPresenter(
            OperationService operationService,
            INavigationService navigation,
            UIDocument resultDocument)
        {
            _operationService = operationService;
            _navigation       = navigation;
            _resultDocument   = resultDocument;
        }

        /// <summary>Subscribes to OperationCompleted at scope start.</summary>
        void IStartable.Start()
        {
            _root        = _resultDocument.rootVisualElement;
            _successView = _root.Q("SuccessView");
            _looseView   = _root.Q("LooseView");
            _repeatButton    = _root.Q<Button>("RepeatOperationButton");
            _backToMenuButton = _root.Q<Button>("MainMenuButton");

            // Hide result screen initially
            _root.style.display = DisplayStyle.None;

            _repeatButton.RegisterCallback<ClickEvent>(_ => _operationService.RestartOperation());
            _backToMenuButton.RegisterCallback<ClickEvent>(_ =>
                _navigation.NavigateToMainMenu(MainMenuTarget.Statistics));

            _operationService.OperationCompleted += OnOperationCompleted;
        }

        void OnOperationCompleted(bool passed, Surgery surgery)
        {
            _root.style.display    = DisplayStyle.Flex;
            _successView.style.display = passed ? DisplayStyle.Flex : DisplayStyle.None;
            _looseView.style.display   = passed ? DisplayStyle.None : DisplayStyle.Flex;

            // Show failure reasons in the Loose view
            if (!passed)
            {
                var reasonsList = _looseView.Q<Label>("FailureReasonsLabel");
                if (reasonsList != null && surgery.FailureReasons?.Length > 0)
                    reasonsList.text = string.Join("\n",
                        FailureChecker.GetLoseCriteriaListAsString(surgery.FailureReasons));
            }
        }

        /// <summary>Unsubscribes from the event when the scope ends.</summary>
        void IDisposable.Dispose() =>
            _operationService.OperationCompleted -= OnOperationCompleted;
    }
}
```

**Update** `FailureChecker` to use `[Inject]` instead of `GameManager.Instance`:

```csharp
/// <summary>
/// MonoBehaviour for collision and trigger events in the operation scene. Receives FailureEvaluator and OperationService via VContainer injection instead of singleton access.
/// </summary>
public class FailureChecker : MonoBehaviour
{
    FailureEvaluator _evaluator;
    OperationService _operationService;

    /// <summary>VContainer injection point. Called automatically after scene instantiation.</summary>
    [Inject]
    public void Construct(FailureEvaluator evaluator, OperationService operationService)
    {
        _evaluator = evaluator;
        _operationService = operationService;
    }
    // ... rest of collision/evaluation logic calls _operationService.ReportCompletion(passed, surgery)
    // OperationService fires its own event Action<bool, Surgery> OperationCompleted
}
```

**Delete** `GameManager` after its responsibilities move to `OperationService`.

### Phase 3g verification

- [ ] VR surgery starts correctly from MainMenu
- [ ] FailureChecker detects failures via FailureEvaluator
- [ ] Surgery data saved to DB via ISurgeryRepository
- [ ] Result screen shows pass/fail
- [ ] "Back to Menu" navigation works
- [ ] `GameManager.Instance` no longer referenced anywhere

---

# Phase 3h — Onboarding Feature

`OnBoardingManager` is a singleton MonoBehaviour with three responsibilities that are being separated:

| Responsibility                                                 | Stays with                                   | Reason                  |
|----------------------------------------------------------------|----------------------------------------------|-------------------------|
| State machine (`OnBoardingState`, transitions)                   | `OnboardingService` (plain C#)                 | Testable without Unity  |
| Persistence (read/write `IsOnboardingCompleted`)                 | `OnboardingService` via `IPreferencesRepository` | No `DataManager.Instance` |
| Callout wiring (20+ `[SerializeField]` GameObjects, `TurnOnStuff`) | `OnBoardingManager` MonoBehaviour              | Remains Unity-specific  |

---

## Sequenzdiagramm: Onboarding-Start

```
OperationScene loads
        │
        └─► OnboardingScope.Configure()
                    │
                    ├─ RegisterComponent(onBoardingManager)
                    └─ Register<OnboardingService>

OnBoardingManager.[Inject]
        │
        ├─ receives OnboardingService
        ├─ receives ISessionService
        └─ receives OperationService

OnBoardingManager.Start()
        │
        ├─ isLeftHanded = _onboardingService.IsLeftHanded()
        │   (instead of DataManager.Instance.CurrentUser.Preferences.IsLeftHanded)
        │
        └─ Invoke("DelayedStartup", 2.0f)
                    │
                    └─ _onboardingService.GetResumeState()
                                │
                                ├─ IsOnboardingCompleted == 2 → no tutorial
                                └─ otherwise → isTutorialActive = true
                                           UpdateOnboardingState(resumeState)

─────────── Events (instead of static subscriptions) ──────────────────

// Old (OnBoardingManager.Awake):
ApplicationManager.OnSwitchToLoginOrMainMenu += SaveOnBoardingStatusOnLeaving;
GameManager.OnRestartOperation               += SaveOnBoardingStatusOnLeaving;

// New (IStartable.Start / IDisposable.Dispose):
_session.LoggedOut          += OnLeave;
_operationService.OperationCompleted += OnLeave;
```

---

## Step 3h.1 — OnboardingService

**New file:** `Assets/KoniTrainer/Features/Onboarding/OnboardingService.cs`

```csharp
using KoniTrainer.Core.Repositories;
using KoniTrainer.Core.Services;

namespace KoniTrainer.Onboarding
{
    /// <summary>
    /// Encapsulates onboarding state logic and persistence. Reads and writes tutorial progress via IPreferencesRepository instead of DataManager.Instance.
    /// </summary>
    public class OnboardingService
    {
        readonly IPreferencesRepository _prefs;
        readonly ISessionService _session;

        public OnboardingService(IPreferencesRepository prefs, ISessionService session)
        {
            _prefs = prefs;
            _session = session;
        }

        /// <summary>Returns true if the onboarding of the current user is fully completed (status == 2).</summary>
        public bool IsCompleted()
        {
            var p = _prefs.GetForUser(_session.CurrentUser.Username);
            return p.IsOnboardingCompleted == 2;
        }

        /// <summary>Returns true if the current user is configured as left-handed.</summary>
        public bool IsLeftHanded()
        {
            var p = _prefs.GetForUser(_session.CurrentUser.Username);
            return p.IsLeftHanded;
        }

        // Returns the state from which the tutorial should be resumed.
        // Returns null if no tutorial is needed.
        /// <summary>Calculates the onboarding state from which the tutorial should be resumed. Returns null if no tutorial is needed.</summary>
        public OnBoardingState? GetResumeState()
        {
            var p = _prefs.GetForUser(_session.CurrentUser.Username);
            return p.IsOnboardingCompleted switch
            {
                2                => null,
                0 or 1 or 10     => OnBoardingState.Lesson_Start,
                >= 11            => OnBoardingState.Lesson_Start + (p.IsOnboardingCompleted - 10),
                _                => null
            };
        }

        /// <summary>Saves the current tutorial progress of the given state to the user preferences.</summary>
        public void MarkProgress(OnBoardingState state)
        {
            var p = _prefs.GetForUser(_session.CurrentUser.Username);
            p.IsOnboardingCompleted = (int)state + 10;
            _prefs.SaveAsync(_session.CurrentUser.Username, p);
        }

        /// <summary>Marks the onboarding as fully completed (status 2) and saves this to the user preferences.</summary>
        public void MarkCompleted()
        {
            var p = _prefs.GetForUser(_session.CurrentUser.Username);
            p.IsOnboardingCompleted = 2;
            _prefs.SaveAsync(_session.CurrentUser.Username, p);
        }
    }
}
```

---

## Step 3h.2 — OnBoardingManager: [Inject] instead of Singletons

**Existing file:** `Assets/KoniTrainer/Features/Onboarding/OnBoardingManager.cs`

Rewrite the existing `Awake()` logic:

```csharp
// NEW: fields for injected dependencies
OnboardingService _onboardingService;
ISessionService _session;
OperationService _operationService;

[Inject]
public void Construct(
    OnboardingService onboardingService,
    ISessionService session,
    OperationService operationService)
{
    _onboardingService = onboardingService;
    _session = session;
    _operationService = operationService;
}

// IStartable.Start — subscriptions (instead of Awake)
void IStartable.Start()
{
    _session.LoggedOut += OnLeave;
    _operationService.OperationCompleted += OnOperationEvent;
}

// IDisposable.Dispose — unsubscribe
void IDisposable.Dispose()
{
    _session.LoggedOut -= OnLeave;
    _operationService.OperationCompleted -= OnOperationEvent;
}

void OnLeave() => SaveOnBoardingStatusOnLeaving();
void OnOperationEvent(bool _, Surgery __) => SaveOnBoardingStatusOnLeaving();
```

`DataManager.Instance.WriteCurrentUserPreferences()` → `_onboardingService.MarkProgress(state)` / `MarkCompleted()`.

`DataManager.Instance.CurrentUser.Preferences.*` → `_onboardingService.IsLeftHanded()`, `_onboardingService.GetResumeState()`.

`GameManager.Instance.RestartOperation()` → `_operationService.RestartOperation()` (if available, otherwise `INavigationService.NavigateToOperation()`).

**Remove singleton pattern** (`static Instance`, `Awake` guard).

---

## Step 3h.3 — OnboardingScope

**New file:** `Assets/KoniTrainer/Features/Onboarding/OnboardingScope.cs`

`OnboardingScope` is a child scope of `OperationRoomScope`. This means it inherits `OperationService`, `ISessionService` etc. from the parent scope without needing to re-register them.

```csharp
using KoniTrainer.Onboarding;
using VContainer;
using VContainer.Unity;
using UnityEngine;

namespace KoniTrainer.Onboarding
{
    /// <summary>
    /// VContainer scope for the onboarding system as a child scope of OperationRoomScope. Registers OnboardingService and passes the OnBoardingManager MonoBehaviour to the container.
    /// </summary>
    public class OnboardingScope : LifetimeScope
    {
        [SerializeField] OnBoardingManager onBoardingManager;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(onBoardingManager);
            builder.Register<OnboardingService>(Lifetime.Scoped);
            builder.RegisterEntryPoint<OnboardingEntryPoint>();
        }
    }
}
```

**New file:** `Assets/KoniTrainer/Features/Onboarding/OnboardingEntryPoint.cs`

```csharp
using VContainer.Unity;

namespace KoniTrainer.Onboarding
{
    /// <summary>
    /// Entry point for the onboarding system within <c>OnboardingScope</c>.
    /// Checks at scene start whether the tutorial for the current user has not yet
    /// been completed and starts it automatically.
    /// Replaces the singleton checks (<c>DataManager.Instance</c>, <c>ApplicationManager</c>)
    /// that were previously scattered in <c>OnBoardingManager.Awake()</c> and <c>Start()</c>.
    /// </summary>
    public class OnboardingEntryPoint : IStartable
    {
        readonly OnboardingService     _onboarding;
        readonly IPreferencesRepository _prefs;
        readonly ISessionService        _session;

        public OnboardingEntryPoint(
            OnboardingService onboarding,
            IPreferencesRepository prefs,
            ISessionService session)
        {
            _onboarding = onboarding;
            _prefs      = prefs;
            _session    = session;
        }

        /// <summary>
        /// Starts the tutorial automatically when <c>TutorialStatus &lt; 2</c>
        /// (0 = not started, 1 = in progress, 2 = completed).
        /// Called by VContainer after all constructors as <c>IStartable</c>.
        /// </summary>
        public void Start()
        {
            UserPreferences prefs = _prefs.GetForUser(_session.CurrentUser.Username);

            // TutorialStatus: 0 = not started, 1 = in progress, 2 = completed
            if (prefs.TutorialStatus < 2)
            {
                _onboarding.BeginTutorial(prefs.TutorialStatus);
            }
        }
    }
}
```

**Scene setup:**

1. Open `VR_OperationRoom.unity`
2. Create empty GameObject `OnboardingScope`
3. Add `OnboardingScope` component
4. Set `parentReference` to `OperationRoomScope` (child scope)
5. Wire `onBoardingManager` in the Inspector

---

### Phase 3h verification

- [ ] Tutorial starts automatically for a new user
- [ ] Tutorial progress is correctly saved to SQLite after scene end (via `IPreferencesRepository`)
- [ ] Tutorial resumes at the correct step after app restart
- [ ] Completed tutorial (status 2) no longer starts automatically
- [ ] Skip button marks tutorial as completed and restarts the operation
- [ ] Left-/right-handed callouts switch correctly
- [ ] No `DataManager.Instance`, `ApplicationManager`, `GameManager.Instance` in `OnBoardingManager`

---

# Phase 4 — Responsive Design

See koni-restructure.md Section 14 for full USS contents and UXML audit checklist.

## Steps (in order)

1. Create `Core/UI/Responsive/InputModeDetector.cs` — detects VR vs Desktop via `XRDisplaySubsystem`
2. Create `Core/UI/Responsive/ResponsiveStyleApplier.cs` — adds `.vr-mode` or `.desktop-mode` class to root
3. Register both in `RootLifetimeScope` as Singleton
4. Update `ViewBase.OnEnable()` to call `_responsiveStyle.Apply(RootElement)` (inject via `[Inject]`)
5. Create `Core/UI/Styles/VR/VR_HitTargets.uss` — 64px min buttons, 56px inputs
6. Create `Core/UI/Styles/VR/VR_Typography.uss` — 22px body, 32px heading
7. Create `Core/UI/Styles/VR/VR_Spacing.uss` — generous padding, 2-column stats grid
8. Add `@import` for all three VR files to `Core/UI/Styles/KoniStyles.uss`
9. Screen by screen: audit for inline styles, replace with USS classes, verify VR hit targets

---

## Step 4.1 — InputModeDetector

**New file:** `Assets/KoniTrainer/Core/UI/Responsive/InputModeDetector.cs`

```csharp
using System.Collections.Generic;
using UnityEngine.XR;

namespace KoniTrainer.Core.UI.Responsive
{
    /// <summary>
    /// Detects at runtime whether the application is running in VR mode (Meta Quest XR display active) or
    /// as a desktop application. Registered as a Singleton in <c>RootLifetimeScope</c>
    /// so that all scopes can inject the same instance.
    /// </summary>
    public class InputModeDetector
    {
        public enum InputMode { VR, Desktop }

        /// <summary>
        /// Checks all active <c>XRDisplaySubsystem</c> instances.
        /// Returns <c>InputMode.VR</c> as soon as a running display is found,
        /// otherwise <c>InputMode.Desktop</c>.
        /// </summary>
        public InputMode Detect()
        {
            List<XRDisplaySubsystem> displays = new();
            SubsystemManager.GetSubsystems(displays);

            foreach (XRDisplaySubsystem display in displays)
                if (display.running) return InputMode.VR;

            return InputMode.Desktop;
        }
    }
}
```

---

## Step 4.2 — ResponsiveStyleApplier

**New file:** `Assets/KoniTrainer/Core/UI/Responsive/ResponsiveStyleApplier.cs`

```csharp
using UnityEngine.UIElements;

namespace KoniTrainer.Core.UI.Responsive
{
    /// <summary>
    /// Adds either the USS class <c>vr-mode</c> or <c>desktop-mode</c> to the root
    /// of a UIDocument, depending on the detected <c>InputMode</c>.
    /// Called once in <c>ViewBase.OnEnable()</c>.
    /// The USS classes activate larger hit targets, larger fonts, and more generous
    /// spacing in the VR_*.uss files for VR use on Meta Quest.
    /// </summary>
    public class ResponsiveStyleApplier
    {
        readonly InputModeDetector _detector;

        public ResponsiveStyleApplier(InputModeDetector detector)
        {
            _detector = detector;
        }

        /// <summary>
        /// Removes both responsive classes and sets the appropriate one.
        /// Safe to call multiple times (idempotent).
        /// </summary>
        public void Apply(VisualElement root)
        {
            root.RemoveFromClassList("vr-mode");
            root.RemoveFromClassList("desktop-mode");

            string className = _detector.Detect() == InputModeDetector.InputMode.VR
                ? "vr-mode"
                : "desktop-mode";

            root.AddToClassList(className);
        }
    }
}
```

---

## Step 4.3 — RootLifetimeScope Registration

Add to `RootLifetimeScope.Configure()`:

```csharp
// Responsive design — Singleton, shared across all scopes
builder.Register<InputModeDetector>(Lifetime.Singleton);
builder.Register<ResponsiveStyleApplier>(Lifetime.Singleton);
```

---

## Step 4.4 — ViewBase Integration

Extend `ViewBase.OnEnable()` with Inject:

```csharp
using KoniTrainer.Core.UI.Responsive;
using VContainer;

public abstract class ViewBase : MonoBehaviour
{
    [Inject] ResponsiveStyleApplier _responsiveStyle;

    protected virtual void OnEnable()
    {
        _responsiveStyle?.Apply(RootElement);
    }
}
```

> **Note:** `[Inject]` on a MonoBehaviour field requires the GameObject to be initialized via `container.InjectGameObject(gameObject)` or the VContainer Inspector hook. Alternative: pass `_responsiveStyle` as a constructor parameter in the presenter (preferred, since no MonoBehaviour).

---

## Step 4.5 — VR USS Files

**New file:** `Assets/KoniTrainer/Core/UI/Styles/VR/VR_HitTargets.uss`

```css
/* Only applies when the root element has the class vr-mode */
.vr-mode Button,
.vr-mode .unity-button {
    min-height: 64px;
    min-width: 64px;
}

.vr-mode TextField,
.vr-mode .unity-text-field {
    min-height: 56px;
}

.vr-mode DropdownField,
.vr-mode .unity-dropdown-field {
    min-height: 56px;
}
```

**New file:** `Assets/KoniTrainer/Core/UI/Styles/VR/VR_Typography.uss`

```css
.vr-mode Label {
    font-size: 22px;
}

.vr-mode .heading {
    font-size: 32px;
}

.vr-mode .subheading {
    font-size: 26px;
}
```

**New file:** `Assets/KoniTrainer/Core/UI/Styles/VR/VR_Spacing.uss`

```css
.vr-mode .panel {
    padding: 24px;
}

.vr-mode .row {
    margin-bottom: 16px;
}

/* 2-column grid for statistics overview on VR */
.vr-mode .stats-grid {
    flex-direction: row;
    flex-wrap: wrap;
}

.vr-mode .stats-grid > * {
    flex-basis: 48%;
    margin: 1%;
}
```

Add to `KoniStyles.uss`:

```css
@import url("VR/VR_HitTargets.uss");
@import url("VR/VR_Typography.uss");
@import url("VR/VR_Spacing.uss");
```

### Phase 4 verification

- [ ] On desktop: layout identical to before
- [ ] On Quest: all buttons min 64px, text readable at arm's length
- [ ] No inline `style=""` attributes with pixel values in UXML
- [ ] `KoniStyles.uss` is the single style import in all UXML files

---

# Phase 5 — Cleanup

After all features are migrated, remove the legacy infrastructure.

| File                             | Action                                                     | Pre-condition                                                       |
|----------------------------------|------------------------------------------------------------|---------------------------------------------------------------------|
| `DataManager.cs`                   | Delete                                                     | No `DataManager.Instance` references remain                           |
| `ApplicationManager.cs`            | Delete                                                     | `ISessionService` and `INavigationService` replace its responsibilities |
| `GameManager.cs`                   | Delete                                                     | `OperationService` replaces its responsibilities                      |
| `OnBoardingManager.cs`             | Refactored in Phase 3h (singleton removed, `[Inject]` added) | `OnboardingScope` + `OnboardingService` replace the singleton logic     |
| `LoginRegisterScreenManager.cs`    | Delete                                                     | `LoginPresenter`, `RegisterPresenter` replace it                        |
| `MainMenuScreenManager.cs`         | Delete                                                     | `MainMenuTabController` + sub-presenters replace it                   |
| `ExportFactory.cs`                 | Deleted in Phase 3e                                        | `AdminPresenter` receives `ExportPresenter` via constructor injection   |
| All `static event` / `static Action` | Delete (once no subscribers remain)                        | Plain C# events on injected services replace all                    |
| Namespace `VR_Koni`                | Replace with `KoniTrainer.{Feature}` project-wide            | All files migrated                                                  |

### Static Event Migration Map

Complete mapping of all static events to new service events:

| Old static event                               | Old pattern               | New event / method                          | Subscribed in                                              |
|------------------------------------------------|---------------------------|---------------------------------------------|------------------------------------------------------------|
| `ApplicationManager.OnSwitchToLoginOrMainMenu`   | `static event`              | `ISessionService.LoggedOut`                   | `OnBoardingManager.Start()` via `[Inject]`                     |
| `GameManager.OnRestartOperation`                 | `static event`              | `IOperationService.OperationCompleted`        | `OnBoardingManager.Start()` via `[Inject]`                     |
| `GameManager.OnGameStateChanged`                 | `public event` on singleton | `IOperationService.OperationCompleted`        | `FailureEvaluator`, `ResultScreenPresenter` (already migrated) |
| `LoginRegisterScreenManager.PrivacyPolicyIsOpen` | `static event Action<bool>` | `INavigationService.NavigateToRegister()`     | `DsgvoPresenter.OnGoBack()` (already migrated)               |
| `GameManager.Instance.AddLoseCriteria()`         | singleton call            | `FailureEvaluator.AddLoseCriteriaIfEnabled()` | internally in `FailureEvaluator` (already migrated)          |

**Run grep commands before deleting:**

```bash
grep -r "ApplicationManager\."  Assets/ --include="*.cs" | grep -v ".meta"
grep -r "GameManager\.Instance"  Assets/ --include="*.cs" | grep -v ".meta"
grep -r "static event"           Assets/ --include="*.cs" | grep -v ".meta"
```

### Phase 5 verification

- [ ] Zero references to `Instance` pattern in codebase (grep: `\.Instance\b`)
- [ ] Zero `static event` declarations (grep: `static event`)
- [ ] All namespaces start with `KoniTrainer.`
- [ ] Full test suite passes
- [ ] CI pipeline passes
- [ ] VR build runs on Quest without errors

---

## Naming Convention Reference

| Element              | Convention                           | Example                                                            |
|----------------------|--------------------------------------|--------------------------------------------------------------------|
| LifetimeScope        | `{Scene}Scope`                         | `ConsultationRoomScope`, `OperationRoomScope`, `CalibrationScope`             |
| Presenter            | `{View}Presenter`                      | `LoginPresenter`, `AdminPresenter`                                     |
| TabController        | `{Feature}TabController`               | `MainMenuTabController`, `StatisticsTabController`                     |
| ViewModel            | `{Feature}ViewModel`                   | `PatientSelectionViewModel`                                          |
| Service event        | `event Action<T>` on service interface | `ISessionService.LoggedIn`, `IPatientSelectionService.PatientSelected` |
| Repository interface | `I{Entity}Repository`                  | `IUserRepository`                                                    |
| Service interface    | `I{Name}Service`                       | `ISessionService`, `INavigationService`                                |
| Namespace            | `KoniTrainer.{Feature}`                | `KoniTrainer.Authentication`                                         |

## Files Changed Summary

| Phase | Key Files Added                                                                                               | Key Files Deleted                                                         |
|-------|---------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------|
| 0     | `RootLifetimeScope.cs`, `KoniTrainer.Core.asmdef`, 5 repository interfaces, 3 service interfaces, 3 event structs | —                                                                         |
| 1     | 5 repository implementations, `DatabaseConnection.cs`                                                           | (DataManager gutted to facade)                                            |
| 2     | `SessionService.cs`, `NavigationService.cs`, `PatientSelectionService.cs`                                           | —                                                                         |
| 3a    | `LoginPresenter.cs`, `RegisterPresenter.cs`, `DsgvoPresenter.cs`, `ConsultationRoomScope.cs`                               | `LoginRegisterScreenManager.cs`                                             |
| 3b    | `CalibrationScope.cs`, `CalibrationService.cs`, `HeightAdjustmentPresenter.cs`                                      | Old calibration manager                                                   |
| 3c    | `MainMenuTabController.cs`, `HomePresenter.cs`, `SettingsPresenter.cs`, etc.                                        | `MainMenuScreenManager.cs`                                                  |
| 3d    | `PatientSelectionPresenter.cs`, `PatientSelectionViewModel.cs`                                                    | `PatientSelectionSubView.cs` (old)                                          |
| 3e    | `AdminPresenter.cs`, `AdminScope.cs`                                                                              | `MainMenuAdminView.cs`                                                      |
| 3f    | `StatisticsTabController.cs`, 3 Stats Presenters                                                                | Old `MainMenuStatisticsView.cs`                                             |
| 3g    | `OperationRoomScope.cs`, `OperationEntryPoint.cs`, `OperationService.cs`                                            | `GameManager.cs`                                                            |
| 3h    | `OnboardingScope.cs`, `OnboardingService.cs`                                                                      | `OnBoardingManager.cs` (singleton removed, remains as a thin MonoBehaviour) |
| 4     | `InputModeDetector.cs`, `ResponsiveStyleApplier.cs`, 3 VR USS files                                               | —                                                                         |
| 5     | —                                                                                                             | `DataManager.cs`, `ApplicationManager.cs`, all static event declarations      |

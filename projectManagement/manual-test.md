# Manual Test Plan (Release Readiness)

This document is a release-readiness manual test plan for the VR Koni Trainer across:

- **Quest standalone (VR)**: full app incl. surgery operation
- **Tablet (touch)**: **review-only** (no surgery operation)
- **PC + Valve Index (VR)**: surgery operation + review/download workflows

Data required

- admin account 
- nextcloud url

**Document anything, which is odd.**
Notify Ute, Taja, Chris, and Tobias via email with a summary of findings.

## 1) Common (All Platforms)

Run this section first for **Quest**, **Tablet**, and **PC**.


### Build artifacts (required)

- [ ] **Tablet build**: create an **Android build** and produce an **`.apk`**; install that `.apk` on the tablet and run tests on-device.
- [ ] **Quest build**: create an **Android build** for Quest (standalone) and produce an **`.apk`**; install that `.apk` on the Quest and run tests on-device.
- [ ] **Windows build**: create a **Windows `.exe`** build; run it on the target PC with a Valve Index attached and run tests there.

#### Registration + consent 

- [ ] From Login, start registration.
- [ ] Complete registration with a new username.
- [ ] Forget to accept the required consent. Check for the error message.
- [ ] Accept required consent/DSGVO prompts.
- [ ] Confirm you land in MainMenu and the username is displayed.
- [ ] Logout, then login again with the new user.

#### Launch + basic navigation
- [ ] Launch app.
- [ ] Confirm localization renders (no placeholder keys like `MainMenu.PatientInfo.Header`).
- [ ] Login
- [ ] Navigate through all MainMenu tabs:
  - [ ] Home
  - [ ] Statistics
  - [ ] Guide
  - [ ] Settings
  - [ ] Tutorials
  - [ ] About
  - [ ] Admin tab visibility matches user role (admin only).

#### Logout / relogin stability
- [ ] Logout to Login screen.
- [ ] Login again.

#### Localization: switch to German and verify

- [ ] Switch language to **German**.
- [ ] Re-check these screens in German:
  - [ ] Login / Register / DSGVO (if present)
  - [ ] MainMenu sidebar + headers (Home/Statistics/Guide/Settings/…)
  - [ ] Operation entry UI (Start VR / onboarding toggles)
  - [ ] Result screen labels and failure/success messaging
  - [ ] Statistics filters, table headers, trend labels
  - [ ] Admin export/upload dialogs (if present)

**Expected**
- [ ] No localization placeholder keys are shown.
- [ ] German text is not clipped/overlapping and fits buttons/labels on Quest + tablet + PC.
- [ ] Switching language does not break navigation or leave stale UI (no blank views).

### UX consistency (all platforms)

Run this once per platform (Quest, Tablet, PC) after the smoke suite.

#### Text quality (casing, spelling, consistency)
- [ ] Button/label casing is consistent within a screen (no random Title Case vs sentence case).
- [ ] Medical terms are consistent and correct across the app:
  - [ ] Conization / Konisation (pick the shipped vocabulary and keep it consistent)
  - [ ] LLETZ/LEEP terminology (if shown) is used consistently
  - [ ] Patient-facing vs clinician-facing wording is consistent (no mixed “game” vs “procedure” tone unless intended)
- [ ] German localization uses consistent medical terms (no mixed English/German unless explicitly intended).
- [ ] No typos, double spaces, or truncated words in headers/buttons.


#### Layout + interaction consistency
- [ ] No clipped UI: dropdowns, dialogs, and table rows are fully readable at default scale.
- [ ] Controls behave consistently across tabs:
  - [ ] Same filter choices mean the same thing in Overview and Trend.
  - [ ] Selected values stay in sync when switching tabs.
- [ ] Touch UX (tablet): tap targets feel large enough; scrolling works reliably in lists/tables.
- [ ] VR UX (Quest/Index): focus/selection is predictable; dialogs can be closed reliably; no “lost pointer” situations.


## 2) Tablet (Review-Only)

- [ ] Verify there is **no** way to start an operation (no “Start VR”, no hidden entry point).
- [ ] Verify UI is usable with **touch**:
  - [ ] Scroll views
  - [ ] Dropdowns
  - [ ] Buttons
  - [ ] Sliders

### Review functionality
- [ ] Login → Statistics.
- [ ] Validate:
  - [ ] Surgery detail view works.
  - [ ] Filters work (patient/outcome; admin user scope).

### Review-source workflow (tablet)

- [ ] Select a downloaded review source.
- [ ] Confirm Statistics updates to reflect selected source.
- [ ] Admin may select a user and the shown statistics match the expected data

## 3) VR Platforms Shared (Quest + PC + Valve Index)

This section is identical for **Quest** and **PC + Valve Index**.

### Operation start + onboarding paths
Run both of these:

1) **Start operation (no onboarding)**
- [ ] From MainMenu, start operation.
- [ ] Confirm XR is active and the operation scene loads.

2) **Start operation with onboarding**
- [ ] Start operation with onboarding enabled/continued.
- [ ] Confirm onboarding appears in-headset and is usable.
- [ ] Quit the onboarding, start again and make sure you continue, where you stopped.

### Operation outcomes (success + failure)
Run at least **one failure** and **one success**:

- [ ] Result screen always appears and is interactive.
- [ ] Failed operations still create exactly one persisted surgery row (see Statistics later).
- [ ] Successful operations require SDF/frame data (a “success” without cutout data must not silently persist as success).
  - [ ] Grab the cutout and view it from all sides.

### Exit convergence 
From the operation/result flow, test **all** exit routes and ensure they converge to the same cleanup pipeline:

- [ ] Result screen: **Back to MainMenu**
- [ ] Result screen: **Repeat operation**
- [ ] In-operation radial menu: **Home**
- [ ] In-operation radial menu: **Logout**
- [ ] Onboarding exit/repeat (if available)

Repeat at least once:
- [ ] Fail → Repeat → Fail → Back to MainMenu
- [ ] Success → Back to MainMenu → Start operation again


### Persistence + Statistics 
- [ ] After the runs above, open Statistics.
- [ ] Confirm:
  - [ ] Both success and failure attempts appear.
  - [ ] Counts match runs (no double inserts; no missing rows).
  - [ ] Surgery detail (if available) can be opened without missing assets.

### Upload 

- [ ] Login as admin → Admin tab.
- [ ] Configure provider (e.g., Nextcloud URL) until provider is “ready”.
- [ ] Run **Upload**; verify progress dialog, completion dialog, and cancellation behavior.
- [ ] Force a negative test:
  - [ ] Disable network mid-upload or provide an invalid URL; ensure error messaging is clear and app remains usable afterward.

## 4) Quest Only (Standalone VR)

- [ ] Verify Login/MainMenu are in **world-space VR UI**.
- [ ] Rapidly switch MainMenu views (Home ↔ Statistics ↔ Settings ↔ Home).
- [ ] Enter and exit any popup dialogs (patient info, logout confirm) repeatedly.

- [ ] From operation/result, return to MainMenu.

- [ ] Put the headset into sleep/standby during:
  - [ ] MainMenu
  - [ ] Operation (safe moment)
  - [ ] Result screen
- [ ] Resume the app.

## 5) PC + Valve Index Only

- [ ] Verify Login/MainMenu are **2D screen-space** on the PC monitor.
- [ ] Start operation → enter VR.
From operation/result:
- [ ] Back to MainMenu.

**Expected**
- [ ] XR stops and the app returns to a working 2D ConsultationRoom/MainMenu.
- [ ] No headset freeze on the result screen after returning to menu.

Repeat cycle:
- [ ] Start VR → Fail quickly → Back → Start VR again → Success → Back.

### Review-source workflow (download/import/select) (PC-only)

  - [ ] Download a review package/database.
  - [ ] Import/register it as a `ReviewDataSource`.
  - [ ] Switch current review source to the downloaded one.

**Expected**
- [ ] Statistics/detail reads follow the **current review source**.
- [ ] Live operations still write to the **live local DB** even when review source is downloaded. Test it with a new VR surgery and check the statistics.
- [ ] Switching sources refreshes Statistics cleanly (no stale UI; no mixing data between sources).

### “Discuss surgery” workflow (admin + trainee) 
Use the PC build to simulate the real review scenario:
- [ ] Login as admin.
- [ ] Open Statistics.
- [ ] Apply filters relevant for review:
  - [ ] Patient filter
  - [ ] Outcome filter (All/Failed/Succeeded)
  - [ ] User scope filter (All users vs single user) if available for admins
- [ ] Open at least one surgery detail and walk through:
  - [ ] Outcome, depth/volume metrics
  - [ ] Any screenshots/cutouts/statistics images available

**Expected**
- [ ] The same filters behave consistently across Overview and Trend (no mismatched subsets).
- [ ] Changing user scope clears any stale selection/details state (no “detail from previous user”).

### Export 

- [ ] As Admin choose the Export Excel to a chosen folder.

**Expected**
- [ ] Export succeeds and produces a readable file. Open the Excel file and check the charts are there.




# Changelog

## 1.3.1.6 — 2026-11-30

* Add compatibility with Steam 6.498.592.0 and Microsoft Store/Xbox app 3.498.592.0.
* Update the car-only MAX DETAIL route for the new game build

## 1.3.1.5 — 2026-11-06

* Fix Restart \& install closing the app without installing or reopening.
* Correct the update helper startup exception and verify the restarted process.
* Record update-helper progress and show cleanup failures in the update notice.
* Allow MAX DETAIL across native Free Roam exterior cameras using the game's
cockpit predicate, replacing the restriction to two chase-camera types.
* Keep cockpit suspension, automatic exterior/Photo Mode continuation and
restoration through OFF, RESET STATE and tool exit.

## 1.3.1.4 — 2026-11-05

* Add compatibility with Steam 6.483.970.0 and Microsoft Store/Xbox app 3.483.970.0.
* Add the new MAX DETAIL route for full car detail while retaining normal world detail.
* Keep enabled detail active through Free Roam and Photo Mode transitions automatically.
* Pause both detail overrides in cockpit and unrecognized camera views, then resume
in the qualified chase camera or Photo Mode to keep cockpit views clear.
* Restore captured detail settings through OFF, RESET STATE and tool exit.
* Include the existing vehicle mappings, Hide Driver, five-speed Wipers, lighting,
presets, in-app updates and project buttons.

Known limitation. ENGINE OFF can still permit movement from a dead stop.

## 1.3.1.3 — 2026-11-02

* Add support for Steam 6.479.874.0 and Microsoft Store/Xbox app 3.479.874.0.
* Add Hide Driver / Show Driver with RESET STATE and exit restoration.
* Add manual Wipers with five speeds, Normal at 3, smooth stopping/parking,
engine OFF/ON handling, and front/rear support where authored.
* Include the additional roof, storage, vent, aero, window and DRL mappings,
including Purosangue and Zenvo TSR-S.
* Include roofs in EXPLODE/IMPLODE, correct MX-5 folding-roof closing timing,
and restore immediately on RESET or exit.
* Keep enabled MAX DETAIL active across Free Roam/Photo Mode transitions with
automatic cleanup and resume; retain manual ON/OFF in either view.
* Rename IGNITION to ENGINE and initialize it ON when the supported session starts.
* Add GitHub update download/install with verified downloads, backup and restart.
* Add Forza Mod Tool installation with confirmation and folder selection, plus
the Forza Mods Discord link.
* Retain earlier supported-build profiles, settings, presets and diagnostics.

Known limitation: ENGINE OFF can still allow movement from a dead stop.

## 1.3.1.2 — 2026-10-15

* Add 2025 BMW M4 CS DRL support: FRONT DRL now controls both the original elements and yellow strips, with color/RGB and strobe support.
* Fix the M4 CS white daytime overlay interfering with DRL colors and strobe when headlights are OFF.
* Include the GR GT DRL color mapping fix.
* Add ignition ON/OFF with engine sound and drive-power control, plus restoration through RESET STATE and tool exit.
* Improve MAX DETAIL restoration when switching between Free Roam and Photo Mode.
* Map the new ignition and MAX DETAIL fixes for Steam 6.461.691.0 and Xbox app / Microsoft Store 3.461.691.0.
* Preserve existing lighting features, vehicle controls, Xbox window fixes and diagnostics.

Known limitation: ignition OFF can still allow movement from a dead stop.



## 1.3.1.1 — 2026-10-09

* Fix Microsoft Store / Xbox app 3.461.691.0 side windows doing nothing when clicked.
* Use the detected platform mapping when validating window updates and RESET STATE restoration.
* Restore tracked side windows and their button labels through RESET STATE.
* Keep native-call memory allocated when thread completion cannot be verified.
* Restore only menu-owned presentation flags on the same car/process.
* Record local action/shutdown diagnostics and include an optional read-only crash-record collector.
* Retain the checks for the current car and render scene, and all v1.3.1 features and settings.

## 1.3.1 — 2026-10-07

* Add DRL color picker, smooth rainbow/custom cycles, and 0–400% brightness.
* Add native and adjustable custom strobe, fade on/off timing, and named lighting presets.
* Add front/rear DRL, headlight, and combined light switches with a compact themed layout.
* Add the running version at the top right of the title bar.
* Improve animation scheduling and button response; reject queued duplicate actions.
* Validate current render scenes and session-local bindings across car/scene changes and restarts.
* Add PG bus and M2 FE DRL material coverage; catalog totals 292 candidates / 944 materials.
* Map lighting for Steam 6.461.691.0 and Microsoft Store/Xbox app 3.461.691.0.
* Preserve vehicle controls and prior supported-build profiles.

## 1.3.0.1

* Add vehicle-control compatibility for Steam 6.461.691.0 and Xbox app 3.461.691.0.

## 1.3.0

* Provide panel, window, roof, detail, and keyboard/controller controls in Free Roam.


# TIDEBREAK: Sea & Sky

An original, offline naval tower-defense game for Android, built with Unity 6000.3.6f1. Art, effects, and audio are generated locally in C#; there are no downloaded or paid game assets.

## Current game

- Eight campaign operations across tropical, storm, night, volcanic, arctic, fog, and ash waters.
- Eight defenses with four upgrade levels, including an Elite perk.
- Fourteen hostile units across surface, air, and submerged domains, including three bosses.
- Airstrike, Tidal Surge, and Overdrive commander abilities.
- A movable allied flagship with grid pathfinding and kill-based levels.
- A permanent Fleet Tech Lab, Endless Survival, wave previews, early-wave bonuses, offline saves, and recovery from a damaged save file.
- Generated islands, ocean depth and wave shaders, original unit sprites, effects, sound effects, and menu and battle music.
- Campaign chart, briefings, guided First Contact tutorial, combat HUD, pause/results, Intel, and Settings screens.
- Clearer tower selection and status, protected touch controls, and original art for the defenses and allied flagship.

## Open and play in Unity

1. Open this project folder with Unity 6000.3.6f1 and wait for script compilation and asset import.
2. Open Assets/_Tidebreak/Scenes/Bootstrap.unity and press Play.
3. Choose Campaign, select an unlocked operation, read its briefing, then deploy.
4. Tap an anchor build site, inspect a defense's cost and coverage, then confirm construction. Select built defenses to inspect range, upgrade, change targeting priority, or sell them.
5. On flagship missions, tap MOVE FLAGSHIP, then tap open water. Use commander abilities and protect harbor integrity.

An empty Scene view outside Play mode is the Unity authoring scene, not the game screen. Use the Game view after pressing Play.

## Run validation and build the Android APK

This machine has Android Build Support but Unity's batch-mode license entitlement is unavailable. Use the GUI editor workflow:

1. In PowerShell at the project root, run: ./Tools/Unity.ps1 Build
2. Keep the Unity Editor open. The queued request runs the EditMode suite and builds only if all tests pass.
3. Follow Logs/EditorVerification.log. The upgraded APK is written to Builds/Android/Tidebreak-V2.apk. The original Tidebreak-v1.apk is kept separately.

For setup only, use ./Tools/Unity.ps1 Setup. To run tests without building, use ./Tools/Unity.ps1 Test. The script opens Unity in GUI mode; it does not use headless licensing. If Windows blocks .ps1 files, do not change the execution policy: enter Set-Content -LiteralPath Tools\verify-in-editor.trigger -Value build -NoNewline -Encoding ascii in PowerShell, then choose Assets > Refresh in Unity.

## Install on a phone

Copy Builds/Android/Tidebreak-V2.apk to the phone, open it, and allow your file manager to install apps from that source when Android prompts. For USB install, enable Developer options and USB debugging, accept the phone's computer authorization prompt, then run adb install -r Builds/Android/Tidebreak-V2.apk.

Package ID: com.tidebreak.seaandsky. The app runs offline. A USB device previously appeared as unauthorized, so direct ADB install requires the phone's approval first.

## Verification status

Core, Presentation, Editor, and Tests assemblies compile with Unity's bundled C# compiler. The Core simulation passed wave parsing, damage mitigation, sonar targeting, construction/refunds, and 1,867 sampled campaign sea-route points. Unity GUI EditMode tests and the Version 2 APK build passed; see Docs/TEST_REPORT.md and Logs/EditorVerification.log. Physical phone runtime testing remains separate.

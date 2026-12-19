# TIDEBREAK Version 2 progress

Updated: 2026-12-19

## First delivery implemented

- [x] Audit current mobile UX and document owner feedback.
- [x] Hide unavailable tower choices and add tower icons, costs, and target coverage to construction selection.
- [x] Make flagship movement an explicit mode.
- [x] Add a working cancel interaction for targeted abilities.
- [x] Show the current targeting priority instead of the vague AIM label.
- [x] State mission objective and core touch interactions in the briefing.
- [x] Clarify harbor integrity, credits, wave, and enemy count in the HUD.
- [x] Extend First Contact guidance through tower construction, the first wave, inspection, and an upgrade.
- [x] Keep the existing APK intact and configure a separate Version 2 APK filename.
- [x] Add original transparent art for all eight defense turrets and the allied flagship; connect it to the runtime sprite cache.
- [x] Fit the fixed-layout screens within Android safe areas and expand touch-hit tracking.
- [x] Reimport modified scripts in Unity, run EditMode tests, and build the Version 2 APK.
- [x] Fix the build-menu overlap, keep paused combat controls inactive, gate commander abilities by combat/cooldown state, and require a cannon before the first tutorial wave.
- [x] Correct tower range-ring sizing and avoid rebuilding cached procedural sprites or destroying imported texture assets.
- [x] Open First Contact closer to the entrance and recommended foundations; support drag/pinch zoom and keep the camera within the ocean.
- [x] Add a mission-bounds overview toggle, larger build pads and ship silhouettes, short vessel wakes, entrance markers, and the first-site gold pennant. Remove visible route lines.
- [x] Fix small-screen HUD wrapping, build-choice truncation, and campaign card mission-title clipping found during the phone review.
- [x] Install the updated APK on Samsung SM-S916N and inspect the First Contact battle view and build-site selection. A full combat/gesture pass and flagship review remain.

## Next milestones

1. Replace IMGUI menus with responsive mobile UI, device-sized readable type, and reliable touch targets.
2. Create an original, consistent art direction and replace procedural placeholder-like assets with production-quality environments, structures, units, and interface art.
3. Make the campaign chart, construction choices, upgrade panel, targeting, abilities, flagship movement, and tutorial understandable through contextual feedback.
4. Rework combat waves, tower roles, defeat feedback, and rewards based on human playtests.
5. Polish animation, audio, accessibility, save recovery, and Android performance.
6. Verify every mission and screen on-device. Record evidence and update known limitations honestly.

## Verification policy

Compilation and automated tests verify code behavior. They do not establish graphics quality, touch usability, campaign fairness, or enjoyable gameplay. Record those results only after observing the running game or a real phone playtest.

## Build handoff

- Version 2 APK: `Builds/Android/Tidebreak-V2.apk` (29,042,095 bytes; built 2026-12-19 15:28).
- Original install preserved: `Builds/Android/Tidebreak-v1.apk`.
- Unity EditMode: 17 passed, 0 failed; APK archive contains the Android manifest and ARM64 IL2CPP library.
- APK installed on Samsung SM-S916N; First Contact and construction-site selection were visible during the device review. The 15:28 update installed after the display went idle, so its final screen was not captured. Continue with a full combat and gesture review.

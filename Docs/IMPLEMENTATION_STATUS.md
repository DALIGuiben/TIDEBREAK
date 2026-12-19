# Implementation status

Updated: 2026-12-19

## Implemented

- Deterministic battle simulation with wave parsing, enemy movement and behavior, targeting by domain, armor, effects, damage, leaks, rewards, boss phases, commander abilities, and endless scaling.
- Eight campaign maps with sea and air routes, build sites, themes, weather, waves, briefing text, and mission health scaling.
- Eight towers, four levels per tower, target priorities, sell refunds, sonar detection, tech modifiers, and the movable flagship with A* routing and levels.
- Version 2 offline save data, v1 migration, validation, atomic replacement, and backup recovery.
- Procedural C# sprite painting for every unit, islands, UI glyphs, effects, and scenery. Animated ocean and additive shaders have a CPU/Sprites fallback.
- Synthesized offline sound effects and two music loops; pooled effects, damage/reward text, weather, aircraft flybys, and screen shake.
- Runtime title, campaign, tech, Intel, settings, mission briefing/tutorial, battle, pause, and results flows. The bootstrap component is created at runtime if the scene lacks it.
- Unity setup, campaign validation, GUI EditMode verification, and Android APK build menu commands.
- Version 2 usability pass: explicit flagship movement mode, reliable targeted-ability cancellation, visible tower priority, a two-step build choice with role/cost/coverage/range, clearer mission instructions and wave/status HUD, and First Contact guidance through the first upgrade.
- Version 2 visual pass started: original transparent art for the eight basic defenses and allied flagship loads at runtime; the screen layout scales inside the phone safe area and tracks more touch-blocking UI controls.
- Follow-up usability fixes: construction panel no longer overlaps the tutorial or action buttons, paused combat controls are not drawn as active, ability buttons show lock/readiness/cooldown state, and First Contact blocks wave launch until the player builds a cannon.
- Presentation fixes: firing-range rings match the authored ring sprite bounds, procedural sprites are only generated on cache misses, and cleanup preserves textures owned by imported art assets.
- Port Azure readability slice: the first battle opens close to the entrance and first foundations; pinch/wheel zoom and drag pan preserve the focus and stay inside the ocean; MAP fits mission bounds and restores the close view; larger construction pads and enemy hulls improve recognition; a gold bobbing pennant highlights the first build site; the harbor can be brought back into frame with an edge button; visible path lines are removed while enemy wakes remain.

## Verification completed in this workspace

- Unity 6000.3.6f1 bundled Roslyn compilation: Core, Presentation, Tests, Editor, and harness all compiled after the Version 2 touch layout changes.
- The headless Core harness passed parser, mitigation, sonar, construction/refund, 1,867 sampled campaign sea-route points, and the 17/20 three-star boundary checks.
- The Bootstrap component draws a top-down Scene view map preview; the Tidebreak menu has Focus Scene Preview and Play Game Preview commands.
- Unity GUI EditMode tests passed: 17 passed, 0 failed, 0 skipped, including authored art persistence across tower upgrades and ability availability during preparation/cooldown.
- Android development APK rebuilt at `Builds/Android/Tidebreak-V2.apk` (29,042,095 bytes, 2026-12-19 15:28); `Builds/Android/Tidebreak-v1.apk` preserves the previous install. The APK includes the Android manifest and ARM64 IL2CPP library, passed all 17 EditMode tests, and the final update installed on Samsung SM-S916N.

The phone displayed the First Contact map and opened the construction picker after a site tap. The final APK reinstall succeeded after the display went idle, so its final screen was not captured. This limited smoke check does not replace a full device playtest. Most of the world art remains procedural, and the full art, responsive UI, balance, and effects redesign is still ahead.

## Pending verification

- Verify pinch and pan, combat impacts, sound, save recovery, and campaign/play performance on the phone.
- A simple scripted tower-placement simulation won some missions and lost Silent Depths and Tidebreak even with maximum tech. That bot is not a reliable player model, but its result flags campaign balance for manual playtesting.

## Known polish work

The core game systems and UI flows exist, but the final visual and game-feel pass still needs human playtesting on a real aspect ratio and device. In particular, tune the tower economy against the campaign, confirm target sizes and contrast on smaller displays, and review each mission's difficulty curve. Do not treat a successful compile or the current simulation harness as a completed release test.

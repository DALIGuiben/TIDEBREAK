# TIDEBREAK Version 2 experience audit

Updated: 2026-12-19

## Owner feedback

The Android playtest found the graphics far below expectations. The gameplay, instructions, and interface were hard to understand, and the game did not feel user friendly. This is the leading product requirement for Version 2.

## Source review

- `GameBootstrap` currently combines scene creation, input, menus, tutorial state, combat presentation, and save handling.
- Player facing screens are drawn through one fixed 1280 by 720 IMGUI layout.
- The battle HUD compresses harbor health, credits, and wave status into one line.
- The construction panel included locked towers and offered little information to distinguish available choices.
- Empty-water taps moved the flagship automatically, which made movement easy to trigger by accident.
- Targeted ability mode had no working cancel interaction despite instructing players to tap again to cancel.
- The First Contact tutorial moved from building and calling a wave to a vague instruction, then ended before teaching upgrades.
- Tower targeting used the label `AIM` without showing the current priority.
- The mission briefing did not state the objective and touch controls explicitly.
- Current campaign simulation indicates balance needs human playtesting. Several later missions were not won by the simple scripted strategy.

## First implementation slice

- Separate harbor integrity and credits from wave status in the HUD.
- Explain the objective and basic touch interactions before deploying.
- Show only unlocked towers in the build panel, with an icon, cost, and target domains.
- Require the player to choose Move Flagship before tapping water to move it.
- Let players cancel targeted ability mode by tapping its selected ability again.
- Display the current tower targeting priority.
- Teach construction, starting the first wave, inspecting a defense, and upgrading it.
- Preserve the existing APK and give the Version 2 build a separate filename.
- Add original art in visible gameplay areas. Transparent art for all eight defense turrets and the allied flagship is now in the project; islands, environments, and enemy units still use procedural artwork.

## Remaining product work

The first slice does not complete the visual redesign. The project still needs a new art direction, production quality environment and unit art, responsive Canvas-based menus, campaign map, full tutorial, combat effects and animation pass, mission rebalance, accessibility review, performance profiling, and physical-device playtesting. Track these in `Docs/V2_PROGRESS.md`.

# Architecture

## Runtime flow

- Tidebreak.Core owns definitions, campaign data, navigation, battle simulation, and saves. The simulation exposes commands and an event queue, and advances only when Tick is called.
- Tidebreak.Presentation paints procedural canvases, converts them into cached sprites, synthesizes audio, manages combat effects, draws the world, and presents the touch-sized IMGUI screens.
- Tidebreak.Editor configures the scene and Android player, validates campaign routes, runs EditMode checks in the licensed GUI editor, and builds the APK.
- Tidebreak.Tests contains NUnit EditMode tests for parser input, mitigation, build and sell transactions, sonar, star ratings, save migration and recovery, and sea routes.

## Battle loop

GameBootstrap owns the screen state and user input. During a battle it advances Battle, drains Battle.events, synchronizes sprites and HUD state, and persists completed results. Battle stays independent from GameObjects and can be compiled into a small headless simulation harness.

Enemy routes use Catmull-Rom control points. Sea route validation samples the complete curve at short intervals. The flagship uses grid A* over navigable water. Combat targeting checks surface, air, and submerged domains separately; sonar reveals submarines and Torpedo Bays detect them directly.

## Art, effects, and audio

Painter.cs and ArtUnits.cs create original vector-like SDF illustrations in pixel buffers. ArtMisc.cs paints effects, scenery, and interface glyphs. ArtCache.cs builds and caches Unity sprites and textures at runtime. Resources contains the animated ocean shader and additive shader; the ocean falls back to a flat sprite if its shader is unsupported.

Fx.cs uses pooled SpriteRenderers and LineRenderers rather than Unity's particle module. Audio.cs synthesizes clips off the main thread, creates Unity AudioClips on the main thread, and uses a source pool. Neither system downloads content.

## Persistence

SaveService stores versioned JSON under Application.persistentDataPath. It clamps progression and settings, migrates the v1 campaign field, and attempts the backup after a corrupt primary file. Progress is written on result, pause, focus loss, and application pause.

## Editor build

ProjectTools configures the Bootstrap scene and Android player settings, validates the campaign, and builds Builds/Android/Tidebreak-V2.apk. Batch mode lacks a Unity editor entitlement on this machine, so Tools/Unity.ps1 queues requests for the GUI editor instead.

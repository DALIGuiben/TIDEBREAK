# TIDEBREAK · Make the first battle readable

**Design proposal for Android · First Contact, Port Azure**

## Implemented readability slice — 2026-12-19

- Battle opens at a close camera scale. Touch and mouse can pan; two-finger pinch and mouse wheel zoom around the pointer. The camera stays within the ocean bounds, and camera shake is applied after the selected framing.
- The MAP control fits the active sea and air lanes, all build sites, the harbor and island bounds for the current mission, then restores the player's previous close framing.
- The rendered route lines and route chevrons are absent from the battle map. Enemy entrances, vessel silhouettes, short wakes, island shorelines and distinct land/water foundations identify the play space.
- Foundations are larger and easier to tap. The first recommended site has a gold pennant that bobs until the player constructs its first defense. Enemy presentation scale is independent of the simulation size used for combat.
- An off-screen Port Azure edge button returns the camera to the harbor without changing the zoom.

This is an initial readability slice, not the full plan below. It has been compiled, exercised by EditMode tests and packaged into an APK; the new framing, art scale and touch behavior still need a phone playtest before the acceptance targets below can be considered met.

The first playable milestone covers one harbor, one attacking fleet and two defenses. A player should be able to point to the harbor, pick a useful gun position, see a ship take a hit and decide where to spend the remaining credits. Use that experience to set the scale and art direction for the other seven missions.

## What the recording shows

I reviewed the supplied 63-second landscape recording at 2340 × 1080, including the opening, construction sequences and both zoom levels. The following are observations of the reference. The naval designs in the last column are proposals for TIDEBREAK.

| Time | What makes the action clear | Application to Port Azure |
| --- | --- | --- |
| 0:06–0:17 | The mission selection opens into a recognizable piece of terrain. | Preview the actual harbor and its west entrance on the campaign chart. Reuse the same view when deploying. |
| 0:20–0:26 | Illustrated examples explain the destination, a construction site and the jobs of the units. | Teach those elements directly in the harbor as the player touches them. Allow returning players to skip guidance. |
| 0:27–0:30 | One callout identifies a specific open plot. Choices and prices appear at the plot. | Fly a gold work pennant over one coastal foundation. Open a compact fan of choices beside it. |
| 0:31–0:34 | A preview, visible construction and a wave marker connect the purchase to a place and a threat. | Raise a gun from the foundation. Put the five-skiff warning at the west channel entrance. |
| 0:34–0:38 | Terrain enlarges about **1.64×** while the HUD stays fixed. The close view also pans. | Open on the first engagement at about 1.6×. Keep a one-tap overview available throughout. |
| 0:40–0:47 | The selected position, preview building, coverage area, cost and role are visible together. | Show the actual turret in place, how much navigable water it covers and one plain-language purpose before spending. |
| 0:48–1:03 | Short hits stand out against quieter terrain. The view pulls back around 0:52 and closes in again near 1:02. | Make wake, turret movement and impact explain the fight even with damage numbers disabled. |

Zoom was estimated by matching stationary terrain features at 0:34 and 0:36. The match from 0:34 to 0:52 returns to approximately 1.00×. The clip shows a change of view, but does not establish when the game itself controls the camera. TIDEBREAK should give control back to the player after the opening.

## Baseline issues in the build from the review

- **Scale.** The camera shows 19.2 world units vertically. At 1080 pixels high this gives 56.25 pixels per world unit. A Raider uses 0.9 × 0.66 units, a Swarm Dart 0.6 × 0.66 and an empty anchor 0.38. The code gives estimated sprite boxes of only **33, 22 and 21 pixels** before transparent padding. Zoom alone would leave the anchor at about 34 pixels.
- **Timing.** First Contact offers ten sites. A new player can obey the cannon instruction and still wait most of half a minute for action. Sampling the existing sea lane against a 3.6-unit cannon radius gives first contact near **2.4 seconds** at site 1 and **24.9 seconds** at site 10. These estimates assume a Raider moving at 1.25 units per second from distance −0.4 on the centerline. Lateral offsets, firing and projectile travel change the actual hit time.
- **Terrain.** The battle draws complete sea and air lines, including air on a surface-only opening. Chevrons disappear when fighting begins, but the lines remain. The visible islands and navigation use different coastline formulas. The depth texture spans 32 × 18 world units while the ocean renderer scales with screen aspect. A player cannot reliably use the shoreline as a guide until those agree.
- **Construction.** The selected site can be on the left while the choice panel always opens on the right. A site under that panel can disappear. The current opening limits the first purchase to a cannon and still makes the player go through the full picker. The weapon name, role, coverage and confirmation compete for space.
- **Consistency.** Intel can cache a 96-pixel enemy texture under the same key as the 128-pixel battle version. At a fixed 128 pixels per unit, a type loaded in Intel first can be 25% smaller in battle. Turrets also reuse the same authored sprite at every level. Tint alone gives little evidence that an upgrade changed the weapon.

## The opening, from the player's seat

1. **Recognize the destination.** Show the whole bay briefly. A white lighthouse sweeps over blue dock roofs. A small shield reads **Port Azure · 20**. A red signal buoy answers from the west. A tap skips the opening. Reduced motion cuts directly to the first battery.
2. **Make one good placement obvious.** Settle on the western headland with the incoming water, the first two foundations and room to see the turn. Keep the harbor shield at the right edge when the town leaves the frame. One gold pennant and **Build here** point to the first foundation. Keep other sites quieter and usable.
3. **Show the purchase before charging.** The first tap previews a Coastal Cannon on that foundation with a translucent range disc, a heavy barrel aimed into the channel and **Hits surface ships**. The confirmation reads **Build cannon · 100**. Cancel spends nothing. The normal starting balance changes from 260 to 160 only after confirmation. Returning players can skip directly to normal construction.
4. **Show cause and effect.** A short lift, latch and barrel turn confirm construction. Replace the construction hint with **5 Raider Skiffs · Start wave** anchored at the entry. Each hull brings its own wake. The cannon tracks, recoils and leaves a splash at the hit. Keep the first target and gun in frame. No camera takeover after the player moves it.
5. **Give the player a real second decision.** When the first volley shows what a cannon does, suggest **Gatling · 85** at the next bend for fast boats or **Upgrade · 90** on the cannon for heavier shells. The remaining 160 credits can pay for either option. A player who wants both will need 15 more credits from combat. Before wave 3, introduce the swarm with a small silhouette and a rapid-fire hint. Let either purchase complete this tutorial step.

## Camera and size budget

Start with the following at the recording's aspect ratio. Check all sizes on actual hardware. Measure the visible hull or platform, excluding wake, selection ring and transparent margin.

| Element | Proposed size at 1080 high in battle | Purpose |
| --- | ---: | --- |
| Swarm Dart | 48–60 px long | Distinct pointed bow even in a pack |
| Raider Skiff | 80–96 px long | Clear bow, cabin and stern at normal speed |
| Frigate | 118–145 px long | Broad silhouette with two weapon stations |
| Allied flagship from mission 2 | 150–180 px long | White outriggers, navy deck and a gold command pennant |
| Unoccupied foundation | 96–112 px wide | Solid deck, open socket and bright plus |
| Completed defense | 112–138 px wide | Base and barrel read separately |

Scale these targets with viewport height. At 720 high a Raider should still be roughly 53–64 pixels long. Give every primary control at least 64 reference pixels of touch area at 720 high, verify physical size on phones and resolve nearby site hits by closest screen distance. Keep HUD text and tap targets independent of world zoom.

- **Overview** fits the active entrances, harbor and relevant pads inside the unobstructed safe area. Compute from bounds per mission and aspect ratio. Fit the entry even on 16:9, where the current west spawn at x = −18 starts off screen.
- **Battle** starts near orthographic size 6.0 versus today's 9.6. For Port Azure try center (−7, 0.9) on the recording's wide screen. On narrower devices bias toward the entry and reserve margins for edge indicators. A two-finger pinch keeps the water under its midpoint fixed. One-finger drag pans. Allow inspection down to size 4.8. A compass toggles overview and the last player framing.
- **Touch** resolves a tap on release after ruling out a drag or pinch. A second finger cancels any pending tap. A gesture beginning on the HUD stays with it. Never place a building, move the flagship or spend an airstrike as a side effect of panning. Apply shake after calculating the camera pose. Preserve the view through pause.
- **Off-screen threats** use one compact bearing per active entrance, plus the harbor shield. Tap a warning to inspect it. Group overlapping warnings. Never disclose the position of an undetected submarine. Leave a manually framed view alone.
- **Keep combat stable.** Give each unit a separate presentation footprint. Do not enlarge the simulation size field, which also participates in splash damage. Check densely spaced swarms, bosses at bends and hull clearance from islands before changing any balance values.

## Art direction for Port Azure

Build an illustrated tropical harbor with the look of a miniature naval diorama. Keep top-down aiming. Give stationary objects a visible front face, a consistent light from the upper left and short shadows into the water. Use original local art and the existing painter, sprite and shader pipeline.

**Make the water carry the route.** Compose a broad opening between reefs, a recognizable headland for the first gun and a sheltered inner port. Use opaque warm cliff faces, broken pale sand, turquoise shelves and a broad calm blue basin. Group palms, boathouses, rope coils and fishing boats away from the fighting water. The basin must be wide enough for a formation and should vary independently of the underlying spline. Avoid a narrow dark ribbon that recreates the exact path.

**Separate direction from position.** During preparation show a signal buoy at each active entrance and a brief patch of advancing ripples just inside it. During combat only moving ships leave short fading V wakes. Keep route curves available in the editor for designers. On an air wave, show a plane silhouette and bearing at the edge. No sky line across the sea. Use an expanding sonar echo for detection and keep hidden contacts hidden.

**Give each side a silhouette.** Raiders have a vermilion bow, dark hull, pale cabin and bright stern wash. Swarm craft are short, swept darts. Frigates are wide and plated. Friendly batteries have ivory armor, navy shadows and brass fittings. Make a land socket a cut stone emplacement and a sea socket a moored pontoon. Both share one gold plus. Reserve pulsing for the single suggested action.

**Show upgrades at a glance.** For the cannon, step from a single open gun to an armored housing, reinforced breech and finally twin barrels that match the elite volley. Give the Gatling a visibly rotating barrel cluster and a short tracer burst. Keep muzzle direction, recoil and impact aligned. A hit briefly exposes lost health. A sinking ship lists, loses its wake and leaves foam. Keep rewards short and clear of the next target.

## Build interaction and HUD

- Keep shield, credits and wave in one compact corner group, with speed and pause opposite. Anchor unlocked abilities to the lower safe edge. Hide unavailable abilities in First Contact. Remove the full-width battle bars and the repeated enemy count. Only say **Wave clear** when the corresponding enemies are gone. A countdown for the next wave can coexist with ships still at sea.
- In regular play, tap a foundation for up to four large choices beside it. Start with the two unlocked weapons. Once more are unlocked, split by combat role with a visible way to reach every option. Put the likely counter first. Flip the fan inward at edges and use a short bottom tray if it would cover the foundation or the channel.
- Selecting a choice previews the actual defense on the pad and shows its price, target icons and one job. Display effective range, including fog penalties and the Mortar's inner blind zone. Say **Covers the bend** or **No surface ships in reach** only when supported by sampled coverage for the incoming wave. Keep exact trajectories hidden.
- Open upgrades on the same spot. Show the current and next model, the cost and the change that matters, such as **34 → 56 damage**. Keep priority secondary and confirm selling. Show missing credits numerically and allow inspection of unaffordable weapons.

## Delivery order

| Phase | Work in Unity | Exit check |
| --- | --- | --- |
| 1 · Readability | Extract camera and gesture handling from `GameBootstrap.cs`. Fix `ArtCache.cs` sizing, normalize sprite bounds and separate render scale from simulation. Add overview and bearings. | Capture the same opening at 16:9 and 19.5:9, directly and after Intel. A Raider has the same size either way. Dragging or pinching never triggers a command. |
| 2 · Port Azure | In `Maps.cs`, `ArtCache.cs` and `TidebreakOcean.shader`, use the same shoreline and world coordinates for land, shallow depth, foam and navigation. Replace rendered lanes with headlands, entry buoys and wakes. Use `ArtUnits.cs`, `ArtMisc.cs` and `Fx.cs` for the first three enemies, two batteries and harbor art. | With overlays hidden, viewers can still point out the entrance and destination. No hull cuts land at the turn. Shots and impacts can be followed at 1×. |
| 3 · First purchase | Separate the battle HUD, anchored picker and tutorial from `GameBootstrap.cs`. Use actual costs, unlocked defenses and wave groups. Track guidance independently from whether the mission briefing was seen. | Spend 100 exactly once, cancel for free, then choose either purchase. Check the first and last site, insufficient funds, sell, replay and pause. |
| 4 · Phone review | Record preparation, first impact, first upgrade, swarm and frigate on a real Android phone. Check the same footage at native size with sound off. Profile the busiest wave and reduce foam, particles and scenery first if frame time rises. | At least four of five first-time players can identify the port and first site within five seconds, build and start within 15 seconds without coaching, and explain what hit the first ship. Target the first visible hit within four seconds from launch at the suggested site. |
| 5 · Campaign expansion | Extend the proven scale and art rules to the flagship, air, sonar, split entrances, weather and bosses. Replace the campaign grid with a chart that previews each actual harbor. | Review each mission's approach, warning and counter on a phone. Check dense waves at 2× and aim for stable 60 fps on the agreed target device. |

The first review deliverable should be a short phone recording of **First Contact**, from the initial harbor view through the second spending decision. Use that recording to judge visibility, timing and touch accuracy before producing the rest of the campaign art. These acceptance targets have not been playtested.

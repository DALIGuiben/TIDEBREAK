# Balance and playtest notes

## Configured rules

- Integrity thresholds: 85 percent for three stars, 50 percent for two stars, and any surviving integrity for one star.
- Tower selling returns 70 percent of total investment, rounded down.
- Early-wave income grows with the remaining call timer.
- Armor reduces kinetic damage fully, explosive damage by half its armor value, and energy damage ignores armor.
- Tech ranks increase starting credits, integrity, damage, fire rate, kill rewards, or commander cooldown efficiency.

Tower and enemy statistics are centralized in Assets/_Tidebreak/Scripts/Core/Defs.cs. Mission credits, integrity, weather, routes, health scaling, and wave groups are in Assets/_Tidebreak/Scripts/Core/Maps.cs.

## Automated simulation

The current smoke-test bot builds in site order, upgrades affordable towers in site order, calls waves as soon as possible, and spends ready abilities immediately. It is deliberately simple and does not select optimal towers, targeting priorities, or flagship positions.

Latest recorded maximum-tech run: First Contact, Narrow Straits, and Storm Front won at three stars; Silent Depths and Tidebreak were lost; Twin Channels won at one star; Iron Tide won at three stars; Skyfall won at two stars. Treat these results as a warning to playtest placement, submarine handling, credits, and boss health. Do not rebalance from this bot alone.

## Next balancing pass

Use deliberate defense composition for each domain, upgrade or relocate towers based on lane coverage, and place the flagship along threat paths. Test the first five missions without technology, then test Iron Tide and Tidebreak with earned technology. Record lives, credits, leaks, failed waves, and the upgrades used. Repeat at 1x and 2x speed and on the phone screen.

No claim of final balance or difficulty fairness is made until those runs are completed.

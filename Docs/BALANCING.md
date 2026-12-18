# Initial balance hypotheses

| Item | Values |
|---|---|
| Credits / integrity | 300 / 20 |
| Cannon | 100 credits, 25 damage, 1.1 seconds, 3.4 range |
| Repeater | 110 credits, 8 damage, 0.28 seconds, 2.8 range |
| Raider | 65 HP, 0.85 speed, 12 reward |
| Swarm boat | 38 HP, 1.3 speed, 8 reward |
| Frigate | 210 HP, 0.55 speed, 30% armor, 28 reward |
| Upgrade | 80% of base cost times current level |
| Damage scaling | +65% of base per level |
| Range scaling | +0.3 per level |
| Sell | Floor of 65% total investment |
| Waves | 6, 12, 12, 6, 24, 14 enemies |

These values have not been playtested. After setup, edit the FirstContact ScriptableObject in `Assets/_Tidebreak/Data`. Editor setup preserves existing definitions. Defaults originate in ProjectTools.cs. Selling, armor and level scaling currently live in Battle.cs and should migrate to configuration as the larger game is implemented.

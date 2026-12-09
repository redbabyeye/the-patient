# The Patient — gameplay stability update

This update changes the **existing game** only. The three build scenes (MainMenu, SampleScene, Level2) are intentionally unchanged. Unity editor version: 2021.3.1f1.

## Implemented
- Flashlight: clamp charge, prevent activation with empty battery, prevent wasting a battery when fully charged, subtle low-charge flicker, safe optional audio/UI references.
- Pickups: prevent double collection and let pickup audio continue after the object is destroyed.
- Inventory: single persistent instance, scene callback cleanup, reset when returning to the main menu or restarting the first gameplay scene, centralized key consumption.
- Locked doors: must aim at the actual door collider and be in range to spend a key; hints correctly clear.
- Enemy: clear patrol points each state entry, safe navigation/target checks, line of sight blocked by solid obstacles beyond hearing range, short pursuit of last known player position, attack range hysteresis, defensive kill trigger.
- Scene transitions, win/death UI and menu: input/distance checks, reset timescale and inventory where appropriate, avoid repeated game-over handling.

## Important Unity QA — not yet executed
This patch was reviewed statically. It has NOT been play-tested inside Unity or built into a standalone executable.

Open the project in Unity 2021.3.1f1, then verify:
1. MainMenu -> SampleScene -> Level2 -> win screen -> MainMenu; no exceptions in Console.
2. Collect keys; open one locked door while looking directly at it; look away and test that E/Interact no longer opens the door; check key UI and remaining key count.
3. Pick up batteries; toggle flashlight at empty charge; reload at full charge and at low charge; verify light intensity and UI.
4. Trigger enemy behind a wall vs unobstructed; verify near-range hearing, patrol, chase, losing sight, and death.
5. Die in each gameplay scene, restart and verify keys, input, cursor and movement; restart from menu after victory.
6. Confirm all existing inspector references remain assigned and there are no missing scripts or missing tag/axis errors.
7. Test builds at several quality settings; observe frame rate while the enemy patrols.

## Tuning
- FlashlightAdvanced: `drainPerSecond`, `batteryRestore`, `lowChargeThreshold`, `lowChargeFlicker`.
- Enemy perception: `FieldOfView`, `HearingRange`, chase/search constants in animator state behaviours.

## Known constraints
The existing gameplay uses Unity's legacy Input Manager (`flashlight`, `reload`, `Interact`) and existing scene/prefab references. No new scenes, new story, new levels, or scene-bound UI prefabs were introduced. The enemy's near-range hearing is intentionally obstacle-independent. Additional visual polish and audio mix require running Unity to inspect the actual environments.

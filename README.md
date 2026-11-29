# SoulBound

A 2D action platformer featuring a slime protagonist, two levels, a boss encounter, and a shop. The player controller implements jumps, melee attacks, damage feedback and unlockable movement abilities.

## Open in Unity

1. Install Unity Hub and Unity Editor **6000.2.8f1**, as pinned in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
2. Clone the repository and add its root folder as a project in Unity Hub.
3. Open the project and allow Unity to import assets and resolve [package dependencies](Packages/manifest.json).
4. Open **Landing** from [Assets/Scenes](Assets/Scenes) and enter Play mode.

## Gameplay and controls

Use the landing screen for a full playthrough. The controller reads Unity's `Horizontal` axis plus `Jump`, `Fire1` (attack) and `Fire2` (dash). Dash depends on the ability being unlocked. See [InputManager.asset](ProjectSettings/InputManager.asset) for bindings and [PlayerController.cs](Assets/Scripts/PlayerController.cs) for cooldowns and damage behavior.

## Project layout

- [Assets/Scenes](Assets/Scenes) contains Landing, Level 1, Level 2, Finale, Shop and Death Menu.
- [Assets/Scripts](Assets/Scripts) contains player controls, portal gates, wisp spawning, soul and shop management, death handling and boss logic.
- To tune gameplay, inspect the player and manager components in the scene Inspector. Check the player's attack point, enemy layer and manager objects when previewing a level directly.

## Build

Open **File → Build Profiles**, select an installed platform module, and check the scene list before building. Use the start scene above for an end-to-end playthrough.

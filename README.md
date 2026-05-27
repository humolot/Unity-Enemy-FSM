# AZE Horror Enemy AI — Documentation

![AZE Horror Enemy AI](https://gbxstudios.com/assets/enemyai/Enemy.png)

---

## Overview

A complete enemy AI system for horror games in Unity, featuring:

- Waypoint-based patrolling
- Line of Sight (field of view + hearing)
- NavMesh-driven chase behaviour
- Safe zones
- Electric zones (the only way to defeat the enemy)
- Ambush repositioning when the enemy gets stuck
- Spawn / deactivation / respawn cycle
- Footstep, idle, chase, attack, and stun audio
- Inspector Unity Events for every interaction
- Public API for external spawning
- Auto-Setup via the Unity Editor menu

---

## Preview

<video width="100%" controls>
  <source src="https://gbxstudios.com/assets/enemyai/video.mp4" type="video/mp4">
  Your browser does not support the video tag.
</video>

---

## Included Files

| File | Description |
|---|---|
| `EnemyAI.cs` | Main enemy brain (state machine, detection, combat) |
| `WaypointSystem.cs` | Waypoint system with Editor gizmos |
| `SafeZone.cs` | Safe zone — enemy ignores the player at distance |
| `ElectricZone.cs` | Electric zone — the only way to defeat the enemy |
| `DeathSceneLoader.cs` | Listens to `OnPlayerDied` and loads the death scene |
| `Editor/EnemyAutoSetup.cs` | Auto-setup menu in the Unity Editor |
| `Editor/WaypointSystemEditor.cs` | Custom Inspector for the waypoint system |

---

## Quick Setup (Auto-Setup)

![Editor Menu — AZE > Horror Enemy](https://gbxstudios.com/assets/enemyai/A4.png)

1. In Unity, go to the menu: **AZE > Horror Enemy > Setup Enemy in Scene**
2. With the enemy GameObject selected (or no selection to create a new one), click the menu item
3. The script automatically configures: NavMeshAgent, Animator, AudioSource, CapsuleCollider, Rigidbody, EnemyAI, and WaypointSystem

### After Auto-Setup, do manually:

- **Animator Controller**: Create an Animator with two parameters:
  - `Speed` (Float) — controlled automatically (0 = stopped, 1 = running)
  - `ActionState` (Int) — mapped as follows:
    - 0 = None, 1 = Idle, 2 = Walk, 3 = Run, 4 = Attack, 5 = Hit, 6 = Death, 7 = ClampL, 8 = ClampR, 9 = Back
- **Player Layer Mask**: in the EnemyAI Inspector, set `Player Mask` to your player's layer
- **Obstruction Layer Mask**: set `Obstruction Mask` to the layers of walls and solid objects
- **Audio Clips**: drag audio clips into the `Footstep Clips`, `Idle Clips`, `Chase Clips`, `Attack Clips`, and `Stunned Clips` fields
- **Waypoints**: move the waypoint Transforms to the desired patrol positions

---

## Waypoint System

![Waypoint System in Scene](https://gbxstudios.com/assets/enemyai/A1.png)

Each waypoint in the `WaypointSystem` has the following options:

| Field | Description |
|---|---|
| `Point` | Waypoint Transform in the scene |
| `Wait Time` | Seconds the enemy waits upon arrival (0 = no wait) |
| `Label` | Name displayed on the scene Gizmo |
| `Disable Here` | If enabled, the enemy disappears upon arrival |
| `Disable Duration` | Seconds the enemy stays deactivated (default: 120 s = 2 min) |
| `Is Ambush Point` | Marks this as a preferred repositioning point |

---

## Creating a Safe Zone

1. Menu: **AZE > Horror Enemy > Create Safe Zone**
2. Position the GameObject in the scene
3. Adjust the BoxCollider size in the Inspector
4. The enemy will ignore the player inside this zone if the distance is greater than `Safe Zone Ignore Distance` (default: 5 m)

---

## Creating an Electric Zone

1. Menu: **AZE > Horror Enemy > Create Electric Zone**
2. Position in the scene (trap, generator, etc.)
3. Assign `Electric SFX` and `Electric Effect` (ParticleSystem) in the Inspector
4. When the enemy enters, `ApplyElectricDamage()` is called automatically

---

## Enemy Lifecycle

```
Disabled → Patrolling → Investigating → Chasing → Attacking
                ↑              ↓
          (loses player)  (sees player)
                        ↓ (electricity)
                       Stunned → Disabled
                                    ↓ (after respawnCooldown seconds)
                                 Patrolling
```

---

## Public API

```csharp
// Spawn the enemy at a position and start chasing the player
enemyAI.SpawnAt(transform.position);

// Apply electric damage (stun + respawn cycle)
enemyAI.ApplyElectricDamage();

// Notify that the player entered or left a safe zone
enemyAI.SetPlayerInSafeZone(true);
enemyAI.SetPlayerInSafeZone(false);

// Force the enemy back to patrol immediately
enemyAI.ForceReturnToPatrol();

// Read-only state access
EnemyState state   = enemyAI.CurrentState;
bool       visible = enemyAI.PlayerVisible;
float      health  = enemyAI.HealthPercent;
```

---

## Unity Events Available in the Inspector

![Unity Events Inspector](https://gbxstudios.com/assets/enemyai/A2.png)

| Event | When it fires |
|---|---|
| `OnEnemySpawned` | Enemy appears or reappears in the scene |
| `OnEnemyStartedChasing` | Enemy began chasing the player |
| `OnEnemyLostPlayer` | Enemy lost sight of the player |
| `OnEnemyAttacked` | Enemy performed an attack |
| `OnEnemyStunned` | Enemy was hit by electricity |
| `OnEnemyRecovered` | Enemy recovered after stun |
| `OnEnemyDisabled` | Enemy deactivated (waypoint or stun) |
| `OnStateChanged` | Any state change (receives `EnemyState`) |
| `OnEnemyHealthChanged` | Health changed (receives `current, max`) |

---

## Key Inspector Settings

![EnemyAI Inspector — Main Settings](https://gbxstudios.com/assets/enemyai/A3.png)

### Detection
| Field | Description |
|---|---|
| `Sight Range` | Maximum vision distance (metres) |
| `Sight Angle` | Horizontal field-of-view angle (degrees) |
| `Hearing Range` | Hearing distance (passes through walls) |
| `Eye Offset` | Enemy eye position (adjust to the correct model height) |

### Spawn Settings
| Field | Description |
|---|---|
| `Start Active` | If enabled, the enemy starts patrolling immediately instead of disabled |

### Respawn / Ambush
| Field | Description |
|---|---|
| `Respawn Cooldown` | Time deactivated after being hit by electricity (default: 120 s) |
| `Recover Duration` | Time on the ground before disappearing (default: 6 s) |
| `Respawn Min Dist From Player` | Minimum distance from the player on respawn |
| `Min Disappear Distance` | Minimum distance required for the enemy to teleport/disappear |

### Safe Zone
| Field | Description |
|---|---|
| `Safe Zone Ignore Distance` | If the player is CLOSER than this value inside the safe zone, the enemy attacks anyway (default: 5 m) |

---

## Anti-Stuck & Auto-Repositioning

If the enemy does not move more than **0.4 m** in **3 seconds** on **2 consecutive checks**, it teleports to:

1. The marked ambush point farthest from the player
2. If none exists, a waypoint at least `Respawn Min Dist From Player` away
3. If none exists, a random position on the NavMesh

Additionally, if the enemy remains **idle for more than 5 seconds** while patrolling (e.g. stuck on geometry), it automatically reroutes to the **nearest waypoint**.

---

## Death Scene

1. Add `DeathSceneLoader.cs` to any GameObject in the scene
2. Set `Death Scene Name` to the exact scene name (must be included in **File > Build Settings**)
3. Adjust `Death Delay` if you want a pause before loading

---

## Compatibility

- Unity **2022.3 LTS** or later
- Requires the **AI Navigation** package (NavMesh)

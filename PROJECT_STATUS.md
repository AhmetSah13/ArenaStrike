# Project status

## Phase 1: Core gameplay (done, 2026-12-14)

- Arena with cover, jumpable platforms and physics crates
- Rigidbody FPS controller, Input System
- Rifle and shotgun (hitscan, reload, ScriptableObject config)
- Health, damage, death, respawn, kills/deaths
- Three NavMesh bots with a Patrol / Chase / Attack state machine
- HUD: health, ammo, score, crosshair, hit marker

Verification: 11 EditMode and 3 PlayMode tests pass in the Editor.

## Not verified

- Game feel with a real mouse and keyboard (tests use simulated devices).
- Gamepad bindings.
- Standalone player build (out of scope for this phase).

## Known limitations

- Bots track a single target (the local player) and do not jump onto platforms.
- No audio, animation or muzzle effects.
- Recompiling scripts while in Play Mode breaks runtime state; restart Play Mode.

## Out of scope (later phases)

Multiplayer, visual polish, builds.

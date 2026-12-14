# Project status

## Phase 1: Core gameplay (done)

Arena, Rigidbody FPS controller, rifle and shotgun, health and respawn, NavMesh bots, HUD.

## Phase 2: Multiplayer and polish (done, 2026-12-14)

- NGO + Unity Transport, two-player host/client over direct IP
- Server-authoritative combat, score and match clock; host-run bots
- Host/Join menu, timed match, result screen, rematch and leave
- Muzzle flash, pooled tracers and impacts, weapon sounds, post-processing

## Verification

- 16 EditMode and 5 PlayMode tests passed. Two small fixes came after that run (a null check in
  `EffectsPool`, a launch-only guard for command-line arguments); they compile, tests not re-run.
- Editor host + Windows development build client on one machine, over its LAN address:
  connect, movement, shooting, damage, death, score, respawn, match end and result screen matched on
  both; a third player was not admitted; leave, rejoin and host shutdown worked.

## Not verified

- Two separate machines, a firewall, or latency and packet loss.
- Game feel, sound and effects quality by ear and eye; gamepad bindings.
- The `-host` / `-join` fix in a player build.

## Known issues

- After a client presses Leave, the menu shows the raw transport message
  (`[Disconnect Event]... TransportShutdown`) instead of friendly text.
- The `Builds/` folder (not committed) holds the development build used for verification. It
  predates the command-line fix, so with `-join` it reconnects after leaving. It also includes the
  Unity Pipeline runtime server, which lets local tools run code in it: do not share it.
- Remote players do not show where they aim vertically.
- Unity 6.7 analyzer warnings (UAL0010/0013) about static fields; domain reload is disabled and the
  statics are cleared on despawn or destroy.
- NGO 3 pulls in Netcode for Entities and Entities. The scene disables their automatic bootstrap.
- Bots do not jump onto platforms. No animation.
- Recompiling while in Play Mode breaks runtime state; restart Play Mode.

## Out of scope

Relay, matchmaking, dedicated server, lag compensation, client prediction.

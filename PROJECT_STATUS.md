# Project status

## Phase 1: Core gameplay (done)

Arena, Rigidbody FPS controller, rifle and shotgun, health and respawn, NavMesh bots, HUD.

## Phase 2: Multiplayer and polish (done, 2026-12-14)

- NGO + Unity Transport, two-player host/client over direct IP
- Server-authoritative combat, score and match clock; host-run bots
- Host/Join menu, timed match, result screen, rematch and leave
- Muzzle flash, pooled tracers and impacts, weapon sounds, post-processing

## Phase 3: Release v1.0.0 (done, 2026-12-14)

- Windows x64 release build without the Pipeline package, published as a ZIP on GitHub Releases
- README with screenshots, MIT license, third-party notices

## Verification

- 16 EditMode and 5 PlayMode tests passed.
- Release build, one machine: launch, menu, host, movement, shooting, bot kills, damage, `-join
  127.0.0.1` from a second instance, two-player HUD and result screen. No exceptions in the logs.
- Phase 2 (development build, over the LAN address of the same machine): death, score, respawn,
  third player rejected, leave, rejoin and host shutdown.

## Not verified

- Two separate machines, a firewall, or latency and packet loss.
- Game feel, sound and effects quality by ear and eye; gamepad bindings.

## Known issues

- After a client presses Leave, the menu shows the raw transport message
  (`[Disconnect Event]... TransportShutdown`) instead of friendly text.
- Older development builds in the local `Builds/` folder include the Pipeline runtime server: do not
  share them.
- Remove `com.unity.pipeline` from `Packages/manifest.json` before building for distribution, or its
  attributes assembly ends up in the player.
- Remote players do not show where they aim vertically.
- Unity 6.7 analyzer warnings (UAL0010/0013) about static fields; domain reload is disabled and the
  statics are cleared on despawn or destroy.
- NGO 3 pulls in Netcode for Entities and Entities. The scene disables their automatic bootstrap.
- Bots do not jump onto platforms. No animation.
- Recompiling while in Play Mode breaks runtime state; restart Play Mode.

## Out of scope

Relay, matchmaking, dedicated server, lag compensation, client prediction.

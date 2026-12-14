# ArenaStrike

A small first-person arena shooter built as a Unity portfolio project: a two-player deathmatch over
direct IP, with host-run bots, two raycast weapons and a timed match.

- Unity **6000.7.0f1** (6.7 LTS), URP, Input System, AI Navigation
- Netcode for GameObjects 3.3 with Unity Transport
- Target platform: Windows

## Run

1. Open the folder in Unity 6000.7.0f1.
2. Open `Assets/ArenaStrike/Scenes/Arena.unity` and press Play.
3. **Host Game** to play (alone against bots, or wait for a second player).

To play with two people, make a build (File > Build Profiles, Windows). The other player enters the
host's IP address and presses **Join**. The host listens on UDP port **7777**; allow it in the
firewall. Internet play needs port forwarding, as there is no relay.

`ArenaStrike.exe -host` or `-join <ip>` skips the menu.

## Controls

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Look | Mouse | Right stick |
| Jump | Space | A |
| Fire | Left mouse | Right trigger |
| Reload | R | X |
| Rifle / Shotgun | 1 / 2 | D-pad left / right |
| Pause, leave match | Esc (click to resume) | |

## Networking

The host is the server. Two players at most.

| State | Writer | How it travels |
|---|---|---|
| Player movement | Owning client | `NetworkTransform` (owner authority) |
| Fire, reload, weapon switch | Client requests, server decides | `Rpc(SendTo.Server)` |
| Health, ammo, score, match clock | Server | `NetworkVariable` |
| Respawn position | Server | `Rpc(SendTo.Owner)` |
| Shot effects, hit marker | Server | `Rpc` |
| Bots, physics crates | Server | `NetworkTransform` |

Hit detection runs on the server. It rejects shots that start away from the shooter and enforces the
fire rate. Movement is trusted to the client, which keeps it responsive without prediction but is
not cheat-safe. There is no lag compensation, so shots at moving targets can miss on high ping.

The match restarts when the second player joins. Most kills wins; fewer deaths breaks a tie.

## Layout

```
Assets/ArenaStrike/
  Scripts/  Combat, Weapons, Player, Bots, Match, Net, Effects, UI
  Data/     WeaponData assets (Rifle, Shotgun, BotRifle)
  Audio/    Synthesized weapon sounds
  Prefabs/  Player, Bot, Tracer, Impact
  Scenes/   Arena, its baked NavMesh and post-processing profile
  Tests/    EditMode (rules), PlayMode (hosted arena gameplay)
```

## Design notes

- `PlayerInputReader` produces a `PlayerCommand`; `PlayerController` consumes it on the owner.
- `Health` and `WeaponHolder` are shared by players and bots.
- `MatchManager` owns teams, scoring, respawning and the clock; `NetworkSession` owns connecting.
- Tracers and impact particles are pooled (`EffectsPool`).
- Tune weapons in `Assets/ArenaStrike/Data`. Re-bake the `NavMeshSurface` on the `Arena` object after
  moving static geometry.

## Tests

Window > General > Test Runner, then run EditMode and PlayMode.

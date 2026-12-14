# Arena Strike

A small first-person arena shooter for Windows, built as a Unity portfolio project: a two-player
deathmatch over direct IP, with host-run bots, two raycast weapons and a timed match.

**[Download the Windows x64 build](https://github.com/AhmetSah13/ArenaStrike/releases/latest)**,
extract the ZIP and run `ArenaStrike.exe`. The executable is not code-signed, so Windows SmartScreen
may warn before the first launch.

| | |
|---|---|
| ![Main menu](docs/screenshots/menu.png) | ![Rifle combat against bots](docs/screenshots/combat.png) |
| ![Second player in a two-player match](docs/screenshots/multiplayer.png) | ![Result screen](docs/screenshots/result.png) |

## Technologies

- Unity **6000.7.0f1** (6.7 LTS), C#, Universal Render Pipeline
- Netcode for GameObjects 3.3 with Unity Transport
- Input System, AI Navigation, uGUI
- Unity Test Framework (EditMode and PlayMode)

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

## Multiplayer

1. One player presses **Host Game**. The host can play alone against bots while waiting.
2. The other player enters the host's IPv4 address and presses **Join**. Use `127.0.0.1` to try two
   copies on one machine.
3. The match restarts when the second player joins. It lasts three minutes; most kills wins, and
   fewer deaths breaks a tie.

The host listens on UDP port **7777**. Allow it through the host's firewall. Play over the internet
needs port forwarding on the host's router, as there is no relay or matchmaking.

`ArenaStrike.exe -host` or `-join <ip>` skips the menu.

There is no password, authentication or encryption: anyone who can reach the port can take the
second slot. Play with people you trust and close the port afterwards.

## Architecture

The host is the server, and only the server writes health, ammo, score and match state.

| State | Writer | How it travels |
|---|---|---|
| Player movement | Owning client | `NetworkTransform` (owner authority) |
| Fire, reload, weapon switch | Client requests, server decides | `Rpc(SendTo.Server)` |
| Health, ammo, score, match clock | Server | `NetworkVariable` |
| Respawn position | Server | `Rpc(SendTo.Owner)` |
| Shot effects, hit marker | Server | `Rpc` |
| Bots, physics crates | Server | `NetworkTransform` |

Hit detection runs on the server. It rejects shots that start away from the shooter and enforces the
fire rate. Movement is trusted to the client, which keeps it responsive without prediction.

- Runtime code is one assembly, `ArenaStrike`.
- Input is separate from simulation: `PlayerInputReader` produces a `PlayerCommand`, and
  `PlayerController` consumes it on the owner.
- `Health` and `WeaponHolder` are shared by players and bots.
- `MatchManager` owns teams, scoring, respawning and the clock; `NetworkSession` owns connecting.
- Weapon tuning lives in `WeaponData` assets. Tracers and impacts are pooled (`EffectsPool`).

```
Assets/ArenaStrike/
  Scripts/  Combat, Weapons, Player, Bots, Match, Net, Effects, UI
  Data/     WeaponData assets (Rifle, Shotgun, BotRifle)
  Audio/    Synthesized weapon sounds
  Prefabs/  Player, Bot, Tracer, Impact
  Scenes/   Arena, its baked NavMesh and post-processing profile
  Tests/    EditMode (rules), PlayMode (hosted arena gameplay)
```

## Build from source

1. Open the folder in Unity 6000.7.0f1.
2. Open `Assets/ArenaStrike/Scenes/Arena.unity` and press Play.
3. Run the tests from Window > General > Test Runner.
4. Build for Windows from File > Build Profiles. Re-bake the `NavMeshSurface` on the `Arena` object
   first if you moved static geometry.

`com.unity.pipeline` in `Packages/manifest.json` is a development tool for driving the Editor from
the command line. Remove that line before building a player for distribution; the published release
was built without it.

## Verification

- 16 EditMode and 5 PlayMode tests pass.
- Release build on one Windows 11 machine: launch, menu, hosting, movement, shooting, bot kills,
  taking damage, a second instance joining over `127.0.0.1`, and the result screen.

Not verified:

- Two separate machines, a firewall, the internet, or latency and packet loss.
- Game feel and sound quality judged by a player.
- Gamepad input.
- Other Windows versions or hardware.

## Known limitations

- Two players at most. No relay, matchmaking or dedicated server.
- No lag compensation or client prediction, so shots at moving targets can miss on high ping.
- Movement is not cheat-safe.
- After a client leaves a match, the menu shows the raw transport message instead of friendly text.
- Remote players do not show where they aim vertically.
- Bots do not jump onto platforms. There is no animation, and visuals are primitives.
- Netcode for GameObjects 3 pulls in the Entities packages, which enlarges the build.

## License

[MIT](LICENSE). Unity and other third-party components keep their own licenses, listed in
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

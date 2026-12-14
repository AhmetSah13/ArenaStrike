# ArenaStrike

A small first-person arena shooter built as a Unity portfolio project: one arena, two raycast
weapons, three NavMesh bots, respawns and a score HUD.

- Unity **6000.7.0f1** (6.7 LTS), URP, Input System, AI Navigation
- Target platform: Windows

## Run

1. Open the folder in Unity 6000.7.0f1.
2. Open `Assets/ArenaStrike/Scenes/Arena.unity` and press Play.

## Controls

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Look | Mouse | Right stick |
| Jump | Space | A |
| Fire | Left mouse | Right trigger |
| Reload | R | X |
| Rifle / Shotgun | 1 / 2 | D-pad left / right |
| Release cursor | Esc (click to resume) | |

## Layout

```
Assets/ArenaStrike/
  Scripts/  Combat, Weapons, Player, Bots, Match, UI
  Data/     WeaponData assets (Rifle, Shotgun, BotRifle)
  Prefabs/  Player, Bot
  Scenes/   Arena and its baked NavMesh
  Tests/    EditMode (rules), PlayMode (arena gameplay)
```

## Design notes

- `PlayerInputReader` produces a `PlayerCommand`; `PlayerController` consumes it. A networked
  version can feed the same struct from the network.
- `Health` and `WeaponHolder` are shared by players and bots; team checks live in `Health`.
- `MatchManager` alone owns scoring and respawning.
- Ammo rules (`WeaponState`), bot transitions (`BotBrain`) and spawn choice (`SpawnSelector`) are
  plain C# and unit tested.
- Tune weapons in `Assets/ArenaStrike/Data`. Re-bake the `NavMeshSurface` on the `Arena` object after
  moving static geometry.

## Tests

Window > General > Test Runner, then run EditMode and PlayMode.

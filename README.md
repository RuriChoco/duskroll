# Duskroll — Vale Expedition

A top-down tactical roguelite for Windows x64. Plan a route across ten forest crossings, visit one landmark at each, then fight through a wave of enemies. Built in Godot 4.8 with C# and .NET 10.

**[Download the Windows preview](https://github.com/RuriChoco/duskroll/releases/download/v0.3.3/Duskroll-v0.3.3-win-x64.zip)** · [Original card demo](https://github.com/RuriChoco/duskroll/releases/tag/v0.2.0) · [Design notes and probabilities](docs/design.md)

![Three forest paths, each leading to a different landmark](docs/crossroads.png)

## Chapter I: The Last Ferry

Mira is aboard the last ferry out of the vale. A chain blocks the river and the water is rising. Reach the chain wheel before the tenth bell to get your sister ashore.

## Play

Extract the entire ZIP, open the `Duskroll` folder and run `Duskroll.exe`. Keep `Duskroll.pck` and the `data_Duskroll_windows_x86_64` directory beside it. The .NET runtime is included. This demo is unsigned.

Wine 11.0 stable was used for compatibility testing with the OpenGL renderer. From inside the extracted folder, run `wine Duskroll.exe`. No Wine overrides or extra runtime installers are required for the game. Native Windows has not been tested.

Choose **New Game → Knight**. Open **Routes** to preview all ten crossings. Follow a trail with WASD or the left stick, or click a landmark to walk there. Select **Visit** while nearby. This commits to that lane and its weather. On the next crossing you can stay in your lane or move one lane over.

![The route chart shows weather and services for each possible path](docs/routes.png)

Trade gold for gear or healing at a trader, spend runes at a forge, or choose the third landmark: a shrine, treasure or an elite fight in the ruins. Clear three waves to unlock the Ember Mage. Closing the game ends your run. The Mage unlock, controls, audio and tutorial settings persist. Enable or skip the guide under **Settings**.

## Combat

![Three enemies and the Knight on a turn-based field](docs/arena.png)

The turn roll sets mana and can affect you or your enemies until the turn ends. Both turn and attack d20s favor lower rolls. You have a 15% chance of rolling at least 16 and a 1% chance of a natural 20.

| Turn roll | Mana | Effect for this turn |
| --- | --- | --- |
| 1–2 | 3 | Weakened: −2 attack damage, minimum 1 on a hit |
| 3–5 | 3 | Slowed: two steps instead of three |
| 6–7 | 3 | No modifier |
| 8–15 | 4 | No modifier |
| 16–19 | 5 | Shaken foes: each enemy deals 1 less damage |
| 20 | 5 | +2 attack damage |

Move before or between actions. Each attack makes another d20 roll: **1–3 misses, 4–19 hits, 20 doubles the damage die**. The attack check does not change your turn effect. Range includes diagonals. Red numbers show which foes will hit you if you end your turn here. Other foes advance instead.

| Skill | Mana | Effect before bonuses |
| --- | --- | --- |
| Strike | 1 | d8 + 4 against an adjacent foe |
| Firestorm | 2 | d6 + 3 against all foes within four tiles, using one shared attack roll |
| Guard | 1 | d4 + 6 block, once per turn; always succeeds |
| Bolt | 2 | d12 + 4 against a target within seven tiles |

Click the purple d20, press Space or use LB. The die tumbles into the center of the field, shows your roll and mana, then returns to the corner. Click a mint dot to move.

![The d20 lands and shows the mana gained](docs/dice.png)

The four overlapping cards at the bottom are reusable actions. [Hover to lift a card](docs/hand.png) and inspect its dice and range. Each shows its shortcut on the left and mana cost on the right. The gold nameplate marks your selected attack. Choose Strike or Bolt and click an enemy. Firestorm and Guard activate immediately. Spending your last mana ends the turn.

The orange part of your health bar shows how much HP you would lose by ending the turn here. Hover over an enemy or cycle targets to see its attack and range. Hover over a skill to see its dice and reach. For a full breakdown, click your portrait or open **Equipment** (`I` or gamepad `Y`). The pause menu includes **How to play**.

## Default controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Navigate menus / confirm | Arrows / Enter | D-pad / A |
| Move | WASD | Left stick |
| Routes | M | Click right stick |
| Visit / attack selected target | E | A |
| Roll / end turn | Space / Enter | LB / RB |
| Strike / Firestorm / Guard / Bolt | 1 / 2 / 3 / 4 | D-pad left / up / down / right |
| Cycle target | Tab | X |
| Gear / dismiss guide | I / T | Y / Back |
| Pause / cancel | Esc or right-click | Start / B |

Use **Settings → Controls** to rebind gameplay keys and gamepad buttons. Choosing a binding already in use swaps the two. Menu navigation, stick movement and reserved shortcuts stay fixed. The controller smoke test uses simulated events; physical hardware testing is pending.

## Soundtrack

**Ferry Lights** plays during the story, menu and camp. **Ten Watches** plays in combat. Use **Settings → Soundtrack** to turn music off independently of sound effects. Both original tracks are included in `art/`. To render them again, run `python3 tools/score.py` with NumPy and FFmpeg (libvorbis) installed. Players do not need those tools.

## Build

Use the .NET edition of Godot 4.8 stable, its matching .NET Windows export templates and a .NET 10 SDK. Open `project.godot` and build the C# project before pressing F5. The command-line equivalent, from this directory:

```sh
dotnet build Duskroll.csproj
godot --headless --import
mkdir -p build/Duskroll
godot --headless --export-release "Windows Desktop" build/Duskroll/Duskroll.exe
python3 package.py
```

`package.py` collects notices and writes the release ZIP under `build/`. If the editor is installed from the Linux archive, substitute the path to `Godot_v4.8-stable_mono_linux.x86_64` for `godot`. When upgrading from v0.1.0, start with an empty `build/Duskroll` folder to avoid mixing runtimes.

## Test

```sh
dotnet run --project tests/Rules.csproj
wine build/Duskroll/Duskroll.exe -- --smoke-test
```

The first command checks profile parsing, 3,000 routes, combat rules and 1,000 seeded runs. The second opens a game window and checks controls, menus, movement, route selection, crafting and combat through the next crossing. It saves screenshots in Godot's `user://` directory, leaves player preferences alone and exits automatically. In a debug build, `godot -- --smoke-test` also plays through the ending and starts a run with the unlocked Mage.

`src/Run.cs` holds combat and progression. `Expedition.cs` generates crossings and searches paths. `Field.cs` draws the world and battles, `Hud.cs` draws the floating controls, and `Controls.cs` handles bindings. Run `python3 tools/field_art.py` with Pillow to rebuild the field sprite sheets. Original pixel sprites and the valley background are in `art/`. Cinzel and Alegreya Sans use the SIL Open Font License; their notices and Godot's license and third-party credits are included there.

See [Security](SECURITY.md) for the limits of offline saves and public releases.

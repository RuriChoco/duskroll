# Duskroll

A ten-round card roguelite for Windows x64. Roll a d20, read the weather and spend your mana before the surviving enemies strike back. Built in Godot 4.8 with C# and .NET 10.

**[Download the Windows demo](https://github.com/RuriChoco/duskroll/releases/download/v0.2.0/Duskroll-v0.2.0-win-x64.zip)** · [Design notes and probabilities](docs/design.md)

![Duskroll: The Tenth Bell title screen](docs/menu.png)

## Chapter I: The Last Ferry

Mira is aboard the last ferry out of the vale. A chain blocks the river and the water is rising. Reach the chain wheel before the tenth bell to get your sister ashore.

## Play

Extract the entire ZIP, open the `Duskroll` folder and run `Duskroll.exe`. Keep `Duskroll.pck` and the `data_Duskroll_windows_x86_64` directory beside it. The .NET runtime is included. This demo is unsigned.

Wine 11.0 stable was used for compatibility testing with the OpenGL renderer. From inside the extracted folder, run `wine Duskroll.exe`. No Wine overrides or extra runtime installers are required for the game. Native Windows has not been tested.

Choose **New Game**, then **Knight**. The tutorial guides your first turn. **Skip Tutorial** keeps your current turn and skips the lesson on future runs. Turn it back on under **Settings**. The loading intro accepts a click or keypress once assets are ready.

![Duskroll combat: three ability cards face three enemies across a valley at sunset.](docs/battle.png)

Click **Roll Dice** or press **Space**. A roll of 1–7 gives 3 mana, 8–15 gives 4, and 16–20 gives 5. A natural 20 also adds 2 damage to both attacks this turn.

| Action | Key | Effect |
| --- | --- | --- |
| Strike | `1`, then `1`–`3` | Spend 1 mana to hit one enemy, numbered top to bottom. |
| Firestorm | `2` | Spend 2 mana to hit all enemies. |
| Guard | `3` | Spend 1 mana to block damage once per turn. |
| End turn | `Enter` | Let the surviving enemies attack. Happens automatically at zero mana. |
| Equipment / help | `I` / `H` | Inspect set bonuses or open the rules. |
| Pause / cancel | `Esc` or right-click | Cancel targeting, close a panel or open the pause menu. |

Card values include weather and gear bonuses. **Incoming** shows how much health you would lose if you ended the turn now. On a sunny first turn, try Firestorm followed by Strike on a wounded goblin.

At camp, spend gold on better gear or a potion. Spend a rune card to attempt an upgrade for the current run. Clear round 3 to unlock the Ember Mage, then choose **New Run** from the pause menu or **New Game** from the main menu. Only the unlock, audio preferences and tutorial setting persist across launches. Closing the game ends the run.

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

The first command checks profile parsing, combat rules and 1,000 seeded runs. The second opens a game window, tests menu navigation, audio controls, tutorial completion and skipping, combat, crafting and shopping. It saves screenshots in Godot's `user://` directory, leaves the player's profile alone and exits automatically. In a debug build, `godot -- --smoke-test` also plays through the ending and starts a run with the unlocked Mage.

`src/Run.cs` holds the game rules. `Battle.cs` handles input, audio and saves. The other partial class files render the board, die and menus. Original pixel sprites and the valley background are in `art/`. Cinzel and Alegreya Sans use the SIL Open Font License; their notices and Godot's license and third-party credits are included there.

See [Security](SECURITY.md) for the limits of offline saves and public releases.

# Duskroll — The Drowned City

A top-down tactical roguelite for Windows x64. Take the Knight or Ember Mage across four regions and up to fifteen procedurally generated crossings. Choose one landmark at each, then fight through a wave of enemies. Built in Godot 4.8 with C# and .NET 10.

**[Download the Windows preview](https://github.com/RuriChoco/duskroll/releases/download/v0.7.1/Duskroll-v0.7.1-win-x64.zip)** · [Watch combat in motion](https://github.com/RuriChoco/duskroll/releases/download/v0.7.1/Duskroll-v0.7.1-footwork.mp4) · [Original card demo](https://github.com/RuriChoco/duskroll/releases/tag/v0.2.0) · [Rules and probabilities](docs/design.md)

![Three forest paths, each leading to a different landmark](docs/crossroads.png)

## Chapter I: The Last Ferry

Mira is aboard the last ferry out of Lantern Vale. A chain blocks the river and the water is rising. Cross Cinder Orchard and Rime Pass to reach the chain wheel before the tenth bell.

## Chapter II: The Drowned City

Once Mira is safe, you can end the run or choose **Descend**. Your hero starts the next five crossings at full health with all gear, gifts and supplies intact. Find out why the school bell still rings in an empty city.

![Coral and flooded houses around the Oracle, Forge and Trader](docs/city.png)

Look for a small gold bell on the bank where you arrive at each crossing. Walk onto it before visiting a landmark to collect a lost chime. **Six chimes change the ending.** You can start collecting them at the very first crossing.

## Play

Extract the entire ZIP, open the `Duskroll` folder and run `Duskroll.exe`. Keep `Duskroll.pck` and the `data_Duskroll_windows_x86_64` directory beside it. The .NET runtime is included. This preview is unsigned.

Wine 11.0 stable was used for compatibility testing with the OpenGL renderer. From inside the extracted folder, run `wine Duskroll.exe`. No Wine overrides or extra runtime installers are required for the game. Native Windows has not been tested.

Choose **New Game → Knight**. Open **Routes** to preview all ten crossings. Follow a trail with WASD or the left stick, or click a landmark to walk there. Select **Visit** while nearby. This commits to that lane and its weather. On the next crossing you can stay in your lane or move one lane over.

**Settings → Motion → Reduced** skips the boss introductions, slow motion and cinematic framing. It disables combat zoom and shake, keeps the rolling die centered and softens movement and particle effects. The danger markings, turn order and dice odds are the same in both modes.

![The route chart shows weather and services for each possible path](docs/routes.png)

The Trader sells gear and healing. The Forge turns runes into stronger cards or portable tonics. The third trail may lead to a Shrine, Treasure, Ruins, Garden, Beacon or Oracle. At the last three, take a sure reward or roll an ability check. At the Beacon, for example, you can sell the brass for 30 gold or risk a Strength check to ring the bell for a chime and temporary HP.

Clear three waves to unlock the Ember Mage. Closing the game ends your run. The Mage unlock, controls, audio, motion and tutorial settings persist.

## Combat

### Fighting a guardian

At bells 3, 6, 9, 10, 12 and 15, watch for a striped pattern under your feet. The guardian has already picked its target. You can attack first and then move, as long as you end your turn off the stripes. Look for **Safe here** before ending your turn. You can roll initiative immediately during the guardian's entrance.

![A guardian announces a special attack](docs/guardian.png)

Check the route out. A red diamond warns that leaving melee reach will provoke a strike. **Disengage** to escape safely, or **Dodge** to roll the Dexterity save with advantage if you have to stay. Defeating the guardian cancels the attack.

![Striped danger tiles show where the guardian will strike](docs/warning.png)

### Your turn

Duskroll adapts the 2014 fifth-edition combat rules for solo play. Click the d20 or press **Space / LB** to roll initiative. Everyone rolls a fair d20 and adds their Dexterity modifier. Highest goes first. The same order repeats until the battle ends.

![Initiative roll with the Dexterity modifier and first combatant](docs/dice.png)

On your turn move up to 30 feet, take **one action** and use **one bonus action** in any order. Each step costs 5 feet. Click **End turn** or press Enter / RB when done. Open **Tactics & log** with Space / LB to review individual rolls, Dash, Dodge, Disengage or use a bonus action to Feint.

Once per fight, the Knight can use **Second Wind** to heal and the Mage can **Rekindle** a spent spell slot. Both are bonus actions in Tactics. You can also spend a bonus action to drink a tonic, heal 12 HP and clear a condition. From bell two onward, walk onto the mint cross to heal or the violet diamond to recover a spell slot or gain temporary HP.

![The Knight faces three foes. Red diamonds mark moves that provoke opportunity attacks.](docs/arena.png)

| Skill | Cost | Effect before upgrades and weather |
| --- | --- | --- |
| Strike | Action | Adjacent enemy. Longsword 1d8 or staff 1d6, plus Strength modifier |
| Firestorm | Action + slot | 3d6 as Knight or 4d6 as Mage. Foes within 20 ft make individual Dexterity saves for half |
| Guard | Bonus | 1d4 + 1 temporary HP. Keep the higher pool |
| Bolt | Action | 1d10 ranged cantrip within 35 ft. Marks a surviving foe. Costs no slot |

The four overlapping cards show a shortcut and their cost (A or B). [Hover to lift a card](docs/hand.png) and inspect its dice and range. Choose Strike or Bolt and click an enemy. Firestorm and Guard activate immediately. The Knight has one spell slot per fight and the Mage has two.

Hover over a foe or cycle targets to inspect Armor Class (AC), enemy traits and your selected attack's chance to hit. **d20 + attack bonus** must meet or beat AC. A natural 1 misses and a natural 20 rolls the damage dice twice. Feint grants advantage: roll twice and keep the higher die. An adjacent enemy gives Bolt disadvantage: keep the lower die. The two cancel.

**Arc marks:** A mint diamond means Bolt has primed an enemy. Land a Strike, another Bolt or Firestorm on that foe for an extra 1d6 damage. A critical attack doubles the extra die too. A miss leaves the mark intact. You can mark one foe at a time.

![The Knight lands the final blow in slow motion](docs/finish.png)

Strike cycles through an overhead cut, a rising cut and a thrust. All three use the same attack roll and damage rules. Watch for the target to sidestep a miss or stagger on a hit. Enemies follow the same four-way paths you do, so you can see how they get around a rock or another fighter.

![The Knight swings as a skeleton sidesteps a missed Strike](docs/strike.png)

Red diamonds mark paths that provoke an opportunity attack. Disengage to leave safely. Each foe attacks separately against your AC. After taking damage you roll a Constitution or Wisdom save against poison, daze or a hex.

![Tactics and individual rolls in the combat log](docs/choices.png)

At zero HP, roll death saves. A 10+ succeeds. A 1 counts as two failures, a 20 brings you back with 1 HP, and three failures end the run. In this solo adaptation, three successes let the lantern revive you with 1 HP.

Open **How to Play → Bestiary** for [enemy traits and tactics](docs/bestiary.png). A Bell Guard has AC 18 until wounded. Hit it with Firestorm first: even a successful save deals half damage and breaks its defense.

## Build your hero

Select your portrait or press **I / Y** to see [your six abilities and equipment](docs/equipment.png). Equip a die before initiative: Blood adds 2 damage at half health or below, Frost adds 1 AC, Cursed adds 3 damage but costs 2 AC, Gale adds 10 feet of movement and Dawn adds 3 to initiative and 1 to ability saves.

Match a blade and mail from the same set for extra damage (Ash), armor (Oak), healing after victory (Tide) or a higher spell save DC (Star). After bells 3, 6, 9 and 12 choose a gift. Take Vigor for health, Precision for attack rolls or Sorcery for spells. You can pick the same gift more than once.

![Choosing a gift at camp](docs/gifts.png)

See [rules, house rules and SRD 5.1 attribution](docs/design.md).

## Default controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Navigate menus / confirm | Arrows / Enter | D-pad / A |
| Move | WASD | Left stick |
| Routes | M | Click right stick |
| Visit / attack selected target | E | A |
| Roll or open tactics / end turn | Space / Enter | LB / RB |
| Strike / Firestorm / Guard / Bolt | 1 / 2 / 3 / 4 | D-pad left / up / down / right |
| Cycle target | Tab | X |
| Gear / dismiss guide | I / T | Y / Back |
| Pause / cancel | Esc or right-click | Start / B |

Use **Settings → Controls** to rebind gameplay keys and gamepad buttons. Choosing a binding already in use swaps the two. Menu navigation, stick movement and reserved shortcuts stay fixed. The controller smoke test uses simulated events; physical hardware testing is pending.

## Soundtrack

**Ferry Lights** plays in the menu and first chapter. **Roll Call** accompanies the Drowned City. **Ten Watches** plays in combat. Use **Settings → Soundtrack** to turn music off independently of sound effects. All three original tracks are included in `art/`. To render them again, run `python3 tools/score.py` with NumPy and FFmpeg (libvorbis) installed. Players do not need those tools.

## Build

Use the .NET edition of Godot 4.8 stable, its matching .NET Windows export templates and a .NET 10 SDK. Open `project.godot` and build the C# project before pressing F5. The command-line equivalent, from this directory:

```sh
dotnet build Duskroll.csproj
godot --headless --import
mkdir -p build/Duskroll
godot --headless --export-release "Windows Desktop" build/Duskroll/Duskroll.exe
python3 package.py
```

`package.py` collects notices and writes the release ZIP under `build/`. If the editor is installed from the Linux archive, substitute the path to `Godot_v4.8-stable_mono_linux.x86_64` for `godot`. Start with an empty `build/Duskroll` folder to avoid mixing runtimes.

## Test

```sh
dotnet run --project tests/Rules.csproj
wine build/Duskroll/Duskroll.exe -- --smoke-test
```

The first command checks profile parsing, 3,000 routes, combat rules, landmark decisions and 1,000 seeded runs covering both endings. The second opens a game window and checks controls, menus, movement, chimes, route selection, crafting, initiative, spell slots, tactics, the bestiary and equipping a die. It saves screenshots in Godot's `user://` directory, leaves player preferences alone and exits automatically. In a debug build, `godot -- --smoke-test` also plays through fifteen bells, casts as the unlocked Mage and exercises death saves.

Add `--reduced-motion` after `--smoke-test` to play through with the steady combat camera. Add `--full-campaign` to run the longer fifteen-bell test in an exported build as well.

`src/Turns.cs` resolves combat, `Showdown.cs` defines guardian patterns and arc marks, and `Run.cs` handles encounters and progression. `Expedition.cs` generates crossings and searches paths. `Field.cs` draws the world and battles, `Combat.cs` animates individual attacks, `Cinematics.cs` draws guardian entrances and impact effects, and `Motion.cs` handles the camera and environmental effects. `Hud.cs` draws the floating controls and `Controls.cs` handles bindings. Run `python3 tools/field_art.py` with Pillow to rebuild the field sprite sheets. Original pixel sprites and the valley background are in `art/`. Cinzel and Alegreya Sans use the SIL Open Font License; their notices and Godot's license and third-party credits are included there.

See [Security](SECURITY.md) for the limits of offline saves and public releases.

# Vale Expedition: rules and probabilities

Duskroll adapts the 2014 fifth-edition combat rules for a solo roguelite. The heroes, abilities, monsters, equipment, rest schedule and recovery at zero HP are specific to this game.

## Planning the crossing

The route chart shows the ten crossings of Chapter I or the five crossings of Chapter II. Follow trails and bridges to inspect a landmark. Visiting commits you to its weather and lane. You can move at most one lane over at the next bell. The first center trail is always sunny. At bell 11 all lanes reopen.

| Landmark | Effect before battle |
| --- | --- |
| Trader | Buy a blade, mail, an immediate 18 HP potion or a portable tonic for 24 gold. Gear replaces the upgrade in its slot. |
| Forge | Spend a rune for a 75% chance to add 1 damage or 1 temporary HP to a card for the run. Spend two runes for a guaranteed tonic. |
| Shrine | Recover up to 22 HP. |
| Treasure | Collect 18–40 gold and a rune. |
| Ruins | Fight a Gatekeeper in the first enemy slot for double base gold. |
| Garden | Take two runes or try WIS to heal 12 HP and pack two tonics. |
| Beacon | Sell brass for 30 gold or try STR for a chime and 8 temporary HP. |
| Oracle | Take 8 temporary HP or try INT for advantage on attack rolls throughout the battle. |

At the last three sites the check is d20 + ability modifier against DC 12. A failed attempt yields six gold. Choose once before fighting. You can carry three tonics at most.

Each crossing has a side trail below the river. Walk onto its bell to gather a lost chime and six gold. If that pickup brings your chime count to a multiple of three, you also gain a rune. Collect six chimes before the last battle for a different ending. Opening the route chart shows your tally.

## Heroes

| Hero | STR | DEX | CON | INT | WIS | CHA | Starting HP / AC | Proficient saves |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Knight | 16 | 12 | 16 | 12 | 10 | 8 | 40 / 16 | STR, CON |
| Ember Mage | 8 | 14 | 14 | 16 | 13 | 10 | 30 / 15 | INT, WIS |

Both start at level 3 with 35 gold and one rune. Each ability modifier is `(score − 10) / 2`, rounded down. After bells 3, 6, 9 and 12, gain a level and 8 HP as Knight or 6 HP as Mage. Choose a stacking gift: Vigor (+6 max and current HP), Precision (+1 to attack rolls), or Sorcery (+1 Firestorm save DC and +1 damage to both spells). At level 4 the Knight gains 2 STR and the Mage gains 2 INT. At level 5 proficiency increases from +2 to +3, Bolt gains a second damage die, the Mage adds INT to Bolt damage and the Knight can Strike twice with one Attack action.

## Combat

Each d20 face has a 5% chance. At battle start every combatant rolls d20 + DEX modifier. Highest total acts first and the order repeats. Heroes win ties; tied foes use their spawn order. The large die shows the natural roll. **Tactics & log** shows the last nine events, including modifiers, saves and damage.

Move up to 30 feet before or after acting, in five-foot steps along the grid. Range includes diagonals. Rocks block movement. Most enemies move up to three tiles toward you; moths move five. They can attack immediately if in reach. Each actor gets one reaction, which refreshes at the start of their turn. Leaving melee reach triggers an automatic melee attack before the step. A red diamond means the click path crosses such a boundary. Skeletons attack up to four tiles away and retreat after a close attack, which can trigger your reaction. Kings, Gatekeepers, Bell Guards and the Tollkeeper have two-tile melee reach; others have one.

### Actions

Choose one main action, and up to one bonus action in either order. End your turn explicitly. Slots refill at the next battle. The Knight has one slot, the Mage two.

| Choice | Cost | Effect |
| --- | --- | --- |
| Strike | Action | Melee, 5 ft. STR + proficiency to hit. Longsword 1d8 or staff 1d6, plus STR modifier. |
| Bolt | Action | Ranged cantrip, 35 ft. INT + proficiency to hit. 1d10, or 2d10 at level 5. Marks one target. |
| Firestorm | Action + slot | All foes within 20 ft. Roll 3d6 once as Knight or 4d6 as Mage. Each foe rolls a DEX save against 8 + INT modifier + proficiency. Success halves damage, rounded down. |
| Dodge | Action | Incoming attacks have disadvantage until your next turn. |
| Dash | Action | Add your speed to your remaining movement. |
| Disengage | Action | Movement provokes no opportunity attacks this turn. |
| Guard | Bonus | Gain 1d4 + 1 temporary HP. Keep the higher pool; it absorbs damage first and expires after battle. |
| Feint | Bonus | Advantage on your next attack this turn. |
| Second Wind | Bonus | Knight, once per fight. Heal 1d10 + hero level. |
| Rekindle | Bonus | Mage, once per fight. Refill one spent spell slot. |
| Tonic | Bonus | Consume a tonic to restore 12 HP and remove your condition. |

Starting at bell 2, move onto a glowing sigil for a one-time benefit. A mint spring restores up to 8 HP. A violet spark restores one spent slot or grants 6 temporary HP if slots are full. These pickups use movement only.

### Arc marks

A Bolt hit that leaves an unmarked target alive moves your mark to it. A mint diamond identifies the target. Your next successful attack against it, including an opportunity attack, consumes the mark for an extra 1d6 damage (2d6 on a critical hit). A second Bolt that consumes a mark does not apply a fresh one. Firestorm consumes a mark in its area and adds 1d6 to that foe **after** resolving its save. Misses and turns spent defending leave the mark in place. It expires at the end of the encounter.

### Guardian attacks

On odd-numbered hero turns a living guardian marks tiles relative to the hero's starting position. The pattern stays fixed as you move. On its next initiative the guardian spends its turn executing the attack, even if you got away. A dead guardian cannot finish a cast. During even turns and before the hero's first turn the guardian uses its normal behavior.

| Bell | Attack | Tiles to leave |
| --- | --- | --- |
| 3 | Briar Snare | The 3×3 square around you |
| 6 | Glass Wings | Both diagonals through you |
| 9 | Icefall | Your column and the two beside it |
| 10 | Royal Decree | Your row and column |
| 12 | Starfall | Every other tile, in a checkerboard |
| 15 | Last Toll | Your row, column and both diagonals |

Outside the pattern you take no damage. Inside, save DEX against `10 + proficiency + floor(bell / 6)`. Dodge gives advantage on this save. Damage is 2d6 before bell 10, then 3d6. A successful save halves the total, rounded down, before temporary HP absorb damage. These attacks do not inflict conditions. You have as much time as you need to decide where to move.

### Reading a roll

An attack hits when d20 + attack bonus meets or exceeds the target's Armor Class. A natural 1 always misses. A natural 20 always hits and rolls the damage dice twice, adding flat modifiers once. These exceptions apply to attacks, not initiative or ordinary saves. The game rolls each enemy attack separately.

For example, a starting Knight rolls 12 + 3 STR + 2 proficiency = 17 against a goblin's AC 15. The attack hits. A longsword roll of 6 deals 9 damage before weather and gear. On a critical hit, rolls of 6 and 2 would deal 11. The Knight needs a natural 10 or better here: a 55% chance to hit, including criticals.

Advantage rolls two d20s and keeps the higher. Disadvantage keeps the lower. Opposing sources cancel and duplicates never stack. Against that goblin the Knight hits 79.75% of the time with advantage and 30.25% with disadvantage. Any adjacent enemy gives Bolt disadvantage.

After a foe damages your HP, roll a save against DC 8 + its attack bonus. Add your ability modifier and proficiency if trained. Skeletons, seers and the Tollkeeper hex (WIS save, −2 AC). Bats, kings, guards and moths daze (CON, half speed). Other enemies poison (CON, attack disadvantage). The latest failed save sets the condition until your turn ends or you drink a tonic.

### Solo recovery

At 0 HP enemies pause and the lantern protects you while you roll death saves. A 10 or higher succeeds. A natural 1 counts as two failures. A natural 20 immediately restores 1 HP. Three failures end the run. Three successes stabilize you; the lantern restores 1 HP so you can act again without a party healer. Recovery resets both counts. This adaptation skips attacks on unconscious heroes and the tabletop wait after stabilization.

## Equipment and weather

Blades add their level to Strike attack and damage rolls. Mail adds its level to AC. Matching Ash gear adds 1 damage, Oak adds 1 AC, Star adds 2 to the Firestorm save DC, and Tide restores 5 extra HP on victory. Sun adds 2 Firestorm damage. Rain subtracts 2 Firestorm damage and adds 3 Bolt damage. Frost adds 2 temporary HP to Guard. Storms add 2 Strike damage and subtract 1 from Guard.

After victory, roll d20 + CHA modifier. A total of 16+ grants a random uncollected die, or a rune if all are owned. Bells 1, 4, 7, 11 and 13 guarantee a die if any remain. Otherwise 10–15 awards ten bonus gold. Before initiative choose Vale (no perk), Blood (+2 damage at half HP or less), Frost (+1 AC), Cursed (+3 damage, −2 AC), Gale (+10 feet of movement), or Dawn (+3 initiative and +1 to ability saves). All use the same fair d20.

## Guardians and the Drowned City

Each victory awards 13–20 gold plus the wave number, one rune and up to 5 HP. A loot goblin has a 0.5% chance to replace the third enemy, carrying an additional 5–80 gold. The tenth wave's second foe is 2% Ancient King, 8% Elite King, 60% Dusk King, 20% Frail King and 10% Exiled King.

The Thorn Prince at bell 3 drains up to 4 HP on a damaging hit. Mirrorwing at bell 6 can move five tiles. The Ice Marshal at bell 9 has AC 18 until wounded, then AC 14. At bell 12, the Blind Astrologer rolls with advantage beyond 15 feet. The Tollkeeper at bell 15 reaches three tiles. Kings and the Tollkeeper gain +2 to hit and damage at half HP or below. See **How to Play → Bestiary** to review enemy traits.

Clear bell 3 to unlock the Mage. Clearing ten waves rescues Mira. Choose Main Menu to finish or Descend to enter Chapter II at full HP with your hero, equipment and inventory. The final five encounters resolve the eleventh bell. Only preferences, bindings and hero unlocks persist between runs.

## Rules attribution

This work includes material taken from the System Reference Document 5.1 (“SRD 5.1”) by Wizards of the Coast LLC and available at https://dnd.wizards.com/resources/systems-reference-document. The SRD 5.1 is licensed under the Creative Commons Attribution 4.0 International License available at https://creativecommons.org/licenses/by/4.0/legalcode. Rules have been adapted as described above. Duskroll is an independent game.

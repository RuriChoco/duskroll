# Vale Expedition: rules and probabilities

Duskroll adapts the 2014 fifth-edition combat rules for a solo, ten-encounter roguelite. The heroes, abilities, monsters, equipment, rest schedule and recovery at zero HP are specific to the Vale.

## Planning the crossing

The route chart reveals ten procedurally generated crossings. Follow trails and bridges to inspect a landmark. Visiting commits you to its weather and lane. You can move at most one lane over at the next bell. The first center trail is always sunny.

| Landmark | Effect before battle |
| --- | --- |
| Trader | Buy a blade, mail or an 18 HP potion. Gear replaces the upgrade in its slot. |
| Forge | Spend a rune for a 75% chance to add 1 damage or 1 temporary HP to a card for the run. |
| Shrine | Recover up to 22 HP. |
| Treasure | Collect 18–40 gold and a rune. |
| Ruins | Fight a Gatekeeper in the first enemy slot for double base gold. |

## Heroes

| Hero | STR | DEX | CON | INT | WIS | CHA | Starting HP / AC | Proficient saves |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Knight | 16 | 12 | 16 | 12 | 10 | 8 | 40 / 16 | STR, CON |
| Ember Mage | 8 | 14 | 14 | 16 | 13 | 10 | 30 / 15 | INT, WIS |

Both start at level 3 with 35 gold and one rune. Each ability modifier is `(score − 10) / 2`, rounded down. After bells 3, 6 and 9, gain a level and 8 HP as Knight or 6 HP as Mage. At level 4 the Knight gains 2 STR and the Mage gains 2 INT. At level 5 proficiency increases from +2 to +3, Bolt gains a second damage die and the Knight can Strike twice with one Attack action.

## Combat

Each d20 face has a 5% chance. At battle start every combatant rolls d20 + DEX modifier. Highest total acts first and the order repeats. Heroes win ties; tied foes use their spawn order. The large die shows the natural roll. **Tactics & log** shows the last nine events, including modifiers, saves and damage.

Move up to 30 feet before or after acting, in five-foot steps along the grid. Range includes diagonals. Rocks block movement. Enemies move up to three tiles toward you and can attack immediately if in reach. Each actor gets one reaction, which refreshes at the start of their turn. Leaving melee reach triggers an automatic melee attack before the step. A red diamond means the click path crosses such a boundary. Skeletons attack up to four tiles away and retreat after a close attack, which can trigger your reaction. Kings and Gatekeepers have two-tile melee reach; others have one.

### Actions

Choose one main action, and up to one bonus action in either order. End your turn explicitly. Slots refill at the next battle. The Knight has one slot, the Mage two.

| Choice | Cost | Effect |
| --- | --- | --- |
| Strike | Action | Melee, 5 ft. STR + proficiency to hit. Longsword 1d8 or staff 1d6, plus STR modifier. |
| Bolt | Action | Ranged cantrip, 35 ft. INT + proficiency to hit. 1d10, or 2d10 at level 5. |
| Firestorm | Action + slot | All foes within 20 ft. Roll 3d6 once as Knight or 4d6 as Mage. Each foe rolls a DEX save against 8 + INT modifier + proficiency. Success halves damage, rounded down. |
| Dodge | Action | Incoming attacks have disadvantage until your next turn. |
| Dash | Action | Add your speed to your remaining movement. |
| Disengage | Action | Movement provokes no opportunity attacks this turn. |
| Guard | Bonus | Gain 1d4 + 1 temporary HP. Keep the higher pool; it absorbs damage first and expires after battle. |
| Feint | Bonus | Advantage on your next attack this turn. |

### Reading a roll

An attack hits when d20 + attack bonus meets or exceeds the target's Armor Class. A natural 1 always misses. A natural 20 always hits and rolls the damage dice twice, adding flat modifiers once. These exceptions apply to attacks, not initiative or ordinary saves. The game rolls each enemy attack separately.

For example, a starting Knight rolls 12 + 3 STR + 2 proficiency = 17 against a goblin's AC 15. The attack hits. A longsword roll of 6 deals 9 damage before weather and gear. On a critical hit, rolls of 6 and 2 would deal 11. The Knight needs a natural 10 or better here: a 55% chance to hit, including criticals.

Advantage rolls two d20s and keeps the higher. Disadvantage keeps the lower. Opposing sources cancel and duplicates never stack. Against that goblin the Knight hits 79.75% of the time with advantage and 30.25% with disadvantage. Any adjacent enemy gives Bolt disadvantage.

After a foe damages your HP, roll a save against DC 8 + its attack bonus. Add your ability modifier and proficiency if trained. Skeletons hex (WIS save, −2 AC), bats and kings daze (CON, half speed), and others poison (CON, attack disadvantage). The latest failed save sets the condition until your turn ends.

### Solo recovery

At 0 HP enemies pause and the lantern protects you while you roll death saves. A 10 or higher succeeds. A natural 1 counts as two failures. A natural 20 immediately restores 1 HP. Three failures end the run. Three successes stabilize you; the lantern restores 1 HP so you can act again without a party healer. Recovery resets both counts. This adaptation skips attacks on unconscious heroes and the tabletop wait after stabilization.

## Equipment and weather

Blades add their level to Strike attack and damage rolls. Mail adds its level to AC. Matching Ash gear adds 1 damage and matching Oak adds 1 AC. Sun adds 2 Firestorm damage. Rain subtracts 2 Firestorm damage and adds 3 Bolt damage. Frost adds 2 temporary HP to Guard. Storms add 2 Strike damage and subtract 1 from Guard.

After victory, roll d20 + CHA modifier. A total of 16+ grants a random uncollected die, or a rune if all are owned. Bells 1, 4 and 7 guarantee a die if any remain. Otherwise 10–15 awards ten bonus gold. Before initiative choose Vale (no perk), Blood (+2 damage at half HP or less), Frost (+1 AC), or Cursed (+3 damage, −2 AC). All use the same fair d20.

## The ten bells

Each victory awards 13–20 gold plus the wave number, one rune and up to 5 HP. A loot goblin has a 0.5% chance to replace the third enemy, carrying an additional 5–80 gold. The tenth wave's second foe is 2% Ancient King, 8% Elite King, 60% Dusk King, 20% Frail King and 10% ordinary monster.

Clear bell 3 to unlock the Mage. Clearing all ten waves resolves Mira's rescue and reveals a second die. Only preferences, bindings and hero unlocks persist.

## Rules attribution

This work includes material taken from the System Reference Document 5.1 (“SRD 5.1”) by Wizards of the Coast LLC and available at https://dnd.wizards.com/resources/systems-reference-document. The SRD 5.1 is licensed under the Creative Commons Attribution 4.0 International License available at https://creativecommons.org/licenses/by/4.0/legalcode. Rules have been adapted as described above. Duskroll is an independent game.

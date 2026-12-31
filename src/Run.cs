using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public enum Phase { Roll, Play, Camp, Won, Lost }
public enum Weather { Sunny, Rain, Frost, Storm }
public enum Rank { Normal, Lesser, Warden, Elite, Ancient }
public record Gear(string Set, int Slot, int Level)
{
    public string Name => $"{Set} {(Slot == 0 ? "Blade" : "Mail")}  Lv. {Level}";
    public string Effect => Slot == 0 ? $"+{Level} strike damage" : $"-{Level} incoming damage per turn";
}

public class Foe(string name, string sprite, int hp, int power)
{
    public string Name { get; } = name;
    public string Sprite { get; } = sprite;
    public int MaxHp { get; } = hp;
    public int Hp { get; private set; } = hp;
    public int Power { get; } = power;
    public bool Alive => Hp > 0;
    public void Hurt(int damage) => Hp = Math.Max(0, Hp - damage);
}

// All random events and legal state transitions live here, independently of the renderer.
public class Run
{
    readonly Random rng;
    public const int LastRound = 10;
    public readonly bool Mage;
    public Phase Phase { get; private set; }
    public Weather Sky { get; private set; }
    public int Round { get; private set; }
    public int Turn { get; private set; }
    public int MaxHp => Mage ? 52 : 65;
    public int Hp { get; private set; }
    public int Gold { get; private set; } = 35;
    public int Mana { get; private set; }
    public int Die { get; private set; }
    public int Block { get; private set; }
    public int Runes { get; private set; }
    public int[] Upgrades { get; } = new int[3];
    public Foe[] Foes { get; private set; } = [];
    public Gear?[] Equipped { get; } = new Gear?[2];
    public Gear?[] Offers { get; } = new Gear?[2];
    public int[] Prices { get; } = new int[2];
    public bool Matching => Equipped[0] != null && Equipped[0]?.Set == Equipped[1]?.Set;
    public int Armor => (Equipped[1]?.Level ?? 0) + (Matching && Equipped[0]?.Set == "Oak" ? 3 : 0);
    public int Incoming => Math.Max(0, Foes.Where(f => f.Alive).Sum(f => f.Power) - Block - Armor);
    public string Message { get; private set; } = "";
    public string Reward { get; private set; } = "";
    public int PotionPrice => 12 + Round;
    public bool PotionSold { get; private set; }
    public static int Cost(int card) => card == 1 ? 2 : 1;
    public static string Card(int card) => new[] { "Strike", "Firestorm", "Guard" }[card];
    public int Value(int card)
    {
        int bonus = (Die == 20 ? 2 : 0) + (Matching && Equipped[0]?.Set == "Ash" ? 1 : 0);
        return Upgrades[card] + (card switch {
            0 => 6 + bonus + (Equipped[0]?.Level ?? 0) + (Sky == Weather.Storm ? 2 : 0),
            1 => 5 + bonus + (Mage ? 2 : 0) + (Sky == Weather.Sunny ? 2 : Sky == Weather.Rain ? -2 : 0),
            _ => 8 + (Sky == Weather.Frost ? 4 : Sky == Weather.Storm ? -2 : 0)
        });
    }
    public Run(bool mage = false, Random? random = null)
    {
        rng = random ?? new Random();
        Mage = mage;
        Hp = MaxHp;
        EnterRound();
    }
    public static Rank Boss(int percentile) => percentile switch {
        < 2 => Rank.Ancient, < 10 => Rank.Elite, < 20 => Rank.Normal, < 40 => Rank.Lesser, _ => Rank.Warden
    };

    void EnterRound()
    {
        Round++;
        Turn = 1;
        Block = Mana = Die = 0;
        Phase = Phase.Roll;
        Sky = Round == 1 ? Weather.Sunny : (Weather)rng.Next(4);
        int n = Round - 1;
        Foe Monster(int type)
        {
            int strength = n / 2 + rng.Next(0, 2);
            return type switch {
                0 => new("Goblin", "goblin", 13 + 3*n, 4 + strength),
                1 => new("Skeleton", "skull", 16 + 3*n, 5 + strength),
                2 => new("Violet Slime", "slime", 10 + 3*n, 3 + strength),
                _ => new("Cave Bat", "bat", 9 + 3*n, 5 + strength)
            };
        }
        Foes = Round == 1 ? [Monster(0), Monster(1), Monster(2)] :
            [Monster(rng.Next(4)), Monster(rng.Next(4)), Monster(rng.Next(4))];
        if (Round % 10 == 0)
        {
            Foes[1] = Boss(rng.Next(100)) switch {
                Rank.Ancient => new("Ancient King", "king", 108, 17),
                Rank.Elite => new("Elite King", "king", 89, 15),
                Rank.Warden => new("Dusk King", "king", 69, 12),
                Rank.Lesser => new("Frail King", "king", 49, 10),
                _ => Foes[1]
            };
        }
        if (rng.Next(1000) < 5)
            Foes[2] = new("Loot Goblin", "loot", rng.Next(6, 26) + n, rng.Next(2, 9) + n/2);
        Message = Round == 1 ? "Roll the die to gain mana." : "A new wave approaches. Roll for mana!";
    }
    public void Roll()
    {
        if (Phase != Phase.Roll) return;
        Die = rng.Next(1, 21);
        Mana = Die < 8 ? 3 : Die < 16 ? 4 : 5;
        Phase = Phase.Play;
        Message = Die == 20 ? "Natural 20!  +2 damage this turn." : $"Rolled {Die} for {Mana} mana. Choose a card.";
    }
    public bool CanPlay(int card) => Phase == Phase.Play && card is >= 0 and < 3 &&
        Mana >= Cost(card) && (card != 2 || Block == 0);
    public void Play(int card, int target = -1)
    {
        if (!CanPlay(card) || (card == 0 && (target < 0 || target >= Foes.Length || !Foes[target].Alive))) return;
        Mana -= Cost(card);
        int amount = Value(card);
        if (card == 0) Foes[target].Hurt(amount);
        if (card == 1) foreach (var foe in Foes) foe.Hurt(amount);
        if (card == 2) Block = amount;
        Message = card switch {
            0 => $"Strike hits {Foes[target].Name} for {amount}.",
            1 => $"Firestorm hits all enemies for {amount}.",
            _ => $"Guard blocks up to {amount} this turn."
        };
        if (Foes.All(f => !f.Alive)) Clear();
        else if (Mana == 0) EndTurn();
    }
    public void EndTurn()
    {
        if (Phase != Phase.Play) return;
        int hit = Incoming;
        Hp = Math.Max(0, Hp - hit);
        Block = Die = Mana = 0;
        if (Hp == 0) { Phase = Phase.Lost; return; }
        Turn++;
        Phase = Phase.Roll;
        Message = hit == 0 ? "You blocked the attack. Roll again!" : $"You took {hit} damage. Roll again!";
    }
    void Clear()
    {
        int loot = Foes.Any(f => f.Sprite == "loot") ? rng.Next(5, 81) : 0;
        int gold = rng.Next(13, 21) + Round;
        Gold += gold + loot;
        Runes++;
        Reward = $"+{gold} gold    •    +1 rune card" + (loot > 0 ? $"    •    Goblin stash: +{loot} gold" : "");
        Message = "";
        Phase = Round == LastRound ? Phase.Won : Phase.Camp;
        PotionSold = false;
        for (int i=0; i<2; i++)
        {
            int level = 1 + Round/3 + rng.Next(2);
            Offers[i] = new(rng.Next(2) == 0 ? "Ash" : "Oak", i, level);
            Prices[i] = 9 + level*7 + rng.Next(6);
        }
    }
    public void Buy(int slot)
    {
        if (Phase != Phase.Camp || slot < 0 || slot >= Offers.Length ||
            Offers[slot] is not Gear item || Gold < Prices[slot]) return;
        Equipped[slot] = item;
        Offers[slot] = null;
        Gold -= Prices[slot];
        Message = $"Equipped {item.Name}." + (Matching ? " Set bonus active!" : "");
    }
    public void Heal()
    {
        if (Phase != Phase.Camp || PotionSold || Hp == MaxHp || Gold < PotionPrice) return;
        PotionSold = true;
        Gold -= PotionPrice;
        Hp = Math.Min(MaxHp, Hp + 18);
        Message = $"Potion used. Health: {Hp} / {MaxHp}.";
    }
    public void Forge(int card)
    {
        if (Phase != Phase.Camp || Runes <= 0 || card < 0 || card >= Upgrades.Length) return;
        Runes--;
        if (rng.Next(100) < 75)
        {
            Upgrades[card]++;
            Message = $"{Card(card)} upgraded! +1 power for this run.";
        }
        else Message = "Craft failed. The rune card crumbled.";
    }
    public void Continue()
    {
        if (Phase == Phase.Camp) EnterRound();
    }
}

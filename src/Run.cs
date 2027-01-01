using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public enum Phase { Travel, Visit, Roll, Play, Camp, Won, Lost }
public enum Weather { Sunny, Rain, Frost, Storm }
public enum Rank { Normal, Lesser, Warden, Elite, Ancient }
public enum TurnEffect { None, Weakened, Slowed, ShakenFoes, Empowered }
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
    public Cell Place { get; internal set; }
    public int Reach => Sprite=="skull" ? 4 : Sprite=="king" ? 2 : 1;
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
    public TurnEffect Effect => Phase!=Phase.Play ? TurnEffect.None : Die switch {
        1 or 2 => TurnEffect.Weakened,
        >=3 and <=5 => TurnEffect.Slowed,
        >=16 and <=19 => TurnEffect.ShakenFoes,
        20 => TurnEffect.Empowered,
        _ => TurnEffect.None
    };
    public string EffectText => Effect switch {
        TurnEffect.Weakened => "Weakened: −2 damage",
        TurnEffect.Slowed => "Slowed: −1 step",
        TurnEffect.ShakenFoes => "Shaken foes: −1 attack each",
        TurnEffect.Empowered => "Natural 20: +2 damage",
        _ => ""
    };
    public int Block { get; private set; }
    public int Runes { get; private set; } = 1;
    public int[] Upgrades { get; } = new int[4];
    readonly Crossroads[] maps=new Crossroads[LastRound];
    readonly int[] lanes=Enumerable.Repeat(-1,LastRound).ToArray();
    public Crossroads Map => maps[Round-1];
    public Crossroads Chart(int wave) => maps[wave-1];
    public int Lane(int wave) => lanes[wave-1];
    public bool Accessible(int lane) => lane is >=0 and <3 &&
        (Round==1 || Math.Abs(lanes[Round-2]-lane)<=1);
    public Route? Choice { get; private set; }
    public Cell Hero { get; private set; }
    public int Steps { get; private set; }
    public const int Columns=11, Rows=6;
    public HashSet<Cell> Rocks { get; } = [];
    public int LastAmount { get; private set; }
    public int Accuracy { get; private set; }
    public int DamageRoll { get; private set; }
    public string Result { get; private set; } = "";
    public Foe[] Foes { get; private set; } = [];
    public Gear?[] Equipped { get; } = new Gear?[2];
    public Gear?[] Offers { get; } = new Gear?[2];
    public int[] Prices { get; } = new int[2];
    public bool Matching => Equipped[0] != null && Equipped[0]?.Set == Equipped[1]?.Set;
    public int Armor => (Equipped[1]?.Level ?? 0) + (Matching && Equipped[0]?.Set == "Oak" ? 3 : 0);
    public int EnemyPower(Foe f) => Math.Max(0,f.Power-(Effect==TurnEffect.ShakenFoes?1:0));
    public int Incoming => Math.Max(0, Foes.Where(Threat).Sum(EnemyPower) - Block - Armor);
    public bool Threat(Foe f) => f.Alive && Hero.Distance(f.Place)<=f.Reach;
    public string Message { get; private set; } = "";
    public string Reward { get; private set; } = "";
    public int PotionPrice => 12 + Round;
    public bool PotionSold { get; private set; }
    public static int Cost(int card) => card is 1 or 3 ? 2 : 1;
    public static string Card(int card) => card switch { 0=>"Strike",1=>"Firestorm",2=>"Guard",_=>"Bolt" };
    public static int Sides(int card) => card switch { 0=>8,1=>6,2=>4,_=>12 };
    public static int Reach(int card) => card switch { 0=>1,1=>4,2=>0,_=>7 };
    public bool InRange(int card,int target) => target>=0 && target<Foes.Length && Foes[target].Alive &&
        Hero.Distance(Foes[target].Place)<=Reach(card);
    // Flat bonuses are shown separately from the rolled dice.
    public int Value(int card)
    {
        int bonus = (Effect switch {TurnEffect.Weakened=>-2, TurnEffect.Empowered=>2, _=>0})
            + (Matching && Equipped[0]?.Set == "Ash" ? 1 : 0);
        return Upgrades[card] + (card switch {
            0 => 4 + bonus + (Equipped[0]?.Level ?? 0) + (Sky == Weather.Storm ? 2 : 0),
            1 => 3 + bonus + (Mage ? 2 : 0) + (Sky == Weather.Sunny ? 2 : Sky == Weather.Rain ? -2 : 0),
            2 => 6 + (Sky == Weather.Frost ? 4 : Sky == Weather.Storm ? -2 : 0),
            _ => 4 + bonus + (Mage ? 2 : 0) + (Sky==Weather.Rain ? 3 : 0)
        });
    }
    public Run(bool mage = false, Random? random = null)
    {
        rng = random ?? new Random();
        Mage = mage;
        Hp = MaxHp;
        var routes=new Random(rng.Next());
        for(int n=0;n<LastRound;n++) maps[n]=new(routes.Next(),n+1);
        Travel();
    }
    public static Rank Boss(int percentile) => percentile switch {
        < 2 => Rank.Ancient, < 10 => Rank.Elite, < 20 => Rank.Normal, < 40 => Rank.Lesser, _ => Rank.Warden
    };

    void Travel()
    {
        Round++;
        Phase=Phase.Travel;
        Choice=null;
        Hero=Crossroads.Spawn;
        Foes=[];
        Message="Choose a crossing";
        Result="";
        for (int i=0; i<2; i++)
        {
            int level = 1 + (Round-1)/3 + rng.Next(2);
            Offers[i] = new(rng.Next(2) == 0 ? "Ash" : "Oak", i, level);
            Prices[i] = 9 + level*7 + rng.Next(6);
        }
        PotionSold=false;
    }
    public int Nearby
    {
        get
        {
            int index=Array.FindIndex(Map.Routes,r=>r.Place.Distance(Hero)<=1);
            return Accessible(index) ? index : -1;
        }
    }
    public bool Move(Cell destination)
    {
        if(Math.Abs((long)destination.X-Hero.X)+Math.Abs((long)destination.Y-Hero.Y)!=1) return false;
        if(Phase==Phase.Travel && Map.Walkable(destination)) Hero=destination;
        else if(Phase==Phase.Play && Steps>0 && Open(destination)) { Hero=destination; Steps--; }
        else return false;
        return true;
    }
    public bool Open(Cell p) => p.X>=0 && p.Y>=0 && p.X<Columns && p.Y<Rows && !Rocks.Contains(p)
        && !Foes.Any(f=>f.Alive && f.Place==p);
    public void Visit()
    {
        if(Phase!=Phase.Travel || Nearby<0) return;
        Phase=Phase.Visit;
        lanes[Round-1]=Nearby;
        Choice=Map.Routes[Nearby];
        Sky=Choice.Weather;
        Message=Choice.Effect;
        if(Choice.Stop==Stop.Shrine)
        {
            int heal=Math.Min(22,MaxHp-Hp);
            Hp+=heal;
            Message=$"Restored {heal} HP. The waters fall still.";
        }
        if(Choice.Stop==Stop.Treasure)
        {
            int amount=rng.Next(18,41);
            Gold+=amount;
            Runes++;
            Message=$"Found {amount} gold and a rune.";
        }
    }
    public void EnterRound()
    {
        if(Phase!=Phase.Visit) return;
        Turn = 1;
        Block = Mana = Die = Steps = 0;
        Phase = Phase.Roll;
        Hero=new(3,3);
        Rocks.Clear();
        Rocks.Add(new(rng.Next(1,5),0));
        Rocks.Add(new(rng.Next(5,9),5));
        if(Round>1) Rocks.Add(new(8,rng.Next(1,4)));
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
        if(Choice!.Stop==Stop.Ruins)
            Foes[0]=new("Gatekeeper","king",22+4*n,7+n/2);
        Foes[0].Place=new(5,1); Foes[1].Place=new(7,3); Foes[2].Place=new(5,4);
        Message="Roll the d20 to begin your turn.";
    }
    // Percentile bands shared by turn and accuracy checks. Damage dice stay uniform.
    public static int D20(int ticket) => ticket switch {
        <0 or >=100 => throw new ArgumentOutOfRangeException(nameof(ticket)),
        <21 => 1+ticket/7,
        <45 => 4+(ticket-21)/6,
        <85 => 8+(ticket-45)/5,
        <93 => 16+(ticket-85)/4,
        <99 => 18+(ticket-93)/3,
        _ => 20
    };
    public void Roll()
    {
        if (Phase != Phase.Roll) return;
        Die = D20(rng.Next(100));
        Mana = Die < 8 ? 3 : Die < 16 ? 4 : 5;
        Phase = Phase.Play;
        Steps=Effect==TurnEffect.Slowed?2:3;
        Message = $"Rolled {Die} for {Mana} mana. {EffectText}".TrimEnd();
        Result="";
    }
    public bool CanPlay(int card) => Phase == Phase.Play && card is >= 0 and < 4 &&
        Mana >= Cost(card) && (card != 2 || Block == 0);
    public void Play(int card, int target = -1)
    {
        if(!CanPlay(card) || (card is 0 or 3 && !InRange(card,target)) ||
            (card==1 && !Foes.Any(f=>f.Alive && f.Place.Distance(Hero)<=Reach(1)))) return;
        Mana -= Cost(card);
        Accuracy=card==2 ? 0 : D20(rng.Next(100));
        bool miss=Accuracy is >0 and <4;
        DamageRoll=miss ? 0 : rng.Next(1,Sides(card)+1);
        int bonus=Value(card);
        int raw=DamageRoll*(Accuracy==20 ? 2 : 1)+bonus;
        LastAmount=miss ? 0 : Math.Max(1,raw);
        if(card is 0 or 3) Foes[target].Hurt(LastAmount);
        if(card==1)
            for(int i=0;i<Foes.Length;i++) { if(InRange(card,i)) Foes[i].Hurt(LastAmount); }
        if(card==2) Block=LastAmount;
        string check=card==2 ? "" : $"d20: {Accuracy}   •   ";
        string damage=Accuracy==20 ? $"CRIT!  2 × {DamageRoll}" : $"{DamageRoll}";
        string modifier=bonus<0 ? $"− {-bonus}" : $"+ {bonus}";
        string total=raw<1 ? "1 (minimum)" : $"{LastAmount}";
        Result=$"{Card(card)}   {check}"+(miss ? "Miss" : $"d{Sides(card)}: {damage} {modifier} = {total}");
        Message=card==2 ? $"Guard blocks {Block} damage." : miss ? "The attack missed." : $"Dealt {LastAmount} damage.";
        if (Foes.All(f => !f.Alive)) Clear();
        else if (Mana == 0) EndTurn();
    }
    public void EndTurn()
    {
        if (Phase != Phase.Play) return;
        int hit = Incoming;
        Hp = Math.Max(0, Hp - hit);
        // Only foes already in reach attack. Others approach instead, respecting occupied tiles.
        foreach(var foe in Foes.Where(f=>f.Alive && !Threat(f)))
        {
            var path=Crossroads.Search(foe.Place,Hero,Open,Columns*Rows);
            if(path.Count>1) foe.Place=path[Math.Min(path.Count-2,1)];
        }
        Block = Die = Mana = 0;
        Steps=0;
        if (Hp == 0) { Phase = Phase.Lost; return; }
        Turn++;
        Phase = Phase.Roll;
        Message = hit == 0 ? "You blocked the attack. Roll again!" : $"You took {hit} damage. Roll again!";
    }
    void Clear()
    {
        int loot = Foes.Any(f => f.Sprite == "loot") ? rng.Next(5, 81) : 0;
        int gold = (rng.Next(13, 21) + Round)*(Choice?.Stop==Stop.Ruins ? 2 : 1);
        Gold += gold + loot;
        Runes++;
        Reward = $"+{gold} gold    •    +1 rune" + (loot > 0 ? $"    •    Goblin stash: +{loot} gold" : "");
        Message = "";
        Phase = Round == LastRound ? Phase.Won : Phase.Camp;
        Hp=Math.Min(MaxHp,Hp+5);
    }
    public void Buy(int slot)
    {
        if (Phase != Phase.Visit || Choice?.Stop!=Stop.Trader || slot < 0 || slot >= Offers.Length ||
            Offers[slot] is not Gear item || Gold < Prices[slot]) return;
        Equipped[slot] = item;
        Offers[slot] = null;
        Gold -= Prices[slot];
        Message = $"Equipped {item.Name}." + (Matching ? " Set bonus active!" : "");
    }
    public void Heal()
    {
        if (Phase != Phase.Visit || Choice?.Stop!=Stop.Trader || PotionSold || Hp == MaxHp || Gold < PotionPrice) return;
        PotionSold = true;
        Gold -= PotionPrice;
        Hp = Math.Min(MaxHp, Hp + 18);
        Message = $"Potion used. Health: {Hp} / {MaxHp}.";
    }
    public void Forge(int card)
    {
        if (Phase != Phase.Visit || Choice?.Stop!=Stop.Forge || Runes <= 0 || card < 0 || card >= Upgrades.Length) return;
        Runes--;
        if (rng.Next(100) < 75)
        {
            Upgrades[card]++;
            Message = $"{Card(card)} upgraded! +1 power for this run.";
        }
        else Message = "Craft failed. The rune crumbled.";
    }
    public void Continue()
    {
        if (Phase == Phase.Camp) Travel();
    }
}

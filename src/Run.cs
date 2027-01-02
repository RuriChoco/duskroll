using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public enum Phase { Travel, Visit, Roll, Play, Reply, Camp, Won, Lost }
public enum Weather { Sunny, Rain, Frost, Storm }
public enum Rank { Normal, Lesser, Warden, Elite, Ancient }
public enum Relic { Vale, Blood, Frost, Cursed, Gale, Dawn }
public record Gear(string Set, int Slot, int Level)
{
    public string Name => $"{Set} {(Slot == 0 ? "Blade" : "Mail")}  Lv. {Level}";
    public string Effect => Slot == 0 ? $"+{Level} to Strike rolls and damage" : $"+{Level} AC";
}

public partial class Run
{
    readonly Random rng;
    public const int FerryRound=10, LastRound=15;
    public readonly bool Mage;
    public Phase Phase { get; private set; }
    public Weather Sky { get; private set; }
    public int Round { get; private set; }
    public int MaxHp => (Mage ? 30 : 40)+(Level-3)*(Mage?6:8)+6*Training(Gift.Vigor);
    public int Hp { get; private set; }
    public int Gold { get; private set; } = 35;
    public int Luck { get; private set; }
    public string Find { get; private set; }="";
    public Relic EquippedDie { get; private set; }
    readonly List<Relic> dice=[Relic.Vale];
    public IReadOnlyList<Relic> Dice => dice;
    public static string Perk(Relic die) => die switch {
        Relic.Blood=>"+2 damage at half HP or less",
        Relic.Frost=>"+1 AC",
        Relic.Cursed=>"+3 damage, −2 AC",
        Relic.Gale=>"+10 feet of movement",
        Relic.Dawn=>"+3 initiative and +1 to saving throws",
        _=>"Fair d20"
    };
    public bool CanEquip => Phase==Phase.Travel || Phase==Phase.Roll && Hp>0;
    public void EquipDie(Relic die)
    {
        if(CanEquip && dice.Contains(die)) EquippedDie=die;
    }
    public int Runes { get; private set; } = 1;
    public int[] Upgrades { get; } = new int[4];
    readonly Crossroads[] maps=new Crossroads[LastRound];
    readonly int[] lanes=Enumerable.Repeat(-1,LastRound).ToArray();
    public Crossroads Map => maps[Round-1];
    public Crossroads Chart(int wave) => maps[wave-1];
    public int Lane(int wave) => lanes[wave-1];
    public bool Accessible(int lane) => lane is >=0 and <3 &&
        (Round==1 || Round==FerryRound+1 || Math.Abs(lanes[Round-2]-lane)<=1);
    public Route? Choice { get; private set; }
    public Cell Hero { get; private set; }
    public const int Columns=11, Rows=6;
    public HashSet<Cell> Rocks { get; } = [];
    public Foe[] Foes { get; private set; } = [];
    public Gear?[] Equipped { get; } = new Gear?[2];
    public Gear?[] Offers { get; } = new Gear?[2];
    public int[] Prices { get; } = new int[2];
    public bool Matching => Equipped[0]!=null && Equipped[0]?.Set==Equipped[1]?.Set;
    public string Message { get; private set; } = "";
    public string Reward { get; private set; } = "";
    public int PotionPrice => 12 + Round;
    public bool PotionSold { get; private set; }

    public Run(bool mage = false, Random? random = null)
    {
        rng = random ?? new Random();
        Mage = mage;
        var routes=new Random(rng.Next());
        for(int n=0;n<LastRound;n++) maps[n]=new(routes.Next(),n+1);
        Travel();
        Hp=MaxHp;
    }
    public static Rank Boss(int percentile) => percentile switch {
        < 2 => Rank.Ancient, < 10 => Rank.Elite, < 20 => Rank.Normal, < 40 => Rank.Lesser, _ => Rank.Warden
    };

    void Travel()
    {
        int previous=MaxHp;
        Round++;
        Hp+=MaxHp-previous;
        Phase=Phase.Travel;
        Choice=null;
        ChimeTaken=EventResolved=false;
        Ward=Foresight=false;
        Marked=null;
        Detonation=Warning=null;
        Status=Affliction.None;
        Message="Choose a crossing";
        Foes=[];
        Hero=Crossroads.Spawn;
        for(int i=0;i<2;i++)
        {
            int level=Math.Min(3,1+(Round-1)/4+rng.Next(2));
            Offers[i]=new(Sets[rng.Next(Sets.Length)],i,level);
            Prices[i]=9+level*7+rng.Next(6);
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
        if(Phase==Phase.Travel && Map.Walkable(destination))
        {
            Hero=destination;
            if(Hero==Map.Chime && !ChimeTaken)
            {
                ChimeTaken=true;
                Chimes++;
                Gold+=6;
                if(Chimes%3==0) Runes++;
            }
        }
        else if(Phase==Phase.Play && Steps>0 && Open(destination))
        {
            Opportunity="";
            foreach(var foe in Foes.Where(f=>Provokes(f,Hero,destination)))
            {
                foe.Reaction=false;
                EnemyAttack(foe,true);
                Opportunity=Response;
                if(Hp==0) return false;
            }
            Hero=destination;
            Steps--;
            CollectSigil();
        }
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
        if(Phase!=Phase.Visit || EventPending) return;
        Phase=Phase.Roll;
        Hero=new(3,3);
        Rocks.Clear();
        Rocks.Add(new(rng.Next(1,5),0));
        Rocks.Add(new(rng.Next(5,9),5));
        if(Round>1) Rocks.Add(new(8,rng.Next(1,4)));
        int n=Round-1;
        Foe Monster(int type) => type switch {
            0 => new("Goblin","goblin",10+n*3/2,4+n/4),
            1 => new("Skeleton","skull",13+n*3/2,4+n/4),
            2 => new("Violet Slime","slime",11+n*3/2,3+n/4),
            _ => new("Cave Bat","bat",8+n*3/2,4+n/4)
        };
        Foes=Round==1 ? [Monster(0),Monster(1),Monster(2)] :
            [Monster(rng.Next(4)),Monster(rng.Next(4)),Monster(rng.Next(4))];
        PopulateRegion();
        if(Round==FerryRound)
            Foes[1]=Boss(rng.Next(100)) switch {
                Rank.Ancient => new("Ancient King","king",74,9),
                Rank.Elite => new("Elite King","king",61,8),
                Rank.Warden => new("Dusk King","king",48,7),
                Rank.Lesser => new("Frail King","king",34,6),
                _ => new("Exiled King","king",37,7)
            };
        if(rng.Next(1000)<5) Foes[2]=new("Loot Goblin","loot",rng.Next(6,14)+n,4+n/4);
        if(Choice!.Stop==Stop.Ruins) Foes[0]=new("Gatekeeper","king",15+2*n,5+n/4);
        PlaceEncounter();
        ResetTurns();
    }
    void Clear()
    {
        int loot = Foes.Any(f=>f.Sprite=="loot") ? rng.Next(5, 81) : 0;
        int gold = (rng.Next(13,21)+Round)*(Choice!.Stop==Stop.Ruins ? 2 : 1);
        Gold+=gold+loot;
        Runes++;
        Luck=D20()+Mod(Ability.Cha);
        Find=$"Luck {Luck}";
        var pool=Enum.GetValues<Relic>().Where(d=>!dice.Contains(d)).ToArray();
        if(pool.Length>0 && (Luck>=16 || Round is 1 or 4 or 7 or 11 or 13))
        {
            var die=pool[rng.Next(pool.Length)];
            dice.Add(die);
            Find+=$" • Found the {die} die! Equip it from your portrait.";
        }
        else if(Luck>=16) { Runes++;Find+=" • Found an extra rune"; }
        else if(Luck>=10) { Gold+=10;Find+=" • Found 10 extra gold"; }
        else Find+=" • No hidden loot";
        Reward=$"+{gold} gold    •    +1 rune"+(loot>0?$"    •    Goblin stash: +{loot} gold":"");
        Phase=Round is FerryRound or LastRound?Phase.Won:Phase.Camp;
        Hp=Math.Min(MaxHp,Hp+5+(HasSet("Tide")?5:0));
        Status=Affliction.None;
    }
    public void Buy(int slot)
    {
        if(Phase!=Phase.Visit || Choice?.Stop!=Stop.Trader || slot is <0 or >1 ||
            Offers[slot] is not Gear item || Gold<Prices[slot]) return;
        Gold-=Prices[slot];
        Equipped[slot]=item;
        Offers[slot]=null;
        Message=$"Equipped {item.Name}. "+(Matching?"Set bonus active!":"");
    }
    public void Heal()
    {
        if(Phase!=Phase.Visit || Choice?.Stop!=Stop.Trader || PotionSold || Hp==MaxHp || Gold<PotionPrice) return;
        Gold-=PotionPrice;
        PotionSold=true;
        Hp=Math.Min(MaxHp,Hp+18);
        Message="Potion used. Health: "+Hp+"/"+MaxHp;
    }
    public void Forge(int card)
    {
        if(Phase!=Phase.Visit || Choice?.Stop!=Stop.Forge || Runes<=0 || card is <0 or >3) return;
        Runes--;
        if(rng.Next(100)<75)
        {
            Upgrades[card]++;
            Message=$"{Card(card)} upgraded! +1 power for this run.";
        }
        else Message="Craft failed. The rune crumbled.";
    }
    public void Continue(Gift gift=Gift.Vigor)
    {
        if(Phase!=Phase.Camp || !Enum.IsDefined(gift)) return;
        if(TrainingCamp)
        {
            gifts[(int)gift]++;
            if(gift==Gift.Vigor) Hp+=6;
        }
        Travel();
    }
}

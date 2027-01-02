using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public enum Ability { Str, Dex, Con, Int, Wis, Cha }
public enum Tactic { Feint, Dodge, Dash, Disengage }
public enum Affliction { None, Poisoned, Dazed, Hexed }

public class Foe(string name,string sprite,int hp,int attack)
{
    public string Name { get; }=name;
    public string Sprite { get; }=sprite;
    public int MaxHp { get; }=hp;
    public int Hp { get; private set; }=hp;
    public int Attack => attack+(Enraged?2:0);
    public bool Enraged => Sprite is "king" or "keeper" && Hp*2<=MaxHp;
    public int Dex => Sprite switch { "slime"=>-2,"bat" or "loot" or "moth"=>3,"king" or "guard"=>1,_=>2 };
    public int AC => Sprite switch { "slime"=>10,"bat" or "seer"=>12,"goblin"=>15,"king" or "keeper"=>16,
        "guard"=>Hp==MaxHp?18:14,_=>13 };
    public int Sides => Sprite switch { "king" or "keeper"=>10,"bat"=>4,"guard"=>8,_=>6 };
    public int Bonus => Attack-2;
    public int Initiative { get; internal set; }
    public bool Reaction { get; internal set; }=true;
    public Cell Place { get; internal set; }
    public int Melee => Sprite is "king" or "guard" or "keeper"?2:1;
    public int Reach => Sprite switch { "skull"=>4,"seer"=>6,"keeper"=>3,_=>Melee };
    public string Trait => Sprite switch {
        "thorn"=>"Drains up to 4 HP","seer"=>"Advantage beyond 15 ft","guard"=>"AC 18 until hurt",
        "moth"=>"Fast • Daze","keeper" or "king"=>Enraged?"Enraged +2":"Enrages at half HP",
        "skull"=>"Retreats • Hex","bat"=>"Daze","loot"=>"Bonus gold",_=>"Poison"
    };
    public void Drain(int hp) => Hp=Math.Min(MaxHp,Hp+Math.Min(4,hp));
    public bool Alive => Hp>0;
    public void Hurt(int damage) => Hp=Math.Max(0,Hp-damage);
}

public partial class Run
{
    static readonly int[] knight=[16,12,16,12,10,8], mage=[8,14,14,16,13,10];
    public int Level => 3+Math.Max(0,Round-1)/3;
    public int Proficiency => Level>=5?3:2;
    public int Score(Ability a) => (Mage?mage:knight)[(int)a]+
        (Level>=4 && a==(Mage?Ability.Int:Ability.Str)?2:0);
    public int Mod(Ability a) => (Score(a)-10)>>1;
    public int SaveBonus(Ability a) => Mod(a)+(EquippedDie==Relic.Dawn?1:0)+
        ((Mage?a is Ability.Int or Ability.Wis:a is Ability.Str or Ability.Con)?Proficiency:0);
    public int AC => (Mage?13+Mod(Ability.Dex):16)+(Equipped[1]?.Level??0)
        +(Matching && Equipped[0]?.Set=="Oak"?1:0)+(EquippedDie switch {
            Relic.Frost=>1,Relic.Cursed=>-2,_=>0 })-(Status==Affliction.Hexed?2:0);
    public int AttackBonus(int card) => Proficiency+Training(Gift.Precision)+
        (card==0?Mod(Ability.Str)+(Equipped[0]?.Level??0):Mod(Ability.Int));
    public string AttackBreakdown(int card)
    {
        var a=card==0?Ability.Str:Ability.Int;
        string gear=card==0 && Equipped[0] is Gear item?$" +{item.Level} blade":"";
        return $"{a.ToString().ToUpperInvariant()} {Mod(a):+0;−0;+0} +{Proficiency} prof{gear} +{Training(Gift.Precision)} aim";
    }
    public int SpellDC => 8+Proficiency+Mod(Ability.Int)+Training(Gift.Sorcery)+(HasSet("Star")?2:0);
    public int InitiativeBonus => Mod(Ability.Dex)+(EquippedDie==Relic.Dawn?3:0);
    public int MaxSlots => Mage?2:1;
    public int Slots { get; private set; }
    public int Turn { get; private set; }
    public int Steps { get; private set; }
    public int Speed => (EquippedDie==Relic.Gale?8:6)/(Status==Affliction.Dazed?2:1);
    public int Block { get; private set; }
    public bool ActionReady { get; private set; }
    public bool BonusReady { get; private set; }
    public bool Reaction { get; private set; }
    public bool ExtraStrike { get; private set; }
    public bool Dodging { get; private set; }
    public bool Disengaged { get; private set; }
    public bool Feinting { get; private set; }
    public int Die { get; private set; }
    public int Initiative { get; private set; }
    public int Successes { get; private set; }
    public int Failures { get; private set; }
    public int Accuracy { get; private set; }
    public int DamageRoll { get; private set; }
    public int LastAmount { get; private set; }
    public int EnemyRoll { get; private set; }
    public bool EnemyMiss { get; private set; }
    public int Taken { get; private set; }
    public int Save { get; private set; }
    public Foe? CounterTarget { get; private set; }
    public int CounterDamage { get; private set; }
    public string Response { get; private set; }="";
    public string Result { get; private set; }="";
    public string Opportunity { get; private set; }="";
    public string RollResult { get; private set; }="";
    public Affliction Status { get; private set; }
    public string Condition => Status switch {
        Affliction.Poisoned=>"Poison: attack disadvantage",
        Affliction.Dazed=>"Dazed: half speed",
        Affliction.Hexed=>"Hex: −2 AC",_=>""
    };
    readonly Queue<string> log=new();
    public IEnumerable<string> Log => log;
    readonly Queue<Foe> pending=new();
    public Foe? Acting => Phase==Phase.Reply?pending.Peek():null;
    readonly Dictionary<Cell,int> amounts=new();
    public int DamageAt(Cell c) => amounts.GetValueOrDefault(c);

    void Record(string line)
    {
        if(log.Count>=9) log.Dequeue();
        log.Enqueue(line);
    }
    int D20() => rng.Next(1,21);
    // Any number of opposing sources cancel. Never roll more than two d20s.
    (int face,string text) Check(bool advantage,bool disadvantage)
    {
        int a=D20();
        if(advantage==disadvantage) return (a,$"{a}");
        int b=D20();
        return (advantage?Math.Max(a,b):Math.Min(a,b),$"{(advantage?"Adv":"Dis")} {a}/{b}");
    }
    static bool Hits(int face,int bonus,int ac) => face==20 || face!=1 && face+bonus>=ac;
    (int sum,string text) Damage(int count,int sides,bool crit=false)
    {
        int[] rolls=new int[count*(crit?2:1)];
        for(int i=0;i<rolls.Length;i++) rolls[i]=rng.Next(1,sides+1);
        return (rolls.Sum(),string.Join(" + ",rolls));
    }

    void ResetTurns()
    {
        pending.Clear();
        log.Clear();
        Marked=null;
        Detonation=Warning=null;
        Turn=1;
        Block=Die=Steps=EnemyRoll=Save=Failures=Successes=Initiative=0;
        if(Ward) Block=8;
        TalentReady=true;
        Pickup="";
        Slots=MaxSlots;
        Reaction=true;
        ActionReady=BonusReady=ExtraStrike=Dodging=Disengaged=Feinting=false;
        Status=Affliction.None;
        Result=Response=Opportunity=RollResult="";
        CounterTarget=null;
    }
    public void Roll()
    {
        if(Phase!=Phase.Roll) return;
        Die=D20();
        if(Hp==0)
        {
            if(Die==1) Failures+=2;
            else if(Die<10) Failures++;
            else if(Die!=20) Successes++;
            if(Failures>=3) Phase=Phase.Lost;
            RollResult=Phase==Phase.Lost?"Three failures • Fallen":Die==20?"Natural 20 • Rise with 1 HP":
                Successes==3?"Stable • Lantern restores 1 HP":$"{Successes} successes   /   {Failures} failures";
            Record($"Death save {Die} • {RollResult}");
            if(Die==20 || Successes==3)
            {
                Hp=1;
                Successes=Failures=0;
                BeginTurn();
            }
            return;
        }
        Initiative=Die+InitiativeBonus;
        foreach(var f in Foes) f.Initiative=D20()+f.Dex;
        var order=Foes.OrderByDescending(f=>f.Initiative).ToArray();
        foreach(var f in order.Where(f=>f.Initiative>Initiative)) pending.Enqueue(f);
        RollResult=pending.Count==0?"You act first":$"{pending.Peek().Name} acts first";
        Record($"Initiative • You {Die} + {InitiativeBonus} = {Initiative}   /   "+
            string.Join("   /   ",order.Select(f=>$"{f.Name} {f.Initiative}")));
        NextActor();
    }
    void BeginTurn()
    {
        Phase=Phase.Play;
        ActionReady=BonusReady=Reaction=true;
        ExtraStrike=Disengaged=Dodging=Feinting=false;
        Steps=Speed;
        Telegraph();
        Result=Opportunity="";
    }
    void NextActor()
    {
        while(pending.Count>0 && !pending.Peek().Alive) pending.Dequeue();
        if(pending.Count==0) BeginTurn();
        else Phase=Phase.Reply;
    }
    public void EndTurn()
    {
        if(Phase!=Phase.Play) return;
        ActionReady=ExtraStrike=BonusReady=Feinting=Disengaged=false;
        Steps=0;
        Status=Affliction.None;
        Turn++;
        // Rotate the fixed initiative order around the player's turn.
        foreach(var f in Foes.Where(f=>f.Alive).OrderBy(f=>f.Initiative>Initiative).ThenByDescending(f=>f.Initiative))
            pending.Enqueue(f);
        NextActor();
    }
    public bool CanUse(Tactic t) => Phase==Phase.Play && Enum.IsDefined(t) &&
        (t==Tactic.Feint?BonusReady && (ActionReady || ExtraStrike):ActionReady);
    public void Use(Tactic t)
    {
        if(!CanUse(t)) return;
        if(t==Tactic.Feint) { BonusReady=false;Feinting=true; }
        else ActionReady=false;
        if(t==Tactic.Dodge) Dodging=true;
        if(t==Tactic.Disengage) Disengaged=true;
        if(t==Tactic.Dash) Steps+=Speed;
        Result=t switch {
            Tactic.Feint=>"Feint • Advantage on your next attack this turn",
            Tactic.Dodge=>"Dodge • Attacks against you have disadvantage",
            Tactic.Dash=>$"Dash • {Steps*5} ft remaining",
            _=>"Disengage • Move freely this turn"
        };
        Record(Result);
    }

    public static string Card(int card) => card switch { 0=>"Strike",1=>"Firestorm",2=>"Guard",_=>"Bolt" };
    public int Sides(int card) => card switch { 0=>Mage?6:8,1=>6,2=>4,_=>10 };
    public int Count(int card) => card switch { 1=>Mage?4:3,3 when Level>=5=>2,_=>1 };
    public static int Reach(int card) => card switch { 0=>1,1=>4,2=>0,_=>7 };
    public bool InRange(int card,int target) => target>=0 && target<Foes.Length && Foes[target].Alive &&
        Hero.Distance(Foes[target].Place)<=Reach(card);
    public bool Threat(Foe f) => f.Alive && Hero.Distance(f.Place)<=f.Reach;
    public bool Provokes(Foe f,Cell from,Cell to) => !Disengaged && f.Alive && f.Reaction &&
        from.Distance(f.Place)<=f.Melee && to.Distance(f.Place)>f.Melee;
    public bool Disadvantage(int card) => Status==Affliction.Poisoned ||
        card==3 && Foes.Any(f=>f.Alive && f.Place.Distance(Hero)<=1);
    public int Value(int card)
    {
        int bonus=(EquippedDie switch { Relic.Blood when Hp*2<=MaxHp=>2,Relic.Cursed=>3,_=>0 })
            +(Matching && Equipped[0]?.Set=="Ash"?1:0);
        return Upgrades[card]+(card switch {
            0=>Mod(Ability.Str)+bonus+(Equipped[0]?.Level??0)+(Sky==Weather.Storm?2:0),
            1=>bonus+Training(Gift.Sorcery)+(Sky==Weather.Sunny?2:Sky==Weather.Rain?-2:0),
            2=>1+(Sky==Weather.Frost?2:Sky==Weather.Storm?-1:0),
            _=>bonus+Training(Gift.Sorcery)+(Mage && Level>=5?Mod(Ability.Int):0)+(Sky==Weather.Rain?3:0)
        });
    }
    public bool CanPlay(int card) => Phase==Phase.Play && (card switch {
        0=>ActionReady || ExtraStrike,1=>ActionReady && Slots>0,2=>BonusReady,3=>ActionReady,_=>false
    });
    (int face,int roll,int amount,string line) Attack(int card,Foe foe,bool feint)
    {
        var (face,check)=Check(feint || Foresight,Disadvantage(card));
        int bonus=AttackBonus(card);
        string line=$"{check} + {bonus} = {face+bonus} vs AC {foe.AC}";
        if(!Hits(face,bonus,foe.AC)) return (face,0,0,line+" • Miss");
        var (roll,dice)=Damage(Count(card),Sides(card),face==20);
        int extra=Detonate(foe,face==20);
        int add=Value(card),amount=Math.Max(0,roll+add+extra);
        foe.Hurt(amount);
        if(foe==Guardian && !foe.Alive) Warning=null;
        if(card==3 && extra==0 && foe.Alive) Marked=foe;
        string arc=extra>0?$" + {extra} arc":card==3 && foe.Alive?" • Marked":"";
        return (face,roll,amount,$"{line} • {(face==20?"Crit! ":"")}{dice} {add:+0;−0;+0}{arc} = {amount}");
    }
    public void Play(int card,int target=-1)
    {
        if(!CanPlay(card) || card is 0 or 3 && !InRange(card,target) ||
            card==1 && !Foes.Any(f=>f.Alive && f.Place.Distance(Hero)<=Reach(1))) return;
        Accuracy=DamageRoll=LastAmount=0;
        Detonation=null;
        amounts.Clear();
        if(card==2)
        {
            BonusReady=false;
            DamageRoll=rng.Next(1,5);
            int previous=Block;
            Block=Math.Max(Block,DamageRoll+Value(2));
            LastAmount=Block-previous;
            Result=$"Guard • {DamageRoll} + {Value(2)} • Keep {Block} temporary HP";
        }
        else if(card==1)
        {
            ActionReady=false;
            Slots--;
            var (total,dice)=Damage(Count(1),Sides(1));
            DamageRoll=total;
            LastAmount=Math.Max(0,total+Value(1));
            Result=$"Firestorm • {dice} {Value(1):+0;−0;+0} = {LastAmount} • DEX DC {SpellDC} for half";
            Record(Result);
            foreach(var f in Foes.Where(f=>f.Alive && f.Place.Distance(Hero)<=Reach(1)))
            {
                int face=D20(),save=face+f.Dex;
                int amount=save>=SpellDC?LastAmount/2:LastAmount;
                amount+=Detonate(f);
                amounts[f.Place]=amount;
                f.Hurt(amount);
                if(f==Guardian && !f.Alive) Warning=null;
                Record($"{f.Name} • DEX {face} {f.Dex:+0;−0;+0} = {save} vs DC {SpellDC} • {amount} damage");
            }
        }
        else
        {
            ExtraStrike=card==0 && ActionReady && !Mage && Level>=5;
            ActionReady=false;
            var foe=Foes[target];
            Record($"{Card(card)} against {foe.Name} • {AttackBreakdown(card)}");
            var hit=Attack(card,foe,Feinting);
            Feinting=false;
            Accuracy=hit.face;
            DamageRoll=hit.roll;
            amounts[foe.Place]=LastAmount=hit.amount;
            Result=$"{Card(card)} • {hit.line}";
        }
        if(card!=1) Record(Result);
        if(Foes.All(f=>!f.Alive)) Clear();
    }

    void EnemyAttack(Foe f,bool opportunity)
    {
        var (face,check)=Check(f.Sprite=="seer" && f.Place.Distance(Hero)>3,Dodging);
        EnemyRoll=face;
        Taken=Save=0;
        string line=$"{(opportunity?"Opportunity":f.Name)} • {check} + {f.Attack} = {face+f.Attack} vs AC {AC}";
        EnemyMiss=!Hits(face,f.Attack,AC);
        if(EnemyMiss)
        {
            Response=line+" • Miss";
            Record(Response);
            return;
        }
        var (roll,dice)=Damage(1,f.Sides,face==20);
        int raw=roll+f.Bonus,absorbed=Math.Min(Block,raw);
        Block-=absorbed;
        Taken=raw-absorbed;
        TakeDamage(Taken);
        Response=$"{line} • {(face==20?"Crit! ":"")}−{Taken} HP";
        if(f.Sprite=="thorn" && Taken>0)
        {
            int old=f.Hp;
            f.Drain(Taken);
            if(f.Hp>old) Response+=$" • Drained {f.Hp-old}";
        }
        Record($"{Response} ({dice} + {f.Bonus}, {absorbed} absorbed)");
        if(Hp==0 || Taken==0) return;
        var (status,ability)=f.Sprite switch {
            "skull" or "seer" or "keeper"=>(Affliction.Hexed,Ability.Wis),
            "king" or "bat" or "guard" or "moth"=>(Affliction.Dazed,Ability.Con),
            _=>(Affliction.Poisoned,Ability.Con)
        };
        int dc=8+f.Attack,mod=SaveBonus(ability);
        Save=D20();
        bool saved=Save+mod>=dc;
        if(!saved)
        {
            Status=status;
            if(Phase==Phase.Play) Steps=Math.Min(Steps,Speed);
        }
        string outcome=saved?"Resisted":status.ToString();
        Response+=$" • {outcome}";
        Record($"{ability} save {Save} {mod:+0;−0;+0} = {Save+mod} vs DC {dc} • {outcome}");
    }
    // Preview the exact steps without moving the actor or consuming a roll.
    public List<Cell> AdvancePath(Foe f)
    {
        if(Threat(f)) return [];
        var route=Crossroads.Search(f.Place,Hero,Open,Columns*Rows);
        int count=0;
        while(count<route.Count && count<(f.Sprite=="moth"?5:3))
            if(route[count++].Distance(Hero)<=f.Reach) break;
        route.RemoveRange(count,route.Count-count);
        return route;
    }

    public void Respond()
    {
        if(Phase!=Phase.Reply) return;
        var f=pending.Peek();
        f.Reaction=true;
        CounterTarget=null;
        Detonation=null;
        CounterDamage=Taken=EnemyRoll=Save=0;
        if(Casting)
        {
            pending.Dequeue();
            ResolveTechnique();
            if(Hp==0) return;
        }
        else if(Threat(f))
        {
            pending.Dequeue();
            EnemyAttack(f,false);
            if(Hp==0) return;
            // Archers step back after a close attack, provoking before leaving reach.
            if(f.Sprite=="skull" && f.Place.Distance(Hero)==1)
            {
                foreach(var dir in Cell.Directions)
                {
                    var to=f.Place+dir;
                    if(!Open(to) || to.Distance(Hero)<=1) continue;
                    if(Reaction)
                    {
                        Reaction=false;
                        var hit=Attack(0,f,false);
                        CounterTarget=f;
                        CounterDamage=hit.amount;
                        Record($"Your opportunity attack • {hit.line}");
                        Response+=hit.amount==0?" • Riposte missed":$" • Riposte −{hit.amount}";
                    }
                    if(f.Alive) f.Place=to;
                    break;
                }
            }
        }
        else
        {
            var route=AdvancePath(f);
            if(route.Count>0) f.Place=route[^1];
            Response=$"{f.Name} advances";
            Record(Response);
            // Keep this actor at the front for the attack animation if movement closed the gap.
            if(!Threat(f)) pending.Dequeue();
        }
        if(Foes.All(enemy=>!enemy.Alive)) Clear();
        else NextActor();
    }
}

using System;

namespace Duskroll;

public partial class Run
{
    // A boss commits to a pattern before the player moves. The cast replaces its next turn.
    public Foe? Guardian => Foes.Length==3 && (Round%3==0 || Round==FerryRound) ? Foes[1] : null;
    public string Technique => Round switch {
        3=>"Briar Snare",6=>"Glass Wings",9=>"Icefall",10=>"Royal Decree",
        12=>"Starfall",15=>"Last Toll",_=>""
    };
    public Cell? Warning { get; private set; }
    public bool Casting => Warning!=null && Acting==Guardian && Acting!=null;
    public int TechniqueDC => 10+Proficiency+Round/6;
    public static bool InPattern(int bell,Cell center,Cell tile)
    {
        int x=Math.Abs(tile.X-center.X),y=Math.Abs(tile.Y-center.Y);
        return bell switch {
            3=>x<=1 && y<=1,
            6=>x==y,
            9=>x<=1,
            10=>x==0 || y==0,
            12=>(x+y)%2==0,
            15=>x==0 || y==0 || x==y,
            _=>false
        };
    }
    public bool InDanger(Cell tile) => Warning is Cell c && InPattern(Round,c,tile);
    void Telegraph()
    {
        Warning=Guardian is {Alive:true} && Turn%2==1 ? Hero : null;
        if(Warning!=null) Record($"{Technique} • Leave the striped tiles or save DEX DC {TechniqueDC} for half.");
    }
    void ResolveTechnique()
    {
        bool hit=InDanger(Hero);
        Warning=null;
        EnemyMiss=!hit;
        Save=0;
        if(!hit)
        {
            Response=$"{Technique} • Escaped";
            Record(Response);
            return;
        }
        var (face,check)=Check(Dodging,false);
        Save=face;
        int mod=SaveBonus(Ability.Dex);
        var (damage,rolls)=Damage(Round>=10?3:2,6);
        bool saved=face+mod>=TechniqueDC;
        int raw=saved?damage/2:damage;
        int absorbed=Math.Min(raw,Block);
        Block-=absorbed;
        Taken=raw-absorbed;
        Response=$"{Technique} • DEX {check} + {mod} vs {TechniqueDC} • {(saved?"Half • ":"")}−{Taken} HP";
        Record(Response);
        Record($"Damage {rolls} = {damage} • {absorbed} absorbed");
        TakeDamage(Taken);
    }
    void TakeDamage(int amount)
    {
        Hp=Math.Max(0,Hp-amount);
        if(Hp>0) return;
        Phase=Phase.Roll;
        Warning=null;
        pending.Clear();
        Steps=0;
        Reaction=ActionReady=BonusReady=ExtraStrike=Dodging=Disengaged=Feinting=false;
        Status=Affliction.None;
    }

    // Bolt primes one enemy for the hero's next successful attack or Firestorm.
    public Foe? Marked { get; private set; }
    public Cell? Detonation { get; private set; }
    int Detonate(Foe foe,bool crit=false)
    {
        if(Marked!=foe) return 0;
        Marked=null;
        Detonation=foe.Place;
        var (extra,dice)=Damage(1,6,crit);
        Record($"Arc mark • {foe.Name} • +{dice} damage");
        return extra;
    }
    // Basis points preserve even a 1-in-400 chance without rounding to zero or 100%.
    public int HitChance(int card,Foe foe)
    {
        int hits=Math.Clamp(21+AttackBonus(card)-foe.AC,1,19);
        bool adv=Foresight || Feinting,dis=Disadvantage(card);
        return 25*(adv==dis?20*hits:adv?400-(20-hits)*(20-hits):hits*hits);
    }
}

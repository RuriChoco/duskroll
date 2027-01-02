using System;
using System.Linq;

namespace Duskroll;

public enum Gift { Vigor, Precision, Sorcery }
public enum Region { Vale, Orchard, Glacier, Deep }

public partial class Run
{
    static readonly string[] Sets=["Ash","Oak","Tide","Star"];
    readonly int[] gifts=new int[3];
    public bool Below => Round>FerryRound;
    public Region Land => Round switch { <=3=>Region.Vale,<=6=>Region.Orchard,<=10=>Region.Glacier,_=>Region.Deep };
    public string RegionName => Land switch {
        Region.Vale=>"Lantern Vale",Region.Orchard=>"Cinder Orchard",Region.Glacier=>"Rime Pass",_=>"The Drowned City"
    };
    public bool ChimeTaken { get; private set; }
    public int Chimes { get; private set; }
    public const int Choir=6;
    public bool Restored => Chimes>=Choir;
    public int Tonics { get; private set; }
    public bool Ward { get; private set; }
    public bool Foresight { get; private set; }
    public bool EventResolved { get; private set; }
    public bool EventPending => Phase==Phase.Visit && !EventResolved &&
        Choice?.Stop is Stop.Garden or Stop.Beacon or Stop.Oracle;
    public bool TrainingCamp => Phase==Phase.Camp && Round%3==0;
    public int Training(Gift gift) => gifts[(int)gift];
    public bool HasSet(string set) => Matching && Equipped[0]?.Set==set;
    public bool TalentReady { get; private set; }
    public string Talent => Mage?"Rekindle":"Second Wind";
    public bool CanTalent => Phase==Phase.Play && BonusReady && TalentReady && (Mage?Slots<MaxSlots:Hp<MaxHp);
    public bool CanDrink => Phase==Phase.Play && BonusReady && Tonics>0 && (Hp<MaxHp || Status!=Affliction.None);
    public bool CanBrew => Phase==Phase.Visit && Choice?.Stop==Stop.Forge && Runes>=2 && Tonics<3;
    public bool CanBuyTonic => Phase==Phase.Visit && Choice?.Stop==Stop.Trader && Gold>=24 && Tonics<3;
    public Cell? Sigil { get; private set; }
    public bool HealingSigil => Round%2==0;
    public string SigilEffect => HealingSigil?"Spring • Restore 8 HP":"Spark • Restore a slot or gain 6 temporary HP";
    public string Pickup { get; private set; }="";
    public string ChapterLine => Round switch {
        1=>"Mira taps a spoon on the rail. Three short notes. Your childhood signal.",
        2=>"A loose chime bears the name of a street below the river.",
        3=>"The Ember Mage joins you. “That water used to be our town.”",
        4=>"Ash falls from the orchard. The apples are warm to the touch.",
        5=>"Mira flashes her lantern twice. Water has reached the deck.",
        6=>"The last moth sheds a flake of glass. Inside it, a bell swings in silence.",
        7=>"Tracks in the ice lead straight into the frozen river.",
        8=>"Through the ice you see lit windows, and someone closing a curtain.",
        9=>"The ninth bell falls silent. Mira ties her lantern to the mast.",
        11=>"Mira holds the second die up to a window. The lights inside go out.",
        12=>"The houses are empty. Names line the bells in the schoolyard.",
        13=>"“It called roll every morning,” Mira says. “It still thinks they’re here.”",
        14=>Restored?"Six voices answer the chimes. The keeper turns to listen.":
            "The keeper raises its hammer. The whole city draws breath.",
        _=>"The ferry rocks in the shadow of the bell tower."
    };
    public void Descend()
    {
        if(Phase!=Phase.Won || Round!=FerryRound) return;
        Hp=MaxHp;
        Travel();
    }
    public void StockTonic(bool craft)
    {
        if(craft?!CanBrew:!CanBuyTonic) return;
        if(craft) Runes-=2; else Gold-=24;
        Tonics++;
        Message=$"Packed a tonic ({Tonics}/3). Use it from Tactics.";
    }
    public void Drink()
    {
        if(!CanDrink) return;
        BonusReady=false;
        Tonics--;
        int heal=Math.Min(12,MaxHp-Hp);
        Hp+=heal;
        Status=Affliction.None;
        Result=$"Tonic • +{heal} HP • Conditions cleared";
        Record(Result);
    }
    public void UseTalent()
    {
        if(!CanTalent) return;
        BonusReady=TalentReady=false;
        if(Mage)
        {
            Slots++;
            Result="Rekindle • Restored one spell slot";
        }
        else
        {
            int heal=Math.Min(MaxHp-Hp,rng.Next(1,11)+Level);
            Hp+=heal;
            Result=$"Second Wind • +{heal} HP";
        }
        Record(Result);
    }
    public void ResolveEvent(bool risk)
    {
        if(!EventPending || Choice==null) return;
        EventResolved=true;
        if(!risk)
        {
            if(Choice.Stop==Stop.Beacon) { Gold+=30; Message="You sell the brass for 30 gold."; }
            else if(Choice.Stop==Stop.Garden) { Runes+=2;Message="Two root runes come loose."; }
            else { Ward=true;Message="The oracle grants 8 temporary HP for this fight."; }
            return;
        }
        var ability=Choice.Stop switch { Stop.Garden=>Ability.Wis,Stop.Beacon=>Ability.Str,_=>Ability.Int };
        int roll=D20(),mod=Mod(ability);
        bool success=roll+mod>=12;
        Message=$"{ability} {roll} {mod:+0;−0;+0} vs DC 12 • ";
        if(!success) { Gold+=6;Message+="No luck. Found 6 gold."; }
        else if(Choice.Stop==Stop.Beacon)
        {
            Chimes++; Ward=true;
            Message+="A chime answers. +1 chime, +8 temporary HP.";
        }
        else if(Choice.Stop==Stop.Garden)
        {
            Tonics=Math.Min(3,Tonics+2);
            Hp=Math.Min(MaxHp,Hp+12);
            Message+="Restore up to 12 HP and pack up to two tonics.";
        }
        else
        {
            Foresight=true;
            Message+="Advantage on attacks this battle.";
        }
    }
    void CollectSigil()
    {
        Pickup="";
        if(Hero!=Sigil) return;
        Sigil=null;
        if(HealingSigil)
        {
            int heal=Math.Min(MaxHp-Hp,8);
            Hp+=heal;
            Pickup=$"Spring • +{heal} HP";
        }
        else if(Slots<MaxSlots) { Slots++; Pickup="Spark • +1 spell slot"; }
        else { Block=Math.Max(Block,6); Pickup=$"Spark • {Block} temporary HP"; }
        Record(Pickup);
    }
    void PopulateRegion()
    {
        if(Round==1) return;
        Foe Local(int kind) => kind switch {
            0=>new("Briar Imp","thorn",9+Round,4+Round/4),
            1=>new("Glass Seer","seer",10+Round,4+Round/4),
            2=>new("Bell Guard","guard",13+Round,4+Round/4),
            _=>new("River Moth","moth",7+Round,4+Round/4)
        };
        int local=(int)Land;
        Foes[2]=Local(local);
        if(Below) Foes[0]=Local((Round-11)%3);
        Foes[1]=Round switch {
            3=>new("Thorn Prince","thorn",24,5),
            6=>new("Mirrorwing","moth",34,6),
            9=>new("Ice Marshal","guard",39,6),
            12=>new("Blind Astrologer","seer",48,7),
            LastRound=>new("The Tollkeeper","keeper",72,8),
            _=>Foes[1]
        };
    }
    void PlaceEncounter()
    {
        (Cell a,Cell b,Cell c)=Land switch {
            Region.Orchard=>(new Cell(4,1),new Cell(8,2),new Cell(6,5)),
            Region.Glacier=>(new Cell(6,0),new Cell(7,4),new Cell(2,1)),
            Region.Deep=>(new Cell(2,5),new Cell(8,3),new Cell(6,1)),
            _=>(new Cell(5,1),new Cell(7,3),new Cell(5,4))
        };
        Foes[0].Place=a; Foes[1].Place=b; Foes[2].Place=c;
        Sigil=Round==1?null:new Cell(5,Round%2==0?2:3);
        foreach(var foe in Foes) Rocks.Remove(foe.Place);
        if(Sigil is Cell tile) Rocks.Remove(tile);
    }
}

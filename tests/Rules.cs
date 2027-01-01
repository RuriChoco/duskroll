using Duskroll;

static void Check(bool condition,string label)
{
    if(!condition) throw new Exception(label);
}
string profile=Path.GetTempFileName();
try
{
    var saved=new Preferences(true,false,true,true);
    saved.Write(profile);
    Check(Preferences.Read(profile)==saved,"Preferences round trip");
    File.WriteAllText(profile,"[player]\r\n\r\nmage=true\r\n\r\n[audio]\r\n\r\nmute=false\r\n");
    Check(Preferences.Read(profile)==new Preferences(true,false,false,false),"Legacy migration");
    foreach(string contents in new[]{"",new string('X',1024),"[player]\nmage=true\n[audio]\nmute=false\ngold=1234",
                                     "[player]\nmage=true\n[audio]\nmute=1","[player]\nmage=Object()\n[audio]\nmute=false"})
    {
        File.WriteAllText(profile,contents);
        Check(Preferences.Read(profile)==default,"Invalid preference data");
    }
}
finally { File.Delete(profile); }
var ranks=Enumerable.Range(0,100).Select(Run.Boss).ToArray();
Check(ranks.Count(x=>x==Rank.Ancient)==2 && ranks.Count(x=>x==Rank.Elite)==8 &&
    ranks.Count(x=>x==Rank.Normal)==10,"Boss distribution");
var stops=new HashSet<Stop>();
for(int seed=0;seed<1000;seed++)
{
    var map=new Crossroads(seed,1);
    Check(map.Routes.Select(r=>r.Stop).Distinct().Count()==3,"Three choices");
    foreach(var r in map.Routes)
    {
        stops.Add(r.Stop);
        var path=map.Path(Crossroads.Spawn,r.Place+new Cell(0,1));
        Check(path.Count>0 && path.All(map.Walkable) && path.Any(c=>map.At(c)==Tile.Bridge),"Connected crossings");
    }
}
Check(stops.Count==5,"Special events");
static void Visit(Run r,Stop stop)
{
    var route=r.Map.Routes.Where((_,i)=>r.Accessible(i)).First(x=>x.Stop==stop);
    r.Visit();
    r.EnterRound();
    Check(r.Phase==Phase.Travel && !r.Move(route.Place),"Remote visits");
    for(int i=0;i<3;i++)
    {
        if(r.Accessible(i)) continue;
        foreach(var cell in r.Map.Path(r.Hero,r.Map.Routes[i].Place+new Cell(0,1)))
            Check(r.Move(cell),"Explore locked path");
        r.Visit();
        Check(r.Phase==Phase.Travel && r.Choice==null,"Reject disconnected path");
    }
    foreach(var cell in r.Map.Path(r.Hero,route.Place+new Cell(0,1)))
        Check(r.Move(cell),"Travel movement");
    Check(!r.Move(route.Place),"Landmark is solid");
    r.Visit();
    int gold=r.Gold,runes=r.Runes;
    r.Visit(); r.Forge(-1);r.Forge(4);r.Buy(3);r.Buy(-1);
    if(stop!=Stop.Trader) r.Buy(0);
    if(stop!=Stop.Forge) r.Forge(0);
    Check(r.Choice==route && r.Phase==Phase.Visit && r.Gold==gold && r.Runes==runes,"Service restrictions");
}
int[] weights=[7,7,7,6,6,6,6,5,5,5,5,5,5,5,5,4,4,3,3,1];
Check(Enumerable.Range(0,100).Select(Run.D20).SequenceEqual(
    weights.SelectMany((weight,i)=>Enumerable.Repeat(i+1,weight))),"Weighted d20 odds");
for(int ticket=0;ticket<100;ticket++)
{
    var rng=new CheckRandom(8);
    var r=new Run(false,rng);
    Visit(r,Stop.Trader);
    r.EnterRound();
    int[] values=Enumerable.Range(0,4).Select(r.Value).ToArray();
    int expected=Run.D20(ticket),baseHit=r.Incoming;
    rng.Ticket=ticket;
    r.Roll();
    Check(r.Die==expected && r.Mana==(expected<8?3:expected<16?4:5),"Turn roll");
    Check(r.Steps==(expected is >=3 and <=5?2:3),"Slow affects movement");
    int change=expected<=2?-2:expected==20?2:0;
    for(int i=0;i<4;i++)
        Check(r.Value(i)==values[i]+(i==2?0:change),"Attack modifier and Guard immunity");
    int incoming=baseHit-(expected is >=16 and <=19?1:0);
    Check(r.Incoming==incoming,"Shaken damage preview");
    r.Play(3,0);
    Check(r.Accuracy==expected,"Weighted attack roll");
    int hp=r.Hp;
    r.EndTurn();
    Check(r.Hp==hp-incoming && r.Effect==TurnEffect.None && r.Value(3)==values[3],"Turn effect expires");
}
// Rain and Weakened stack. An independent, successful attack must still deal at least 1.
foreach(int damage in new[]{1,2,6})
{
    var rng=new CheckRandom(8);
    var r=new Run(false,rng);
    int trader=Array.FindIndex(r.Map.Routes,route=>route.Stop==Stop.Trader);
    r.Map.Routes[trader]=r.Map.Routes[trader] with {Weather=Weather.Rain};
    Visit(r,Stop.Trader);
    r.EnterRound();
    rng.Ticket=0;
    r.Roll();
    rng.Ticket=50;
    rng.FireDie=damage;
    r.Play(1);
    Check(r.Effect==TurnEffect.Weakened && r.Value(1)==-1 && r.LastAmount==Math.Max(1,damage-1),
        "Weakened Firestorm in rain");
}
var sample=new Run(false,new CheckRandom(4){Ticket=60});
Visit(sample,Stop.Trader);
sample.Buy(0);
int balance=sample.Gold;
sample.Buy(0);
Check(sample.Gold==balance && sample.Equipped[0]!=null,"No repeated purchases");
sample.EnterRound();
sample.Roll();
int mp=sample.Mana;
sample.Roll(); sample.Play(-1);sample.Play(4);sample.Play(0,0);sample.Play(3,7);
Check(sample.Mana==mp && sample.Steps==3 && !sample.Move(new(5,3)),"No teleport, reroll or illegal attacks");
Check(sample.Move(new(4,3)) && sample.Move(new(4,4)) && !sample.Move(new(5,4)) &&
      sample.Move(new(4,3)) && !sample.Move(new(4,4)),"Step limit and unit collision");
sample.Play(2);
sample.Play(2);
Check(sample.Block is >=7 and <=10 && sample.Mana==mp-1,"Guard once");
while(sample.Phase!=Phase.Lost) { sample.Roll(); sample.EndTurn(); }
Check(sample.Hp==0,"Loss");
int crits=0,misses=0,goblins=0;
var dice=new HashSet<int>();
foreach(bool mage in new[]{false,true})
{
    int wins=0;
    for(int seed=0;seed<500;seed++)
    {
        var r=new Run(mage,new Random(seed));
        for(int step=0;step<800 && r.Phase is not (Phase.Won or Phase.Lost);step++)
        {
            if(r.Phase==Phase.Camp) r.Continue();
            if(r.Phase==Phase.Travel)
            {
                var stop=r.Round%2==1 ? Stop.Forge : Stop.Trader;
                var options=r.Map.Routes.Where((_,i)=>r.Accessible(i)).Select(n=>n.Stop).ToArray();
                if(!options.Contains(stop)) stop=options.First();
                if(r.Hp<r.MaxHp-20 && options.Contains(Stop.Shrine)) stop=Stop.Shrine;
                Visit(r,stop);
                if(stop==Stop.Trader)
                {
                    if(r.Hp<r.MaxHp-8) r.Heal();
                    foreach(int slot in new[]{1,0})
                        if(r.Offers[slot]!.Level>(r.Equipped[slot]?.Level??0)) r.Buy(slot);
                }
                if(stop==Stop.Forge)
                    while(r.Runes>0) r.Forge(1);
                r.EnterRound();
                if(r.Foes.Any(f=>f.Sprite=="loot")) goblins++;
            }
            if(r.Phase==Phase.Roll) r.Roll();
            var living=r.Foes.Where(f=>f.Alive).ToArray();
            Check(living.Select(f=>f.Place).Distinct().Count()==living.Length && r.Open(r.Hero),"Occupancy");
            int target=Array.IndexOf(r.Foes,living.MinBy(f=>f.Place.Distance(r.Hero)*1000+f.Hp));
            for(int i=0;i<3 && !r.InRange(0,target);i++)
            {
                var from=r.Hero;
                var next=Cell.Directions.Select(d=>from+d).Where(r.Open)
                    .MinBy(c=>c.Distance(r.Foes[target].Place));
                if(!r.Move(next)) break;
            }
            int card=r.CanPlay(1) && Enumerable.Range(0,3).Count(i=>r.InRange(1,i))>=2 ? 1 :
                r.InRange(0,target) ? 0 : r.CanPlay(3) && r.InRange(3,target) ? 3 : 2;
            if(!r.CanPlay(card)) { r.EndTurn();continue; }
            int bonus=r.Value(card);
            r.Play(card,target);
            dice.Add(Run.Sides(card));
            if(r.Accuracy==20) crits++;
            if(r.Accuracy is >=1 and <=3) { misses++; Check(r.LastAmount==0,"Miss"); }
            else Check(r.DamageRoll>=1 && r.DamageRoll<=Run.Sides(card) &&
                       r.LastAmount==Math.Max(1,r.DamageRoll*(r.Accuracy==20?2:1)+bonus),"Damage calculation");
        }
        Check(r.Phase==Phase.Lost || (r.Phase==Phase.Won && r.Round==10),"Terminal state");
        if(r.Phase==Phase.Won) wins++;
    }
    Console.WriteLine($"{(mage?"Mage":"Knight")} wins: {wins}/500");
    Check(wins>0,"Winnable");
}
Check(crits>0 && misses>0 && goblins>0 && dice.Count==4,"Random event coverage");
Console.WriteLine($"Passed 3,000 routes and 1,000 runs. Critical hits: {crits}; misses: {misses}; goblins: {goblins}.");

sealed class CheckRandom(int seed):Random(seed)
{
    public int? Ticket;
    public int? FireDie;
    public override int Next(int min,int max) => min==1 && max==7 && FireDie.HasValue ? FireDie.Value : base.Next(min,max);
    public override int Next(int maxValue) => maxValue==100 && Ticket.HasValue ? Ticket.Value : base.Next(maxValue);
}

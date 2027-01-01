using Duskroll;

static void Check(bool condition,string label)
{
    if(!condition) throw new Exception(label);
}
string profile=Path.GetTempFileName();
try
{
    var saved=new Preferences(true,false,true,true,true);
    saved.Write(profile);
    Check(Preferences.Read(profile)==saved,"Preferences round trip");
    File.WriteAllText(profile,"[player]\nmage=true\n[audio]\nmute=false\nmusic_off=true\nskip_tutorial=true\n");
    Check(Preferences.Read(profile)==new Preferences(true,false,true,true),"Four-flag profile migration");
    File.AppendAllText(profile,"reduced_motion=invalid\n");
    Check(Preferences.Read(profile)==default,"Invalid motion preference");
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
    Check(r.Die==expected && r.Mana==4 && r.Ambush==(expected<8),"Initiative and fixed mana");
    Check(r.Steps==(expected switch {>=3 and <=5=>2, >=6 and <=9=>4, _=>3}),"Movement effects");
    int change=expected<=2?-2:expected==20?2:0;
    for(int i=0;i<4;i++)
        Check(r.Value(i)==values[i]+(i==2?(expected is >=6 and <=9?-2:0):change)
            +(i==3 && expected is >=10 and <=15?2:0),"Turn skill modifiers");
    int incoming=baseHit-(expected is >=16 and <=19?1:0);
    Check(r.Incoming==incoming,"Shaken damage preview");
    if(r.Ambush)
    {
        rng.Ticket=90;
        r.Respond();
        Check(r.Phase==Phase.Play && r.Defense>=16 && r.Hp==r.MaxHp && r.Turn==1,"Lost initiative");
    }
    Check(r.CanPlay(2)==(expected!=1),"Curse locks Guard");
    rng.Ticket=ticket;
    r.Play(3,0);
    Check(r.Accuracy==expected,"Weighted attack roll");
    int hp=r.Hp,risk=r.Incoming;
    Check(!r.CanReroll,"No rerolls after an action");
    r.EndTurn();
    r.Respond();
    int hit=expected>=16?0:Math.Max(0,risk-(expected>=10?2:0));
    Check(r.Defense==expected && r.Hp==hp-hit && r.Effect==TurnEffect.None && !r.Cursed,"Defense and expiry");
    Check((r.CounterTarget!=null)==(expected==20),"Counter on 20");
    Check((r.Status!=Affliction.None)==(hit>0 && expected<9),"Saving throw");
    r.Respond();
    Check(r.Hp==hp-hit && r.Turn==2,"Cannot repeat enemy turn");
}
var luckRng=new CheckRandom(8);
var push=new Run(false,luckRng);
Visit(push,Stop.Trader);
push.EnterRound();
luckRng.Ticket=60;
push.Roll();
luckRng.Ticket=0;
push.Reroll();
Check(push.Mana==3 && push.Cursed && push.CanReroll && !push.Ambush,"Reroll curse");
luckRng.Ticket=99;
push.Reroll();
Check(push.Mana==3 && push.Die==20 && push.Hp==push.MaxHp-4 && !push.CanReroll && !push.CanPlay(2),"HP reroll");
push.Reroll();
Check(push.Rerolls==2 && push.Hp==push.MaxHp-4,"Reroll cap");
foreach(var (sprite,status) in new[]{("bat",Affliction.Dazed),("skull",Affliction.Hexed),("slime",Affliction.Poisoned)})
{
    var rng=new CheckRandom(8);
    var r=new Run(false,rng);
    Visit(r,Stop.Trader);
    r.EnterRound();
    r.Foes[1]=new Foe("Attacker",sprite,20,12){Place=new(4,3)};
    rng.Ticket=60;
    r.Roll();
    r.EndTurn();
    rng.Ticket=0;
    r.Respond();
    Check(r.Status==status && r.Save==1 && r.Taken==12,"Failed saving throw");
    rng.Ticket=60;
    r.Roll();
    Check(r.Steps==(status==Affliction.Dazed?2:3) && r.Value(0)==(status==Affliction.Hexed?3:4),
        "Daze and hex penalties");
    rng.Ticket=90;
    r.EndTurn();
    r.Respond();
    Check(r.Taken==(status==Affliction.Poisoned?2:0) && r.Status==Affliction.None && r.Save==0,
        "Poison bypasses dodge; status expires");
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
    rng.Ticket=90;
    r.Respond();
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
int focused=sample.Value(3);
Check(sample.Move(new(4,3)) && sample.Value(3)==focused-2 && !sample.CanReroll &&
      sample.Move(new(4,4)) && !sample.Move(new(5,4)) &&
      sample.Move(new(4,3)) && !sample.Move(new(4,4)),"Step limit and unit collision");
sample.Play(2);
sample.Play(2);
Check(sample.Block is >=7 and <=10 && sample.Mana==mp-1,"Guard once");
while(sample.Phase!=Phase.Lost) { sample.Roll(); sample.EndTurn(); sample.Respond(); }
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
            if(r.Phase==Phase.Camp)
            {
                Check(r.Dice.Count>=2 && r.Luck is >=1 and <=20,"Luck and collectible dice");
                r.Continue();
                r.EquipDie(Relic.Vale);
                int armor=r.Armor,attack=r.Value(0);
                foreach(var die in r.Dice)
                {
                    r.EquipDie(die);
                    Check(r.EquippedDie==die,"Equip found die");
                    Check(r.Armor==armor+(die==Relic.Frost?2:0) &&
                          r.Value(0)==attack+(die==Relic.Cursed?3:die==Relic.Blood && r.Hp*2<=r.MaxHp?2:0),
                          "Collectible die perks");
                }
            }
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
            if(r.Phase==Phase.Reply) { r.Respond();continue; }
            var equipped=r.EquippedDie;
            r.EquipDie(Relic.Vale);
            Check(r.EquippedDie==equipped && r.Cursed==(r.Die<=(equipped==Relic.Cursed?5:1)),"Locked die and curse threshold");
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
            int card=r.CanPlay(2) && r.Incoming>=9 ? 2 :
                r.CanPlay(1) && Enumerable.Range(0,3).Count(i=>r.InRange(1,i))>=2 ? 1 :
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
Check(crits>0 && misses>0 && goblins>0 && dice.Count==4,$"Random event coverage: {crits}, {misses}, {goblins}, dice {string.Join(',',dice)}");
Console.WriteLine($"Passed 3,000 routes and 1,000 runs. Critical hits: {crits}; misses: {misses}; goblins: {goblins}.");

sealed class CheckRandom(int seed):Random(seed)
{
    public int? Ticket;
    public int? FireDie;
    public override int Next(int min,int max) => min==1 && max==7 && FireDie.HasValue ? FireDie.Value : base.Next(min,max);
    public override int Next(int maxValue) => maxValue==100 && Ticket.HasValue ? Ticket.Value : base.Next(maxValue);
}

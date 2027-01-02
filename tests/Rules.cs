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
    var map=new Crossroads(seed,1+seed%Run.LastRound);
    Check(map.Path(Crossroads.Spawn,map.Chime).Count>0,"Reachable lost chime");
    Check(map.Routes.Select(r=>r.Stop).Distinct().Count()==3,"Three choices");
    foreach(var r in map.Routes)
    {
        stops.Add(r.Stop);
        var path=map.Path(Crossroads.Spawn,r.Place+new Cell(0,1));
        Check(path.Count>0 && path.All(map.Walkable) && path.Any(c=>map.At(c)==Tile.Bridge),"Connected crossings");
    }
}
Check(stops.Count==8,"Special events");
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
static (Run r,Scripted dice) Battle(bool mage=false, bool start=true)
{
    var dice=new Scripted();
    var r=new Run(mage,dice);
    Visit(r,Stop.Trader);
    r.EnterRound();
    if(start)
    {
        dice.Set(20,1,2,3);
        r.Roll();
        Check(r.Phase==Phase.Play && r.Steps==6 && r.Slots==r.MaxSlots,"Start turn");
    }
    return (r,dice);
}
{
    var (r,d)=Battle(start:false);
    d.Set(10,10,9,14);
    r.Roll();
    Check(r.Initiative==11 && r.Acting==r.Foes[0],"DEX initiative, stable enemy tie");
    var start=r.Foes[0].Place;
    var path=r.AdvancePath(r.Foes[0]);
    Check(r.Foes[0].Place==start && path.All(r.Open),"Preview a turn without moving");
    Check(path.SequenceEqual(new Cell[]{new(5,2),new(5,3),new(4,3)}),"Follow the corner without a diagonal shortcut");
    r.Respond();
    Check(r.Foes[0].Place==path[^1] && r.AdvancePath(r.Foes[0]).Count==0,"Stop in reach at predicted tile");
    Check(r.Acting==r.Foes[0] && r.Threat(r.Foes[0]),"Move then attack");
    d.Set(1,1);
    r.Respond();
    Check(r.Acting==r.Foes[2],"Second fast enemy");
    r.Respond();
    r.Respond();
    Check(r.Phase==Phase.Play,"Hero wins tie");
    r.EndTurn();
    Check(r.Acting==r.Foes[1],"Wrap to slower enemy");
    d.Set(12,5,10);
    r.Respond();
    Check(r.Taken==7 && r.Hp==33 && r.Status==Affliction.Hexed && r.AC==14,"AC tie and failed WIS save");
    Check(r.Acting==r.Foes[0],"Initiative persists");
}
for(int face=1;face<=20;face++)
{
    var (r,d)=Battle();
    Check(r.Mod(Ability.Cha)==-1 && r.AttackBonus(0)==5 && r.SaveBonus(Ability.Con)==5,"Modifiers");
    r.Foes[0].Place=new(4,3);
    r.Play(0,1);r.Play(3,7);r.Play(-1);r.Play(4);r.Roll();
    Check(r.ActionReady && r.Die==20 && !r.Move(new(4,3)) && !r.Move(new(5,3)),"Illegal actions");
    d.Set(face,3,6);
    r.Play(0,0);
    Check(r.Accuracy==face && !r.ActionReady && r.BonusReady,"Fair d20 and action");
    Check(r.DamageRoll==(face==20?9:face>=10?3:0),"AC 15 and independent crit dice");
    Check(r.LastAmount==(face<10?0:r.DamageRoll+r.Value(0)),"Damage modifier once");
    d.Set(3);
    r.Play(2);
    Check(!r.CanPlay(2) && r.Block==3+r.Value(2) && r.Move(new(3,2)),"Guard and move after action");
}
{
    var (r,d)=Battle();
    d.Set(4,3,5,1,20,10);
    r.Play(1);
    Check(r.DamageRoll==12 && r.Slots==0 && r.Accuracy==0,"Firestorm slot");
    Check(r.DamageAt(r.Foes[0].Place)==r.LastAmount && r.DamageAt(r.Foes[1].Place)==r.LastAmount/2,
        "Individual DEX saves");
    r.EndTurn();
    d.Set(1);
    while(r.Phase==Phase.Reply) r.Respond();
    Check(!r.CanPlay(1) && r.CanPlay(3),"Cantrip without slots");
}
foreach(bool adjacent in new[]{true,false})
foreach(bool feint in new[]{true,false})
{
    var (r,d)=Battle(true);
    if(adjacent) r.Foes[0].Place=new(4,3);
    if(feint) r.Use(Tactic.Feint);
    Check(r.CanPlay(2)!=feint && r.AttackBonus(3)==5 && r.SpellDC==13,"Bonus action and casting");
    d.Set(12,feint==adjacent?6:adjacent?2:18,6);
    r.Play(3,1);
    Check(r.Accuracy==(feint==adjacent?12:feint?18:2),"Advantage, disadvantage, cancellation");
}
foreach(var tactic in Enum.GetValues<Tactic>())
{
    var (r,d)=Battle();
    var foe=r.Foes[0];
    foe.Place=new(4,3);
    r.Use(tactic);
    Check(r.Steps==(tactic==Tactic.Dash?12:6),"Dash");
    d.Set(18,1,12);
    Check(r.Move(new(2,3)),"Retreat");
    Check(foe.Reaction==(tactic==Tactic.Disengage),"Disengage and enemy reaction");
    Check(r.Hp==(tactic is Tactic.Disengage or Tactic.Dodge?40:37),"Dodge and opportunity damage");
    int hp=r.Hp;
    Check(r.Move(new(3,3)) && r.Move(new(2,3)) && r.Hp==hp,"No duplicate opportunity");
}
{
    var (r,d)=Battle();
    r.Foes[1].Place=new(4,3);
    r.EndTurn();
    d.Set(1,14,4);
    r.Respond();
    Check(!r.Reaction && r.CounterDamage>0 && r.Foes[1].Place.Distance(r.Hero)>1,"Hero opportunity attack");
}
foreach(int[] saves in new int[][]{[1,9],[10,11,10],[20]})
{
    var (r,d)=Battle();
    r.Foes[1]=new Foe("Boss","king",60,33){Place=new(4,3),Initiative=14};
    r.EndTurn();
    d.Set(20,4,5);
    r.Respond();
    Check(r.Phase==Phase.Roll && r.Hp==0 && !r.CanEquip && !r.CanPlay(0),"Downed");
    d.Set(saves);
    foreach(int n in saves) r.Roll();
    Check(saves[0]==1?r.Phase==Phase.Lost:r.Phase==Phase.Play && r.Hp==1 && r.Successes==0,"Death saves");
}
foreach(var stop in new[]{Stop.Beacon,Stop.Oracle,Stop.Garden})
foreach(var option in new[]{0,1,2})
{
    var dice=new Scripted();
    var r=new Run(false,dice);
    r.Map.Routes[0]=r.Map.Routes[0] with {Stop=stop};
    Visit(r,stop);
    r.EnterRound();
    Check(r.EventPending && r.Phase==Phase.Visit,"Choose before fighting");
    dice.Set(option==2?20:1);
    int gold=r.Gold;
    r.ResolveEvent(option>0);
    Check(r.EventResolved && (option!=1 || r.Gold==gold+6),"Failed event check");
    if(option==2) Check(stop switch {Stop.Beacon=>r.Ward && r.Chimes==1,
        Stop.Garden=>r.Tonics==2,_=>r.Foresight},"Successful event check");
    var state=(r.Runes,r.Chimes,r.Tonics,r.Gold,r.Ward,r.Foresight);
    r.ResolveEvent(option==0);
    Check(state==(r.Runes,r.Chimes,r.Tonics,r.Gold,r.Ward,r.Foresight),"Event already used");
    r.EnterRound();
    Check(r.Block==(r.Ward?8:0),"Ward carries into battle");
    if(r.Foresight)
    {
        dice.Set(20,1,1,1);
        r.Roll();
        dice.Set(1,17,3);
        r.Play(3,1);
        Check(r.Accuracy==17 && r.BonusReady,"Oracle advantage without Feint");
    }
}
{
    var r=new Run(false,new Random(83));
    r.Descend();
    Check(r.Round==1 && r.Phase==Phase.Travel,"No early descent");
    for(int i=0;i<2;i++)
    {
        foreach(var cell in r.Map.Path(r.Hero,r.Map.Chime)) Check(r.Move(cell),"Walk to chime");
        foreach(var cell in r.Map.Path(r.Hero,Crossroads.Spawn)) Check(r.Move(cell),"Return to trail");
    }
    Check(r.Chimes==1 && r.Gold==41,"Cannot farm a chime");
}
{
    var (r,d)=Battle();
    r.Foes[1]=new Foe("Seer","seer",12,5){Place=new(7,3),Initiative=18};
    r.EndTurn();
    d.Set(1,19,4,20);
    r.Respond();
    Check(r.EnemyRoll==19 && r.Taken==7,"Seer rolls with advantage at range");
    var guard=new Foe("Guard","guard",20,6);
    Check(guard.AC==18,"Unbroken guard");
    guard.Hurt(1);
    Check(guard.AC==14,"Wounded guard");
    var boss=new Foe("Keeper","keeper",72,8);
    boss.Hurt(35);
    Check(!boss.Enraged && boss.Attack==8,"Before enrage");
    boss.Hurt(1);
    Check(boss.Enraged && boss.Attack==10 && boss.Bonus==8,"Enrage at half HP");
}
{
    var d=new Scripted();
    var r=new Run(false,d);
    Visit(r,Stop.Trader);
    r.StockTonic(false);
    r.Drink();
    Check(r.Tonics==1,"Cannot spend tonic outside battle");
    r.EnterRound();
    var imp=new Foe("Imp","thorn",14,4){Place=new(4,3)};
    imp.Hurt(7);
    r.Foes[0]=imp;
    d.Set(10,20,1,1,16,6,1);
    r.Roll();
    r.Respond();
    Check(r.Hp==32 && imp.Hp==11 && r.Status==Affliction.Poisoned,"Drain and poison");
    r.Drink();
    Check(r.Hp==40 && r.Status==Affliction.None && r.Tonics==0 && !r.BonusReady && r.ActionReady,
        "Tonic costs only the bonus action");
}
{
    var dice=new Scripted();
    var r=new Run(true,dice);
    Visit(r,Stop.Trader);
    r.StockTonic(true);
    Check(r.Tonics==0,"No brewing at trader");
    r.StockTonic(false);
    Check(r.Tonics==1 && r.Gold==11,"Pack a tonic");
    r.EnterRound();
    dice.Set(20,1,2,3);
    r.Roll();
    r.Play(1);
    r.UseTalent();
    Check(!r.TalentReady && !r.BonusReady && r.Slots==2,"Rekindle once");
}
{
    var (r,d)=Battle();
    d.Set(15,6,20);
    r.EndTurn();
    r.Respond();
    d.Set(1,1);
    while(r.Phase==Phase.Reply) r.Respond();
    Check(r.CanTalent && r.Hp==32,"Wounded Knight");
    d.Set(4);
    r.UseTalent();r.UseTalent();
    Check(r.Hp==39 && !r.TalentReady && !r.BonusReady,"Second Wind once");
}
{
    var r=new Run(false,new Random(31));
    Visit(r,Stop.Forge);
    r.StockTonic(true);
    Check(r.Tonics==0 && r.Runes==1,"Brew requires two runes");
    r.Equipped[0]=new("Star",0,1);
    r.Equipped[1]=new("Star",1,1);
    Check(r.SpellDC==13,"Star pair");
}
{
    var (r,d)=Battle();
    var goblin=r.Foes[0];
    Check(r.HitChance(0,goblin)==5500,"55% vs AC 15");
    r.Use(Tactic.Feint);
    Check(r.HitChance(0,goblin)==7975,"Feint changes hit chance");
    goblin.Place=new(4,3);
    Check(r.HitChance(3,goblin)==4500,"Bolt disadvantage cancels Feint");
    d.Set(11,1);
    r.Play(3,0);
    Check(r.Marked==null && r.Accuracy==11 && r.HitChance(3,goblin)==2025,"Miss cannot prime a foe");
}
foreach(int card in new[]{0,1,3})
{
    var (r,d)=Battle();
    var foe=r.Foes[1]=new Foe("Seer","seer",90,5){Place=new(7,3),Initiative=14};
    r.Foes[0].Hurt(100);r.Foes[2].Hurt(100);
    d.Set(16,4);
    r.Play(3,1);
    Check(r.Marked==foe && r.Detonation==null,"Bolt primes a survivor");
    r.EndTurn();d.Set(1,1);r.Respond();
    d.Set(1);
    r.Play(3,1);
    Check(r.Accuracy==1 && r.Marked==foe,"Miss preserves mark");
    r.EndTurn();d.Set(1,1);r.Respond();
    if(card==0) foe.Place=new(4,3);
    int hp=foe.Hp;
    if(card==1) d.Set(4,4,4,20,5);
    else d.Set(20,3,4,5,6);
    r.Play(card,1);
    int expected=card==1?(12+r.Value(1))/2+5:7+r.Value(card)+11;
    Check(r.Detonation==foe.Place && r.Marked==null && foe.Hp==hp-expected,"Arc dice, crit and save");
}
foreach(int bell in new[]{3,6,9,10,12,15})
{
    for(int y=0;y<Run.Rows;y++)
    for(int x=0;x<Run.Columns;x++)
    {
        var center=new Cell(x,y);
        Check(Run.InPattern(bell,center,center),"Targets original tile");
        Check(Enumerable.Range(0,Run.Columns*Run.Rows).Select(i=>new Cell(i%Run.Columns,i/Run.Columns))
            .Any(c=>Math.Abs(c.X-x)+Math.Abs(c.Y-y)<=3 && !Run.InPattern(bell,center,c)),"Escape in 15 feet");
    }
}
static (Run r,Scripted d) Showdown()
{
    var d=new Scripted();
    var r=new Run(false,d);
    for(int i=1;i<=3;i++)
    {
        Visit(r,r.Map.Routes[1].Stop);
        r.ResolveEvent(false);
        r.EnterRound();
        r.Foes[0].Hurt(200);r.Foes[2].Hurt(200);
        d.Set(20,1,1,1);
        r.Roll();
        if(i==3) break;
        r.Foes[1].Hurt(r.Foes[1].Hp-1);
        d.Set(20,6,6);
        r.Play(3,1);
        Check(r.Phase==Phase.Camp && r.Warning==null,"No telegraph on ordinary waves");
        r.Continue();
    }
    Check(r.Guardian==r.Foes[1] && r.Warning==r.Hero && r.InDanger(r.Hero),"Boss telegraphs before turn");
    return (r,d);
}
{
    var (r,d)=Showdown();
    var original=r.Hero;
    Check(r.Move(new(2,3)) && r.Move(new(1,3)) && !r.InDanger(r.Hero) && r.Warning==original,"Locked target");
    int hp=r.Hp;
    r.EndTurn();
    Check(r.Casting,"Cast replaces attack");
    r.Respond();
    Check(r.Hp==hp && r.Taken==0 && r.EnemyMiss && r.Warning==null && r.Phase==Phase.Play,"Escape consumes turn");
    r.EndTurn();
    while(r.Phase==Phase.Reply) r.Respond();
    Check(r.Turn==3 && r.Warning==r.Hero,"Retargets every other turn");
}
{
    var (r,d)=Showdown();
    int hp=r.Hp;
    r.Use(Tactic.Dodge);
    r.EndTurn();
    d.Set(1,20,5,6);
    r.Respond();
    Check(r.Save==20 && r.Hp==hp-5 && r.Phase==Phase.Play,"Dodge grants advantage, save rounds down");
}
{
    var (r,d)=Showdown();
    r.Foes[1].Hurt(r.Foes[1].Hp-1);
    d.Set(20,5,5);
    r.Play(3,1);
    Check(r.Warning==null && r.Phase==Phase.Camp,"Killing the boss cancels the cast");
}
int crits=0,misses=0,goblins=0,deaths=0,brews=0,sigils=0,evades=0,bursts=0;
var seen=new HashSet<string>();
var endings=new HashSet<bool>();
foreach(bool mage in new[]{false,true})
{
    int wins=0,rescues=0;
    for(int seed=0;seed<500;seed++)
    {
        var r=new Run(mage,new Random(seed));
        for(int step=0;step<1800 && r.Phase!=Phase.Lost;step++)
        {
            if(r.Phase==Phase.Won)
            {
                if(r.Below) { endings.Add(r.Restored);break; }
                rescues++;
                r.Descend();
                Check(r.Round==11 && r.Hp==r.MaxHp && Enumerable.Range(0,3).All(r.Accessible),"Chapter II");
            }
            if(r.Phase==Phase.Camp)
            {
                Check(r.Dice.Count>=2 && r.Luck is >=0 and <=20,"Loot");
                var gift=(Gift)(seed%3);
                int expected=r.Training(gift)+(r.TrainingCamp?1:0);
                r.Continue(gift);
                Check(r.Training(gift)==expected,"Gift progression");
                r.EquipDie(Relic.Vale);
                int ac=r.AC;
                foreach(var die in r.Dice)
                {
                    r.EquipDie(die);
                    Check(r.AC==ac+(die==Relic.Frost?1:die==Relic.Cursed?-2:0),"Die AC");
                    Check(r.Speed==(die==Relic.Gale?8:6) && r.InitiativeBonus==r.Mod(Ability.Dex)+(die==Relic.Dawn?3:0),"Gale and Dawn");
                }
                r.EquipDie(r.Dice.Contains(Relic.Frost)?Relic.Frost:Relic.Vale);
            }
            if(r.Phase==Phase.Travel)
            {
                if(seed%2==0)
                {
                    int count=r.Chimes;
                    foreach(var tile in r.Map.Path(r.Hero,r.Map.Chime)) Check(r.Move(tile),"Chime path");
                    Check(r.ChimeTaken && r.Chimes==count+1,"Collected chime");
                    foreach(var tile in r.Map.Path(r.Hero,Crossroads.Spawn)) Check(r.Move(tile),"Return from chime");
                }
                var stop=r.Round%2==1?Stop.Forge:Stop.Trader;
                var options=r.Map.Routes.Where((_,i)=>r.Accessible(i)).Select(n=>n.Stop).ToArray();
                if(!options.Contains(stop)) stop=options.First();
                if(r.Hp<r.MaxHp-20 && options.Contains(Stop.Shrine)) stop=Stop.Shrine;
                Visit(r,stop);
                r.ResolveEvent(seed%2==1);
                if(stop==Stop.Trader)
                {
                    if(r.Hp<r.MaxHp-8) r.Heal();
                    foreach(int slot in new[]{1,0})
                        if(r.Offers[slot]!.Level>(r.Equipped[slot]?.Level??0)) r.Buy(slot);
                }
                if(stop==Stop.Forge)
                {
                    if(seed%4==0 && r.CanBrew)
                    {
                        var old=(r.Tonics,r.Runes);
                        r.StockTonic(true);
                        Check((r.Tonics,r.Runes)==(old.Tonics+1,old.Runes-2),"Brew costs two runes");
                        brews++;
                    }
                    while(r.Runes>0) r.Forge(1);
                }
                r.EnterRound();
                foreach(var foe in r.Foes) seen.Add(foe.Name);
                Check(r.Foes.All(f=>!r.Rocks.Contains(f.Place)) && r.Open(r.Hero),"Valid enemy placement");
                if(r.Round>1) Check(r.Sigil is Cell sigil && r.Open(sigil),"Usable sigil");
                if(r.Foes.Any(f=>f.Sprite=="loot")) goblins++;
            }
            if(r.Phase==Phase.Roll) { if(r.Hp==0) deaths++;r.Roll();continue; }
            if(r.Phase==Phase.Reply) { r.Respond();continue; }
            var living=r.Foes.Where(f=>f.Alive).ToArray();
            Check(living.Select(f=>f.Place).Distinct().Count()==living.Length && r.Open(r.Hero),"Occupancy");
            if(r.CanDrink && r.Hp<r.MaxHp-11) { r.Drink();continue; }
            if(r.CanTalent && (r.Mage || r.MaxHp-r.Hp>=7)) { r.UseTalent();continue; }
            if(r.CanPlay(2)) { r.Play(2);continue; }
            if(!r.ActionReady && !r.ExtraStrike)
            {
                if(r.InDanger(r.Hero) && r.Steps>0)
                {
                    bool Safe(List<Cell> path)
                    {
                        var from=r.Hero;
                        foreach(var to in path)
                        {
                            if(r.Foes.Any(f=>r.Provokes(f,from,to))) return false;
                            from=to;
                        }
                        return path.Count>0;
                    }
                    var exit=Enumerable.Range(0,Run.Rows*Run.Columns).Select(i=>new Cell(i%Run.Columns,i/Run.Columns))
                        .Where(c=>!r.InDanger(c) && r.Open(c)).OrderBy(c=>c.Distance(r.Hero))
                        .Select(c=>Crossroads.Search(r.Hero,c,r.Open,r.Steps)).FirstOrDefault(Safe);
                    if(exit!=null)
                    {
                        foreach(var cell in exit) Check(r.Move(cell),"Move off projected attack");
                        Check(!r.InDanger(r.Hero),"Outside projection");
                        evades++;
                    }
                }
                r.EndTurn();
                continue;
            }
            int target=Array.IndexOf(r.Foes,living.MinBy(f=>f.Place.Distance(r.Hero)*1000+f.Hp));
            bool fire=r.CanPlay(1) && living.Count(f=>f.Place.Distance(r.Hero)<=4)>=2;
            while(!fire && r.Steps>0 && !r.InRange(0,target) && !mage)
            {
                var next=Cell.Directions.Select(d=>r.Hero+d).Where(r.Open).MinBy(c=>c.Distance(r.Foes[target].Place));
                bool pickup=r.Sigil==next;
                if(!r.Move(next)) break;
                if(pickup)
                {
                    Check(r.Sigil==null && r.Pickup.Length>0,"Sigil consumed");
                    sigils++;
                }
            }
            if(r.Phase!=Phase.Play) continue;
            int card=fire?1:!mage && r.InRange(0,target)?0:3;
            if(!r.CanPlay(card) || !r.InRange(card,target)) { r.EndTurn();continue; }
            r.Play(card,target);
            if(r.Detonation!=null) bursts++;
            if(r.Accuracy==20) crits++;
            if(r.Accuracy>0 && r.DamageRoll==0) misses++;
            if(r.Accuracy==1) Check(r.LastAmount==0,"Natural 1");
            if(r.Level>=5 && card==3) Check(r.Count(3)==2,"Cantrip scaling");
        }
        Check(r.Phase==Phase.Lost || (r.Phase==Phase.Won && r.Level==7 && r.Round==15),"Terminal state");
        if(r.Phase==Phase.Won) wins++;
    }
    Console.WriteLine($"{(mage?"Mage":"Knight")} rescues: {rescues}/500; Chapter II wins: {wins}/500");
    Check(wins>0,"Winnable");
}
Check(crits>0 && misses>0 && goblins>0 && deaths>0 && brews>0 && sigils>0,"Random event coverage");
Check(endings.Count==2 && new[]{"Thorn Prince","Mirrorwing","Ice Marshal","Blind Astrologer","The Tollkeeper"}.All(seen.Contains),
    "Both endings and all chapter bosses");
Check(evades>0 && bursts>0,"Tactical choices");
Console.WriteLine($"Passed 3,000 routes and 1,000 runs. Crits {crits}, misses {misses}, goblins {goblins}, death saves {deaths}, evades {evades}, arc bursts {bursts}.");

sealed class Scripted():Random(8)
{
    Queue<int> values=new();
    public void Set(params int[] next) => values=new(next);
    public override int Next(int min,int max)
    {
        if(!values.TryDequeue(out int n)) return base.Next(min,max);
        if(n<min || n>=max) throw new Exception($"Unexpected roll {n} for [{min},{max})");
        return n;
    }
}

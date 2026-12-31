using Duskroll;

static void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
}
var rolls = Enumerable.Range(0,100).Select(Run.Boss).ToArray();
Check(rolls.Count(r=>r==Rank.Ancient)==2 && rolls.Count(r=>r==Rank.Elite)==8 &&
      rolls.Count(r=>r==Rank.Normal)==10, "Boss probabilities");
var invalid = new Run();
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
invalid.Play(0,0);
invalid.Continue();
Check(invalid.Foes[0].Hp==13 && invalid.Round==1 && invalid.Mana==0, "Out-of-phase action");
invalid.Roll();
int mana=invalid.Mana;
invalid.Roll();
invalid.Play(0,-1);
invalid.Play(0,3);
invalid.Play(-1);
invalid.Play(int.MaxValue);
Check(mana==invalid.Mana, "Reroll or missing target");
int nextHit=invalid.Incoming;
invalid.Play(2);
invalid.Play(2);
Check(invalid.Incoming==nextHit-8 && invalid.Mana==mana-1, "Guard stacks");
invalid.EndTurn();
Check(invalid.Hp==invalid.MaxHp-nextHit+8 && invalid.Block==0, "Damage resolution");
while(invalid.Phase!=Phase.Lost) { invalid.Roll();invalid.EndTurn(); }
Check(invalid.Hp==0 && new Run().Hp==65,"Death");

// Simple repeatable strategy to detect unwinnable encounters, progression bugs or stale state.
var skies = new HashSet<Weather>();
var dice = new HashSet<int>();
int goblins=0,failedCrafts=0,sets=0;
foreach(bool mage in new[]{false,true})
{
    int wins=0;
    for(int seed=0;seed<500;seed++)
    {
        var r=new Run(mage,new Random(seed));
        for(int step=0;step<500 && r.Phase is not (Phase.Won or Phase.Lost);step++)
        {
            if(r.Phase==Phase.Camp)
            {
                int gold=r.Gold;
                r.Forge(-1);
                r.Forge(3);
                r.Buy(-1);
                r.Buy(2);
                r.Roll();
                r.EndTurn();
                Check(r.Runes==1 && r.Gold==gold && r.Phase==Phase.Camp,"Rejected camp commands");
                if(r.Hp<r.MaxHp-10) r.Heal();
                foreach(int slot in new[]{1,0})
                    if(r.Offers[slot]!.Level>(r.Equipped[slot]?.Level??0)) r.Buy(slot);
                if(r.Matching) sets++;
                int bonus=r.Upgrades.Sum();
                r.Forge(1);
                if(r.Upgrades.Sum()==bonus) failedCrafts++;
                Check(r.Gold>=0 && r.Runes==0 && r.Hp<=r.MaxHp,"Camp resources");
                int round=r.Round;
                r.Continue();
                Check(r.Round==round+1 && r.Phase==Phase.Roll && r.Mana==0 && r.Turn==1,"Round progression");
            }
            if(r.Phase==Phase.Roll)
            {
                if(r.Turn==1 && r.Foes.Any(f=>f.Sprite=="loot")) goblins++;
                skies.Add(r.Sky);
                r.Roll();
                dice.Add(r.Die);
                Check(r.Die is >=1 and <=20 && r.Mana is >=3 and <=5,"Roll range");
            }
            int count=r.Foes.Count(f=>f.Alive);
            int target=Array.FindIndex(r.Foes,f=>f.Alive && f.Hp==r.Foes.Where(x=>x.Alive).Min(x=>x.Hp));
            if(r.CanPlay(1) && count*r.Value(1)>=2*r.Value(0)) r.Play(1);
            else if(r.CanPlay(2) && r.Mana==1 && r.Incoming>0 && r.Foes[target].Hp>r.Value(0)) r.Play(2);
            else r.Play(0,target);
        }
        Check(r.Phase==Phase.Lost || (r.Phase==Phase.Won && r.Round==10 && r.Hp>0),"Run ended");
        if(r.Phase==Phase.Won) wins++;
    }
    Console.WriteLine($"{(mage?"Mage":"Knight")} wins: {wins}/500");
    Check(wins>0,"No wins");
}
Check(skies.Count==4 && dice.Count==20 && goblins>0 && failedCrafts>0 && sets>0,"Event coverage");
Console.WriteLine($"Rules passed. Goblins: {goblins}, failed crafts: {failedCrafts}, matching sets at camp: {sets}.");

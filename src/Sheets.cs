using Godot;
using System;

namespace Duskroll;

public partial class Battle
{
    void Window(string heading,int width,int height)
    {
        Box(0,0,1440,810,"050513ba");
        float x=720-width/2f,y=405-height/2f;
        Panel(x,y,width,height,Ink,Brass,22);
        Panel(x+8,y+8,width-16,height-16,"18182e","413650",18);
        Label(heading,720,y+54,33,Gold,true);
        Rule(720,y+91,width-108,Brass);
    }
    void Service()
    {
        var route=game.Choice!;
        Window(route.Stop.ToString(),850,662);
        Label($"{game.Hp} / {game.MaxHp} HP      •      {game.Gold} gold      •      {game.Runes} runes      •      {game.Sky}",720,199,22,Mint);
        if(route.Stop==Stop.Trader)
        {
            for(int i=0;i<3;i++)
            {
                int slot=i,y=278+i*96;
                var item=i<2 ? game.Offers[i] : null;
                bool potion=i==2, sold=potion ? game.PotionSold : item==null;
                int price=potion ? game.PotionPrice : game.Prices[i];
                Sprite(potion?"logo":i==0?"strike":"guard",407,y,64);
                Text(potion ? "Health potion" : item?.Name ?? "Equipped",462,y-13,23);
                Text(potion ? "Restore 18 HP" : item?.Effect ?? game.Equipped[i]?.Name ?? "",462,y+15,20,Pale);
                bool buy=!sold && game.Gold>=price && (!potion || game.Hp<game.MaxHp);
                Button(968,y,190,52,sold ? "Sold" : potion && game.Hp==game.MaxHp ? "Full" : $"{price} gold",
                    ()=>{if(potion) game.Heal();else game.Buy(slot);},false,buy);
            }
            Text($"Pack a tonic   •   Heal 12 HP in combat    ({game.Tonics}/3)",389,546,20,Mint);
            Button(968,546,190,45,"24 gold",()=>game.StockTonic(false),false,game.CanBuyTonic);
        }
        else if(route.Stop==Stop.Forge)
        {
            for(int i=0;i<4;i++)
            {
                int n=i,y=260+i*76;
                Icon(i,420,y,56);
                Text(Run.Card(i),476,y,22,Cream,true);
                Text($"+{game.Upgrades[i]} power",684,y,21,Blue);
                Button(962,y,186,48,"Craft",()=>Craft(n,V(420,y)),false,game.Runes>0);
            }
            ForgeSparks();
            Text("Craft: 1 rune, 75% chance.    Tonic: 2 runes, guaranteed.",365,552,19,Pale);
            Button(962,552,186,43,$"Brew ({game.Tonics}/3)",()=>game.StockTonic(true),false,game.CanBrew,18);
        }
        else if(route.Stop is Stop.Beacon or Stop.Oracle or Stop.Garden)
        {
            var (line,safe,test,reward)=route.Stop switch {
                Stop.Garden=>("A gardener offers you her last two roots.","Take 2 runes","WIS • Brew","Heal 12 and pack 2 tonics"),
                Stop.Beacon=>("A bronze bell hangs above a rusted winch.","Sell for 30 gold","STR • Ring","Find a chime and start with 8 temporary HP"),
                _=>("The oracle opens one eye. “Which future do you want?”","8 temporary HP","INT • Read","Gain advantage on attacks for this battle")
            };
            Prop(LandmarkArt(route.Stop),720,350,143);
            Label(line,720,379,23);
            Label($"DC 12: {reward}. On failure, collect 6 gold.",720,421,20,Mint);
            Button(548,493,303,54,safe,()=>game.ResolveEvent(false),false,!game.EventResolved,18);
            Button(892,493,303,54,test,()=>{game.ResolveEvent(true);Sound(842);},true,!game.EventResolved,18);
            Label(game.EventResolved?"The path is clear.":"Take the sure reward or roll a d20 with your ability modifier.",720,551,19,Pale);
        }
        else
        {
            Prop(4+(int)route.Stop,720,488,240);
            Label(route.Stop==Stop.Ruins ? "A Gatekeeper guards this pass. Defeat the wave for double gold." :
                "You have claimed the blessing of this crossing.",720,535,23,Pale);
        }
        Label(game.Message,720,600,23,Mint,false,767);
        Button(720,673,335,60,$"Fight wave {game.Round}",()=>{
            game.EnterRound();
            ResetField();
            if(lesson>=0) lesson=1;
        },true,!game.EventPending);
    }
    void Camp()
    {
        Window($"Bell {game.Round} rings",920,game.TrainingCamp?646:506);
        Celebration();
        float bounce=reducedMotion?0:Math.Abs(S(sceneTime*10))*Math.Max(0,1-sceneTime)*21;
        Sprite("logo",720,(game.TrainingCamp?262:315)-bounce,92);
        if(game.TrainingCamp)
        {
            Label(game.Reward,720,322,22,Gold);
            Label(game.Find,720,355,21,Blue,false,810);
            Label(game.ChapterLine,720,396,22,Cream,false,839);
            Label($"Level {game.Level+1}   •   Choose a permanent gift for this run",720,460,24,Mint);
            foreach(var gift in Enum.GetValues<Gift>())
            {
                int x=444+276*(int)gift;
                Button(x,540,245,60,gift.ToString(),()=>{game.Continue(gift);ResetField();Sound(856);},false,true,20);
                Label(gift switch { Gift.Vigor=>"+6 max HP",Gift.Precision=>"+1 to attack rolls",_=>"+1 spell DC and damage" },x,597,20,Gold);
                Label($"Taken {game.Training(gift)} times",x,632,18,Pale);
            }
            return;
        }
        Label(game.Reward,720,378,24,Gold);
        Label(game.Find,720,418,22,Blue,false,792);
        Label($"HP {game.Hp} / {game.MaxHp}    •    Chimes {game.Chimes}    •    Tonics {game.Tonics}",720,458,22,Mint);
        Label(game.ChapterLine,720,502,22,Pale,false,832);
        Button(720,586,321,60,"Next crossing",()=>{game.Continue();ResetField();},true);
    }
    void HeroButtons(float y)
    {
        Button(570,y,242,58,"Knight",()=>Start(false),true);
        Button(870,y,242,58,unlocked ? "Ember Mage" : "Mage locked",()=>Start(true),false,unlocked);
        Label(unlocked ? "Knight: 40 HP, AC 16, 1 slot.    Mage: 30 HP, AC 15, 2 slots." : "Clear round 3 to unlock the Ember Mage.",720,y+66,20,Pale);
    }
    void Result()
    {
        Window("Fallen in battle",780,542);
        Sprite("skull",720,318,120);
        Label($"You fell in round {game.Round}. The die rolls back to the first bell.",720,410,24);
        Button(720,504,260,58,"Try again",()=>Start(game.Mage),true);
        Button(720,589,260,54,"Main Menu",Home);
    }
    void Overlay()
    {
        if(sheet==Sheet.Tactics)
        {
            Window("Tactics & combat log",950,744);
            Label("Choose a maneuver or review your last nine rolls and actions.",720,154,21,Pale);
            void Maneuver(Tactic tactic,int x,string hint)
            {
                Button(x,215,195,52,tactic.ToString(),()=>{
                    game.Use(tactic);
                    noticeTime=0;
                    Back();
                },false,game.CanUse(tactic));
                Label(tactic==Tactic.Feint?"Bonus action":"Action",x,267,18,tactic==Tactic.Feint?Blue:Gold);
                Label(hint,x,292,18,Cream,false,205);
            }
            Maneuver(Tactic.Feint,405,"Next attack: advantage");
            Maneuver(Tactic.Dodge,615,"Foes roll at disadvantage");
            Maneuver(Tactic.Dash,825,$"Move {game.Speed*5} ft farther");
            Maneuver(Tactic.Disengage,1035,"Avoid opportunity attacks");
            Button(506,348,346,47,game.Talent,()=>{game.UseTalent();Back();Sound(740);},false,game.CanTalent,19);
            Button(934,348,346,47,$"Drink tonic ({game.Tonics})",()=>{game.Drink();Back();Sound(646);},false,game.CanDrink,19);
            Label(!game.TalentReady?"Used this battle":game.Mage?"Bonus • Restore a slot once per battle":
                $"Bonus • Heal 1d10 + {game.Level} once per battle",506,395,18,Blue);
            Label("Bonus • Heal 12 and clear conditions",934,395,18,Blue);
            Rule(720,418,827,Brass);
            int row=0;
            foreach(var line in game.Log)
            {
                Text(line,313,438+row*26,19,row%2==0?Cream:Pale,false,false,817);
                row++;
            }
            Button(720,707,192,54,"Back",Back,true);
        }
        if(sheet==Sheet.Routes) RouteChart();
        if(sheet==Sheet.Controls) BindingsMenu();
        if(sheet==Sheet.Settings) Options();
        if(sheet==Sheet.Leave)
        {
            Window("Leave the vale?",740,366);
            Label("Returning to the menu ends this run. Hero unlocks are kept.",720,384,23);
            Button(566,484,234,58,"Keep playing",()=>sheet=Sheet.None,true);
            Button(874,484,234,58,"End Run",Home);
        }
        if(sheet==Sheet.Pause)
        {
            Window("Paused",552,658);
            Button(720,204,328,56,"Resume",Back,true);
            Button(720,284,328,56,"Equipment",()=>sheet=Sheet.Gear);
            Button(720,364,328,56,"How to play",()=>sheet=Sheet.Guide);
            Button(720,443,328,56,"Settings",()=>sheet=Sheet.Settings);
            Button(720,524,328,56,"New run",()=>sheet=Sheet.Restart);
            Button(720,605,328,56,"Main Menu",()=>sheet=Sheet.Leave);
        }
        if(sheet==Sheet.Restart)
        {
            Window("New run",770,446);
            Label("Choosing a hero will end your current run.",720,325,23);
            HeroButtons(411);
            Button(720,554,195,53,"Cancel",Back);
        }
        if(sheet==Sheet.Gear)
        {
            Window($"{(game.Mage?"Ember Mage":"Knight")}   •   Level {game.Level}",880,766);
            Label($"AC {game.AC}    •    Proficiency +{game.Proficiency}    •    Spell DC {game.SpellDC}    •    {game.Gold} gold    •    {game.Runes} runes",720,139,21,Gold);
            for(int i=0;i<2;i++)
            {
                int y=199+75*i;
                var item=game.Equipped[i];
                Sprite(i==0?"strike":"guard",420,y,72);
                Text(item?.Name ?? (i==0 ? game.Mage?"Staff":"Longsword" : game.Mage?"Arcane ward":"Chain mail"),480,y-17,23,Cream,true);
                Text(item?.Effect ?? (i==0?$"Strike • {SkillDice(0)}":$"Base AC {(game.Mage?15:16)}"),480,y+17,21,Pale);
            }
            Label("Pairs: Ash +1 damage   •   Oak +1 AC   •   Star +2 spell DC   •   Tide +5 HP on victory",720,330,20,Gold);
            Label((game.Matching?$"{game.Equipped[0]?.Set} set active   •   ":"")+$"Tonics {game.Tonics}/3    •    Chimes {game.Chimes}",720,357,20,Mint);
            bool choose=game.CanEquip;
            for(int i=0;i<game.Dice.Count;i++)
            {
                var die=game.Dice[i];
                float width=Math.Min(182,810/game.Dice.Count);
                float x=720+(i-(game.Dice.Count-1)*.5f)*width;
                Button(x,408,width-9,48,$"{die} die",()=>game.EquipDie(die),die==game.EquippedDie,choose,18);
            }
            Label($"{game.EquippedDie}: {Run.Perk(game.EquippedDie)}",720,462,22,Mint);
            Label(choose?"Choose a die before initiative. All faces have equal odds.":"Die locked for this encounter.",720,493,19,Pale);
            foreach(var stat in Enum.GetValues<Ability>())
            {
                int x=405+126*(int)stat;
                Label($"{stat.ToString().ToUpperInvariant()} {game.Score(stat)}",x,537,20,Gold);
                Label($"{game.Mod(stat):+0;−0;+0}   Save {game.SaveBonus(stat):+0;−0;+0}",x,562,18,Cream);
            }
            Label($"Strike +{game.AttackBonus(0)} vs AC   •   Bolt +{game.AttackBonus(3)} vs AC   •   {game.MaxSlots} spell slot{(game.Mage?"s":"")} per battle",720,610,21,Mint);
            Label(BattleActive?Forecast(game.Sky):"Choose a gift every three bells. Forge runes into stronger cards.",720,646,20,Pale);
            Label($"Vigor {game.Training(Gift.Vigor)}   •   Precision {game.Training(Gift.Precision)}   •   Sorcery {game.Training(Gift.Sorcery)}",720,675,18,Gold);
            Button(720,724,200,54,"Back",Back,true);
        }
        if(sheet==Sheet.Guide)
        {
            Window("How to play",1050,744);
            (string title,string note)[] tips=[
                ("The crossing","Walk to a landmark and interact. M shows routes. Move at most one lane per bell."),
                ("Side trails","Follow the gold bell for a chime. Six chimes change the ending in Chapter II."),
                ("Initiative","Everyone rolls d20 + DEX once. Highest acts first. You win ties."),
                ("Each turn","Move up to 30 ft in 5 ft steps. Use one action (A) and one bonus (B), then End turn."),
                ("Attack","Strike or Bolt must meet AC. Hover a foe or cycle targets to see your hit chance."),
                ("Critical hit","A natural 20 hits and rolls the damage dice twice. All d20 faces have a 5% chance."),
                ("Firestorm","Spend one slot. Enemies within 20 ft each make a DEX save for half damage."),
                ("Bonus","Guard grants temporary HP. Feint gives advantage on your next attack this turn."),
                ("Arc marks","Bolt marks one foe. Your next hit on it or Firestorm adds 1d6 and clears the mark."),
                ("Position","An adjacent foe gives Bolt disadvantage. Red diamonds warn of a risky retreat."),
                ("Reaction","Leaving melee reach provokes a free strike. Disengage prevents this for the turn."),
                ("Tactics",$"{KeyName(13)} opens the log, maneuvers, your class ability and tonics from the trader or forge."),
                ("Death saves","At 0 HP, roll 10+ three times to rise. Three failures end the run. A 1 fails twice."),
                ("Boss attacks","Leave striped tiles before ending your turn. Dodge helps the DEX save for half.")
            ];
            for(int i=0;i<tips.Length;i++)
            {
                int y=154+i*38;
                Text(tips[i].title,252,y,21,Gold);
                Text(tips[i].note,428,y,21,Cream,false,false,755);
            }
            Button(570,707,220,54,"Back",Back,true);
            Button(870,707,242,54,"Bestiary",()=>sheet=Sheet.Bestiary);
        }
        if(sheet==Sheet.Bestiary)
        {
            Window("A ferryman’s bestiary",1168,750);
            (string sprite,string name,string hint)[] entries=[
                ("goblin","Goblin","AC 15. Feint before you strike."),
                ("slime","Violet Slime","AC 10. Its bite can poison you."),
                ("bat","Cave Bat","Daze halves your speed. Carry a tonic."),
                ("skull","Skeleton","Close in to catch it as it retreats."),
                ("loot","Loot Goblin","Its purse holds 5 to 80 extra gold."),
                ("king","Dusk King","Below half health, it hits harder."),
                ("thorn","Briar Imp","Drains up to 4 HP on a hit. Guard first."),
                ("seer","Glass Seer","Has advantage beyond 15 feet. Move in."),
                ("guard","Bell Guard","AC falls from 18 to 14 after taking damage."),
                ("moth","River Moth","Moves 25 feet and can daze you."),
                ("keeper","The Tollkeeper","Reaches 15 feet. Beware its final fury.")
            ];
            for(int i=0;i<entries.Length;i++)
            {
                var (sprite,name,hint)=entries[i];
                int x=i<6?221:767,y=178+i%6*83;
                Actor(sprite,V(x,y+31),size:73);
                Text(name,x+53,y-13,20,Gold,true);
                Text(hint,x+53,y+15,20,Cream,false,false,417);
            }
            Label("Named guardians share their kin’s traits.",956,594,20,Mint);
            Rule(720,651,966,Brass);
            Button(720,708,230,52,"Back",Back,true);
        }
    }
    void RouteChart()
    {
        Window(game.Below?"The Drowned City":"Road to the ferry",1368,738);
        Label("Each column is a bell. Follow your lane or move one lane over. Gold marks your journey.",720,163,21,Pale);
        int first=game.Below?11:1,last=game.Below?Run.LastRound:Run.FerryRound;
        int X(int wave)=>game.Below?260+230*(wave-first):150+(wave-1)*126;
        for(int wave=first;wave<last;wave++)
        for(int lane=0;lane<3;lane++)
        for(int next=Math.Max(lane-1,0);next<=Math.Min(2,lane+1);next++)
        {
            bool past=game.Lane(wave)==lane && game.Lane(wave+1)==next;
            bool possible=game.Lane(wave)==lane && wave==game.Round-1;
            Line(X(wave),278+lane*133,X(wave+1),278+next*133,past?Gold:possible?Mint:"50445d",past?4:2);
            if((past || possible) && !reducedMotion)
            {
                float t=(float)((clock*.84+wave*.25)%1);
                Diamond(Mathf.Lerp(X(wave),X(wave+1),t),278+Mathf.Lerp(lane,next,t)*133,5,Cream);
            }
        }
        for(int wave=first;wave<=last;wave++)
        {
            int x=X(wave);
            Label($"{wave:00}",x,205,20,wave==game.Round?Gold:Pale,true);
            for(int lane=0;lane<3;lane++)
            {
                int y=278+lane*133;
                var route=game.Chart(wave).Routes[lane];
                bool here=wave==game.Round && game.Accessible(lane);
                bool taken=game.Lane(wave)==lane;
                Panel(x-47,y-48,94,96,taken?"47343b":here?"1d3f45":Ink,taken?Gold:here?Mint:Rim);
                Prop(LandmarkArt(route.Stop),x,y+1,48);
                Label(route.Stop.ToString(),x,y+11,16,StopColors[(int)route.Stop]);
                Label(route.Weather.ToString(),x,y+31,15,Pale);
            }
        }
        Label($"Listen for lost chimes on side paths. Collect {Run.Choir} to change the city's fate.    •    Found {game.Chimes}",720,636,21,Mint);
        Button(720,702,210,52,"Back",Back,true);
    }
}

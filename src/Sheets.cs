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
            Label("Purchases replace gear. Match two Ash pieces for damage or two Oak for armor.",720,550,19,Pale);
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
            Label("Each attempt consumes 1 rune. Success chance: 75% for +1 power.",720,552,20,Pale);
        }
        else
        {
            Prop(4+(int)route.Stop,720,488,240);
            Label(route.Stop==Stop.Ruins ? "A Gatekeeper guards this pass. Defeat the wave for double gold." :
                "You have claimed the blessing of this crossing.",720,535,23,Pale);
        }
        Label(game.Message,720,600,23,Mint);
        Button(720,673,335,60,$"Fight wave {game.Round}",()=>{
            game.EnterRound();
            ResetField();
            if(lesson>=0) lesson=1;
        },true);
    }
    void Camp()
    {
        Window($"Bell {game.Round} rings",865,506);
        Celebration();
        float bounce=reducedMotion?0:Math.Abs(S(sceneTime*10))*Math.Max(0,1-sceneTime)*21;
        Sprite("logo",720,315-bounce,92);
        Label(game.Reward,720,378,24,Gold);
        Label(game.Find,720,418,22,Blue,false,792);
        Label($"You rest by the river.   HP {game.Hp} / {game.MaxHp}",720,458,22,Mint);
        string tip = game.Round switch {
            1 => "A bell tolls across the water. The ferryman lights a lantern.",
            3 => "The Ember Mage joins the crossing. Choose her on your next run.",
            5 => "Mira flashes her lantern twice. The water has reached the deck.",
            8 => "You can see the chain wheel now. Two bells remain.",
            9 => "The ninth bell falls silent. Mira ties the lantern to the mast.",
            _ => "Spend your runes at a forge or seek out the trader for supplies."
        };
        Label(tip,720,502,22,Pale);
        Button(720,586,321,60,"Next crossing",()=>{game.Continue();ResetField();},true);
    }
    void HeroButtons(float y)
    {
        Button(570,y,242,58,"Knight",()=>Start(false),true);
        Button(870,y,242,58,unlocked ? "Ember Mage" : "Mage locked",()=>Start(true),false,unlocked);
        Label(unlocked ? "Mage: 52 HP and +2 spell damage.    Knight: 65 HP." : "Clear round 3 to unlock the Ember Mage.",720,y+66,20,Pale);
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
            Window("Equipment",840,766);
            Label($"{game.Gold} gold     •     {game.Runes} runes",720,144,21,Gold);
            for(int i=0;i<2;i++)
            {
                int y=199+75*i;
                var item=game.Equipped[i];
                Sprite(i==0?"strike":"guard",420,y,72);
                Text(item?.Name ?? (i==0 ? "No blade" : "No mail"),480,y-17,23,Cream,true);
                Text(item?.Effect ?? "Visit a trader on the trail.",480,y+17,21,Pale);
            }
            Label("Two Ash pieces: +1 to attacks.    Two Oak pieces: +3 armor.",720,330,21,Gold);
            if(game.Matching) Label($"{game.Equipped[0]?.Set} set bonus active!",720,357,20,Mint);
            bool choose=game.Phase is Phase.Travel or Phase.Roll;
            for(int i=0;i<game.Dice.Count;i++)
            {
                var die=game.Dice[i];
                float x=720+(i-(game.Dice.Count-1)*.5f)*182;
                Button(x,408,168,48,$"{die} die",()=>game.EquipDie(die),die==game.EquippedDie,choose,18);
            }
            Label($"{game.EquippedDie}: {Run.Perk(game.EquippedDie)}",720,462,22,Mint);
            Label(choose?"Select a die before rolling. Find more after battles.":"Die locked until the next turn.",720,493,19,Pale);
            if(BattleActive)
            {
                Label(Forecast(game.Sky),720,538,21,Blue);
                for(int i=0;i<4;i++)
                    Label(SkillDetail(i),720,572+i*31,20,Cream);
            }
            else Label("Visit the forge to improve a skill for this run.",720,580,21,Pale);
            Button(720,724,200,54,"Back",Back,true);
        }
        if(sheet==Sheet.Guide)
        {
            Window("How to play",1050,744);
            (string title,string note)[] tips=[
                ("The crossing","Walk to a landmark and interact. M shows routes. Move at most one lane per bell."),
                ("Travel","Trader: buy gear. Forge: improve skills. Other crossings offer risks or rewards."),
                ("Movement","Use WASD, click mint dots or use the left stick. Check Steps beside your portrait."),
                ("Initiative","4 mana per turn. Roll 8+ to act first in a wave. A 1 locks Guard for the turn."),
                ("This turn","1–2: −2 damage. 3–5: −1 step. 16–19: −1 attack per foe. 20: +2 damage."),
                ("Tactics","6–9: +1 step but −2 Guard. 10–15: Bolt deals +2 damage until you move."),
                ("Reroll","Before moving or playing a card, reroll for 1 mana, then 4 HP. Curses stay."),
                ("Attacks","4+ hits. A 20 (1% chance) doubles the damage die. Guard rolls d4 without a hit check."),
                ("Targeting","Click an enemy or cycle targets. Strike and Bolt need a target. Range includes diagonals."),
                ("Defense","Orange HP is at risk. Roll 10+ to parry 2, 16+ to dodge or 20 to counter for 5."),
                ("Saves","After a hit, roll 9+ to resist poison, a hex or a daze. Conditions last one turn."),
                ("Weather","Sun: +2 fire. Rain: −2 fire, +3 Bolt. Frost: +4 Guard. Storm: +2 Strike, −2 Guard."),
                ("New heroes","Survive ten waves to rescue Mira. Clearing three unlocks the Ember Mage."),
                ("Luck","Find gold, runes or dice after battle. Equip a die from your portrait before rolling.")
            ];
            for(int i=0;i<tips.Length;i++)
            {
                int y=154+i*38;
                Text(tips[i].title,252,y,21,Gold);
                Text(tips[i].note,428,y,21,Cream,false,false,755);
            }
            Button(720,707,192,54,"Back",Back,true);
        }
    }
    void RouteChart()
    {
        Window("Road to the ferry",1368,738);
        Label("Each column is a bell. Follow your lane or move one lane over. Gold marks your journey.",720,163,21,Pale);
        for(int wave=1;wave<10;wave++)
        for(int lane=0;lane<3;lane++)
        for(int next=Math.Max(lane-1,0);next<=Math.Min(2,lane+1);next++)
        {
            bool past=game.Lane(wave)==lane && game.Lane(wave+1)==next;
            bool possible=game.Lane(wave)==lane && wave==game.Round-1;
            Line(150+(wave-1)*126,278+lane*133,150+wave*126,278+next*133,past?Gold:possible?Mint:"50445d",past?4:2);
            if((past || possible) && !reducedMotion)
            {
                float t=(float)((clock*.84+wave*.25)%1);
                Diamond(150+(wave-1+t)*126,278+Mathf.Lerp(lane,next,t)*133,5,Cream);
            }
        }
        for(int wave=1;wave<=10;wave++)
        {
            int x=150+(wave-1)*126;
            Label($"{wave:00}",x,205,20,wave==game.Round?Gold:Pale,true);
            for(int lane=0;lane<3;lane++)
            {
                int y=278+lane*133;
                var route=game.Chart(wave).Routes[lane];
                bool here=wave==game.Round && game.Accessible(lane);
                bool taken=game.Lane(wave)==lane;
                Panel(x-47,y-48,94,96,taken?"47343b":here?"1d3f45":Ink,taken?Gold:here?Mint:Rim);
                Prop(4+(int)route.Stop,x,y+1,48);
                Label(route.Stop.ToString(),x,y+11,16,StopColors[(int)route.Stop]);
                Label(route.Weather.ToString(),x,y+31,15,Pale);
            }
        }
        Label("Top row: left trail     •     Middle: center trail     •     Bottom: right trail",720,636,21,Mint);
        Button(720,702,210,52,"Back",Back,true);
    }
}

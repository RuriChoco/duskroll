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
    void Camp()
    {
        Window($"Round {game.Round} cleared",1010,710);
        Label(game.Reward,720,167,23,Mint);
        Label($"Health  {game.Hp} / {game.MaxHp}       •       Gold  {game.Gold}       •       Rune cards  {game.Runes}",720,201,22,Cream);
        Label("Wandering Trader",485,265,25,Gold,true);
        Label("Card Forge",955,265,25,Gold,true);
        Line(720,244,720,573,Rim);
        Label("Purchases replace equipped gear.",485,304,19,Pale);
        Label("Spend 1 rune card for a 75% chance of +1.",955,304,19,Pale);
        for(int i=0;i<3;i++)
        {
            int n=i,y=363+i*83;
            var item=i<2 ? game.Offers[i] : null;
            bool potion=i==2, sold=potion ? game.PotionSold : item==null;
            int price=potion ? game.PotionPrice : game.Prices[i];
            Text(potion ? "Health potion" : item?.Name ?? "Equipped",280,y-12,23);
            Text(potion ? "Restore 18 HP" : item?.Effect ?? game.Equipped[i]?.Name ?? "",280,y+16,18,Pale);
            bool buy=!sold && game.Gold>=price && (!potion || game.Hp<game.MaxHp);
            Button(610,y,130,52,sold ? "Sold" : potion && game.Hp==game.MaxHp ? "Full" : $"{price} G",
                ()=> {if(potion) game.Heal();else game.Buy(n);},false,buy);
            Text(Run.Card(i),770,y-13,22,Cream,true);
            Text($"Upgrade bonus: +{game.Upgrades[i]}",770,y+16,18,Pale);
            Button(1090,y,137,52,"Craft",()=>game.Forge(n),false,game.Runes>0);
        }
        string tip = game.Round switch {
            1 => "A bell tolls across the water. The ferryman lights a lantern.",
            3 => "The Ember Mage joins the crossing. You can choose her on your next run.",
            5 => "Mira flashes her lantern twice. The water has reached the deck.",
            8 => "You can see the chain wheel now. Two bells remain.",
            9 => "The ninth bell falls silent. Mira ties the lantern to the mast.",
            _ => "Runes carry over between rounds. A failed craft consumes the rune."
        };
        Label(game.Message=="" ? tip : game.Message,720,605,22,Mint);
        Button(475,689,253,57,"Equipment",()=>sheet=Sheet.Gear);
        Button(908,689,342,60,$"Enter Round {game.Round+1}",()=>game.Continue(),true);
    }
    void HeroButtons(float y)
    {
        Button(570,y,242,58,"Knight",()=>Start(false),true);
        Button(870,y,242,58,unlocked ? "Ember Mage" : "Mage locked",()=>Start(true),false,unlocked);
        Label(unlocked ? "Mage: 52 HP and +2 Firestorm.    Knight: 65 HP." : "Clear round 3 to unlock the Ember Mage.",720,y+66,20,Pale);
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
            Window("Paused",552,558);
            Button(720,281,328,56,"Resume",Back,true);
            Button(720,362,328,56,"How to play",()=>sheet=Sheet.Guide);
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
            Window("Equipment",780,530);
            for(int i=0;i<2;i++)
            {
                int y=310+99*i;
                var item=game.Equipped[i];
                Sprite(i==0?"strike":"guard",420,y,72);
                Text(item?.Name ?? (i==0 ? "No blade" : "No mail"),480,y-17,23,Cream,true);
                Text(item?.Effect ?? "Buy gear from the trader after a fight.",480,y+17,21,Pale);
            }
            Label("Two Ash pieces: +1 to both attacks.    Two Oak pieces: +3 armor.",720,503,21,Gold);
            Label(game.Matching ? $"{game.Equipped[0]?.Set} set bonus active!" : "Match both pieces to activate a set bonus.",720,541,20,Mint);
            Button(720,606,200,54,"Back",Back,true);
        }
        if(sheet==Sheet.Guide)
        {
            Window("How to play",944,696);
            (string title,string note)[] tips=[
                ("The goal","Survive 10 rounds. Death resets your gold, gear and upgrades."),
                ("Roll • Space","1–7: 3 mana.  8–15: 4 mana.  16–20: 5 mana.  A 20 adds 2 damage."),
                ("Play • 1–3","Blue gems show costs. Pick Strike, then a foe. Firestorm hits all."),
                ("Defense","Guard once per turn. Block and armor reduce the total attack."),
                ("End • Enter","At zero mana or End Turn, living enemies hit for the amount shown."),
                ("Weather","The sky changes each round. Cards already include its effects."),
                ("Between fights","Buy gear or heal. Crafting always uses a rune, even on failure."),
                ("New heroes","Clear round 3 to unlock the mage. Choose New Run to switch."),
                ("Controls","Esc: pause or cancel.   I: equipment.   H: help.   Click to play.")
            ];
            for(int i=0;i<tips.Length;i++)
            {
                int y=193+i*52;
                Text(tips[i].title,300,y,21,Gold);
                Text(tips[i].note,490,y,21,Cream,false,false,655);
            }
            Button(720,684,192,54,"Back",Back,true);
        }
    }
}

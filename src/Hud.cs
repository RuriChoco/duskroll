using Godot;
using System;

namespace Duskroll;

public partial class Battle
{
    int inspected=-1;
    float inspectTime;
    const string Glass="111328ef";

    void CornersAt(Vector2 p,string color)
    {
        for(int i=-1;i<=1;i+=2)
        for(int j=-1;j<=1;j+=2)
        {
            var c=p+V(i*44,j*34);
            DrawPolyline([c-V(i*13,0),c,c-V(0,j*12)],C(color),3,true);
        }
    }

    void Pointer(float x,float y,string color)
    {
        DrawColoredPolygon([V(x-11,y-9),V(x+11,y-9),V(x,y+4)],C(Ink));
        DrawColoredPolygon([V(x-8,y-8),V(x+8,y-8),V(x,y+1)],C(color));
    }

    // A shaded rim keeps the map visible between the floating controls.
    void RimLight()
    {
        for(int i=0;i<32;i++)
        {
            var color=new Color(.035f,.034f,.12f,(1-i/32f)*.68f);
            DrawRect(new(0,i*4,1440,4),color);
            DrawRect(new(0,810-(i+1)*5,1440,5),color);
        }
    }

    void Medallion(float x,float y,float r,bool hot,string fill=Dim)
    {
        Dot(x,y+3,r+4,"090c20c4");
        Dot(x,y,r+2,hot?Cream:Brass);
        Dot(x,y,r,Ink);
        Dot(x,y,r-4,hot?"493860":fill);
        DrawArc(V(x,y),r-3,Mathf.Pi,Mathf.Tau,32,C(hot?Gold:Rim),2,true);
    }

    void WeatherIcon(Weather weather,float x,float y)
    {
        if(weather==Weather.Sunny)
        {
            Dot(x,y,6,"ffd56c");
            for(int j=0;j<8;j++)
            {
                var d=Vector2.Right.Rotated(Mathf.Tau*j/8);
                DrawLine(V(x,y)+d*8,V(x,y)+d*12,C(Gold),2,true);
            }
        }
        else if(weather==Weather.Frost)
        {
            for(int j=0;j<6;j++)
            {
                var d=Vector2.Up.Rotated(Mathf.Tau*j/6);
                var p=V(x,y)+d*7;
                DrawLine(V(x,y),V(x,y)+d*12,C("b7efff"),2,true);
                DrawPolyline([p+d.Rotated(1)*5,p,p+d.Rotated(-1)*5],C(Blue),2,true);
            }
        }
        else if(weather==Weather.Rain)
        {
            Dot(x,y+3,7,Blue);
            DrawColoredPolygon([V(x,y-12),V(x+6,y),V(x-6,y)],C(Blue));
            Line(x-3,y+2,x-3,y+5,Cream);
        }
        else
            DrawColoredPolygon([V(x,y-11),V(x+9,y-11),V(x+2,y-1),V(x+8,y-1),
                V(x-6,y+12),V(x-2,y+2),V(x-9,y+2)],C(Gold));
    }

    static string Forecast(Weather sky) => sky switch {
        Weather.Rain=>"Rain   •   Bolt +3, Firestorm −2",
        Weather.Frost=>"Frost   •   Guard +2",
        Weather.Storm=>"Storm   •   Strike +2, Guard −1",
        _=>"Sunny   •   Firestorm +2"
    };

    void Caption(string text,float y,string color,float x=720,float max=640)
    {
        float w=Math.Min(max,body.GetStringSize(text,fontSize:21).X+44);
        Panel(x-w/2,y-19,w,38,Glass,"59516b",15);
        Label(text,x,y,21,color,false,w-23);
    }

    void HeroHud()
    {
        bool hot=Hot(23,20,285,83,()=>sheet=Sheet.Gear);
        Panel(66,30,242,65,Glass,hot?Gold:Brass,16);
        const int x=104,w=191;
        float filled=w*game.Hp/(float)game.MaxHp;
        Box(x,39,w,23,"481e34");
        if(!reducedMotion && healthTrail>game.Hp) Box(x,39,w*healthTrail/game.MaxHp,23,"ffdfad");
        Box(x,39,filled,23,"c53955");
        Box(x,39,filled,4,"f96975");
        Label($"{game.Hp} / {game.MaxHp} HP",201,50,19);
        if(Exploring)
        {
            Dot(135,78,10,Gold);Dot(135,78,7,"d98227");Diamond(135,78,5,"ffe595");
            Text($"{game.Gold}",152,78,20,Gold);
            Diamond(223,78,10,Mint);Diamond(223,78,6,"249689");
            Text($"{game.Runes}",241,78,20,Mint);
        }
        else
        {
            Text($"AC {game.AC}",115,78,19,Blue);
            Text($"{game.Steps*5} ft",170,78,19,Mint);
            Text($"Slots {game.Slots}",230,78,18,Gold);
            if(game.Block>0) Caption($"+{game.Block} temporary HP",122,Blue,176);
        }
        Medallion(66,62,40,hot,"302442");
        Sprite(game.Mage?"mage":"knight",66,61,66);
        Diamond(66,103,6,Gold);
        if(hot) Caption($"Gear  •  {KeyName(11)}",Exploring?121:168,Cream,108,190);
    }

    bool Navigation()
    {
        bool map=Hot(1230,25,112,54,()=>sheet=Sheet.Routes);
        Panel(1230,25,112,54,map?Dim:Glass,map?Cream:Brass,16);
        Label("Routes",1286,52,19,map?Gold:Cream,true);
        bool pause=Hot(1357,23,58,58,()=>sheet=Sheet.Pause);
        Medallion(1386,52,26,pause);
        Box(1377,42,6,20,Cream);Box(1389,42,6,20,Cream);
        float width=Exploring?190:350;
        float left=720-width/2;
        bool info=BattleActive && Hot(left,22,width,51,()=>sheet=Sheet.Gear);
        Panel(left,22,width,51,Glass,info?Cream:Brass,22);
        Diamond(left+2,47,5,Gold);Diamond(left+width-2,47,5,Gold);
        // A small brass bell tracks the ferry instead of a second progress bar.
        float x=left+37;
        Dot(x,37,4,Gold);Dot(x,45,8,"e9a14b");
        DrawColoredPolygon([V(x-8,44),V(x+8,44),V(x+11,53),V(x-11,53)],C("e9a14b"));
        Box(x-11,52,22,3,Gold);Dot(x,58,3,Gold);Line(x-5,43,x-5,50,Cream,3);
        Label($"Bell {game.Round} / {(game.Below?Run.LastRound:Run.FerryRound)}",left+111,47,21,Cream,true);
        if(Exploring)
        {
            string chimes=game.Restored?$"Choir restored   {game.Chimes}":$"Chimes   {game.Chimes} / {Run.Choir}";
            Caption($"{game.RegionName}   •   {chimes}",99,Gold);
        }
        if(!Exploring)
        {
            Line(728,33,728,61,Rim);
            WeatherIcon(game.Sky,757,47);
            Label($"Turn {game.Turn}",820,47,20,Pale);
        }
        if(map) Caption(controller?"Routes  •  R3":"Routes  •  M",107,Gold,1286);
        if(pause) Caption(controller?"Pause  •  Start":"Pause  •  Esc",107,Gold,1326);
        if(info) Caption(Forecast(game.Sky),101,Gold);
        return info;
    }

    void Landmarks()
    {
        Route? hover=null;
        for(int i=0;i<3;i++)
        {
            var route=game.Map.Routes[i];
            var p=World(Point(route.Place));
            float x=Mathf.Clamp(p.X,95+182*i,1345-182*(2-i));
            float y=Math.Max(145,p.Y-116);
            var hero=World(walker);
            if(Math.Abs(x-hero.X)<128 && hero.Y>y-40 && hero.Y<y+112)
                y=Math.Max(145,hero.Y-107);
            bool close=i==game.Nearby,available=game.Accessible(i);
            string accent=available?StopColors[(int)route.Stop]:Pale;
            bool hot=Hot(x-84,y-22,168,44,()=>Approach(route));
            hot|=Hot(p.X-54,p.Y-83,108,103,()=>Approach(route));
            if(hot) hover=route;
            if(close || hot) y+=S(clock*4)*2;
            Panel(x-82,y-20,164,40,hot?Dim:Glass,hot||close?Cream:accent,18);
            if(available) WeatherIcon(route.Weather,x-55,y);
            Label(available?route.Stop.ToString():"Closed",available?x+14:x,y,19,accent,true);
            if(Math.Abs(p.X-x)<85) Pointer(x,y+29,accent);
            else
            {
                int sign=Math.Sign(p.X-x);
                DrawColoredPolygon([V(x+sign*82,y-6),V(x+sign*82,y+6),V(x+sign*92,y)],C(accent));
            }
        }
        if(game.Nearby>=0)
        {
            var route=game.Map.Routes[game.Nearby];
            Caption($"{route.Effect}   •   {route.Weather}",679,Cream);
            Button(720,741,294,56,$"Visit {route.Stop}  •  {KeyName(4)}",Interact,true);
        }
        else if(noticeTime>0) Caption(notice,753,Gold);
        else if(hover!=null && game.Accessible(Array.IndexOf(game.Map.Routes,hover)))
            Caption($"{hover.Effect}   •   {Forecast(hover.Weather)}",753,Cream);
        else if(lesson>=0) Tutorial();
    }

    static string Aim(int i) => i switch {0=>"5 ft",1=>"20 ft • 1 slot",2=>"Bonus",_=>"35 ft"};
    string SkillDice(int i) => $"{game.Count(i)}d{game.Sides(i)}{game.Value(i):+0;−0;+0}";
    string SkillDetail(int i)
    {
        string check=i switch {1=>$"DEX DC {game.SpellDC} • half on save",2=>"Temporary HP",
            _=>$"+{game.AttackBonus(i)} vs AC"+((game.Feinting || game.Foresight)==game.Disadvantage(i)?"":game.Feinting || game.Foresight?" • Advantage":" • Disadvantage")};
        return $"{Run.Card(i)}   •   {check}   •   {SkillDice(i)}   •   {Aim(i)}";
    }

    static readonly string[] CardSky=["3b507a","762c3c","21486a","4d3074"];
    static readonly string[] CardLight=["ffd981","ff7536","5edaff","c589ff"];

    void CardArt(int n)
    {
        // The illustration sits behind the original skill icon, in local card coordinates.
        Box(-46,6,92,84,CardSky[n]);
        for(int i=0;i<5;i++)
            Dot(0,48,42-i*6,CardLight[n]+"19");
        for(int i=0;i<17;i++)
        {
            int x=(i*37+n*7)%86-43,y=12+(i*29+n*17)%62;
            if(i%5==0) Diamond(x,y,2,CardLight[n]);
            else Box(x,y,2,2,CardLight[n]+"b0");
        }
        for(int i=0;i<2;i++)
        {
            string shade=i==0?"18173388":"13132be6";
            for(int j=0;j<10;j++)
            {
                int x=-45+j*10,top=73+(i*9)-(j*13+n*7+i*3)%15;
                if(n==2)
                {
                    Box(x,top,10,90-top,shade);
                    Box(x,top-3,3,3,shade);
                    Box(x+7,top-3,3,3,shade);
                }
                else
                    DrawColoredPolygon([V(x,90),V(x+5,top),V(x+10,90)],C(shade));
            }
        }
        Icon(n,0,52,60);
    }

    const int HandSize=4;
    readonly float[] lift=new float[HandSize];
    int hoveredCard=-1;
    Vector2 cardPointer;

    // Draw and pick in the same local coordinates. The top card gets first refusal.
    Transform2D CardPose(int i,float t)
    {
        float offset=i-1.5f;
        float angle=Mathf.DegToRad(offset*8)*(1-t);
        float scale=1+t*.26f;
        float x=720+offset*80;
        float y=Mathf.Lerp(731+offset*offset*4,625+62*scale,t);
        if(!reducedMotion)
        {
            float deal=Mathf.SmoothStep(i*.045f,i*.045f+.25f,sceneTime);
            y+=114*(1-deal);
            x=Mathf.Lerp(720,x,deal);
            angle*=deal;
            if(animating && !replying && effect==i)
            {
                float play=S(progress*Math.PI);
                y-=play*28;
                angle*=1-play;
                scale+=.11f*play;
            }
        }
        return new Transform2D(angle,V(x,y)-V(0,62*scale).Rotated(angle)).ScaledLocal(V(scale,scale));
    }

    static float CardHeight(float t) => 124+18*t;
    bool OverCard(int i,float t,Vector2 mouse)
    {
        var local=CardPose(i,t).AffineInverse()*mouse;
        return Math.Abs(local.X)<=52 && local.Y>=0 && local.Y<=CardHeight(t);
    }

    int CardAt(Vector2 mouse)
    {
        if(mouse.Y<621 || !BattleActive || MenuInput || Busy) return -1;
        // Keep the original corner under the pointer active as the card straightens.
        if(hoveredCard>=0 && (OverCard(hoveredCard,lift[hoveredCard],mouse) ||
            OverCard(hoveredCard,0,mouse))) return hoveredCard;
        for(int i=HandSize-1;i>=0;i--)
            if(OverCard(i,lift[i],mouse)) return i;
        return -1;
    }

    void UpdateHand(float delta)
    {
        hoveredCard=usingPad ? -1 : CardAt(cardPointer);
        for(int i=0;i<HandSize;i++)
            lift[i]=Mathf.MoveToward(lift[i],i==hoveredCard?1:0,delta*8);
    }

    void DrawCard(int i)
    {
        float t=lift[i];
        bool hot=i==hoveredCard,ready=game.CanPlay(i),selected=ready && skill==i;
        DrawSetTransformMatrix(CardPose(i,t));
        bool played=animating && !replying && effect==i;
        string edge=hot?Cream:played?CardLight[i]:selected?"ffe290":ready?Brass:Rim;
        float h=CardHeight(t);
        if(hot || played) Panel(-55,-3,110,h+6,"ffbe4833","ffda7980",11);
        Panel(-52,4,104,h,"080a19b0","080a1977",9);
        Panel(-52,0,104,h,selected?"a16434":Ink,edge,9);
        CardArt(i);
        if(!ready && !played) Box(-46,6,92,84,"10132c95");
        float divider=87-7*t;
        Panel(-47,divider,94,h-6-divider,selected?"f9d78c":"19182f",edge,5);
        // The next card covers part of the right edge in the resting fan.
        float inset=i==HandSize-1?0:14*(1-t);
        Label(Run.Card(i),-inset,divider+15,19,selected?"32192a":ready?Cream:Pale,false,86-inset*2);
        if(t>.85f)
        {
            Label($"{SkillDice(i)} {(i==2?"temp HP":"dmg")}",0,112,14,selected?"32192a":Gold,false,88);
            Label(Aim(i),0,127,14,selected?"32192a":Pale,false,88);
        }
        Line(-45,6,45,6,edge);
        Diamond(0,divider,5,edge);
        Diamond(0,divider,3,CardLight[i]);
        string key=KeyName(6+i);
        float w=Math.Clamp(body.GetStringSize(key,fontSize:16).X+10,26,42+20*t);
        Panel(-49,3,w,24,Ink,edge,5);
        Label(key,-49+w/2,15,16,Cream,false,w-4);
        float cost=34-inset*1.6f;
        Dot(cost,17,15,Ink);
        Dot(cost,17,13,ready?Blue:Rim);
        Dot(cost,17,11,ready?"2456a0":"30334c");
        Label(i==2?"B":"A",cost,17,18);
        DrawSetTransform(Vector2.Zero);
    }

    void CheckBanner()
    {
        bool noCheck=!replying && effect is 1 or 2;
        string title=castArea!=null?game.Technique:replying?(attackers.Length==0?"Enemy movement":$"{attackers[0].Name} attacks"):Run.Card(effect);
        int result=castArea!=null?game.Save:replying?game.EnemyRoll:game.Accuracy;
        string text=Impact?(replying?game.Response:game.Result):title;
        string color=replying?Red:effect==2?Blue:Gold;
        float w=Math.Clamp(body.GetStringSize(text,fontSize:23).X+134,240,690);
        Panel(720-w/2,90,w,55,Glass,color,18);
        Label(text,753,117,23,Cream,false,w-111);
        if(castArea!=null && Impact && game.EnemyMiss) Diamond(759-w/2,117,12,Mint);
        else if(noCheck || replying && attackers.Length==0) Icon(noCheck?effect:0,759-w/2,117,43);
        else RollingDie(V(757-w/2,117),41,Mathf.Pow(Math.Max(0,1-progress/Contact),2)*8,0,Impact?result:0);
    }

    void CombatHud(bool forecast)
    {
        bool roll=game.Phase==Phase.Roll;
        int front=animating && !replying?effect:hoveredCard;
        for(int i=0;i<HandSize;i++) if(i!=front) DrawCard(i);
        if(front>=0) DrawCard(front);
        bool turn=Hot(1160,685,244,93,()=>{if(roll) Roll();else End();});
        Panel(1196,701,205,62,turn?"ffdb82":"efb351","fff0b4",22);
        if(rolling<=0) FieldDie(DieHome.X,DieHome.Y,turn);
        else Dot(DieHome.X,DieHome.Y,42,Ink);
        Label(rolling>0?"Rolling…":animating?(replying?"Enemies":Run.Card(effect)):roll?(game.Hp==0?"Death save":"Initiative"):"End turn",1317,722,21,"32192a",true,134);
        Label(KeyName(roll || rolling>0?13:5),1317,746,17,"32192a",false,129);
        if(rolling>0) return;
        if(animating) { CheckBanner();return; }
        if(!roll)
        {
            bool hot=Hot(42,702,298,64,Roll);
            Panel(42,702,298,64,hot?Dim:Glass,hot?Cream:Brass,20);
            Label($"Tactics & log   •   {KeyName(13)}",191,721,20,Gold,true,267);
            void Resource(float x,string name,bool available,string color)
            {
                Diamond(x,747,5,available?color:Rim);
                Text(name,x+10,747,18,available?Cream:"a39cae");
            }
            Resource(64,game.ExtraStrike?"Strike":"Action",game.ActionReady || game.ExtraStrike,Gold);
            Resource(148,"Bonus",game.BonusReady,Blue);
            Resource(229,"Reaction",game.Reaction,Mint);
        }
        if(game.Status!=Affliction.None) Caption(game.Condition,131,Red,1260,282);
        bool overSigil=game.Sigil is Cell tile && new Rect2(Grid(Point(tile))-V(39,32),V(78,64)).HasPoint(GetLocalMousePosition());
        if(game.Sigil!=null && !overSigil) Caption(game.HealingSigil?"Spring • Heal 8":"Spark • Slot or shield",653,game.HealingSigil?Mint:"efb8ff",1260,310);
        bool raised=hoveredCard>=0 || Array.Exists(lift,t=>t>0);
        float cx=raised?270:720,cy=raised?657:643;
        if(roll && game.Hp==0) Caption($"Death saves   •   {game.Successes} successes   /   {game.Failures} failures   •   Roll 10+",cy,Red,cx,490);
        else if(noticeTime>0) Caption(notice,cy,Gold,cx,490);
        else if(hoveredCard>=0) Caption(SkillDetail(hoveredCard),cy,Cream,cx,490);
        else if(roll) Caption($"Roll initiative   •   d20 + {game.InitiativeBonus}",cy,Gold,cx,490);
        else if(game.Result.Length>0) Caption(game.Result,cy,Gold,cx,raised?490:670);
        else if(game.Response.Length>0 && flash>-3) Caption(game.Response,cy,Mint,cx,raised?490:660);
        else if(usingPad && !raised) Caption($"{KeyName(10)}  Target     {KeyName(4)}  Attack",643,Cream);
        if(forecast || Entrance) return;
        bool warning=game.Warning!=null && game.Phase==Phase.Play;
        if(warning)
        {
            bool risk=game.InDanger(game.Hero);
            Caption($"{game.Technique}   •   "+(risk?$"Leave stripes before End turn   •   DEX DC {game.TechniqueDC} for half":"Safe here   •   Avoid striped tiles"),
                102,risk?Red:Mint,720,758);
        }
        if(inspected>=0 || (inspectTime>0 && !roll))
        {
            int index=inspected>=0?inspected:target;
            var f=game.Foes[index];
            string details=$"+{f.Attack} to hit   •   {f.Reach*5} ft";
            if(game.Phase==Phase.Play && game.CanPlay(skill))
                details=game.InRange(skill,index)?$"{Run.Card(skill)} {game.HitChance(skill,f)/100.0:0.##}% hit":$"{Run.Card(skill)} out of range";
            string mark=game.Marked==f?"   •   Arc +1d6":"";
            Caption($"{f.Name}   •   AC {f.AC}   •   {details}   •   {f.Trait}{mark}",warning?145:101,Cream,720,862);
        }
        else if(overSigil) Caption(game.SigilEffect,warning?145:101,game.HealingSigil?Mint:"efb8ff");
        else if(hoveredCard==3 && !warning) Caption("Bolt marks a foe   •   Your next hit on it adds 1d6",101,Mint);
        else if(lesson>=0) Tutorial();
        else if(roll && game.Hp>0 && (game.Round%3==0 || game.Round==Run.FerryRound))
            Caption($"{game.Foes[1].Name}   •   {game.Foes[1].Trait}",101,Gold);
    }

    void FieldHud()
    {
        RimLight();
        if(Exploring) Landmarks();
        HeroHud();
        bool forecast=Navigation();
        if(BattleActive) CombatHud(forecast);
    }
}

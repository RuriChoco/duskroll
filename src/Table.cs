using Godot;
using System;

namespace Duskroll;

public partial class Battle
{
    const string Gold="f5ce85", Cream="fff0d4", Brass="a37b50", Ink="121329", Pale="c3c3dd",
        Mint="85e9cc", Red="ff8b87", Blue="79cdfc", Rim="635375", Dim="28263f";
    static Color C(string color) => new(color);
    static Vector2 V(float x, float y) => new(x,y);
    static float S(double n) => (float)Math.Sin(n);
    void Box(float x,float y,float w,float h,string color) => DrawRect(new(x,y,w,h),C(color));
    void Line(float x,float y,float u,float v,string color,float width=2) =>
        DrawLine(V(x,y),V(u,v),C(color),width,true);
    void Dot(float x,float y,float r,string color) => DrawCircle(V(x,y),r,C(color),true,-1,true);
    void Sprite(string key, float x,float y,float size) =>
        DrawTextureRect(art[key],new(Mathf.Round(x-size/2),Mathf.Round(y-size/2),size,size),false);
    void Text(string text,float x,float y,int size,string color=Cream,bool fancy=false,bool center=false,float max=1400)
    {
        Font f = fancy ? title : body;
        float Width() => f.GetStringSize(text,fontSize:size).X;
        while (Width() > max && size>13) size--;
        if (center) x-=Width()/2;
        var p=V(Mathf.Round(x),Mathf.Round(y+(f.GetAscent(size)-f.GetDescent(size))*.5f));
        if(color!="32192a") DrawString(f,p+V(0,2),text,fontSize:size,modulate:C("080817aa"));
        DrawString(f,p,text,fontSize:size,modulate:C(color));
    }
    void Label(string text,float x,float y,int size=24,string color=Cream,bool fancy=false,float max=1400)
        => Text(text,x,y,size,color,fancy,true,max);
    void Diamond(float x,float y,float r,string color) =>
        DrawColoredPolygon([V(x,y-r),V(x+r,y),V(x,y+r),V(x-r,y)],C(color));
    void Panel(float x,float y,float w,float h,string fill=Ink,string stroke=Brass,float cut=10)
    {
        Vector2[] p=[V(x+cut,y),V(x+w-cut,y),V(x+w,y+cut),V(x+w,y+h-cut),
            V(x+w-cut,y+h),V(x+cut,y+h),V(x,y+h-cut),V(x,y+cut)];
        DrawColoredPolygon(p,C(fill));
        DrawPolyline([..p,p[0]],C(stroke),2,true);
    }
    void Rule(float cx,float y,float w,string color)
    {
        Line(cx-w/2,y,cx+w/2,y,color,1);
        Diamond(cx-w/2,y,3,color);Diamond(cx+w/2,y,3,color);
    }
    bool Hot(float x,float y,float w,float h,Action action,bool enabled=true)
    {
        if (!enabled || rolling > 0) return false;
        Rect2 r=new(x,y,w,h);
        buttons.Add((r,action));
        return r.HasPoint(GetLocalMousePosition());
    }
    void Button(float cx,float cy,float w,float h,string text,Action action,bool primary=false,bool enabled=true,int size=21)
    {
        float x=cx-w/2,y=cy-h/2;
        bool lit=Hot(x,y,w,h,action,enabled);
        Panel(x,y+4,w,h,"090918","090918");
        string stroke=!enabled ? "4c465f" : lit ? Cream : primary ? "ffdf90" : Brass;
        Panel(x,y,w,h, !enabled ? "222034" : primary ? "a65827" : lit ? "413658" : Dim,stroke);
        if (primary && enabled)
        {
            Panel(x+3,y+3,w-6,h-8,lit ? "ffdf8e" : "efad50","ffe49e",7);
            Line(x+12,y+6,x+w-12,y+6,"fff0b0");
            Diamond(x+15,cy,4,"a95d32");Diamond(x+w-15,cy,4,"a95d32");
        }
        Label(text,cx,cy-1,size,!enabled ? "888299" : primary ? "32192a" : Cream,true,w-34);
    }
    void Sun(float x,float y)
    {
        for (int i=0;i<8;i++)
        {
            var a=V(1,0).Rotated(i*Mathf.Pi/4);
            DrawLine(V(x,y)+a*15,V(x,y)+a*22,C("ffc656"),4,true);
        }
        Dot(x,y,11,"ffad39");Dot(x-1,y-1,9,"ffe882");
    }
    void Background()
    {
        DrawTextureRect(art["vale"],new(0,0,1440,810),false);
        var sky = stage==Stage.Playing ? game.Sky : Weather.Sunny;
        if (sky!=Weather.Sunny) Box(0,0,1440,810,sky==Weather.Frost?"578ad055":"111e5088");
        for (int i=0;i<76;i++)
        {
            float x = (i*181)%1440 + S(clock+i)*11;
            float y = (float)((i*233 + clock*(sky==Weather.Sunny ? -12 : 55)+810000)%810);
            if (sky is Weather.Rain or Weather.Storm)
                Line(x,y,x-5,y+16,"c0eaff77");
            else
                DrawRect(new(x,y,3,3),new Color(C(sky==Weather.Sunny ? "ffdf8a" : "e7faff"),.55f+.42f*S(clock*2+i)));
        }
    }
    void Header()
    {
        Box(0,0,1440,83,"0d0e20f7");
        Box(0,82,1440,2,Brass);Box(0,78,1440,1,"473749");
        Sprite("logo",65,41,50);
        Text("Duskroll",105,41,34,Gold,true);
        Label($"Round {game.Round:00} / 10",720,26,23,Cream,true);
        Line(585,59,855,59,"605069");
        for (int i=0;i<10;i++)
        {
            float x=585+i*30;
            Diamond(x,59,8,i<game.Round ? Gold : Rim);
            if (i>=game.Round) Diamond(x,59,5,Ink);
            if (i==game.Round-1) Diamond(x,59,4,"fff6cb");
        }
        Sprite("skull",882,58,25);
        Dot(1118,41,15,"bb692b");Dot(1118,40,13,"ffce59");Dot(1118,40,9,"da8935");
        Diamond(1118,40,6,"ffe598");
        Text($"{game.Gold}",1142,40,27,Gold);
        Line(1206,22,1206,60,"534058");
        for (int i=0;i<3;i++)
        {
            int index=i, x=1251+61*i;
            bool hot=Hot(x-24,17,48,48,()=>{
                if(index==0) ToggleMute();
                else sheet=index==1 ? Sheet.Guide : Sheet.Pause;
            });
            Panel(x-23,18,46,46,hot ? "433955" : "1c1c34",hot ? Gold : Rim,7);
            if (i==1) Label("?",x,40,28,Gold,true);
            if (i==2) {Box(x-9,31,6,20,Gold);Box(x+3,31,6,20,Gold);}
            if (i==0)
            {
                DrawColoredPolygon([V(x-13,37),V(x-8,37),V(x-1,30),V(x-1,52),V(x-8,45),V(x-13,45)],C(Gold));
                if (mute) {Line(x+4,36,x+13,46,Red);Line(x+4,46,x+13,36,Red);}
                else for (int a=7;a<=13;a+=6) DrawArc(V(x-1,41),a,-.78f,.78f,14,C(Gold),2,true);
            }
        }
    }
    void Footer()
    {
        Box(0,675,1440,135,"0f1023fb");
        Box(0,675,1440,2,Brass);Box(0,680,1440,1,"46374f");
        Dot(92,743,49,Brass);Dot(92,743,47,Ink);Dot(92,743,43,"363455");
        float kick=recoil>0 ? S(recoil*60)*recoil*12 : 0;
        Sprite(game.Mage ? "mage" : "knight",92+kick,742,80);
        if(recoil>0)
        {
            DrawCircle(V(92,743),46,new Color(1,.1f,.2f,recoil*.55f));
            Label($"-{damageTaken} HP",92,621+recoil*93,27,Red);
        }
        Text(game.Mage ? "Ember Mage" : "Knight",161,706,22,Gold,true);
        Text("HP",161,739,19,Red);
        Text("MP",161,771,19,Blue);
        Panel(200,731,178,16,"311d32","7e4758",4);
        float hp=172f*game.Hp/game.MaxHp;
        Box(203,734,hp,10,"d4485c");Box(203,734,hp,3,"ff8190");
        for(int i=0;i<5;i++)
        {
            bool full=i<game.Mana;
            Panel(200+36*i,763,33,16,full?"328ae2":"1e2747",full?Blue:"4c6087",3);
            if(full) Box(204+36*i,765,25,3,Blue);
        }
        Text($"{game.Hp} / {game.MaxHp}",392,738,20);
        Text($"{game.Mana} / 5",392,770,20);
        foreach(int x in new[]{490,950})
        {
            Line(x,702,x,785,"625066");Diamond(x,744,5,Brass);
        }
        Label($"Turn {game.Turn}",720,721,23,Gold,true);
        Rule(614,721,70,Brass);Rule(826,721,70,Brass);
        string info = rolling>0 ? "Rolling…" : aiming ? "Choose an enemy to strike." : game.Message;
        Label(info,720,759,23,Cream,false,425);
        Text($"Block   {game.Block+game.Armor}",986,725,22,Blue);
        Text($"Incoming   {game.Incoming}",986,760,22,Red);
        if(lesson<0) Button(1280,743,200,58,"Equipment",()=>sheet=Sheet.Gear);
    }
    void SideHeading(int x,string text,string color)
    {
        Label(text,x,136,25,Cream,true);
        Rule(x-144,136,69,color);Rule(x+144,136,69,color);
        Diamond(x-102,136,5,color);Diamond(x+102,136,5,color);
    }
    void Cards()
    {
        SideHeading(252,"Your Cards",Mint);
        SideHeading(1188,"Enemies",Red);
        string[] icons=["strike","fire","guard"];
        string[] colors=["354773","692d3c","253869"];
        string[] enemyColors=["2d413a","3f3649","422f60"];
        for(int i=0;i<3;i++)
        {
            int k=i;
            var f=game.Foes[i];
            float y=182+i*154;
            bool active=game.CanPlay(i) && Allowed(i);
            bool hover=Hot(50,y,404,132,()=>Cast(k),active && CanInteract);
            bool selected=aiming && i==0;
            float x=50+(hover || selected?9:0);
            Frame(x,y,colors[i],hover||selected?Gold:active?Mint:"887598");
            Sprite(icons[i],x+69,y+66,96);
            Text(Run.Card(i),x+144,y+44,25,Cream,true);
            string desc=i==0 ? "damage" : i==1 ? "to all foes" : "block";
            bool spent = i==2 && game.Block>0;
            Text(spent ? "Used this turn" : $"{game.Value(i)} {desc}",x+145,y+85,23,i==2 ? Blue : i==1 ? "ffb080" : Pale);
            float mx=x+358;
            Diamond(mx,y+66,30,"423c61");Diamond(mx,y+66,27,"85ccfc");
            Diamond(mx,y+66,24,"245cb2");Diamond(mx,y+66,20,"357fd5");
            Label($"{Run.Cost(i)}",mx,y+65,28);
            if (game.Phase==Phase.Play && !active) Panel(x,y,404,132,"100f2377","494763",13);
            hover=Hot(986,y,404,132,()=>Cast(0,k),f.Alive && aiming && CanInteract);
            x=986-(hover?9:0);
            bool hurt=flash>0 && (hit==-1 || hit==i);
            if(recoil>0 && f.Alive)
                x-=Mathf.Max(0,S((.60f-recoil)*10))*28;
            if(hurt) x+=S(flash*68)*flash*14;
            Frame(x,y,enemyColors[i],hover?Gold:aiming&&f.Alive?"ffaba1":"926471");
            Sprite(f.Sprite,x+69,y+66+S(clock*2.4+i)*3,100);
            Text(f.Name,x+143,y+36,24,Cream,true,false,206);
            Panel(x+144,y+64,172,13,"301929","794354",3);
            float w=166f*f.Hp/f.MaxHp;
            Box(x+147,y+67,w,7,"cb3b54");Box(x+147,y+67,w,2,"ff8c8b");
            Text($"{f.Hp} / {f.MaxHp} HP",x+145,y+97,19,Pale);
            Sprite("strike",x+361,y+54,36);
            Label($"{f.Power}",x+361,y+92,24,Red);
            if(hurt && flash>.29f)
            {
                float t=(.55f-flash)/.26f;
                var c=V(x+68,y+66);
                if(hit==-1)
                {
                    DrawCircle(c,28+t*38,new Color(1,.45f,.18f,(1-t)*.65f));
                    for(int j=0;j<9;j++)
                    {
                        var p=c+V(22+60*t,0).Rotated(Mathf.Tau*j/9);
                        Diamond(p.X,p.Y-32*t,6*(1-t),j%2==0 ? Gold : Red);
                    }
                }
                else
                {
                    var v=V(65,-66);
                    DrawLine(c+v*(2*t-1),c+v*Mathf.Min(1,3*t),C("fff3c1"),8*(1-t)+1,true);
                }
            }
            if(!f.Alive)
            {
                Panel(x,y,404,132,"0a0a1ac9","4c4057",13);
                Label("Defeated",x+202,y+66,22,Pale,true);
            }
            if(hurt && flash>.14f) Label(popup,x+86,y+flash*86-12,34,Red);
            if(hit==3 && flash>.14f && i==2) Label(popup,122,y+flash*86-12,34,Blue);
        }
    }
    void Frame(float x,float y,string fill,string edge)
    {
        Panel(x,y+6,404,132,"090819","090819",13);
        Panel(x,y,404,132,"17172dfc",edge,13);
        Panel(x+6,y+6,392,120,"1f1e36","39334e",10);
        Panel(x+12,y+12,114,108,fill,"564962",9);
        foreach(int i in new[]{0,1})
        {
            float a=x+18+i*368;
            Diamond(a,y+6,4,edge);Diamond(a,y+126,4,edge);
        }
    }
}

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
        return !usingPad && r.HasPoint(GetLocalMousePosition());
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
    void Background()
    {
        DrawTextureRect(art["vale"],new(0,0,1440,810),false);
        Motes(Weather.Sunny);
    }
    void Motes(Weather sky)
    {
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
        Box(0,0,1440,79,"0d0e20fa");
        Box(0,78,1440,2,Brass);
        Sprite("logo",48,38,48);
        Text("Duskroll",85,38,29,Gold,true);
        if(game.Phase==Phase.Travel) Button(423,38,226,46,controller?"Routes • R3":"Routes • M",()=>sheet=Sheet.Routes);
        else Text($"{game.Sky}   •   Turn {game.Turn}",310,38,22,Mint);
        Label($"Bell {game.Round:00} / 10",720,25,23,Cream,true);
        Line(585,56,855,56,"605069");
        for (int i=0;i<10;i++)
        {
            float x=585+i*30;
            Diamond(x,56,8,i<game.Round ? Gold : Rim);
            if (i>=game.Round) Diamond(x,56,5,Ink);
            if (i==game.Round-1) Diamond(x,56,4,"fff6cb");
        }
        Sprite("skull",884,56,26);
        Diamond(957,38,12,Mint);Text($"{game.Runes}",977,38,24,Mint);
        Dot(1048,39,13,"ffce59");Dot(1048,39,9,"da8935");Diamond(1048,39,6,"ffe598");
        Text($"{game.Gold}",1069,38,24,Gold);
        Button(1192,38,105,43,"Gear",()=>sheet=Sheet.Gear,false,true,17);
        Button(1290,38,60,43,"?",()=>sheet=Sheet.Guide);
        Button(1373,38,78,43,"II",()=>sheet=Sheet.Pause);
    }
}

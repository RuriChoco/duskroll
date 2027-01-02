using Godot;
using System;

namespace Duskroll;

public partial class Battle
{
    // All camera transforms end before the HUD; hit boxes stay in logical screen space.
    Transform2D worldLens=Transform2D.Identity;
    void LocalSpace(Vector2 at,float angle,Vector2 scale) =>
        DrawSetTransformMatrix(worldLens*new Transform2D(angle,at).ScaledLocal(scale));
    void WorldSpace() => DrawSetTransformMatrix(worldLens);

    (Stage stage,Phase phase,int round) lastView;
    float sceneTime,stepTime=1,travelled,healthTrail;
    float craftTime;
    Vector2 craftAt;
    bool upgraded;
    Vector2 stepFrom,stepDir,follow;
    readonly record struct Footfall(Vector2 At,Vector2 Direction,double Time,bool Bridge);
    readonly Footfall[] prints=new Footfall[5];
    int foot;

    void UpdatePresentation(float dt)
    {
        var view=(stage,stage==Stage.Playing && BattleActive?Phase.Play:game.Phase,game.Round);
        if(view!=lastView) { sceneTime=0;lastView=view; }
        else sceneTime+=dt;
        craftTime-=dt;
        healthTrail=Mathf.MoveToward(Math.Max(healthTrail,game.Hp),game.Hp,dt*18);
        follow=reducedMotion ? walker : follow.Lerp(walker,1-Mathf.Exp(-dt*13));
        if(follow.DistanceSquaredTo(walker)<.0001f) follow=walker;
    }

    void Craft(int card,Vector2 at)
    {
        int old=game.Upgrades[card];
        game.Forge(card);
        upgraded=old!=game.Upgrades[card];
        craftTime=.55f;
        craftAt=at;
    }

    void ForgeSparks()
    {
        if(reducedMotion || craftTime<=0) return;
        float t=1-craftTime/.55f;
        for(int i=0;i<24;i++)
        {
            var dir=Vector2.Right.Rotated(i*2.4f);
            var p=craftAt+dir*(30+(i%4+2)*21*t)+V(0,52*t*t);
            DrawLine(p,p+dir*7,new Color(C(upgraded?Gold:Red),1-t),3,true);
        }
        Label(upgraded?"+1":"Failed",craftAt.X,craftAt.Y-31-t*20,22,upgraded?Mint:Red);
    }

    Transform2D BattleCamera()
    {
        if(!animating || reducedMotion || replying && attackers.Length==0) return Transform2D.Identity;
        var hero=Grid(Point(origin));
        var start=replying?AimPoint:hero;
        var end=replying?hero:AimPoint;
        float glide=Mathf.SmoothStep(.10f,.62f,progress);
        float push=Spotlight?Mathf.SmoothStep(Contact,.58f,progress):0;
        var focus=start.Lerp(end,.35f+.26f*glide).Lerp(impactPoint,push*.72f);
        float ease=Mathf.SmoothStep(0,Contact,progress)*(1-Mathf.SmoothStep(.64f,1,progress));
        float kick=Impact?Mathf.Pow(1-After,4)*ImpactStrength:0;
        float baseZoom=castArea!=null?.13f:replying?.09f:effect==1?.08f:effect==2?.055f:.16f;
        float zoom=1+ease*(baseZoom+push*(finisher?.47f:.31f))+kick*.04f;
        var offset=V(S(After*38),S(After*52+.8))*kick*4;
        var center=V(720,405);
        var pan=(center-focus)*ease*(.18f+.7f*push);
        var shift=focus*(1-zoom)+pan;
        shift.X=Mathf.Clamp(shift.X,1440*(1-zoom),0);
        shift.Y=Mathf.Clamp(shift.Y,810*(1-zoom),0);
        return new Transform2D(0,shift+offset).ScaledLocal(Vector2.One*zoom);
    }

    void LeavePrint(Vector2 p)
    {
        if(reducedMotion) return;
        bool boards=Exploring && game.Map.At(new((int)p.X,(int)p.Y))==Tile.Bridge;
        prints[foot++%prints.Length]=new(p,stepDir,clock,boards);
    }

    void Footsteps()
    {
        if(reducedMotion) return;
        foreach(var mark in prints)
        {
            float t=(float)(clock-mark.Time)*2.1f;
            if(mark.Time==0 || t>=1) continue;
            var at=(Exploring?World(mark.At):Grid(mark.At))+V(0,Exploring?16:25);
            var side=mark.Direction.Orthogonal();
            for(int j=-2;j<=2;j++)
            {
                var p=at+side*(j*(5+t*11))-mark.Direction*(9+t*17)-V(0,Math.Abs(S(t*3.6+j))*t*23);
                float size=(1-t)*(7-Math.Abs(j));
                DrawRect(new Rect2(p,V(size,size)),new Color(C(mark.Bridge?"97eaff":j==0?"effeb3":"ffd483"),(1-t)*.78f));
            }
        }
    }

    void Trail()
    {
        int n=0;
        foreach(var cell in path)
        {
            var p=Exploring?World(Point(cell)):Grid(Point(cell));
            float wave=reducedMotion?0:.5f+.5f*S(clock*9-n*1.2);
            if(++n==path.Count)
            {
                DrawArc(p,15+wave*5,0,Mathf.Tau,32,C("ffda8cbd"),2,true);
                Diamond(p.X,p.Y,8,Gold);
            }
            else Diamond(p.X,p.Y,3+wave*3,Cream);
        }
    }

    // Anchor props to their roots so gusts move the canopy, not the ground.
    void Tree(int kind,Vector2 basePoint,float size,float wind,bool behind=false)
    {
        kind=game.Land switch { Region.Orchard=>kind==2?1:2,Region.Glacier=>15+kind%2,Region.Deep=>17+kind,_=>kind };
        float sway=reducedMotion?0:.024f*S(clock*1.6+wind)+.009f*S(clock*3.1+wind*2);
        LocalSpace(basePoint,sway,Vector2.One);
        DrawTextureRectRegion(art["props"],new(-size/2,-size,size,size),new(64*kind,0,64,64),
            new Color(1,1,1,behind?.43f:1));
        WorldSpace();
    }

    void Embers(Vector2 source,int count,string color)
    {
        if(reducedMotion) return;
        for(int j=0;j<count;j++)
        {
            float t=(float)((clock*(.48+j%4*.09)+j*.618)%1);
            var p=source+V(S(t*5+j)*12+9*t,-t*(44+j%5*9));
            DrawRect(new(p,V(3,4)),new Color(C(color),1-t));
        }
    }

    void Water(Vector2 p,int seed)
    {
        Box(p.X-36,p.Y-28,72,5,"274d50");
        Box(p.X-36,p.Y+24,72,4,"70bcb2");
        for(int j=0;j<3;j++)
        {
            float t=(float)((clock*(.34f+j*.06f)+seed*.23+j*.44)%1);
            float width=(j==0?22:13)*S(t*Mathf.Pi);
            float x=p.X+48*(t-.5f),y=p.Y-20+j*15+seed;
            Box(x-width*.5f,y,width,2,j==0?"b1f6df":"7cdfd5");
            if(j==0 && t>.43f && t<.75f) Diamond(x,y,3,Cream);
        }
    }

    void ValeLights(float offset)
    {
        if(reducedMotion) return;
        foreach(int x in new[]{461,956})
        {
            var p=V(x,535+offset);
            DrawCircle(p,44+7*S(clock*7+x),C("ff975329"));
            DrawCircle(p,24+5*S(clock*12+x),C("ffbd6540"));
            Embers(p,12,Gold);
        }
        for(int i=0;i<24;i++)
        {
            float x=554+(i*57)%218;
            float y=487+offset+i*5;
            float a=.5f+.5f*S(clock*2.8+i*82);
            DrawRect(new(x+S(clock+i)*12,y,10+22*a,3),new Color(C("ffca96"),a*.56f));
        }
        for(int i=0;i<24;i++)
        {
            float pulse=S(clock*1.7+i*23);
            if(pulse>.54f) Diamond((i*433+25)%1430,(i*89)%102+offset+12,pulse*3,Cream);
        }
        // A small flock crosses the lit part of the sky.
        float flock=(float)((clock*39+413)%1800)-190;
        for(int i=0;i<6;i++)
        {
            float x=flock-i*33,y=298+offset+S(clock*1.7-i)*7+(i%2==0?-1:1)*i*7;
            float wing=S(clock*8+i*2)*6;
            DrawPolyline([V(x-10,y-wing),V(x-5,y-3),V(x,y),V(x+5,y-3),V(x+10,y-wing)],C("281c39"),3);
        }
    }

    void Celebration()
    {
        if(reducedMotion) return;
        for(int j=0;j<48;j++)
        {
            float t=sceneTime*.65f-j%8*.05f;
            if(t<=0 || t>=1) continue;
            float x=720+(j%2==0?1:-1)*(310+t*(135+j%7*33));
            float y=550-t*(765+j%5*98)+880*t*t;
            DrawRect(new(x,y,3+Math.Abs(S(j+t*18))*6,7),new Color(C(j%3==0?Mint:Gold),1-t));
        }
    }
}

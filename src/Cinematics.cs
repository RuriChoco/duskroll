using Godot;
using System;

namespace Duskroll;

public partial class Battle
{
    string BossColor => game.Round switch {
        3=>"a4ef78",6=>"ff9de8",9=>"82ebff",10=>"ffbf60",12=>"cca0ff",_=>"ffd77c"
    };

    // The portrait is a transient layer between the battlefield and the controls.
    // Initiative, gear and the route chart work throughout the entrance.
    bool Entrance => !reducedMotion && game.Guardian!=null && game.Phase==Phase.Roll &&
        game.Hp>0 && !Busy && sceneTime<2.3f;
    void Introduce(Foe boss)
    {
        float t=sceneTime;
        float reveal=Mathf.SmoothStep(0,.28f,t)*(1-Mathf.SmoothStep(1.98f,2.3f,t));
        if(reveal<.01f) return;
        float slide=1-reveal;
        var tint=C(BossColor);
        float drift=30*t;
        DrawRect(new(0,0,1440,810),new Color(C("070923"),reveal*.64f));
        // Slanted shutters part to reveal the guardian against a moving eclipse.
        DrawSetTransform(V(0,380),0,V(1,reveal));
        DrawColoredPolygon([V(0,-194),V(1440,-250),V(1440,183),V(0,248)],C("101129"));
        for(int i=0;i<12;i++)
            DrawCircle(V(390,-6),300-i*14,new Color(tint,.034f));
        DrawCircle(V(390,-6),146,tint);
        DrawCircle(V(421-drift*.43f,-16),126,C("34203f"));
        for(int i=0;i<36;i++)
        {
            float x=(i*137+drift*(1+i%3))%1560-120;
            float y=(i*79%302)-151;
            DrawLine(V(x,y),V(x+34+i%8*13,y-5),new Color(tint,.16f),i%3+1);
        }
        for(int i=0;i<2;i++)
        for(int j=0;j<26;j++)
        {
            float x=j*64-94+drift*(i==0?.32f:1);
            float y=172-x*.046f+i*32;
            float h=30+(j*37+i*23)%81;
            var ink=C(i==0?"282441":"17142b");
            DrawColoredPolygon([V(x,y),V(x+49,y-h),V(x+93,y)],ink);
        }
        DrawLine(V(0,-194),V(1440,-250),tint,4,true);
        DrawLine(V(0,-184),V(1440,-240),new Color(tint,.35f),2,true);
        DrawLine(V(0,248),V(1440,183),tint,4,true);
        DrawSetTransform(Vector2.Zero);
        if(reveal<.3f) return;
        float x0=364-480*slide+drift*.58f;
        float y0=554+8*S(t*4);
        Actor(boss.Sprite,V(x0,y0),size:375+t*14);
        for(int j=0;j<22;j++)
        {
            float x=x0-206+(j*59+drift*.7f)%418,y=y0-(j*83+drift*2)%362;
            Diamond(x,y,2+j%4,BossColor);
        }
        float cx=970+640*slide-drift*.18f;
        Label($"Bell {game.Round}    /    {game.RegionName}",cx,260,23,BossColor,true);
        Label(boss.Name,cx,331,59,Cream,true,700);
        Rule(cx,391,479,BossColor);
        Diamond(cx,391,9,BossColor);
        Label(game.Technique,cx,443,31,BossColor,true);
        Label("Leave the striped tiles before you end your turn.",cx,492,23,Cream);
    }

    void WarningTile(Vector2 p,Cell tile)
    {
        float beat=reducedMotion?0:.5f+.5f*S(clock*5);
        Color hue=C("ff513c");
        DrawRect(new(p-V(45,35),V(90,70)),new Color(hue,.24f+.10f*beat));
        for(int i=-60;i<90;i+=18)
        {
            float a=Math.Max(0,-i),b=Math.Min(70,90-i);
            DrawLine(p+V(i+a-45,35-a),p+V(i+b-45,35-b),new Color(C("ffad72"),.46f),4);
        }
        DrawRect(new(p-V(45,35),V(90,70)),C("ff7b5e"),false,2);
        if(tile==game.Warning)
        {
            DrawArc(p,29+beat*3,0,Mathf.Tau,36,C("ffe9b0"),2,true);
            for(int j=0;j<4;j++)
            {
                var ray=Vector2.Right.Rotated(Mathf.Pi*j/2);
                DrawLine(p+ray*23,p+ray*35,C(Cream),3);
            }
        }
    }

    void TechniqueEffect(Cell center,Vector2 hero)
    {
        var tint=C(BossColor);
        var source=Grid(Point(attackers[0].Place))-V(0,82);
        if(!Impact)
        {
            DrawCircle(source,20+Wind*24,new Color(tint,.29f));
            DrawArc(source,48-28*Wind,0,Mathf.Tau,44,tint,3,true);
            Diamond(source.X,source.Y,15,BossColor);
        }
        for(int y=0;y<Run.Rows;y++)
        for(int x=0;x<Run.Columns;x++)
        {
            var tile=new Cell(x,y);
            if(!Run.InPattern(game.Round,center,tile)) continue;
            var p=Grid(Point(tile));
            if(!Impact)
            {
                float radius=36-26*progress/Contact;
                DrawArc(p,radius,0,Mathf.Tau,20,tint,2,true);
                if(game.Round==12 && !reducedMotion)
                {
                    var tail=V(149,-305);
                    var star=p+tail*(1-Mathf.SmoothStep(.05f,Contact,progress));
                    DrawLine(star,star+tail*.27f,new Color(tint,.60f),4);
                    Diamond(star.X,star.Y,7,Cream);
                }
                continue;
            }
            float u=After;
            float h=(reducedMotion?20:101+19*S(x*3+y))*(1-u*u);
            DrawCircle(p,31,new Color(tint,.36f*(1-u)));
            DrawArc(p,16+u*28,0,Mathf.Tau,30,new Color(tint,1-u),3,true);
            if(!reducedMotion && game.Round!=3)
            {
                Signature(p,h,tint);
                continue;
            }
            for(int j=-1;j<=1;j++)
            {
                var basePoint=p+V(j*18,6);
                var tip=basePoint+V(j*h*.18f,-h*(j==0?1:.63f));
                DrawColoredPolygon([basePoint-V(10,0),tip,basePoint+V(10,0)],new Color(tint,.79f*(1-u)));
                DrawLine(basePoint,tip,new Color(C(Cream),1-u),3,true);
            }
        }
        if(!Impact) return;
        if(game.Round==15 && !reducedMotion)
        {
            for(int i=0;i<3;i++)
            {
                float wave=After*1.44f-i*.16f;
                if(wave>0 && wave<1) DrawArc(Grid(Point(center)),wave*616,0,Mathf.Tau,96,
                    new Color(tint,1-wave),6-4*wave,true);
            }
        }
        if(game.Taken>0) Sparks(hero,Red);
        Label(game.EnemyMiss?"Escaped":game.Taken>0?$"−{game.Taken}":"Block",
            hero.X,hero.Y+(origin.Y==0?65:-65)-After*16,31,game.Taken>0?Red:Mint,true);
    }

    void Signature(Vector2 p,float height,Color tint)
    {
        float life=1-After;
        var edge=new Color(C(Cream),life);
        var fill=new Color(tint,life*.72f);
        switch(game.Round)
        {
            case 6:
                // Two mirrored wings separate into shards along the diagonals.
                for(int side=-1;side<=1;side+=2)
                {
                    var root=p+V(side*After*69,-After*49);
                    var tip=root+V(side*(29+12*S(After*10)),-height*.62f);
                    var fold=root+V(side*26,-8);
                    DrawColoredPolygon([root,tip,fold],fill);
                    DrawPolyline([root,tip,fold,root],edge,2,true);
                    DrawLine(root,fold+V(side*4,14),fill,6,true);
                }
                break;
            case 9:
                var top=p-V(0,height);
                DrawColoredPolygon([p-V(19,0),top,p+V(19,0),p+V(0,12)],fill);
                DrawColoredPolygon([p-V(19,0),top,p+V(1,9)],new Color(C("3765b4"),life*.74f));
                DrawPolyline([p-V(19,0),top,p+V(19,0)],edge,3,true);
                DrawLine(top,p+V(1,9),edge,2,true);
                break;
            case 10:
                var grip=p-V(0,height*.68f);
                DrawColoredPolygon([p,grip-V(8,0),grip+V(8,0)],fill);
                DrawLine(p,p-V(0,height),edge,3,true);
                DrawLine(grip-V(21,0),grip+V(21,0),fill,6,true);
                break;
            case 12:
                for(int i=0;i<4;i++)
                {
                    var ray=Vector2.Up.Rotated(After+i*Mathf.Pi/2);
                    DrawLine(p,p+ray*height*.4f,edge,3,true);
                }
                DrawCircle(p,11*life,fill);
                break;
            case 15:
                DrawArc(p,35*life,0,Mathf.Tau,28,edge,3,true);
                DrawLine(p,p-V(0,height*.77f),fill,5,true);
                DrawLine(p,p-V(0,height*.95f),edge,2,true);
                break;
        }
    }

    void ImpactRays(Vector2 p)
    {
        float t=After;
        var shade=C(arcBurst?"76fff8":replying?BossColor:Gold);
        float life=Mathf.Pow(1-t,2);
        for(int j=0;j<24;j++)
        {
            var d=Vector2.Right.Rotated(j*2.4f);
            float r=45+t*(121+j%5*21);
            var middle=p+d*r;
            var tip=middle+d*(20+j%7*13)*life;
            if(life<.01f) break;
            DrawLine(middle,tip,new Color(shade,life*.72f),1+j%3,true);
        }
        DrawArc(p,57+t*133,0,Mathf.Tau,60,new Color(C(Cream),life*.65f),3,true);
        if(!finisher && !critical) return;
        var axis=V(1,-.36f).Normalized();
        float length=life*620;
        DrawLine(p-axis*length,p+axis*length,new Color(shade,life*.3f),17,true);
        DrawLine(p-axis*length,p+axis*length,new Color(C(Cream),life),3,true);
    }

    void ActionFrame()
    {
        float t=castArea!=null?Mathf.SmoothStep(0,.22f,progress):Mathf.SmoothStep(0,.15f,After);
        t*=1-Mathf.SmoothStep(.72f,1,progress);
        float h=87*t;
        Box(0,0,1440,h,"080817");
        Box(0,810-h,1440,h,"080817");
        string hue=arcBurst?Mint:replying?BossColor:Gold;
        if(t<.05f) return;
        Line(0,h,1440,h,hue,1);
        Line(0,810-h,1440,810-h,hue,1);
        string name=castArea!=null?game.Technique:finisher?"Final blow":critical?"Critical hit":"Arc burst";
        Label(name,720,h-41,34,hue,true);
        Label(Impact?(replying?game.Response:game.Result):game.Guardian!.Name,720,810-h+43,24,Cream,false,1110);
        for(int i=0;i<2;i++)
        for(int j=0;j<20;j++)
        {
            float x=(j*91+progress*450)%305,y=h+24+(j*67)%565;
            var at=V(i==0?x:1440-x,y);
            var dir=(V(720,405)-at).Normalized();
            DrawLine(at,at+dir*(35+j%5*29)*t,new Color(C(hue),.34f*t),1+j%2,true);
        }
    }
}

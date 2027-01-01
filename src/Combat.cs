using Godot;
using System;
using System.Linq;

namespace Duskroll;

public partial class Battle
{
    // One timeline per action. Damage, sounds and the visible contact share a single boundary.
    const float Contact=.44f;
    bool animating,replying;
    float progress;
    int victimIndex;
    Foe[] attackers=[];
    Vector2 castPoint;
    bool Impact => progress>=Contact;
    float After => Math.Max(0,(progress-Contact)/(1-Contact));
    float Swing => Mathf.SmoothStep(.18f,.51f,progress);
    float Reach => Mathf.SmoothStep(.2f,Contact,progress)*(1-Mathf.SmoothStep(.54f,.96f,progress));
    float Wind => S(Math.Min(1,progress/.37f)*Mathf.Pi);
    Vector2 AimPoint => replying ? attackers.Length==0?Grid(walker)+Vector2.Right:Grid(Point(attackers[0].Place))
        : Grid(Point(struck[0]));

    void StartMotion(bool enemies)
    {
        animating=true;
        replying=enemies;
        progress=0;
        origin=game.Hero;
        walker=Point(origin);
        path.Clear();
        moving=noticeTime=inspectTime=0;
        buttons.Clear();
        if(enemies)
        {
            BeginEnemyMove();
            attackers=game.Foes.Where(game.Threat).ToArray();
        }
        if(AimPoint.X!=Grid(walker).X) facing=Math.Sign(AimPoint.X-Grid(walker).X);
        backView=false;
        CombatSound(enemies || effect==0?Cue.Swish:Cue.Charge);
    }

    void AdvanceMotion(float delta)
    {
        bool before=!Impact;
        progress=Math.Min(1,progress+delta/(replying?.84f:effect==0?.58f:.72f));
        if(before && Impact)
        {
            if(replying)
            {
                game.Respond();
                AnimateEnemies();
                CombatSound(game.Taken>0?Cue.Hit:game.Defense>=16 || attackers.Length==0?Cue.Swish:Cue.Clang);
            }
            else
            {
                game.Play(effect,victimIndex);
                CombatSound(game.LastAmount==0?Cue.Swish:effect switch {
                    1=>Cue.Flame,2=>Cue.Clang,3=>Cue.Thunder,_=>Cue.Hit
                });
            }
            flash=.55f;
        }
        if(progress<1) return;
        animating=false;
        FinishAction();
    }

    enum Cue { Swish, Charge, Hit, Clang, Flame, Thunder }
    // Short, deterministic noise bursts and resonances. Never consume the gameplay RNG.
    void CombatSound(Cue cue)
    {
        if(mute) return;
        int key=-1-(int)cue;
        if(!sounds.TryGetValue(key,out var sound))
        {
            const int rate=22050;
            byte[] data=new byte[rate];
            var rng=new Random(121);
            double low=0;
            for(int i=0;i<data.Length/2;i++)
            {
                double t=i/(double)rate, a=t*Math.Tau, noise=rng.NextDouble()*2-1;
                low+=.16*(noise-low);
                double wave=cue switch {
                    Cue.Swish=>low*3*Math.Exp(-260*(t-.11)*(t-.11)),
                    Cue.Charge=>Math.Sin(a*(180+940*t))*Math.Exp(-7*t),
                    Cue.Hit=>(Math.Sin(a*(61+135*Math.Exp(-30*t)))+noise*Math.Exp(-40*t))*Math.Exp(-13*t),
                    Cue.Clang=>(Math.Sin(a*886)+.53*Math.Sin(a*1434)+noise*Math.Exp(-70*t))*Math.Exp(-9*t),
                    Cue.Flame=>(low*3+.65*Math.Sin(a*(54+80*Math.Exp(-9*t))))*Math.Exp(-6*t),
                    _=>(noise+Math.Sin(a*79))*(.4+.6*Math.Abs(Math.Sin(a*19)))*Math.Exp(-9*t)
                };
                short s=(short)(5400*wave*Math.Clamp((.5-t)*40,0,1)*Math.Min(1,t*500));
                data[i*2]=(byte)s;
                data[i*2+1]=(byte)(s>>8);
            }
            sounds[key]=sound=new() { Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=rate,Data=data };
        }
        audio.Stream=sound;
        audio.Play();
    }

    // Atlas poses omit the weapon. Rotate it around the animated hand, independently of the body.
    void Pose(string sprite,Vector2 feet,int face,int frame,float lean,float lift,float blade,float size,
        float alpha=1,bool hit=false)
    {
        float unit=size/48;
        int row=Array.IndexOf(Creatures,sprite)*2;
        DrawSetTransform(feet,0,V(1,.33f));
        DrawCircle(Vector2.Zero,size*.35f,new Color(C(Ink),.55f*alpha));
        DrawSetTransform(feet-V(0,lift),face*lean,V(face*unit,unit));
        DrawTextureRectRegion(art["actors"],new(-24,-43,48,48),new(frame*48,row*48,48,48),
            new Color(hit?C("ff9595"):Colors.White,alpha));
        if(sprite is not ("slime" or "bat") && frame!=6 && alpha>.8f)
        {
            var hand=frame switch {4=>V(8,-28),5=>V(17,-16),_=>V(6,-7)};
            var pivot=feet-V(0,lift)+V(hand.X*face,hand.Y).Rotated(lean*face)*unit;
            DrawSetTransform(pivot,(lean+blade)*face,V(face*unit,unit));
            if(sprite is "mage" or "knight")
                castPoint=pivot+V(0,-(sprite=="mage"?22:26)*unit).Rotated((lean+blade)*face);
            if(sprite=="mage")
            {
                Box(-2,-22,4,33,Ink);Box(-1,-22,2,32,"bc7042");
                Dot(0,-22,5,Gold);Dot(0,-22,3,"aa54ff");Diamond(0,-23,2,Cream);
            }
            else
            {
                Box(-2,-6,4,12,"633048");
                DrawColoredPolygon([V(-4,-4),V(-3,-23),V(0,-30),V(3,-23),V(4,-4)],C(Ink));
                DrawColoredPolygon([V(-3,-4),V(-2,-22),V(0,-27),V(2,-22),V(3,-4)],C("92addb"));
                Line(-1,-5,-1,-23,Cream,1.8f);
                Box(-7,-6,14,3,Gold);Diamond(0,-5,2,"ee6542");
            }
        }
        DrawSetTransform(Vector2.Zero);
    }

    void HeroMotion(Vector2 p)
    {
        string hero=game.Mage?"mage":"knight";
        var dir=(AimPoint-Grid(walker)).Normalized();
        if(replying)
        {
            if(attackers.Length==0) { Actor(hero,p,false,false,facing);return; }
            float kick=S(Mathf.Pi*Math.Min(1,After*1.45f));
            if(Impact && game.Defense>=16)
            {
                var slide=-dir*45*kick;
                Pose(hero,p+slide*.4f,facing,5,-.28f,6,1,91,.3f);
                Pose(hero,p+slide,facing,5,-.28f*kick,15*kick,1,92);
            }
            else if(Impact && game.Taken>0)
                Pose(hero,p-dir*(19*kick+S(After*36)*6*(1-After)),facing,7,-.39f*kick,8*kick,.65f,92,1,After<.35f);
            else Pose(hero,p,facing,6,.1f,0,0,92);
            return;
        }
        if(effect==2) { Pose(hero,p,facing,6,.09f*Reach,0,0,92);return; }
        bool melee=effect==0;
        var offset=dir*((melee?38:12)*Reach-Wind*12);
        float arc=melee?15*Reach:12*S(progress*Math.PI);
        float tilt=.28f*Reach-.23f*Wind;
        int frame=progress<.32f?4:5;
        float angle=Mathf.Atan2(dir.Y,Math.Abs(dir.X));
        float blade=Mathf.Lerp(-.62f,melee?2.02f+angle*.76f:1.05f,Swing);
        if(melee && Reach>.25f) Pose(hero,p+offset*.4f,facing,frame,tilt,arc,blade,92,.25f);
        Pose(hero,p+offset,facing,frame,tilt,arc,blade,92);
    }

    void FoeMotion(Foe f,Vector2 p,bool hurt)
    {
        var dir=(Grid(walker)-Grid(Point(f.Place))).Normalized();
        int face=dir.X<0?-1:1;
        float size=f.Sprite=="king"?105:82;
        if(hurt)
        {
            float kick=S(Mathf.Pi*Math.Min(1,After*1.3f));
            Pose(f.Sprite,p-dir*(kick*21+S(After*37)*5*(1-After)),face,7,-.42f*kick,12*kick,.5f,
                size,f.Alive?1:1-After,After<.4f);
            return;
        }
        float dash=f.Place.Distance(origin)>1?14:32;
        Pose(f.Sprite,p+dir*(dash*Reach-11*Wind),face,progress<.32f?4:5,.32f*Reach-.22f*Wind,
            Reach*13,Mathf.Lerp(-.48f,2.12f,Swing),size);
    }

    void Sparks(Vector2 p,string color,bool critical=false)
    {
        float t=After,life=1-t;
        int count=critical?26:14;
        if(critical)
        {
            DrawArc(p,28+102*t,0,Mathf.Tau,64,new Color(C(Gold),life),4,true);
            DrawArc(p,24+87*t,0,Mathf.Tau,64,new Color(C(Cream),life*.72f),2,true);
        }
        DrawCircle(p,34*life,new Color(C(color),life*.38f));
        for(int i=0;i<count;i++)
        {
            var ray=Vector2.Right.Rotated(i*2.4f);
            var tail=p+ray*(6+t*(39+i%5*10))+V(0,32*t*t);
            DrawLine(tail,tail+ray*(3+life*(i%3+1)*9),new Color(C(i%2==0?Cream:color),life),i%3+2);
        }
    }

    void Slash(Vector2 p,Vector2 dir,string color)
    {
        float t=Mathf.SmoothStep(.24f,.65f,progress);
        if(t<=0 || t>=1) return;
        float end=dir.Angle()-2+t*4.5f;
        for(int i=0;i<10;i++)
        {
            float r=51+i*1.6f;
            DrawArc(p,r,end-2.36f+i*.13f,end,24,new Color(C(i<6?color:Cream),1-t*t),2.4f,true);
        }
    }

    void FirePillar(Vector2 p)
    {
        float heat=Mathf.SmoothStep(.18f,.46f,progress)*(1-Mathf.SmoothStep(.65f,.94f,progress));
        DrawCircle(p,56*heat,new Color(C("ff591c"),heat*.28f));
        DrawArc(p,40+8*heat,progress*6,progress*6+5.9f,32,C(Gold),3,true);
        // Pixel rows curl independently so the base stays dense as the tips break apart.
        for(int i=0;i<7;i++)
        {
            float wave=i*2.4f+progress*22;
            float x=p.X+11*(i-3);
            int rows=(int)(heat*(23-3*Math.Abs(i-3)+5*S(wave)));
            for(int row=0;row<rows;row++)
            {
                float f=row/(float)rows;
                float center=x+4*Mathf.Round(f*3*S(wave+f*6));
                float half=2*Mathf.Ceil(6*(1-f));
                float y=p.Y+11-4*row;
                Box(center-half,y,2*half,4,"e9411b");
                if(half>2) Box(center-half+2,y,2*half-4,4,"ff9823");
                if(half>6) Box(center-half+5,y,2*half-10,4,"fff299");
            }
            if(rows>1) Diamond(x+9*S(wave),p.Y-4*rows-12,3,Gold);
        }
    }

    void Lightning(Vector2 a,Vector2 b)
    {
        var end=a.Lerp(b,Mathf.SmoothStep(.13f,Contact,progress));
        if(progress<.14f || After>.72f) return;
        Vector2[] points=new Vector2[15];
        var normal=(b-a).Normalized().Orthogonal();
        for(int i=0;i<points.Length;i++)
            points[i]=a.Lerp(end,i/14f)+normal*(i is 0 or 14?0:13*S(i*37+Math.Floor(progress*34)*4));
        DrawPolyline(points,C("8428fa70"),18,true);
        DrawPolyline(points,C("d482ff"),8,true);
        DrawPolyline(points,C("fffbf5"),3,true);
    }

    void Barrier(Vector2 p)
    {
        for(int i=0;i<3;i++)
        {
            float angle=progress*5+i*Mathf.Tau/3;
            DrawArc(p,57,angle,angle+1.9f,32,C(Blue),5,true);
            var tip=p+Vector2.Right.Rotated(angle)*57;
            Diamond(tip.X,tip.Y,6,Cream);
        }
        DrawCircle(p,55,C("55cbff33"));
    }

    void CombatEffects()
    {
        var hero=Grid(Point(origin))-V(0,10);
        if(replying)
        {
            foreach(var f in attackers)
            {
                var from=Grid(Point(f.Place))-V(0,17);
                var dir=(hero-from).Normalized();
                if(!Impact)
                {
                    DrawDashedLine(from,hero,C("ff8366bf"),2,9);
                    DrawArc(from,45+Wind*7,0,Mathf.Tau,32,C("ff6b5999"),3,true);
                }
                if(f.Place.Distance(origin)<=1) Slash(from+dir*24,dir,"ff5845");
                else if(!Impact)
                {
                    var tip=from.Lerp(hero,Mathf.SmoothStep(.1f,Contact,progress));
                    DrawLine(tip-dir*42,tip,C("db2354a0"),11,true);
                    DrawLine(tip-dir*26,tip,C("ffb452"),5,true);
                    Diamond(tip.X,tip.Y,9,Cream);
                }
            }
            if(!Impact) return;
            if(game.Defense==20 && game.CounterTarget!=null)
            {
                var p=Grid(Point(game.CounterTarget.Place));
                Lightning(hero,p);Sparks(p,Gold,true);
                Label("−5",p.X,p.Y-53-30*After,30,Gold);
            }
            if(game.Taken>0)
            {
                Sparks(hero,Red);
                Label($"−{game.Taken}",hero.X,hero.Y-59-32*After,33,Red,true);
            }
            else if(game.Defense>0)
            {
                if(game.Defense<16) Barrier(hero);
                Label(game.Defense>=16?"Dodge":"Block",hero.X,hero.Y-54-33*After,26,Mint,true);
            }
            return;
        }
        if(effect==2) Barrier(hero);
        if(effect is 1 or 3 && !Impact)
        {
            var charge=C(effect==1?"ff762a":"b564ff");
            DrawCircle(castPoint,progress*61,new Color(charge,.38f));
            DrawCircle(castPoint,progress*28,charge);
            DrawCircle(castPoint,progress*15,C(Cream));
        }
        foreach(var cell in struck)
        {
            var p=Grid(Point(cell))-V(0,13);
            var dir=(p-hero).Normalized();
            bool miss=Impact && game.LastAmount==0;
            if(effect==0) Slash(hero+dir*30,dir,Gold);
            if(effect==1 && progress>.18f && After<.86f) FirePillar(p+V(miss?60*Mathf.SmoothStep(0,.23f,After):0,16));
            if(effect==3) Lightning(castPoint,miss?p-V(0,55):p);
            if(!Impact) continue;
            if(!miss) Sparks(p,effect==3?"d483ff":effect==2?Blue:Gold,game.Accuracy==20);
            string result=miss?"Miss":effect==2?$"+{game.Block}":$"−{game.LastAmount}";
            Label(result,p.X,p.Y-51-48*After,game.Accuracy==20?42:31,miss?Pale:effect==2?Blue:Gold,true);
        }
    }
}

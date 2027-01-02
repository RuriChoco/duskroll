using Godot;
using System;
using System.Linq;

namespace Duskroll;

public partial class Battle
{
    // One timeline per action. Damage, sounds and the visible contact share a single boundary.
    const float Contact=.44f;
    bool animating,replying;
    float progress,elapsedFraction;
    int strikePattern;
    int victimIndex;
    Cell? castArea;
    bool finisher,critical,arcBurst;
    Vector2 impactPoint;
    bool Spotlight => animating && (castArea!=null || finisher || critical || arcBurst);
    Foe[] attackers=[];
    Vector2 castPoint;
    bool Impact => progress>=Contact;
    float After => Math.Max(0,(progress-Contact)/(1-Contact));
    float Swing => Mathf.SmoothStep(.23f,.50f,progress);
    float Reach => Mathf.SmoothStep(.24f,Contact,progress)*(1-Mathf.SmoothStep(.55f,.95f,progress));
    float Wind => S(Math.Min(1,progress/.37f)*Mathf.Pi);
    float ImpactStrength => replying ? game.Taken>0?1:game.CounterDamage>0?1.4f:0 :
        game.LastAmount==0?0:game.Accuracy==20?1.75f:effect==2?.25f:1;
    Vector2 AimPoint => replying ? attackers.Length==0?Grid(walker)+Vector2.Right:Grid(Point(attackers[0].Place))
        : Grid(Point(struck[0]));

    void StartMotion(bool enemies)
    {
        animating=true;
        replying=enemies;
        progress=elapsedFraction=0;
        finisher=critical=arcBurst=false;
        castArea=enemies && game.Casting ? game.Warning : null;
        if(!enemies && effect==0) strikePattern=(strikePattern+1)%3;
        origin=game.Hero;
        walker=Point(origin);
        path.Clear();
        moving=noticeTime=inspectTime=0;
        buttons.Clear();
        if(enemies)
        {
            BeginEnemyMove();
            attackers=game.Acting is Foe foe && (castArea!=null || game.Threat(foe))?[foe]:[];
        }
        if(AimPoint.X!=Grid(walker).X) facing=Math.Sign(AimPoint.X-Grid(walker).X);
        backView=false;
        impactPoint=castArea is Cell area?Grid(Point(area)):enemies?Grid(walker):AimPoint;
        CombatSound(castArea!=null?Cue.Gather:enemies || effect==0?Cue.Swish:Cue.Charge);
    }

    void AdvanceMotion(float delta)
    {
        bool before=!Impact;
        float duration=castArea!=null?1.12f:replying?attackers.Length==0?.34f:.66f:effect==0?.56f:.72f;
        if(!before && !reducedMotion && Spotlight)
            duration+=finisher?.76f:critical?.48f:.22f;
        elapsedFraction=Math.Min(1,elapsedFraction+delta/duration);
        progress=elapsedFraction;
        if(before && Impact)
        {
            if(replying)
            {
                game.Respond();
                CombatSound(castArea!=null?Cue.Break:game.Taken>0?Cue.Hit:game.EnemyMiss || attackers.Length==0?Cue.Swish:Cue.Clang);
            }
            else
            {
                game.Play(effect,victimIndex);
                CombatSound(game.LastAmount==0?Cue.Swish:effect switch {
                    1=>Cue.Flame,2=>Cue.Clang,3=>Cue.Thunder,_=>Cue.Hit
                });
            }
            finisher=game.Phase is Phase.Camp or Phase.Won;
            critical=replying?game.EnemyRoll==20:game.Accuracy==20;
            arcBurst=game.Detonation!=null;
            if(game.Detonation is Cell arc) impactPoint=Grid(Point(arc));
            else if(replying && finisher && game.CounterTarget!=null) impactPoint=Grid(Point(game.CounterTarget.Place));
            if(finisher || critical || arcBurst) CombatSound(arcBurst?Cue.Arc:Cue.Break);
            flash=.55f;
        }
        // Stretch contact without advancing the rules a second time.
        if(!reducedMotion && Impact && elapsedFraction<1)
        {
            float t=After;
            float hold=Spotlight?.30f:.17f*ImpactStrength;
            float remap=t<hold?t*.23f:hold*.23f+(t-hold)*(1-hold*.23f)/(1-hold);
            progress=Contact+remap*(1-Contact);
        }
        if(elapsedFraction<1) return;
        animating=false;
        FinishAction();
    }

    enum Cue { Swish, Charge, Hit, Clang, Flame, Thunder, Gather, Break, Arc }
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
                    Cue.Gather=>(low*1.8+Math.Sin(a*(39+150*t*t)))*Math.Sin(t*Math.Tau),
                    Cue.Break=>(1.4*Math.Sin(a*(46+220*Math.Exp(-28*t)))+noise*Math.Exp(-19*t)
                        +.5*Math.Sin(a*917)*Math.Exp(-7*t))*Math.Exp(-5.4*t),
                    Cue.Arc=>(noise*Math.Exp(-17*t)+Math.Sin(a*(112+490*Math.Exp(-12*t)))+.45*Math.Sin(a*1532))*Math.Exp(-7*t),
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
        LocalSpace(feet,0,V(1,.33f));
        DrawCircle(Vector2.Zero,size*.35f,new Color(C(Ink),.55f*alpha));
        LocalSpace(feet-V(0,lift),face*lean,V(face*unit,unit));
        DrawTextureRectRegion(art["actors"],new(-24,-43,48,48),new(frame*48,row*48,48,48),
            new Color(hit?C("ff9595"):Colors.White,alpha));
        if(sprite is not ("slime" or "bat" or "moth") && frame!=6 && alpha>.8f)
        {
            var hand=frame switch {4=>V(8,-28),5=>V(17,-16),_=>V(6,-7)};
            var pivot=feet-V(0,lift)+V(hand.X*face,hand.Y).Rotated(lean*face)*unit;
            LocalSpace(pivot,(lean+blade)*face,V(face*unit,unit));
            if(sprite is "mage" or "knight")
                castPoint=pivot+V(0,-(sprite=="mage"?22:26)*unit).Rotated((lean+blade)*face);
            if(sprite is "mage" or "seer")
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
        WorldSpace();
    }

    void HeroMotion(Vector2 p)
    {
        string hero=game.Mage?"mage":"knight";
        var dir=(AimPoint-Grid(walker)).Normalized();
        if(replying)
        {
            if(attackers.Length==0) { Actor(hero,p,false,false,facing);return; }
            if(castArea!=null && (!Impact || game.EnemyMiss)) { Actor(hero,p,false,false,facing);return; }
            float kick=S(Mathf.Pi*Math.Min(1,After*1.45f));
            if(Impact && game.EnemyMiss)
            {
                var slide=(-dir*38+dir.Orthogonal()*29)*kick;
                if(!reducedMotion) Pose(hero,p+slide*.4f,facing,5,-.28f,6,1,91,.3f);
                Pose(hero,p+slide,facing,5,-.32f*kick,21*kick,1,92);
            }
            else if(Impact && game.Taken>0)
                Pose(hero,p-dir*(24*kick+(reducedMotion?0:S(After*36)*5*(1-After))),facing,7,-.44f*kick,12*kick,.65f,92,1,After<.35f);
            else Pose(hero,p,facing,6,.1f,0,0,92);
            return;
        }
        if(effect==2) { Pose(hero,p,facing,6,.09f*Reach,0,0,92);return; }
        bool melee=effect==0;
        bool rising=melee && strikePattern==2;
        var offset=dir*((melee?44:14)*Reach-Wind*15);
        float arc=melee?(rising?24:11)*Reach:18*S(progress*Math.PI);
        float tilt=.33f*Reach-.26f*Wind;
        int frame=progress<.32f?4:5;
        float angle=Mathf.Atan2(dir.Y,Math.Abs(dir.X));
        float blade=rising?Mathf.Lerp(2.6f,.1f+angle*.6f,Swing):Mathf.Lerp(-.81f,melee?2.12f+angle*.76f:1.05f,Swing);
        blade=Mathf.Lerp(blade,.33f,Mathf.SmoothStep(.67f,1,progress));
        if(melee && !reducedMotion && Reach>.25f)
        {
            Pose(hero,p+offset*.2f,facing,frame,tilt,arc,blade,92,.18f);
            Pose(hero,p+offset*.58f,facing,frame,tilt,arc,blade,92,.34f);
        }
        Pose(hero,p+offset,facing,frame,tilt,arc,blade,92);
    }

    void FoeMotion(Foe f,Vector2 p,bool hurt)
    {
        var dir=(Grid(walker)-Grid(Point(f.Place))).Normalized();
        int face=dir.X<0?-1:1;
        float size=f.Sprite is "king" or "keeper" || game.Foes[1]==f && game.Round%3==0?105:82;
        if(castArea!=null && !hurt)
        {
            float raise=Mathf.SmoothStep(.01f,.34f,progress)*(1-Mathf.SmoothStep(.42f,.58f,progress));
            Pose(f.Sprite,p,face,Impact?5:4,-.21f*raise+.23f*Reach,raise*38,Mathf.Lerp(-.54f,1.82f,Swing),size);
            return;
        }
        if(hurt)
        {
            float kick=S(Mathf.Pi*Math.Min(1,After*1.3f));
            var knock=p-dir*(kick*25+(reducedMotion?0:S(After*37)*4*(1-After)));
            Pose(f.Sprite,knock,face,7,-.47f*kick,13*kick,.5f,size,f.Alive?1:1-After,After<.4f);
            if(!f.Alive && !reducedMotion)
                for(int j=0;j<30;j++)
                {
                    float u=Math.Clamp(After*1.4f-j%5*.07f,0,1);
                    var shard=knock+V((j*17%61-30)*(1+u),-j*19%70-u*(35+j%9*9));
                    DrawRect(new(shard,V(6,6)),new Color(C(j%2==0?Gold:"ed9aff"),S(u*Math.PI)));
                }
            return;
        }
        float dash=f.Place.Distance(origin)>1?14:f.Sprite is "slime" or "bat"?55:36;
        float height=f.Sprite switch {
            "slime"=>44*S(Math.Clamp((progress-.14f)/.35f,0,1)*Math.PI),
            "bat" or "moth"=>14+29*Wind-8*Reach,
            "king"=>31*Wind,
            _=>Reach*13
        };
        Pose(f.Sprite,p+dir*(dash*Reach-11*Wind),face,progress<.32f?4:5,.32f*Reach-.22f*Wind,
            height,Mathf.Lerp(-.48f,2.12f,Swing),size);
    }

    void ActionGround()
    {
        if(reducedMotion) return;
        float weight=S(progress*Math.PI);
        DrawRect(new(-100,-100,1640,1010),new Color(C("090b26"),(Spotlight?.43f:.23f)*weight));
        var hero=Grid(Point(origin));
        if(replying)
        {
            if(attackers.Length>0 && !Impact)
            {
                DrawCircle(hero,50+Wind*10,C("fb335037"));
                DrawArc(hero,64-progress*59,0,Mathf.Tau,48,C("ff8474bb"),3);
            }
            return;
        }
        var hue=C(CardLight[effect]);
        if(effect==0)
        {
            var dir=(AimPoint-hero).Normalized();
            for(int i=-4;i<=4;i++)
            {
                var tip=hero+dir.Orthogonal()*i*8+dir*(Reach*65-10+i%3*8);
                DrawLine(tip-dir*(22+Reach*94),tip,new Color(hue,Reach*.52f),i%2==0?3:1);
            }
            return;
        }
        LocalSpace(hero+V(0,20),0,V(1,.43f));
        float r=37+Mathf.SmoothStep(0,.4f,progress)*45;
        DrawCircle(Vector2.Zero,r,new Color(hue,.2f*weight));
        for(int j=0;j<2;j++)
        {
            float radius=r-12*j;
            DrawArc(Vector2.Zero,radius,0,Mathf.Tau,64,new Color(hue,weight),3,true);
            for(int i=0;i<12;i++)
            {
                var ray=Vector2.Right.Rotated(i*Mathf.Tau/12+progress*(j==0?2:-2));
                DrawLine(ray*radius,ray.Rotated(Mathf.Pi/3)*radius,new Color(hue,.49f*weight),2,true);
                DrawCircle(ray*radius,4,new Color(C(Cream),weight));
            }
        }
        WorldSpace();
        if(effect==1)
            foreach(var cell in struck)
            {
                var p=Grid(Point(cell));
                DrawCircle(p,63,new Color(hue,.22f*weight));
                DrawArc(p,65-22*Reach,0,Mathf.Tau,48,new Color(hue,.83f*weight),3,true);
            }
    }

    void Sparks(Vector2 p,string color,bool critical=false)
    {
        float t=After,life=1-t;
        int count=reducedMotion?6:critical?32:19;
        if(!reducedMotion && t<.45f)
        {
            float pulse=1-t/.45f;
            DrawCircle(p,57*pulse,new Color(C(color),.27f*pulse));
            for(int i=0;i<8;i++)
            {
                var dir=Vector2.Right.Rotated(i*Mathf.Pi/4+.27f);
                float length=(i%2==0?75:42)*pulse;
                DrawLine(p,p+dir*length,new Color(C(color),pulse*.7f),11*pulse+1,true);
                DrawLine(p,p+dir*length,new Color(C(Cream),pulse),4*pulse+1,true);
            }
        }
        if(critical && !reducedMotion)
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

    void Slash(Vector2 p,Vector2 dir,string color,bool rising=false)
    {
        float t=Mathf.SmoothStep(.24f,.74f,progress);
        if(t<=0 || t>=1) return;
        float sign=(rising?-1:1)*(dir.X<0?-1:1);
        float end=dir.Angle()+sign*(-1.38f+t*4.6f);
        // Draw a tapered crescent, brightest at the moving edge.
        for(int i=0;i<28;i++)
        {
            float u=i/28f;
            float a=end-sign*(1-u)*2.54f;
            var v=Vector2.Right.Rotated(a);
            var w=v.Rotated(sign*.1f);
            float thickness=S(u*Math.PI)*15+1;
            float opacity=(1-t*t)*(.34f+u*.64f);
            float r=47+u*21;
            if(!reducedMotion) DrawLine(p+v*r,p+w*(r+1),new Color(C(color),opacity*.5f),thickness+12,true);
            DrawLine(p+v*r,p+w*(r+1),new Color(C(color),opacity),thickness,true);
            DrawLine(p+v*(r+5),p+w*(r+6),new Color(C(Cream),opacity),thickness*.42f+1,true);
            if(!reducedMotion) DrawLine(p+v*(r+19),p+w*(r+20),new Color(C(color),opacity),2,true);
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
        if(reducedMotion) return;
        for(int i=3;i<=11;i+=4)
        {
            var fork=points[i]+normal*(i==7?1:-1)*(24+13*S(i+progress*51));
            DrawPolyline([points[i-1],fork,points[i+1].Lerp(fork,.42f),points[i+2]],C("f1bfffca"),2,true);
        }
    }

    void Barrier(Vector2 p)
    {
        if(!reducedMotion)
        {
            for(int i=0;i<6;i++)
            {
                var a=Vector2.Up.Rotated(i*Mathf.Tau/6);
                var b=a.Rotated(Mathf.Tau/6);
                DrawLine(p+a*50,p+b*50,C("a3faffdd"),3,true);
                DrawLine(p+a*50,p+a*36,C("a3faffaa"),2,true);
            }
            if(Impact)
                for(int j=0;j<16;j++)
                {
                    var spoke=Vector2.Up.Rotated(j*Mathf.Tau/16+.3f*After);
                    var tip=p+spoke*(55+After*(18+j%3*13));
                    DrawLine(tip,tip+spoke*10,new Color(C(j%2==0?Blue:Cream),1-After),3,true);
                }
        }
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
        if(Impact && Spotlight && !reducedMotion) ImpactRays(impactPoint-V(0,13));
        if(Impact && game.Detonation is Cell arc)
        {
            var burst=Grid(Point(arc))-V(0,16);
            Sparks(burst,"77ffff",true);
            if(!reducedMotion) DrawArc(burst,30+After*98,0,Mathf.Tau,60,new Color(C(Mint),1-After),5,true);
        }
        if(replying)
        {
            if(castArea is Cell pattern)
            {
                TechniqueEffect(pattern,hero);
                return;
            }
            foreach(var f in attackers)
            {
                var from=Grid(Point(f.Place))-V(0,17);
                var dir=(hero-from).Normalized();
                if(!Impact)
                {
                    DrawDashedLine(from,hero,C("ff8366bf"),2,9);
                    DrawArc(from,45+Wind*7,0,Mathf.Tau,32,C("ff6b5999"),3,true);
                }
                if(f.Sprite is "seer" or "keeper")
                {
                    if(!Impact) DrawArc(from,22+Wind*20,0,Mathf.Tau,24,C("b478fd"),4,true);
                    if(progress>.28f && progress<.68f) Lightning(from,hero);
                }
                else if(f.Sprite=="thorn" && Impact && game.Taken>0)
                {
                    for(int j=0;j<7;j++)
                    {
                        var bead=hero.Lerp(from,Math.Clamp(After*1.6f-j*.1f,0,1))+V(0,-12*S(After*5+j));
                        Diamond(bead.X,bead.Y,5,Mint);
                    }
                }
                else if(f.Sprite=="slime" && Impact)
                    DrawArc(hero,16+After*73,0,Mathf.Tau,48,new Color(C("c780ff"),1-After),6,true);
                else if(f.Place.Distance(origin)<=1) Slash(from+dir*24,dir,"ff5845",f.Sprite=="bat");
                else if(!Impact)
                {
                    var tip=from.Lerp(hero,Mathf.SmoothStep(.1f,Contact,progress));
                    DrawLine(tip-dir*63,tip,C("db235462"),19,true);
                    DrawLine(tip-dir*42,tip,C("ff7149"),7,true);
                    DrawLine(tip-dir*26,tip,C("ffed95"),3,true);
                    DrawColoredPolygon([tip+dir*15,tip+dir.Orthogonal()*9,tip-dir*13,tip-dir.Orthogonal()*9],C(Cream));
                    DrawCircle(tip,5,C("ff3648"));
                }
            }
            if(!Impact) return;
            if(game.CounterTarget!=null)
            {
                var p=Grid(Point(game.CounterTarget.Place));
                Slash(hero,(p-hero).Normalized(),Gold,true);
                if(game.CounterDamage>0) Sparks(p,Gold,true);
                Label(game.CounterDamage==0?"Miss":$"−{game.CounterDamage}",p.X,p.Y-53-30*After,30,Gold);
            }
            if(game.Taken>0)
            {
                Sparks(hero,Red);
                Label($"−{game.Taken}",hero.X,hero.Y-59-32*After,33,Red,true);
            }
            else if(game.EnemyRoll>0)
            {
                if(!game.EnemyMiss) Barrier(hero);
                Label(game.EnemyMiss?"Miss":"Block",hero.X,hero.Y-54-33*After,26,Mint,true);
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
            bool miss=Impact && effect is 0 or 3 && game.DamageRoll==0;
            if(effect==0)
            {
                Slash(hero+dir*30,dir,game.Mage?"dc8aff":Gold,strikePattern==2);
                if((strikePattern==0 || Impact && game.Accuracy==20) && progress>.38f)
                    Slash(hero+dir*39,dir.Rotated(.66f),Cream,true);
            }
            if(effect==1 && progress>.18f && After<.86f) FirePillar(p+V(miss?60*Mathf.SmoothStep(0,.23f,After):0,16));
            if(effect==3) Lightning(castPoint,miss?p-V(0,55):p);
            if(!Impact) continue;
            if(!miss && effect!=2) Sparks(p,effect==3?"d483ff":Gold,game.Accuracy==20);
            string result=miss?"Miss":effect==2?$"+{game.LastAmount}":$"−{game.DamageAt(cell)}";
            float lift=42*Mathf.SmoothStep(0,.5f,After)-12*Mathf.SmoothStep(.6f,1,After);
            float y=p.Y-58-lift;
            if(cell.Y==0) y=p.Y+58+lift*.4f;
            else y=Math.Max(y,(worldLens.AffineInverse()*V(p.X,177)).Y);
            Label(result,p.X,y,(game.Accuracy==20?42:30)+(int)(10*S(After*Math.PI*2)*(1-After)),
                miss?Pale:effect==2?Blue:Gold,true);
        }
    }
}

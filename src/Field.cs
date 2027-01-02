using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public partial class Battle
{
    readonly Queue<Cell> path=new();
    readonly HashSet<Cell> reachable=new();
    readonly HashSet<Cell> risky=new();
    (Cell pos,int steps,int turn,int living,bool disengaged) reachKey;
    Foe? mover;
    Cell departure;
    List<Cell> routeSteps=[];
    void BeginEnemyMove(Foe? enemy)
    {
        mover=enemy;
        if(enemy==null) return;
        departure=enemy.Place;
        routeSteps=castArea==null?game.AdvancePath(enemy):[];
    }
    Vector2 Footwork(Foe f,out float stride,out int face,out bool back)
    {
        face=f.Place.X>game.Hero.X?-1:1;
        back=false;
        stride=0;
        if(!animating || !replying || f!=mover) return Point(f.Place);
        if(routeSteps.Count==0)
        {
            // An archer releases the shot, then steps away from a possible riposte.
            stride=Mathf.SmoothStep(.34f,.95f,After);
            return Point(departure).Lerp(Point(f.Place),stride);
        }
        float t=Mathf.Lerp(progress,Mathf.SmoothStep(0,1,progress),.35f);
        stride=t*routeSteps.Count;
        int i=Math.Min((int)stride,routeSteps.Count-1);
        var a=i==0?departure:routeSteps[i-1];
        var b=routeSteps[i];
        if(a.X!=b.X) face=Math.Sign(b.X-a.X);
        back=b.Y<a.Y && f.Sprite is not ("bat" or "moth" or "slime");
        return Point(a).Lerp(Point(b),stride-i);
    }
    Vector2 walker;
    Cell origin;
    int effect, facing=1;
    bool backView;
    float moving, noticeTime;
    string notice="";
    static readonly string[] Creatures=["knight","mage","goblin","skull","slime","bat","loot","king","thorn","seer","guard","moth","keeper"];
    static readonly string[] StopColors=[Gold,"ff9c71",Mint,"ffe083",Red,"a7f48c","ffb26a","daafff"];
    static int LandmarkArt(Stop stop) => (int)stop+(stop>=Stop.Garden?7:4);
    bool Exploring => game.Phase is Phase.Travel or Phase.Visit;
    static Vector2 Point(Cell p) => V(p.X,p.Y);
    float CamX => Mathf.Clamp(follow.X,10,20);
    float CamY => Mathf.Clamp(follow.Y-3.45f,6.5f,10.15f);
    Vector2 World(Vector2 p) => V(Mathf.Round(720+(p.X-CamX)*72),Mathf.Round(382+(p.Y-CamY)*56));
    static Vector2 Grid(Vector2 p) => V(250+94*p.X,212+74*p.Y);
    void ResetField()
    {
        walker=follow=stepFrom=Point(game.Hero);
        travelled=0;
        stepTime=1;
        foot=0;
        strikePattern=0;
        craftTime=0;
        healthTrail=game.Hp;
        Array.Clear(prints);
        path.Clear();
        reachable.Clear();
        reachKey=default;
        moving=noticeTime=inspectTime=flash=0;
        animating=false;
        backView=false;
        facing=1;
        skill=target=focus=0;
        hoveredCard=-1;
        Array.Clear(lift);
        buttons.Clear();
    }
    void Notice(string text) { notice=text; noticeTime=1.85f; }
    void NextTarget(int step)
    {
        if(!BattleActive) return;
        inspectTime=step==0 ? 0 : 3;
        for(int i=0;i<game.Foes.Length;i++)
        {
            int index=(target+step+i+game.Foes.Length)%game.Foes.Length;
            if(game.Foes[index].Alive) { target=index; return; }
        }
    }
    string Unavailable(int n) => n==2?"Bonus action spent.":n==1 && game.Slots==0?
        "No spell slots left. Bolt costs no slot.":game.ExtraStrike?"Extra Attack: use Strike.":"Action spent. Move or end your turn.";
    void Select(int n)
    {
        if(!CanInteract || game.Phase!=Phase.Play) return;
        if(!game.CanPlay(n)) { Notice(Unavailable(n)); return; }
        if(n is 1 or 2) { Cast(n);return; }
        skill=n;
        if(!game.InRange(skill,target))
            for(int i=0;i<3;i++) if(game.InRange(skill,i)) { target=i;break; }
        Notice($"{SkillDetail(n)}   •   {KeyName(4)} to attack");
    }
    void Interact()
    {
        if(!CanInteract) return;
        if(game.Phase==Phase.Travel)
        {
            if(game.Nearby<0) { Notice("Walk to one of the three landmarks.");return; }
            game.Visit();
            path.Clear();focus=0;buttons.Clear();
        }
        else if(game.Phase==Phase.Roll) Roll();
        else if(game.Phase==Phase.Play) Cast(skill,target);
    }
    void WalkTo(Cell to)
    {
        path.Clear();
        var cells=Exploring ? game.Map.Path(game.Hero,to) :
            Crossroads.Search(game.Hero,to,game.Open,game.Steps);
        foreach(var p in cells) path.Enqueue(p);
        if(path.Count==0 && to!=game.Hero) Notice(Exploring?"The path is blocked.":"Choose a highlighted tile within reach.");
    }
    void Approach(Route route)
    {
        if(game.Phase!=Phase.Travel) return;
        if(!game.Accessible(Array.IndexOf(game.Map.Routes,route))) { Notice("That lane is closed. Open Routes to see your options.");return; }
        WalkTo(route.Place+new Cell(0,1));
    }
    void ClickField(Vector2 mouse)
    {
        if(!CanInteract) return;
        if(Exploring)
        {
            if(lesson>=0 && new Rect2(387,738,666,48).HasPoint(mouse)) return;
            Cell c=new(Mathf.RoundToInt((mouse.X-720)/72+CamX),Mathf.RoundToInt((mouse.Y-382)/56+CamY));
            WalkTo(c);
        }
        else if(game.Phase==Phase.Play)
        {
            if(!new Rect2(203,175,1034,444).HasPoint(mouse)) return;
            Cell c=new(Mathf.RoundToInt((mouse.X-250)/94),Mathf.RoundToInt((mouse.Y-212)/74));
            int index=Array.FindIndex(game.Foes,f=>f.Alive && f.Place==c);
            if(index>=0) { target=index; Cast(skill,index); }
            else WalkTo(c);
        }
    }
    void UpdateField(float delta)
    {
        if(BattleActive) UpdateHand(delta);
        noticeTime-=delta;
        inspectTime-=delta;
        moving-=delta;
        if(!Exploring && !BattleActive) return;
        var pos=Point(game.Hero);
        if(walker!=pos)
        {
            float prev=stepTime;
            stepTime=Math.Min(1,stepTime+delta*(Exploring?6.8f:9));
            float t=Mathf.Lerp(stepTime,Mathf.SmoothStep(0,1,stepTime),Exploring?.22f:.63f);
            walker=stepTime>=1?pos:stepFrom.Lerp(pos,t);
            travelled+=stepTime-prev;
            if(stepTime>=1) LeavePrint(pos);
            return;
        }
        if(!CanInteract || game.Phase is not (Phase.Travel or Phase.Play)) return;
        int direction=HeldDirection();
        if(direction>=0) path.Clear();
        if(direction<0 && path.Count==0) return;
        Cell to=direction>=0 ? game.Hero+Cell.Directions[direction] : path.Dequeue();
        int before=game.Chimes;
        if(game.Move(to))
        {
            stepFrom=pos;
            stepDir=Point(to)-pos;
            stepTime=0;
            moving=.22f;
            noticeTime=0;
            if(before<game.Chimes)
            {
                Sound(1080);
                Notice($"Lost chime {game.Chimes}   •   +6 gold"+(game.Chimes%3==0?"   •   +1 rune":""));
            }
            if(!Exploring && game.Pickup.Length>0) { Sound(910);Notice(game.Pickup); }
            backView=to.Y<pos.Y;
            if(to.X!=pos.X) facing=Math.Sign(to.X-pos.X);
        }
        else path.Clear();
        if(!Exploring && game.Opportunity.Length>0) Notice(game.Opportunity);
    }
    int Variant(int x,int y)
    {
        // Stable decorations across processes for a given map seed.
        uint bits=unchecked((uint)(game.Map.Seed+x*73856093+y*19349663));
        return (int)((bits^(bits>>12)^(bits>>21))&7);
    }
    void Ground(int kind,int variation,float x,float y,float w,float h)
    {
        if(game.Land!=Region.Vale && kind is 0 or 1 or 3)
            kind=3+2*(int)game.Land+(kind==0?0:1);
        DrawTextureRectRegion(art["terrain"],new(x-w/2,y-h/2,w,h),new(variation*32,kind*32,32,32));
    }
    void Prop(int index,float x,float bottom,float size)
    {
        DrawTextureRectRegion(art["props"],new(Mathf.Round(x-size/2),Mathf.Round(bottom-size),size,size),
            new(64*index,0,64,64));
    }
    void Actor(string name,Vector2 pos,bool walk=false,bool back=false,int face=1,float size=92,float stride=0)
    {
        int index=Array.IndexOf(Creatures,name);
        bool hero=index<2;
        float cycle=hero?travelled:stride;
        int frame=walk ? 8+(int)(cycle*4)%8 : 0;
        int row=2*index+(back?1:0);
        float breath=S(clock*3.3+index*2.2+pos.X*.003);
        float step=Math.Abs(S(cycle*Math.PI));
        float bounce=walk?step*(Exploring?6:10):1+breath;
        float lean=walk?.115f:.017f*breath;
        float stretch=walk?.08f*(step-.5f):.018f*breath;
        if(name is "bat" or "moth")
        {
            bounce=13+6*S(clock*5);
            frame=8+(int)(clock*18)%8;
        }
        if(name=="slime")
        {
            stretch+=walk?.28f*step-.15f:S(clock*4.3+pos.X)*.08f;
            if(walk) bounce=step*24;
        }
        if(reducedMotion) { stretch=lean=0;bounce*=.35f; }
        LocalSpace(pos,0,V(1,.36f));
        Dot(0,0,size*.35f-bounce*.34f,"090c24a0");
        LocalSpace(pos-V(0,bounce),face*lean,V(face*(1-stretch*.55f),1+stretch));
        if(hero && walk && !reducedMotion)
        {
            var tail=V(-28,-35)-V(face*stepDir.X,stepDir.Y)*27+V(0,6*S(clock*20));
            DrawPolyline([V(-5,-36),V(-25,-34),tail,tail+V(-12,4)],C(game.Mage?"a769fa":"da3851"),6);
        }
        DrawTextureRectRegion(art["actors"],new(-size/2,-size+10,size,size),new(frame*48,row*48,48,48));
        WorldSpace();
    }
    void Forest()
    {
        var map=game.Map;
        int left=(int)CamX-11,top=(int)CamY-7;
        for(int y=top;y<=top+17;y++)
        for(int x=left;x<=left+22;x++)
        {
            var c=new Cell(x,y);
            var p=World(Point(c));
            int v=Variant(x,y);
            var tile=map.At(c);
            int kind=tile switch { Tile.Trail=>1, Tile.Bridge or Tile.River=>2,_=>0 };
            Ground(kind,v,p.X,p.Y,72,56);
            if(tile==Tile.Grass && v<3) Prop(game.Below?20:10,p.X,p.Y+22,68);
            if(tile==Tile.Trail)
            {
                for(int i=0;i<4;i++)
                {
                    if(map.At(c+Cell.Directions[i])==Tile.Trail) continue;
                    for(int j=0;j<7;j++)
                    {
                        float xx=i%2==0? j*10-29 : (i==1?31:-38);
                        float yy=i%2!=0? j*8-27 : (i==2?22:-30);
                        string edge=game.Land switch { Region.Deep=>"36758b",Region.Glacier=>"85afc7",
                            Region.Orchard=>"af503b",_=>"568654" };
                        Box(p.X+xx,p.Y+yy,9,5+(j+v)%5,edge);
                    }
                }
            }
            if(tile==Tile.River) Water(p,v);
            if(tile==Tile.Bridge) Prop(9,p.X,p.Y+34,74);
        }
        Trail();
        Footsteps();
        bool drawn=false;
        for(int y=top;y<=top+17;y++)
        {
            for(int x=left;x<=left+22;x++)
            {
                var c=new Cell(x,y);
                var p=World(Point(c));
                int v=Variant(x,y);
                if(map.At(c)==Tile.Tree)
                {
                    var tree=v==7?2:v%2;
                    bool behind=walker.Y<y && y-walker.Y<2.3f && Math.Abs(walker.X-x)<1.15f;
                    Tree(tree,p+V(v-4,28),113+v*4,x*.73f+y*.5f,behind);
                }
                if(map.At(c)!=Tile.Boulder) continue;
                var route=Array.Find(map.Routes,r=>r.Place==c);
                if(route==null) Prop(3,p.X,p.Y+20,80);
                else
                {
                    Dot(p.X,p.Y-17,68+4*S(clock*2),"ffe45923");
                    if(route.Stop==Stop.Forge) Embers(p+V(-25,-60),14,"ff9851");
                    if(route.Stop==Stop.Shrine) Embers(p-V(0,69),10,Mint);
                    if(walker.Y<y && y-walker.Y<2 && Math.Abs(walker.X-x)<1)
                        DrawTextureRectRegion(art["props"],new(p.X-61,p.Y-100,122,122),
                            new(LandmarkArt(route.Stop)*64,0,64,64),new Color(1,1,1,.45f));
                    else Prop(LandmarkArt(route.Stop),p.X,p.Y+22,122);
                }
            }
            if(!drawn && y>=walker.Y)
            {
                var p=World(walker)+V(0,16);
                Actor(game.Mage?"mage":"knight",p,moving>0,backView,facing);
                Diamond(p.X,p.Y-94+S(clock*4)*3,6,Gold);
                drawn=true;
            }
        }
        if(!game.ChimeTaken)
        {
            var p=World(Point(map.Chime));
            float x=p.X,y=p.Y-20+(reducedMotion?0:S(clock*3)*4);
            Dot(x,y,33,"fcd56840");Dot(x,y,23,"432843cc");
            DrawArc(V(x,y),24,0,Mathf.Tau,24,C(Gold),2);
            Dot(x,y-12,4,Gold);Dot(x,y,10,"f79838");
            DrawColoredPolygon([V(x-9,y-1),V(x+9,y-1),V(x+14,y+8),V(x-14,y+8)],C(Gold));
            Box(x-5,y-6,3,9,Cream);Dot(x,y+12,3,Gold);
            Embers(V(x,y),6,Gold);
            Hot(x-28,y-28,56,56,()=>WalkTo(map.Chime));
        }
        Motes(game.Land==Region.Glacier?Weather.Frost:Weather.Sunny);
    }
    void Arena()
    {
        var key=(game.Hero,game.Steps,game.Turn,game.Foes.Count(f=>f.Alive),game.Disengaged);
        if(reachKey!=key)
        {
            reachKey=key;
            reachable.Clear();
            risky.Clear();
            var edge=new Queue<Cell>();
            edge.Enqueue(game.Hero);
            for(int step=0;step<game.Steps;step++)
            for(int remaining=edge.Count;remaining>0;remaining--)
            {
                var c=edge.Dequeue();
                foreach(var d in Cell.Directions)
                {
                    var next=c+d;
                    if(next==game.Hero || !game.Open(next) || !reachable.Add(next)) continue;
                    // Match the four-way click path, including exits partway along it.
                    if(risky.Contains(c) || game.Foes.Any(f=>game.Provokes(f,c,next))) risky.Add(next);
                    edge.Enqueue(next);
                }
            }
        }
        for(int y=-1;y<=10;y++)
        for(int x=0;x<17;x++)
        {
            var p=Grid(V(x-3,y-2));
            Ground(0,Variant(x,y),p.X,p.Y,94,74);
        }
        for(int y=0;y<=11;y++)
        for(int x=0;x<17;x++)
        {
            int v=Variant(x,y);
            var p=Grid(V(x-3,y-2));
            if(y<=1 || y>=8 || x<2 || x>=15)
                Tree(v==7?2:v%2,p+V(0,48),141+v*3,x*.72f+y*.4f);
            else if(v%2==0) Prop(game.Below?20:10,p.X,p.Y+35,83);
        }
        foreach(int x in new[]{139,1301}) foreach(int y in new[]{275,557})
        {
            Dot(x,y-66,51+S(clock*8)*5,"ffd06331");
            Prop(11,x,y,94);
            Embers(V(x,y-66),9,Gold);
        }
        Panel(196,168,1048,458,"192f32","192332bb",6);
        inspected=-1;
        for(int y=0;y<Run.Rows;y++)
        for(int x=0;x<Run.Columns;x++)
        {
            Cell c=new(x,y);
            var p=Grid(Point(c));
            bool nearby=!Busy && game.Phase==Phase.Play && reachable.Contains(c);
            Ground(game.Choice?.Stop==Stop.Ruins || game.Round==10 ? 4 : (x+y)%2==0?3:0,Variant(x,y),p.X,p.Y,93,73);
            if((game.Phase==Phase.Play && !Busy && game.InDanger(c)) ||
                (animating && castArea is Cell zone && !Impact && Run.InPattern(game.Round,zone,c)))
                WarningTile(p,c);
            if(nearby || c==game.Hero)
            {
                bool hover=!Busy && new Rect2(p.X-47,p.Y-37,94,74).HasPoint(GetLocalMousePosition());
                Box(p.X-46,p.Y-36,92,72,hover?"8bfde67c":"80ffe125");
                if(c==game.Hero || hover) CornersAt(p,c==game.Hero?Gold:Mint);
                else Dot(p.X,p.Y,4,"bcffe6b5");
                if(nearby && risky.Contains(c)) Diamond(p.X,p.Y,6,Red);
            }
            if(game.Rocks.Contains(c)) Prop(3,p.X,p.Y+20,90);
            if(c==game.Sigil)
            {
                string hue=game.HealingSigil?Mint:"edb2ff";
                float t=reducedMotion?0:(float)clock;
                Dot(p.X,p.Y,23,"10162bbd");
                DrawArc(p,23,0,Mathf.Tau,32,C(hue),2);
                for(int j=0;j<4;j++)
                {
                    var star=p+V(24,0).Rotated(t+j*Mathf.Pi/2);
                    Diamond(star.X,star.Y,4,Cream);
                }
                if(game.HealingSigil) { Box(p.X-4,p.Y-12,8,24,hue);Box(p.X-12,p.Y-4,24,8,hue); }
                else Diamond(p.X,p.Y,12,hue);
            }
        }
        if(game.Sky!=Weather.Sunny) Box(0,0,1440,810,game.Sky==Weather.Frost?"a2eaff25":"10193643");
        Motes(game.Sky);
        Footsteps();
        Trail();
        if(animating) ActionGround();
        if(!Busy && game.Phase==Phase.Play && skill==3)
        {
            var p=Grid(Point(game.Foes[target].Place));
            DrawDashedLine(Grid(walker),p,C(game.InRange(skill,target)?Gold:"d6e8eb88"),2,8);
        }
        for(int y=0;y<Run.Rows;y++)
        {
            if(game.Hero.Y==y)
            {
                var p=Grid(walker)+V(0,25);
                if(animating) HeroMotion(p);
                else Actor(game.Mage?"mage":"knight",p,moving>0,backView,facing);
            }
            for(int i=0;i<game.Foes.Length;i++)
            {
                var f=game.Foes[i];
                var at=Footwork(f,out float stride,out int face,out bool back);
                if(Mathf.RoundToInt(at.Y)!=y) continue;
                var move=Grid(at);
                var p=Grid(Point(f.Place));
                bool hurt=animating && Impact && (replying ? game.CounterTarget==f && game.CounterDamage>0 :
                    effect!=2 && game.DamageAt(f.Place)>0);
                if(!f.Alive && !hurt) continue;
                int n=i;
                bool hover=Hot(p.X-46,p.Y-36,92,72,()=>{if(game.Phase==Phase.Play) {target=n;Cast(skill,n);}});
                if(hover) inspected=i;
                bool mark=!Busy && target==i && game.Phase==Phase.Play;
                if(hover || mark) CornersAt(p,hover?Cream:Gold);
                bool walking=animating && replying && f==mover && routeSteps.Count>0;
                bool dodge=animating && Impact && !replying && effect is 0 or 3 && victimIndex==i && game.DamageRoll==0;
                if(dodge)
                {
                    var dir=(move-Grid(walker)).Normalized();
                    float evade=Mathf.SmoothStep(0,.19f,After)*(1-Mathf.SmoothStep(.29f,.86f,After));
                    var aside=move+(dir*17+dir.Orthogonal()*29)*evade*(reducedMotion?.2f:1);
                    Actor(f.Sprite,aside+V(0,25),false,false,face,f==game.Guardian?105:82);
                }
                else if(hurt || animating && replying && attackers.Contains(f)) FoeMotion(f,move+V(0,25),hurt);
                else Actor(f.Sprite,move+V(0,25),walking,back,face,
                    f.Sprite is "king" or "keeper" || i==1 && game.Round%3==0?105:82,stride);
                if(!f.Alive) continue;
                p=move;
                if(f.Enraged) Embers(p,14,Red);
                if(animating && (replying?attackers.Contains(f):struck.Contains(f.Place))) continue;
                if(game.Marked==f)
                {
                    float r=reducedMotion?12:12+2*S(clock*5);
                    Diamond(p.X-31,p.Y-31,r+3,Ink);
                    Diamond(p.X-31,p.Y-31,r,Mint);
                    Diamond(p.X-31,p.Y-31,5,"6740c5");
                }
                if(!Busy && game.Phase==Phase.Play && hoveredCard==1 && game.InRange(1,i))
                    CornersAt(p,"ff914f");
                if(Spotlight && !reducedMotion) continue;
                Box(p.X-37,p.Y+16,74,18,"19142b");
                Box(p.X-36,p.Y+17,72f*f.Hp/f.MaxHp,16,"a12d4a");
                Label($"{f.Hp} HP",p.X,p.Y+25,16);
                if(game.Threat(f))
                {
                    Dot(p.X+31,p.Y-31,15,"992342");
                    Label($"+{f.Attack}",p.X+31,p.Y-31,18);
                }
                if(!walking && mark && !hurt) Pointer(p.X,p.Y-59+S(clock*4)*3,Gold);
            }
        }
        if(animating) CombatEffects();
    }

    void Icon(int n,float x,float y,float size)
    {
        if(n<3) Sprite(n==0?"strike":n==1?"fire":"guard",x,y,size);
        else
        {
            // Preserve the caller's transform when drawing on a tilted card.
            Vector2 P(float u,float v) => V(x,y)+V(u,v)*(size/50);
            DrawColoredPolygon([P(3,-22),P(18,-22),P(1,-4),P(15,-4),P(-15,23),P(-5,3),P(-17,3)],C("d090fb"));
            DrawPolyline([P(6,-17),P(-10,0),P(6,0),P(-10,15)],C(Cream),3*size/50,true);
        }
    }
}

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public partial class Battle
{
    readonly Queue<Cell> path=new();
    readonly HashSet<Cell> reachable=new();
    (Cell pos,int steps,int turn,int mana) reachKey;
    readonly Dictionary<Cell,Vector2> oldFoes=new();
    readonly Cell[] starts=new Cell[3];
    void BeginEnemyMove()
    {
        for(int i=0;i<game.Foes.Length;i++) starts[i]=game.Foes[i].Place;
    }
    void AnimateEnemies()
    {
        oldFoes.Clear();
        for(int i=0;i<game.Foes.Length;i++)
            if(game.Foes[i].Alive) oldFoes[game.Foes[i].Place]=Grid(Point(starts[i]));
    }
    Vector2 walker;
    Cell origin;
    int effect, facing=1;
    bool backView;
    float moving, noticeTime;
    string notice="";
    static readonly string[] Creatures=["knight","mage","goblin","skull","slime","bat","loot","king"];
    static readonly string[] StopColors=[Gold,"ff9c71",Mint,"ffe083",Red];
    static readonly string[] SkillColors=[Cream,"ffad78",Blue,"e7a4ff"];
    bool Exploring => game.Phase is Phase.Travel or Phase.Visit;
    static Vector2 Point(Cell p) => V(p.X,p.Y);
    float CamX => Mathf.Clamp(walker.X,10,20);
    float CamY => Mathf.Clamp(walker.Y-3.45f,6.5f,12.6f);
    Vector2 World(Vector2 p) => V(Mathf.Round(720+(p.X-CamX)*72),Mathf.Round(382+(p.Y-CamY)*56));
    static Vector2 Grid(Vector2 p) => V(250+94*p.X,212+74*p.Y);
    void ResetField()
    {
        walker=Point(game.Hero);
        path.Clear();
        oldFoes.Clear();
        reachable.Clear();
        reachKey=default;
        moving=noticeTime=flash=recoil=0;
        backView=false;
        facing=1;
        skill=target=focus=0;
        buttons.Clear();
    }
    void Notice(string text) { notice=text; noticeTime=1.85f; }
    void NextTarget(int step)
    {
        if(!BattleActive) return;
        for(int i=0;i<game.Foes.Length;i++)
        {
            int index=(target+step+i+game.Foes.Length)%game.Foes.Length;
            if(game.Foes[index].Alive) { target=index; return; }
        }
    }
    void Select(int n)
    {
        if(!CanInteract || game.Phase!=Phase.Play) return;
        if(!game.CanPlay(n)) { Notice(n==2 && game.Block>0?"Guard is already active.":"Not enough mana."); return; }
        if(n is 1 or 2) { Cast(n);return; }
        skill=n;
        if(!game.InRange(skill,target))
            for(int i=0;i<3;i++) if(game.InRange(skill,i)) { target=i;break; }
        Notice("Select an enemy or confirm the marked target.");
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
        if(!CanInteract || mouse.Y<80 || mouse.Y>=650) return;
        if(Exploring)
        {
            Cell c=new(Mathf.RoundToInt((mouse.X-720)/72+CamX),Mathf.RoundToInt((mouse.Y-382)/56+CamY));
            WalkTo(c);
        }
        else if(game.Phase==Phase.Play)
        {
            Cell c=new(Mathf.RoundToInt((mouse.X-250)/94),Mathf.RoundToInt((mouse.Y-212)/74));
            int index=Array.FindIndex(game.Foes,f=>f.Alive && f.Place==c);
            if(index>=0) { target=index; Cast(skill,index); }
            else WalkTo(c);
        }
    }
    void UpdateField(float delta)
    {
        noticeTime-=delta;
        moving-=delta;
        if(!Exploring && !BattleActive) return;
        var pos=Point(game.Hero);
        if(walker!=pos)
        {
            walker=walker.MoveToward(pos,delta*(Exploring?6.8f:9f));
            return;
        }
        if(!CanInteract || game.Phase is not (Phase.Travel or Phase.Play)) return;
        int direction=HeldDirection();
        if(direction>=0) path.Clear();
        if(direction<0 && path.Count==0) return;
        Cell to=direction>=0 ? game.Hero+Cell.Directions[direction] : path.Dequeue();
        if(game.Move(to))
        {
            moving=.22f;
            noticeTime=0;
            backView=to.Y<pos.Y;
            if(to.X!=pos.X) facing=Math.Sign(to.X-pos.X);
        }
        else path.Clear();
    }
    int Variant(int x,int y)
    {
        // Stable decorations across processes for a given map seed.
        uint bits=unchecked((uint)(game.Map.Seed+x*73856093+y*19349663));
        return (int)((bits^(bits>>12)^(bits>>21))&7);
    }
    void Ground(int kind,int variation,float x,float y,float w,float h)
    {
        DrawTextureRectRegion(art["terrain"],new(x-w/2,y-h/2,w,h),new(variation*32,kind*32,32,32));
    }
    void Prop(int index,float x,float bottom,float size)
    {
        DrawTextureRectRegion(art["props"],new(Mathf.Round(x-size/2),Mathf.Round(bottom-size),size,size),
            new(64*index,0,64,64));
    }
    void Actor(string name,Vector2 pos,bool walk=false,bool back=false,int face=1,float size=92)
    {
        int index=Array.IndexOf(Creatures,name);
        int frame=walk ? (int)(clock*14)%4 : 0;
        int row=2*index+(back?1:0);
        float bounce=walk ? Math.Abs(S(clock*21))*4 : S(clock*3+index)*2;
        DrawSetTransform(pos,0,V(1,.36f));
        Dot(0,0,size*.35f,"090c24a0");
        DrawSetTransform(pos,0,V(face,1));
        DrawTextureRectRegion(art["actors"],new(-size/2,-size+10-bounce,size,size),new(frame*48,row*48,48,48));
        DrawSetTransform(Vector2.Zero);
    }
    void Forest()
    {
        var map=game.Map;
        int left=(int)CamX-11,top=(int)CamY-6;
        for(int y=top;y<=top+13;y++)
        for(int x=left;x<=left+22;x++)
        {
            var c=new Cell(x,y);
            var p=World(Point(c));
            int v=Variant(x,y);
            var tile=map.At(c);
            int kind=tile switch { Tile.Trail=>1, Tile.Bridge or Tile.River=>2,_=>0 };
            Ground(kind,v,p.X,p.Y,72,56);
            if(tile==Tile.Grass && v<3) Prop(10,p.X,p.Y+22,68);
            if(tile==Tile.Trail)
            {
                for(int i=0;i<4;i++)
                {
                    if(map.At(c+Cell.Directions[i])==Tile.Trail) continue;
                    for(int j=0;j<7;j++)
                    {
                        float xx=i%2==0? j*10-29 : (i==1?31:-38);
                        float yy=i%2!=0? j*8-27 : (i==2?22:-30);
                        Box(p.X+xx,p.Y+yy,9,5+(j+v)%5,"568654");
                    }
                }
            }
            if(tile==Tile.River)
            {
                Box(p.X-36,p.Y-28,72,5,"274d50");Box(p.X-36,p.Y+24,72,4,"70bcb2");
                Box(p.X-18+S(clock*2+x)*16,p.Y+v*4-16,18,2,"9ee5d9");
            }
            if(tile==Tile.Bridge) Prop(9,p.X,p.Y+34,74);
        }
        foreach(var c in path)
        {
            var p=World(Point(c));
            Diamond(p.X,p.Y,5,Cream);
        }
        bool drawn=false;
        for(int y=top;y<=top+13;y++)
        {
            for(int x=left;x<=left+22;x++)
            {
                var c=new Cell(x,y);
                var p=World(Point(c));
                int v=Variant(x,y);
                if(map.At(c)==Tile.Tree)
                {
                    var tree=game.Round%3==0 && v<4 || v==7 ? 2 : v%2;
                    bool behind=walker.Y<y && y-walker.Y<2.3f && Math.Abs(walker.X-x)<1.15f;
                    if(behind) DrawTextureRectRegion(art["props"],new(p.X-57,p.Y-86,114,114),
                        new(tree*64,0,64,64),new Color(1,1,1,.45f));
                    else Prop(tree,p.X+v-4,p.Y+28,113+v*4);
                }
                if(map.At(c)!=Tile.Boulder) continue;
                var route=Array.Find(map.Routes,r=>r.Place==c);
                if(route==null) Prop(3,p.X,p.Y+20,80);
                else
                {
                    Dot(p.X,p.Y-17,68,"ffe45923");
                    Prop(4+(int)route.Stop,p.X,p.Y+22,122);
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
        Motes(Weather.Sunny);
        for(int i=0;i<3;i++)
        {
            var route=map.Routes[i];
            var p=World(Point(route.Place));
            float y=Math.Max(lesson>=0?151:91,p.Y-143);
            float x=Mathf.Clamp(p.X,117+224*i,1323-224*(2-i));
            bool close=i==game.Nearby;
            bool available=game.Accessible(i);
            string accent=available?StopColors[(int)route.Stop]:Rim;
            bool hot=Hot(x-109,y,218,58,()=>Approach(route));
            hot|=Hot(p.X-54,p.Y-83,108,103,()=>Approach(route));
            Panel(x-109,y,218,58,close?"303047":"121329f5",hot||close?Cream:accent);
            Label(route.Stop.ToString(),x,y+18,20,accent,true);
            Label(available?route.Weather.ToString():"Closed",x,y+42,17,available?Cream:Red);
            Diamond(x,y+60,6,accent);
        }
    }
    void Arena()
    {
        var key=(game.Hero,game.Steps,game.Turn,game.Mana);
        if(reachKey!=key)
        {
            reachKey=key;
            reachable.Clear();
            var edge=new Queue<Cell>();
            edge.Enqueue(game.Hero);
            for(int step=0;step<game.Steps;step++)
            for(int remaining=edge.Count;remaining>0;remaining--)
            {
                var c=edge.Dequeue();
                foreach(var d in Cell.Directions)
                {
                    var next=c+d;
                    if(next!=game.Hero && game.Open(next) && reachable.Add(next)) edge.Enqueue(next);
                }
            }
        }
        for(int y=0;y<10;y++)
        for(int x=0;x<17;x++)
        {
            int v=Variant(x,y);
            var p=Grid(V(x-3,y-2));
            Ground(0,v,p.X,p.Y,94,74);
            if(y<=1 || y>=8 || x<2 || x>=15)
                Prop(v==7?2:v%2,p.X,p.Y+48,141+v*3);
            else if(v%2==0) Prop(10,p.X,p.Y+35,83);
        }
        foreach(int x in new[]{139,1301}) foreach(int y in new[]{275,557})
        {
            Dot(x,y-66,51+S(clock*8)*5,"ffd06331");
            Prop(11,x,y,94);
        }
        Panel(191,163,1058,469,"12172b",Brass,15);
        for(int y=0;y<Run.Rows;y++)
        for(int x=0;x<Run.Columns;x++)
        {
            Cell c=new(x,y);
            var p=Grid(Point(c));
            bool nearby=game.Phase==Phase.Play && reachable.Contains(c);
            Ground(game.Choice?.Stop==Stop.Ruins || game.Round==10 ? 4 : (x+y)%2==0?3:0,Variant(x,y),p.X,p.Y,93,73);
            if(nearby || c==game.Hero)
            {
                bool hover=new Rect2(p.X-47,p.Y-37,94,74).HasPoint(GetLocalMousePosition());
                Box(p.X-46,p.Y-36,92,72,hover?"8bfde67c":"80ffe12e");
                DrawRect(new(p.X-44,p.Y-34,88,68),C(c==game.Hero?Gold:"91ebc89e"),false,2);
            }
            if(game.Rocks.Contains(c)) Prop(3,p.X,p.Y+20,90);
        }
        if(game.Sky!=Weather.Sunny) Box(0,80,1440,570,game.Sky==Weather.Frost?"a2eaff40":"1019364d");
        Motes(game.Sky);
        if(game.Phase==Phase.Play)
        {
            var p=Grid(Point(game.Foes[target].Place));
            DrawDashedLine(Grid(walker),p,C(game.InRange(skill,target)?Gold:"d6e8eb88"),2,8);
        }
        for(int y=0;y<Run.Rows;y++)
        {
            if(game.Hero.Y==y)
            {
                var p=Grid(walker)+V(0,25);
                Actor(game.Mage?"mage":"knight",p,moving>0,backView,facing);
                if(recoil>0) Label($"-{damageTaken}",p.X,p.Y-100,26,Red);
            }
            for(int i=0;i<game.Foes.Length;i++)
            {
                var f=game.Foes[i];
                if(!f.Alive || f.Place.Y!=y) continue;
                var p=Grid(Point(f.Place));
                int n=i;
                bool hover=Hot(p.X-46,p.Y-36,92,72,()=>{target=n;Cast(skill,n);},game.Phase==Phase.Play);
                bool mark=target==i && game.Phase==Phase.Play;
                string edge=mark?Gold:hover?Cream:game.Threat(f)?Red:Rim;
                DrawRect(new(p.X-44,p.Y-34,88,68),C(edge),false,mark?4:2);
                bool hurt=flash>0 && struck.Contains(f.Place);
                var move=oldFoes.GetValueOrDefault(f.Place,p);
                bool walking=move.DistanceTo(p)>1;
                if(walking) oldFoes[f.Place]=move.Lerp(p,.2f);
                Actor(f.Sprite,move+V(hurt?S(64*flash)*9:0,25),walking,false,f.Place.X>game.Hero.X?-1:1,f.Sprite=="king"?105:82);
                Box(p.X-37,p.Y+16,74,18,"19142b");
                Box(p.X-36,p.Y+17,72f*f.Hp/f.MaxHp,16,"a12d4a");
                Label($"{f.Hp} HP",p.X,p.Y+25,16);
                if(game.Threat(f))
                {
                    Dot(p.X+31,p.Y-31,15,"992342");
                    Label($"{f.Power}",p.X+31,p.Y-31,18);
                }
                if(!walking && mark) Diamond(p.X,p.Y-68+S(clock*4)*3,7,Gold);
            }
        }
        if(flash>0)
        foreach(var c in struck)
        {
            var p=Grid(Point(c));
            float t=1-flash/.55f;
            DrawArc(p,12+36*t,0,Mathf.Tau,32,new Color(C(SkillColors[effect]),1-t),4,true);
            if(effect is 0 or 3) DrawLine(Grid(Point(origin)).Lerp(p,t),p,new Color(C(SkillColors[effect]),1-t),5);
            Label(popup,p.X,p.Y-45-36*t,30,Gold);
        }
        if(BattleActive)
        {
            FieldDie();
            var enemy=game.Foes[target];
            Panel(1265,291,160,170,"14132bf7",game.Threat(enemy)?Red:Brass);
            Label("Target",1345,317,16,Gold,true);
            Label(enemy.Name,1345,346,20,Cream,false,144);
            Rule(1345,369,104,Brass);
            Label($"Attack {enemy.Power}",1345,390,19,Pale);
            Label($"Range {enemy.Reach}",1345,414,19,Pale);
            Label(game.Threat(enemy)?"Attacking":"Advancing",1345,441,18,game.Threat(enemy)?Red:Mint);
        }
        if(lesson<0)
        {
            string detail=game.Sky switch {
                Weather.Rain=>"Rain   •   Bolt +3   /   Firestorm −2",
                Weather.Frost=>"Frost   •   Guard +4",
                Weather.Storm=>"Storm   •   Strike +2   /   Guard −2",
                _=>"Sunny   •   Firestorm +2"
            };
            Panel(500,95,440,46,"111225ec",Brass);
            Label(detail,720,118,21,Gold);
        }
    }

    void Icon(int n,float x,float y,float size)
    {
        if(n<3) Sprite(n==0?"strike":n==1?"fire":"guard",x,y,size);
        else
        {
            DrawSetTransform(V(x,y),0,V(size/50,size/50));
            DrawColoredPolygon([V(3,-22),V(18,-22),V(1,-4),V(15,-4),V(-15,23),V(-5,3),V(-17,3)],C("d090fb"));
            Line(6,-17,-10,0,Cream,3);Line(-10,0,6,0,Cream,3);Line(6,0,-10,15,Cream,3);
            DrawSetTransform(Vector2.Zero);
        }
    }
    void FieldHud()
    {
        Box(0,648,1440,162,"0e1022fa");
        Line(0,648,1440,648,Brass);
        Sprite(game.Mage?"mage":"knight",70,733,79);
        Text(game.Mage?"Ember Mage":"Knight",122,697,22,Gold,true);
        Text($"{game.Hp} / {game.MaxHp} HP",122,728,21,Cream);
        Box(122,752,151,12,"4f2237");Box(122,752,151f*game.Hp/game.MaxHp,12,"ed586a");
        if(Exploring)
        {
            var near=game.Nearby>=0 ? game.Map.Routes[game.Nearby] : null;
            Label(near==null?"Choose a crossing":$"{near.Stop}   •   {near.Weather}",719,693,26,Gold,true);
            Label(noticeTime>0?notice:near?.Effect??"Walk to a landmark or click its sign. Only one path opens.",719,731,22,Cream);
            Label($"{MoveHint}   Move      •      {KeyName(4)}   Interact      •      {(controller?"Start":"Esc")}   Pause",719,773,19,Pale);
            Button(1240,731,270,62,near==null?"View Routes":$"Visit {near.Stop}",
                ()=>{ if(near==null) sheet=Sheet.Routes;else Interact(); },near!=null);
            return;
        }
        Text($"Mana {game.Mana}    Steps {game.Steps}",315,698,21,Blue);
        Text($"Block {game.Block+game.Armor}",315,730,21,Mint);
        Text($"Incoming {game.Incoming}",315,762,21,Red);
        for(int i=0;i<4;i++)
        {
            float x=487+157*i;
            int n=i;
            bool ready=game.CanPlay(n),selected=ready && skill==i;
            bool hot=Hot(x,684,148,108,()=>Select(n),ready);
            Panel(x,684,148,108,hot?"413553":Dim,selected?Gold:ready?Mint:Rim);
            Icon(i,x+74,711,42);
            Text(KeyName(6+i),x+10,705,17,Gold,false,false,36);
            Diamond(x+126,705,16,"2765ba");Label($"{Run.Cost(i)}",x+126,705,18);
            Label(Run.Card(i),x+74,746,18,SkillColors[i],true);
            string distance=i==2?"Self":i==0?"1 tile":$"{Run.Reach(i)} tiles";
            Label($"d{Run.Sides(i)} + {game.Value(i)}   •   {distance}",x+74,773,16,Pale);
        }
        Label(noticeTime>0 ? notice : game.Result.Length>0 ? game.Result : game.Message,742,665,20,Gold,false,795);
        var foe=game.Foes[target];
        Label($"{foe.Name}  •  {foe.Hp} HP",1263,674,20,Cream);
        Button(1264,727,254,55,rolling>0?"Rolling…":game.Phase==Phase.Roll?$"Roll d20  •  {KeyName(13)}":$"End Turn  •  {KeyName(5)}",
            ()=>{ if(game.Phase==Phase.Roll) Roll();else End();},true,true,19);
        Label($"{KeyName(10)}   Target     {KeyName(4)}   Confirm",1262,780,17,Pale);
    }
}

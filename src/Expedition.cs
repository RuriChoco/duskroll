using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public readonly record struct Cell(int X,int Y)
{
    public int Distance(Cell p) => Math.Max(Math.Abs(X-p.X),Math.Abs(Y-p.Y));
    public static Cell operator +(Cell p, Cell d) => new(p.X+d.X,p.Y+d.Y);
    public static readonly Cell[] Directions = [new(0,-1),new(1,0),new(0,1),new(-1,0)];
}

public enum Stop { Trader, Forge, Shrine, Treasure, Ruins, Garden, Beacon, Oracle }
public enum Tile { Grass, Trail, River, Bridge, Tree, Boulder }
public record Route(Cell Place, Stop Stop, Weather Weather)
{
    public string Effect => Stop switch {
        Stop.Trader => "Buy gear or a potion",
        Stop.Forge => "Spend runes on skills",
        Stop.Shrine => "Recover 22 health",
        Stop.Treasure => "Find gold and a rune",
        Stop.Garden => "Brew a remedy or gather runes",
        Stop.Beacon => "Light the beacon or salvage its brass",
        Stop.Oracle => "Read the stars or take a blessing",
        _ => "Elite fight • double gold"
    };
}

public sealed class Crossroads
{
    public const int Width=31, Height=19;
    public static readonly Cell Spawn=new(15,13);
    public readonly int Seed;
    public readonly Route[] Routes;
    public readonly Cell Chime;
    readonly Tile[,] map=new Tile[Width,Height];
    public Tile At(Cell p) => p.X>=0 && p.Y>=0 && p.X<Width && p.Y<Height ? map[p.X,p.Y] : Tile.Tree;
    public bool Walkable(Cell p) => At(p) is Tile.Grass or Tile.Trail or Tile.Bridge;

    public Crossroads(int seed,int wave)
    {
        Seed=seed;
        var rng=new Random(seed);
        Stop[] stops=[Stop.Trader, Stop.Forge, (Stop)rng.Next(2,wave==1?5:8)];
        rng.Shuffle(stops);
        Routes=new Route[3];
        for(int x=0;x<Width;x++)
        for(int y=0;y<Height;y++)
        {
            int roll=rng.Next(100);
            map[x,y] = x<2 || x>=Width-2 || y<4 || y>=Height-2 ? Tile.Tree :
                y==10 ? Tile.River : roll<24 ? Tile.Tree : roll<29 ? Tile.Boulder : Tile.Grass;
        }
        // Carve each trail after placing obstacles, keeping its bridge and approach accessible.
        for(int i=0;i<3;i++)
        {
            int x=15+(i-1)*7+rng.Next(-1,2), y=rng.Next(7,9);
            var sky=wave==1 && i==1 ? Weather.Sunny : (Weather)rng.Next(4);
            Routes[i]=new(new(x,y),stops[i],sky);
            int bend=rng.Next(11,14);
            int bridge=x+rng.Next(-1,2);
            for(int j=Math.Min(15,bridge);j<=Math.Max(15,bridge);j++) map[j,bend]=Tile.Trail;
            for(int j=bend;j<=15;j++) map[15,j]=Tile.Trail;
            for(int j=9;j<=bend;j++) map[bridge,j]=j==10?Tile.Bridge:Tile.Trail;
            for(int u=x-2;u<=x+2;u++)
            for(int v=y-1;v<=9;v++)
                map[u,v]=Math.Abs(u-x)<=1 && v>=y ? Tile.Trail : Tile.Grass;
            map[x,y]=Tile.Boulder;
        }
        for(int x=14;x<=16;x++)
        for(int y=12;y<=14;y++) map[x,y]=Tile.Trail;
        // A short detour from the main paths; always reachable from spawn.
        int side=rng.Next(2)==0?-1:1;
        Chime=new(15+side*rng.Next(4,8),rng.Next(14,17));
        for(int x=15;x!=Chime.X;x+=side) map[x,14]=Tile.Trail;
        for(int y=14;y<=Chime.Y;y++) map[Chime.X,y]=Tile.Trail;
    }

    public List<Cell> Path(Cell from, Cell goal) =>
        Search(from,goal,Walkable,Width*Height);

    // The same four-way search handles click-to-walk and tactical movement.
    public static List<Cell> Search(Cell from,Cell goal,Func<Cell,bool> open,int limit)
    {
        if(from==goal || !open(goal) || from.Distance(goal)>limit) return [];
        var q=new Queue<Cell>();
        var prev=new Dictionary<Cell,Cell>{{from,from}};
        q.Enqueue(from);
        for(int depth=0;depth<limit && q.Count>0;depth++)
        {
            for(int n=q.Count;n>0;n--)
            {
                Cell p=q.Dequeue();
                foreach(var d in Cell.Directions)
                {
                    Cell next=p+d;
                    if(!open(next) || !prev.TryAdd(next,p)) continue;
                    if(next==goal)
                    {
                        var path=new List<Cell>();
                        for(Cell c=goal;c!=from;c=prev[c]) path.Add(c);
                        path.Reverse();
                        return path;
                    }
                    q.Enqueue(next);
                }
            }
        }
        return [];
    }
}

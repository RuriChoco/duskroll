using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Duskroll;

public partial class Battle
{
    // Drive public input paths without touching the player's files.
    async void SmokeTest()
    {
        // The script drives _Input directly. Desktop events must not replace its pointer or bindings.
        SetProcessInput(false);
        async Task Frame() => await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        async Task Show(double seconds)
        {
            double until=clock+seconds;
            while(clock<until) await Frame();
        }
        async Task Resolve()
        {
            while(Busy) await Frame();
        }
        async Task Click(float x,float y)
        {
            using var e = new InputEventMouseButton { Position=V(x,y), Pressed=true, ButtonIndex=MouseButton.Left };
            _Input(e);
            await Frame();
        }
        async Task Hover(float x,float y)
        {
            using var e=new InputEventMouseMotion {Position=V(x,y),Relative=V(1,0)};
            _Input(e);
            await Show(.21);
        }
        async Task Pad(JoyButton button)
        {
            using var e=new InputEventJoypadButton { Pressed=true, ButtonIndex=button };
            _Input(e);await Frame();
        }
        async Task Press(Key key)
        {
            using var e=new InputEventKey { Pressed=true, Keycode=key };
            _Input(e);await Frame();
        }
        async Task Stick(float x)
        {
            using var e=new InputEventJoypadMotion { Axis=JoyAxis.LeftX, AxisValue=x };
            _Input(e); await Frame();
        }
        void Capture(string name)
        {
            using var image=GetViewport().GetTexture().GetImage();
            if(image.SavePng($"user://{name}.png")!=Error.Ok) throw new Exception("Capture failed");
        }
        try
        {
            while(stage==Stage.Loading) await Frame();
            await Frame();
            if(stage!=Stage.Menu || !music.Playing || music.Stream!=ferry) throw new Exception("Menu");
            await Show(.8);
            Capture("menu");
            await Click(720,621);
            await Click(872,315);
            if(!reducedMotion) throw new Exception("Reduced motion toggle");
            if(!OS.GetCmdlineUserArgs().Contains("--reduced-motion"))
            {
                await Click(872,315);
                if(reducedMotion) throw new Exception("Full motion toggle");
            }
            await Click(872,408);
            if(!music.StreamPaused) throw new Exception("Music toggle");
            await Click(872,408);
            await Click(720,607);
            Capture("controls");
            await Click(503,162);
            await Press(Key.Z);
            if(keys[0]!=Key.Z) throw new Exception("Key binding");
            await Click(645,434);
            await Pad(JoyButton.X);
            if(pads[0]!=JoyButton.X) throw new Exception("Pad binding");
            await Click(550,722);
            await Press(Key.Escape);
            await Press(Key.Escape);
            await Pad(JoyButton.A);
            if(stage!=Stage.Story) throw new Exception("Opening");
            await Show(.9);
            await Pad(JoyButton.A);
            if(lesson!=0 || stage!=Stage.Playing) throw new Exception("Travel");
            Capture("crossroads");
            await Click(1286,52);
            if(sheet!=Sheet.Routes) throw new Exception("Overview");
            Capture("routes");
            await Pad(JoyButton.B);
            await Press(Key.M);
            if(sheet!=Sheet.Routes) throw new Exception("Route shortcut");
            await Press(Key.Escape);
            await Click(972,762);
            if(lesson>=0) throw new Exception("Skip tutorial");
            await Click(66,62);
            if(sheet!=Sheet.Gear) throw new Exception("Portrait");
            await Press(Key.Escape);
            await Stick(-1);
            await Stick(0);
            while(walker!=Point(game.Hero)) await Frame();
            if(game.Hero.X!=Crossroads.Spawn.X-1) throw new Exception("Analog movement");
            using(var move=new InputEventKey { Keycode=Key.D, Pressed=true })
            {
                Input.ParseInputEvent(move);
                for(int i=0;i<6 && game.Hero!=Crossroads.Spawn;i++) await Frame();
                using var release=new InputEventKey { Keycode=Key.D,Pressed=false };
                Input.ParseInputEvent(release);
                await Frame();
            }
            while(walker!=Point(game.Hero)) await Frame();
            if(game.Hero!=Crossroads.Spawn) throw new Exception("Keyboard movement");
            int forge=Array.FindIndex(game.Map.Routes,r=>r.Stop==Stop.Forge);
            var place=World(Point(game.Map.Routes[forge].Place));
            await Click(place.X,place.Y);
            await Show(.57);
            Capture("running");
            while(path.Count>0 || walker!=Point(game.Hero)) await Frame();
            if(game.Nearby!=forge) throw new Exception("Pathfinding");
            Capture("forge");
            await Click(720,741);
            if(game.Phase!=Phase.Visit) throw new Exception("Interaction");
            await Click(962,336);
            if(game.Runes!=0) throw new Exception("Craft");
            await Show(.5);
            await Click(720,673);
            if(game.Phase!=Phase.Roll) throw new Exception("Combat");
            while(sceneTime<.44f) await Frame();
            Capture("roll");
            await Click(750,736);
            if(game.Phase!=Phase.Roll || game.Block!=0) throw new Exception("Cards before roll");
            await Click(1209,732);
            if(rolling<=0 || Faces.Length!=20) throw new Exception("D20 launch");
            while(rolling>RollDuration-.49f) await Frame();
            Capture("tumble");
            await Press(Key.Space);
            while(rolling>RollDuration-Landing-.22f) await Frame();
            if(game.Phase!=Phase.Play || game.Die is <1 or >20) throw new Exception("D20 landing");
            int landed=game.Die,earned=game.Mana;
            Capture("dice");
            await Click(720,393);
            await Click(1209,732);
            await Pad(JoyButton.DpadUp);
            while(rolling>0) await Frame();
            if(game.Phase!=Phase.Play || music.Stream!=watches || game.Die!=landed || game.Mana!=earned || earned!=4)
                throw new Exception("Roll or animation input lock");
            Capture("arena");
            foreach(int i in new[]{0,1,2,3,2,1,0})
            {
                int x=600+80*i;
                await Hover(x,745);
                if(hoveredCard!=i || lift[i]<.99f || CardAt(V(x,640))!=i)
                    throw new Exception($"Hover failed at {i}: {cardPointer} / {hoveredCard}");
                if(i==1) Capture("hand");
            }
            await Hover(1010,742);
            if(hoveredCard!=-1 || lift.Any(t=>t!=0)) throw new Exception("Hand did not settle");
            await Pad(JoyButton.X);
            if(target!=1 || inspectTime<=0) throw new Exception("Target inspection");
            await Pad(JoyButton.DpadRight);
            if(skill!=3) throw new Exception("Bolt selection");
            await Pad(JoyButton.B);
            await Hover(830,736);
            await Click(830,641);
            if(skill!=3) throw new Exception("Bolt card");
            Capture("bolt");
            await Hover(610,736);
            await Click(610,736);
            if(skill!=0) throw new Exception("Strike card");
            await Press(Key.I);
            Capture("equipment");
            await Press(Key.Escape);
            await Click(626,434);
            while(path.Count>0 || walker!=Point(game.Hero)) await Frame();
            if(game.Hero!=new Cell(4,3)) throw new Exception("Move");
            await Hover(683,736);
            await Click(683,736);
            if(!animating || game.Mana!=4) throw new Exception("Spell windup");
            await Press(Key.Key3);
            while(animating && progress<.32f) await Frame();
            if(!animating || (BattleCamera()==Transform2D.Identity)!=reducedMotion)
                throw new Exception("Combat camera setting");
            while(animating && progress<.53f) await Frame();
            if(game.DamageRoll==0 && game.Accuracy==0) throw new Exception("Spell");
            Capture("spell");
            await Resolve();
            int beforeGuard=game.Mana;
            if(beforeGuard!=2 || game.CanReroll) throw new Exception("Spell cost or late reroll");
            await Hover(756,736);
            await Click(756,736);
            while(animating && progress<.45f) await Frame();
            Capture("barrier");
            await Resolve();
            if(game.Block==0 || game.Mana!=beforeGuard-1) throw new Exception("Guard card");
            await Click(756,736);
            if(game.Mana!=beforeGuard-1) throw new Exception("Guard already active");
            for(int step=0;step<60 && BattleActive;step++)
            {
                if(game.Phase==Phase.Roll)
                {
                    if(game.Turn==2) await Pad(JoyButton.LeftShoulder);
                    else await Press(Key.Space);
                    await Resolve();
                    if(game.Phase!=Phase.Play) throw new Exception("HUD roll");
                    if(game.Turn==2)
                    {
                        await Click(135,732);
                        await Resolve();
                        if(game.Mana!=3 || game.Rerolls!=1) throw new Exception("Mana reroll");
                        int hp=game.Hp;
                        await Press(Key.Space);
                        await Resolve();
                        if(game.Hp!=hp-Run.BloodCost || game.CanReroll) throw new Exception("Blood reroll");
                        await Press(Key.Key4);
                        await Press(Key.E);
                        while(animating && progress<.46f) await Frame();
                        Capture("lightning");
                        await Resolve();
                        continue;
                    }
                }
                int close=Array.FindIndex(game.Foes,f=>f.Alive && f.Place.Distance(game.Hero)==1);
                if(close>=0)
                {
                    var p=Grid(Point(game.Foes[close].Place));
                    await Click(p.X,p.Y);
                }
                else if(game.CanPlay(1)) await Press(Key.Key2);
                else await Press(Key.Enter);
                while(animating && !replying && progress<.50f) await Frame();
                if(animating && !replying && effect==0) Capture("strike");
                while(animating && !replying) await Frame();
                if(animating && replying)
                {
                    while(animating && progress<.54f) await Frame();
                    Capture("defense");
                }
                await Resolve();
            }
            if(game.Phase!=Phase.Camp) throw new Exception("Camp");
            while(sceneTime<.56f) await Frame();
            Capture("camp");
            await Press(Key.Enter);
            if(game.Round!=2 || game.Phase!=Phase.Travel) throw new Exception("Progression");
            await Press(Key.I);
            await Click(811,408);
            if(game.EquippedDie==Relic.Vale) throw new Exception("Equip collectible die");
            Capture("relic");
            await Press(Key.Escape);
            await Press(Key.H);
            Capture("guide");
            await Press(Key.Escape);
            await Pad(JoyButton.Start);
            if(sheet!=Sheet.Pause) throw new Exception("Controller pause");
            await Pad(JoyButton.B);
            await Click(1386,52);
            if(sheet!=Sheet.Pause) throw new Exception("Pause");
            await Click(720,605);
            await Click(874,484);
            if(stage!=Stage.Menu) throw new Exception("Return");
            if(OS.IsDebugBuild())
            {
                // Play a complete seeded run through the same combat handlers without animation delays.
                await Press(Key.Enter);
                await Press(Key.Enter);
                if(lesson!=-1) throw new Exception("Tutorial preference");
                for(int step=0;step<800 && stage==Stage.Playing;step++)
                {
                    if(game.Phase==Phase.Camp) await Press(Key.Enter);
                    if(game.Phase==Phase.Travel)
                    {
                        var options=game.Map.Routes.Where((_,i)=>game.Accessible(i)).ToArray();
                        var wanted=game.Round%2==1 ? Stop.Forge : Stop.Trader;
                        var route=options.FirstOrDefault(r=>r.Stop==Stop.Shrine && game.Hp<game.MaxHp-20)
                            ?? options.FirstOrDefault(r=>r.Stop==wanted) ?? options[0];
                        foreach(var cell in game.Map.Path(game.Hero,route.Place+new Cell(0,1)))
                            if(!game.Move(cell)) throw new Exception("Path blocked");
                        ResetField();
                        await Press(Key.E);
                        if(game.Phase!=Phase.Visit) throw new Exception("Visit");
                        if(route.Stop==Stop.Trader)
                        {
                            if(game.Hp<game.MaxHp-8) await Click(968,470);
                            foreach(int slot in new[]{1,0})
                                if(game.Offers[slot]!.Level>(game.Equipped[slot]?.Level??0)) await Click(968,278+slot*96);
                        }
                        if(route.Stop==Stop.Forge)
                            for(int n=game.Runes;n>0;n--) await Click(962,336);
                        await Click(720,673);
                    }
                    if(game.Phase==Phase.Roll) game.Roll();
                    if(game.Phase==Phase.Reply)
                    {
                        StartMotion(true);
                        AdvanceMotion(1);
                    }
                    if(game.Phase!=Phase.Play) throw new Exception($"Round {game.Round}: {game.Phase}");
                    var closest=game.Foes.Where(f=>f.Alive).MinBy(f=>f.Place.Distance(game.Hero)*1000+f.Hp)!;
                    int index=Array.IndexOf(game.Foes,closest);
                    // Cast from safety when Firestorm already covers multiple foes.
                    bool fire=game.CanPlay(1) && Enumerable.Range(0,game.Foes.Length).Count(i=>game.InRange(1,i))>=2;
                    while(!fire && game.Steps>0 && !game.InRange(0,index))
                    {
                        var next=Cell.Directions.Select(d=>game.Hero+d).Where(game.Open).MinBy(c=>c.Distance(closest.Place));
                        if(!game.Move(next)) break;
                    }
                    walker=Point(game.Hero);
                    if(game.CanPlay(2) && game.Incoming>=7 && game.Mana>=3) Cast(2);
                    else if(fire) Cast(1);
                    else if(game.InRange(0,index)) Cast(0,index);
                    else if(game.CanPlay(3) && game.InRange(3,index)) Cast(3,index);
                    else if(game.CanPlay(2)) Cast(2);
                    else End();
                    while(animating) AdvanceMotion(1);
                    await Frame();
                }
                if(stage!=Stage.Epilogue || !unlocked) throw new Exception("Ending or unlock");
                Capture("ending");
                await Press(Key.Enter);
                await Press(Key.Enter);
                await Click(870,597);
                if(stage!=Stage.Playing || !game.Mage) throw new Exception("Mage selection");
                var lane=game.Map.Routes[1];
                foreach(var cell in game.Map.Path(game.Hero,lane.Place+new Cell(0,1)))
                    if(!game.Move(cell)) throw new Exception("Mage path");
                ResetField();
                await Press(Key.E);
                await Click(720,673);
                await Press(Key.Space);
                await Resolve();
                await Press(Key.Key2);
                while(animating && progress<.55f) await Frame();
                Capture("mage");
                await Resolve();
                if(game.Mana!=2) throw new Exception("Mage spell");
                GD.Print("Ten bells and Mage unlock passed");
            }
            GD.Print("Expedition smoke test passed");
            audio.Stop();music.Stop();bell.Stop();
            await Frame();
            GetTree().Quit();
        }
        catch(Exception ex) { GD.PushError(ex.ToString());GetTree().Quit(1); }
    }
}

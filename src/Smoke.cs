using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Duskroll;

public partial class Battle
{
    // Exercise the exported renderer, sound, animation and button hit areas in a clean run.
    async void SmokeTest()
    {
        async Task Frame() => await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        async Task Click(float x,float y)
        {
            using var e = new InputEventMouseButton { Position = V(x,y), Pressed = true, ButtonIndex = MouseButton.Left };
            _Input(e);
            await Frame();
        }
        void Capture(string name)
        {
            using var image = GetViewport().GetTexture().GetImage();
            string path = $"user://{name}.png";
            if(image.SavePng(path)!=Error.Ok) throw new Exception("Capture failed");
            GD.Print(ProjectSettings.GlobalizePath(path));
        }
        try
        {
            while(stage==Stage.Loading) await Frame();
            await Frame();
            if(stage!=Stage.Menu || !music.Playing || music.Stream!=ferry) throw new Exception("Menu music");
            Capture("menu");
            await Click(720,621);
            await Click(872,408);
            if(!music.StreamPaused) throw new Exception("Music toggle");
            await Click(872,408);
            await Click(720,612);
            await Click(720,471);
            if(stage!=Stage.Story) throw new Exception("Opening");
            Capture("opening");
            await Click(570,597);
            if(lesson!=0 || stage!=Stage.Playing) throw new Exception("Begin tutorial");
            Capture("tutorial");
            await Click(720,575);
            while(rolling>0) await Frame();
            int firstMana=game.Mana;
            await Click(250,230);
            if(aiming || lesson!=1 || firstMana<3) throw new Exception("Lesson gating");
            await Click(250,390);
            await Click(200,220);
            await Click(1140,230);
            if(lesson!=3 || !music.Playing || music.Stream!=watches) throw new Exception("Guided turn");
            await Click(1260,742);
            if(!skipTutorial || lesson!=-1) throw new Exception("Lesson completion");
            await Click(1373,42);
            await Click(720,605);
            await Click(874,484);
            if(stage!=Stage.Menu) throw new Exception("Return to menu");
            await Click(720,471);
            await Click(884,708);
            await Click(570,597);
            if(lesson!=0) throw new Exception("Replay tutorial");
            await Click(1260,742);
            if(lesson!=-1 || game.Turn!=1 || !skipTutorial) throw new Exception("Skip tutorial");
            Capture("battle");
            await Click(1312,42);
            if(sheet!=Sheet.Guide) throw new Exception("Guide");
            Capture("guide");
            await Click(720,684);
            await Click(720,575);
            while(rolling>0) await Frame();
            if(game.Phase!=Phase.Play) throw new Exception("Roll");
            await Click(200,220);
            if(!aiming) throw new Exception("Target selection");
            Capture("aim");
            int expected = game.Foes[0].Hp - game.Value(0);
            await Click(1140,230);
            if(game.Foes[0].Hp!=expected) throw new Exception("Strike");
            for(int turns=0;turns<6 && BattleActive;turns++)
            {
                if(game.Phase==Phase.Roll)
                {
                    await Click(720,575);
                    while(rolling>0) await Frame();
                }
                while(game.CanPlay(1))
                {
                    int mana=game.Mana;
                    await Click(250,390);
                    if(mana==game.Mana) throw new Exception("Firestorm");
                }
                if(game.Phase==Phase.Play) await Click(720,575);
            }
            if(game.Phase!=Phase.Camp) throw new Exception("Camp");
            Capture("camp");
            await Click(1090,363);
            await Click(610,363);
            await Click(908,689);
            if(game.Round!=2 || game.Equipped[0]==null || game.Runes!=0) throw new Exception("Trader or crafting");
#if DEBUG
            // Drive legal turns without waiting on animations; exercise the actual victory transition.
            for(int step=0; step<500 && stage==Stage.Playing; step++)
            {
                if(game.Phase==Phase.Lost) throw new Exception($"Lost in round {game.Round}");
                if(game.Phase==Phase.Camp)
                {
                    if(game.Hp<game.MaxHp-10) game.Heal();
                    foreach(int slot in new[]{1,0})
                        if(game.Offers[slot]!.Level>(game.Equipped[slot]?.Level??0)) game.Buy(slot);
                    game.Forge(1);
                    game.Continue();
                }
                if(game.Phase==Phase.Roll) game.Roll();
                int living=game.Foes.Count(f=>f.Alive);
                int victim=Array.IndexOf(game.Foes,game.Foes.Where(f=>f.Alive).MinBy(f=>f.Hp));
                if(game.CanPlay(1) && living*game.Value(1)>=2*game.Value(0)) Cast(1);
                else if(game.CanPlay(2) && game.Mana==1 && game.Incoming>0 && game.Foes[victim].Hp>game.Value(0)) Cast(2);
                else { Cast(0); Cast(0,victim); }
            }
            if(stage!=Stage.Epilogue || !unlocked) throw new Exception("Missing ending or hero unlock");
            await Frame();
            Capture("ending");
            await Click(720,691);
            await Click(720,471);
            await Click(870,597);
            if(!game.Mage || game.Round!=1 || lesson>=0) throw new Exception("New run");
#endif
            GD.Print("Duskroll smoke test passed");
            bell.Stop();
            music.Stop();
            audio.Stop();
            await Frame();
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}

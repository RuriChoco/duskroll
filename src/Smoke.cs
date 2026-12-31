using Godot;
using System;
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
            game = new(false,new Random(77));
            await Frame();
            await Frame();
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
            GD.Print("Duskroll smoke test passed");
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

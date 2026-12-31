using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public partial class Battle : Node2D
{
    enum Sheet { None, Guide, Gear, Pause, Restart }
    Sheet sheet;
    Run game = new();
    bool unlocked, mute, aiming;
    double clock;
    float rolling, flash, recoil;
    int damageTaken;
    int hit = -2;
    string popup = "";
    readonly Dictionary<string, Texture2D> art = new();
    readonly List<(Rect2 box, Action action)> buttons = new();
    readonly Dictionary<int, AudioStreamWav> sounds = new();
    readonly AudioStreamPlayer audio = new();
    Font body = null!, title = null!;
    bool BattleActive => game.Phase is Phase.Roll or Phase.Play;
    bool CanInteract => sheet == Sheet.None && rolling <= 0;
    const string Profile = "user://profile.cfg";

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        foreach (var key in "vale logo knight mage strike fire guard goblin loot king skull slime bat".Split())
            art[key] = GD.Load<Texture2D>($"res://art/{key}.png");
        body = GD.Load<Font>("res://art/AlegreyaSans-Bold.ttf");
        title = new FontVariation {
            BaseFont = GD.Load<Font>("res://art/Cinzel.ttf"),
            VariationOpentype = new Godot.Collections.Dictionary { [TextServerManager.GetPrimaryInterface().NameToTag("wght")] = 700 }
        };
        AddChild(audio);
        if (OS.GetCmdlineUserArgs().Contains("--smoke-test"))
        {
            SmokeTest();
            return;
        }
        var save = new ConfigFile();
        if (save.Load(Profile) == Error.Ok)
        {
            unlocked = save.GetValue("player","mage",false).AsBool();
            mute = save.GetValue("audio","mute",false).AsBool();
        }
    }
    void Save()
    {
        var save = new ConfigFile();
        save.SetValue("player","mage",unlocked);
        save.SetValue("audio","mute",mute);
        if (save.Save(Profile) != Error.Ok) GD.PushWarning("Could not save profile.");
    }
    // Short synthesized impact and UI sounds.
    void Sound(int pitch)
    {
        if (mute) return;
        if (!sounds.TryGetValue(pitch, out var sound))
        {
            byte[] samples = new byte[8000];
            var rand = new Random(5);
            for (int i=0; i<samples.Length/2; i++)
            {
                double t = i / 22050.0;
                double v = Math.Sin(t*pitch*Math.Tau*(1.35-2*t)) + (rand.NextDouble()-.5)*(pitch<240 ? 1 : .15);
                short a = (short)(v * 4300 * Math.Exp(-25*t));
                samples[2*i] = (byte)a;
                samples[2*i+1] = (byte)(a >> 8);
            }
            sound = new() { Format=AudioStreamWav.FormatEnum.Format16Bits, MixRate=22050, Data=samples };
            sounds[pitch] = sound;
        }
        audio.Stream = sound;
        audio.Play();
    }
    void Start(bool mage)
    {
        game = new(mage);
        sheet = Sheet.None;
        aiming = false;
        rolling = flash = recoil = 0;
    }
    void Roll()
    {
        if (game.Phase != Phase.Roll) return;
        rolling = .66f;
        Sound(160);
    }
    void Cast(int card, int target = -1)
    {
        if (!game.CanPlay(card)) return;
        if (card == 0 && target < 0) { aiming = !aiming; return; }
        if (card == 0 && !game.Foes[target].Alive) return;
        int before = game.Hp;
        popup = (card == 2 ? "+" : "-") + game.Value(card);
        hit = card == 2 ? 3 : target;
        game.Play(card, target);
        if (game.Hp < before) Hurt(before-game.Hp);
        if (!unlocked && game.Phase == Phase.Camp && game.Round >= 3)
        {
            unlocked = true;
            Save();
        }
        flash = .55f;
        aiming = false;
        Sound(game.Hp < before ? 87 : card == 2 ? 640 : 206);
    }
    void End()
    {
        aiming = false;
        int before=game.Hp;
        game.EndTurn();
        if(game.Hp<before) Hurt(before-game.Hp);
        Sound(90);
    }
    void Hurt(int damage)
    {
        recoil = .60f;
        damageTaken = damage;
    }
    void Back()
    {
        if (sheet != Sheet.None) sheet = Sheet.None;
        else if (aiming) aiming = false;
        else sheet = Sheet.Pause;
    }
    public override void _Input(InputEvent input)
    {
        if (rolling > 0) return;
        if (input is InputEventMouseButton { Pressed:true } mouse)
        {
            if (mouse.ButtonIndex == MouseButton.Right) { Back(); return; }
            if (mouse.ButtonIndex != MouseButton.Left) return;
            for (int i=buttons.Count-1; i>=0; i--)
                if (buttons[i].box.HasPoint(mouse.Position))
                {
                    Sound(510);
                    buttons[i].action();
                    buttons.Clear();
                    break;
                }
        }
        if (input is not InputEventKey { Pressed:true, Echo:false } key) return;
        buttons.Clear();
        if (key.Keycode == Key.Escape) { Back(); return; }
        if (!CanInteract) return;
        if (key.Keycode == Key.H) sheet = Sheet.Guide;
        if (key.Keycode == Key.I) sheet = Sheet.Gear;
        if (key.Keycode == Key.Space) Roll();
        if (!BattleActive) return;
        if (key.Keycode == Key.Enter && game.Phase == Phase.Play) End();
        int index = (int)key.Keycode - (int)Key.Key1;
        if (index >= 0 && index < 3)
        {
            if (aiming) Cast(0,index);
            else Cast(index);
        }
    }
    public override void _Process(double delta)
    {
        clock += delta;
        flash -= (float)delta;
        recoil -= (float)delta;
        if (rolling > 0)
        {
            int tick = (int)(rolling*12);
            rolling -= (float)delta;
            if (rolling <= 0) { game.Roll(); Sound(760); }
            else if (tick != (int)(rolling*12)) Sound(120+tick*19);
        }
        QueueRedraw();
    }
    public override void _Draw()
    {
        buttons.Clear();
        Background();
        if (BattleActive)
        {
            Cards();
            Centerpiece();
        }
        Header();
        Footer();
        if (!BattleActive)
        {
            buttons.Clear();
            if (game.Phase == Phase.Camp) Camp();
            else Result();
        }
        if (sheet != Sheet.None)
        {
            buttons.Clear();
            Overlay();
        }
        var mouse = GetLocalMousePosition();
        Input.SetDefaultCursorShape(rolling <= 0 && buttons.Any(b => b.box.HasPoint(mouse))
            ? Input.CursorShape.PointingHand : Input.CursorShape.Arrow);
    }
}

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public partial class Battle : Node2D
{
    enum Sheet { None, Guide, Gear, Pause, Restart, Settings, Leave }
    enum Stage { Loading, Menu, Story, Playing, Epilogue }
    Sheet sheet;
    Stage stage = Stage.Loading;
    Run game = new();
    bool unlocked, mute, aiming, noMusic, skipTutorial, testing;
    int lesson = -1;
    double clock;
    float rolling, flash, recoil;
    int damageTaken;
    int hit = -2;
    string popup = "";
    readonly Dictionary<string, Texture2D> art = new();
    readonly List<(Rect2 box, Action action)> buttons = new();
    readonly Dictionary<int, AudioStreamWav> sounds = new();
    readonly AudioStreamPlayer audio = new();
    readonly AudioStreamPlayer bell = new();
    Font body = null!, title = null!;
    bool BattleActive => game.Phase is Phase.Roll or Phase.Play;
    bool CanInteract => stage == Stage.Playing && sheet == Sheet.None && rolling <= 0;
    const string Profile = "user://profile.cfg";

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        art["logo"] = GD.Load<Texture2D>("res://art/logo.png");
        body = GD.Load<Font>("res://art/AlegreyaSans-Bold.ttf");
        title = new FontVariation {
            BaseFont = GD.Load<Font>("res://art/Cinzel.ttf"),
            VariationOpentype = new Godot.Collections.Dictionary { [TextServerManager.GetPrimaryInterface().NameToTag("wght")] = 700 }
        };
        AddChild(audio);
        AddChild(music);
        AddChild(bell);
        testing = OS.GetCmdlineUserArgs().Contains("--smoke-test");
        if (!testing)
        {
            try
            {
                var prefs=Preferences.Read(ProjectSettings.GlobalizePath(Profile));
                (unlocked,mute,noMusic,skipTutorial) = (prefs.Mage,prefs.Muted,prefs.NoMusic,prefs.SkipTutorial);
            }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
            {
                GD.PushWarning("Could not read preferences. Using defaults.");
            }
        }
        if (testing) SmokeTest();
    }
    void Save()
    {
        if (testing) return;
        try
        {
            new Preferences(unlocked,mute,noMusic,skipTutorial).Write(ProjectSettings.GlobalizePath(Profile));
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("Could not save preferences.");
        }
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
        if (mage && !unlocked) return;
        game = new(mage,testing ? new Random(77) : null);
        lesson = skipTutorial ? -1 : 0;
        stage = Stage.Playing;
        sheet = Sheet.None;
        aiming = false;
        rolling = flash = recoil = 0;
    }
    void Roll()
    {
        if (!CanInteract || game.Phase != Phase.Roll || lesson>0) return;
        rolling = .66f;
        Sound(160);
    }
    void Cast(int card, int target = -1)
    {
        if (!CanInteract || !game.CanPlay(card) || !Allowed(card)) return;
        if (card == 0 && target < 0) { aiming = !aiming; return; }
        if (card == 0 && (!aiming || target >= game.Foes.Length || !game.Foes[target].Alive)) return;
        int before = game.Hp;
        popup = (card == 2 ? "+" : "-") + game.Value(card);
        hit = card == 2 ? 3 : target;
        game.Play(card, target);
        if (!mute && game.Phase is Phase.Camp or Phase.Won) bell.Play();
        if(lesson==1) lesson=2;
        else if(lesson==2) lesson=3;
        if(game.Phase==Phase.Won) stage=Stage.Epilogue;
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
        if(!CanInteract || lesson>=0) return;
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
        buttons.Clear();
        if (sheet is Sheet.Leave or Sheet.Restart) sheet=Sheet.Pause;
        else if (sheet != Sheet.None) sheet = Sheet.None;
        else if (stage is Stage.Story or Stage.Epilogue) Home();
        else if (stage!=Stage.Playing) return;
        else if (aiming) aiming = false;
        else sheet = Sheet.Pause;
    }
    public override void _Input(InputEvent input)
    {
        if (stage==Stage.Loading)
        {
            if (input is InputEventMouseButton {Pressed:true} or InputEventKey {Pressed:true}) skipIntro=true;
            return;
        }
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
        if(sheet!=Sheet.None) return;
        if(stage!=Stage.Playing)
        {
            if(key.Keycode==Key.H && stage==Stage.Menu) sheet=Sheet.Guide;
            if(key.Keycode==Key.Enter)
            {
                if(stage==Stage.Menu) stage=Stage.Story;
                else if(stage==Stage.Story) Start(false);
                else Home();
            }
            return;
        }
        if (!CanInteract) return;
        if(lesson==3 && key.Keycode==Key.Enter) { FinishLesson(); return; }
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
        if(stage==Stage.Loading) LoadStep();
        else UpdateScore((float)delta);
        flash -= (float)delta;
        recoil -= (float)delta;
        if (rolling > 0)
        {
            int tick = (int)(rolling*12);
            rolling -= (float)delta;
            if (rolling <= 0) { game.Roll(); if(lesson==0) lesson=1; Sound(760); }
            else if (tick != (int)(rolling*12)) Sound(120+tick*19);
        }
        QueueRedraw();
    }
    public override void _Draw()
    {
        buttons.Clear();
        if(stage==Stage.Loading) Intro();
        else
        {
            if (stage is Stage.Menu or Stage.Playing) Background();
            if(stage==Stage.Menu) MainMenu();
            else if(stage==Stage.Playing) Board();
            else Story(stage==Stage.Epilogue);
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
    void Board()
    {
        if (BattleActive)
        {
            Cards();
            Centerpiece();
        }
        Header();
        Footer();
        if(lesson>=0) Tutorial();
        if (!BattleActive)
        {
            buttons.Clear();
            if (game.Phase == Phase.Camp) Camp();
            else Result();
        }
    }
}

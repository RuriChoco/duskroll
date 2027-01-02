using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Duskroll;

public partial class Battle : Node2D
{
	enum Sheet { None, Guide, Gear, Pause, Restart, Settings, Leave, Controls, Routes, Tactics, Bestiary }
	enum Stage { Loading, Menu, Story, Playing, Epilogue }
	Sheet sheet;
	Stage stage = Stage.Loading;
	Run game = new();
	bool unlocked, mute, noMusic, skipTutorial, testing, reducedMotion;
	int lesson = -1;
	double clock;
	float rolling, flash;
	int skill, target;
	readonly List<Cell> struck = new();
	readonly Dictionary<string, Texture2D> art = new();
	readonly List<(Rect2 box, Action action)> buttons = new();
	readonly Dictionary<int, AudioStreamWav> sounds = new();
	readonly AudioStreamPlayer audio = new();
	readonly AudioStreamPlayer bell = new();
	Font body = null!, title = null!;
	bool BattleActive => Busy || game.Phase is Phase.Roll or Phase.Play or Phase.Reply;
	bool Busy => rolling>0 || animating;
	bool CanInteract => stage == Stage.Playing && sheet == Sheet.None && !Busy;
	const string Profile = "user://profile.cfg";

	public override void _Ready()
	{
		Engine.MaxFps=90;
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
		LoadControls();
		if (!testing)
		{
			GetWindow().MouseExited+=()=>cardPointer=Vector2.Zero;
			try
			{
				var prefs=Preferences.Read(ProjectSettings.GlobalizePath(Profile));
				(unlocked,mute,noMusic,skipTutorial,reducedMotion) = prefs;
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
			new Preferences(unlocked,mute,noMusic,skipTutorial,reducedMotion).Write(ProjectSettings.GlobalizePath(Profile));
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
		ResetField();
		rolling = flash = 0;
	}
	void Roll()
	{
		if(!CanInteract) return;
		if(game.Phase==Phase.Play)
		{
			path.Clear();
			sheet=Sheet.Tactics;
			focus=0;
			buttons.Clear();
			return;
		}
		if(game.Phase!=Phase.Roll) return;
		deathRoll=game.Hp==0;
		rolling = RollDuration;
		noticeTime=0;
		Sound(160);
	}
	void Cast(int card, int victim = -1)
	{
		if(!CanInteract) return;
		if(!game.CanPlay(card)) { Notice(Unavailable(card));return; }
		if (card is 0 or 3 && !game.InRange(card,victim)) { Notice("Out of range. Move closer or use Bolt."); return; }
		struck.Clear();
		if(card==1)
		{
			for(int i=0;i<game.Foes.Length;i++) if(game.InRange(1,i)) struck.Add(game.Foes[i].Place);
			if(struck.Count==0) { Notice("No enemies within four tiles."); return; }
		}
		else struck.Add(card==2 ? game.Hero : game.Foes[victim].Place);
		effect=card;
		victimIndex=victim;
		StartMotion(false);
	}
	void FinishAction()
	{
		if (!mute && game.Phase is Phase.Camp or Phase.Won) bell.Play();
		if(lesson>=0 && !replying) lesson=3;
		if(game.Phase==Phase.Camp && lesson>=0) FinishLesson();
		if(game.Phase==Phase.Won) stage=Stage.Epilogue;
		if (!unlocked && game.Phase == Phase.Camp && game.Round >= 3)
		{
			unlocked = true;
			Save();
		}
		skill=0;
		NextTarget(0);
		buttons.Clear();
		if(game.Phase==Phase.Reply) StartMotion(true);
	}
	void End()
	{
		if(!CanInteract || game.Phase!=Phase.Play) return;
		path.Clear();
		skill=0;
		game.EndTurn();
		StartMotion(true);
	}
	void Back()
	{
		buttons.Clear();
		path.Clear();
		focus=0;
		if (sheet==Sheet.Controls) { binding=-1; sheet=Sheet.Settings; }
		else if(sheet==Sheet.Bestiary) sheet=Sheet.Guide;
		else if (sheet is Sheet.Leave or Sheet.Restart) sheet=Sheet.Pause;
		else if (sheet != Sheet.None) sheet = Sheet.None;
		else if (stage==Stage.Epilogue && !game.Below) focus=1;
		else if (stage is Stage.Story or Stage.Epilogue) Home();
		else if (stage!=Stage.Playing) return;
		else if (skill!=0) skill=0;
		else sheet = Sheet.Pause;
	}
	public override void _Input(InputEvent input)
	{
		if(input is InputEventJoypadMotion move && move.Axis is JoyAxis.LeftX or JoyAxis.LeftY)
		{
			if(move.Device!=stickDevice) ResetStick();
			stickDevice=move.Device;
			if(move.Axis==JoyAxis.LeftX) stick.X=move.AxisValue; else stick.Y=move.AxisValue;
			return;
		}
		if (stage==Stage.Loading)
		{
			if (input is InputEventMouseButton {Pressed:true} or InputEventKey {Pressed:true} or InputEventJoypadButton {Pressed:true}) skipIntro=true;
			return;
		}
		if(input is InputEventMouse pointer) cardPointer=pointer.Position;
		if (Busy) return;
		if(binding>=0) { CaptureBinding(input); return; }
		if(input is InputEventMouseMotion motion && motion.Relative.LengthSquared()>0)
		{
			usingPad=false;
			controller=false;
		}
		if (input is InputEventMouseButton { Pressed:true } mouse)
		{
			usingPad=false;
			controller=false;
			if (mouse.ButtonIndex == MouseButton.Right) { Back(); return; }
			if (mouse.ButtonIndex != MouseButton.Left) return;
			int card=CardAt(mouse.Position);
			if(card>=0)
			{
				Sound(510);
				if(game.Phase==Phase.Roll) Notice("Roll the d20 first.");
				else Select(card);
				return;
			}
			for (int i=buttons.Count-1; i>=0; i--)
				if (buttons[i].box.HasPoint(mouse.Position))
				{
					Activate(i);
					return;
				}
			if(!MenuInput) ClickField(mouse.Position);
			return;
		}
		ControlInput(input);
	}
	public override void _Process(double delta)
	{
		clock += delta;
		if(stage==Stage.Loading) LoadStep();
		else UpdateScore((float)delta);
		flash -= (float)delta;
		if (rolling > 0) AdvanceRoll((float)delta);
		else if(animating) AdvanceMotion((float)delta);
		if(stage==Stage.Playing && sheet==Sheet.None) UpdateField((float)delta);
		UpdatePresentation((float)delta);
		QueueRedraw();
	}
	public override void _Draw()
	{
		buttons.Clear();
		if(stage==Stage.Loading) Intro();
		else
		{
			if (stage==Stage.Menu) Background();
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
		if(MenuInput && usingPad && buttons.Count>0)
		{
			focus=Math.Clamp(focus,0,buttons.Count-1);
			DrawRect(buttons[focus].box.Grow(5),C(Mint),false,3);
		}
		Input.SetDefaultCursorShape(!Busy && (CardAt(mouse)>=0 || buttons.Any(b => b.box.HasPoint(mouse)))
			? Input.CursorShape.PointingHand : Input.CursorShape.Arrow);
	}
	void Board()
	{
		if (game.Phase is Phase.Travel or Phase.Visit) Forest();
		else
		{
			worldLens=BattleCamera();
			DrawSetTransformMatrix(worldLens);
			Arena();
			worldLens=Transform2D.Identity;
			DrawSetTransformMatrix(worldLens);
			if(sheet==Sheet.None && Entrance) Introduce(game.Guardian!);
		}
		if (BattleActive || game.Phase==Phase.Travel)
		{
			if(sheet==Sheet.None)
			{
				if(Spotlight && !reducedMotion) ActionFrame();
				else FieldHud();
				if(rolling>0) RollAnimation();
			}
		}
		else
		{
			buttons.Clear();
			if(game.Phase==Phase.Visit) Service();
			else if (game.Phase == Phase.Camp) Camp();
			else Result();
		}
	}
}

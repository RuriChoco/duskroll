using Godot;
using System;
using System.IO;
using System.Linq;

namespace Duskroll;

public partial class Battle
{
    static readonly string[] Actions=["Up","Right","Down","Left","Interact / attack","End turn",
        "Strike","Firestorm","Guard","Bolt","Next target","Equipment","Skip guide","Roll / tactics"];
    static readonly Key[] Defaults=[Key.W,Key.D,Key.S,Key.A,Key.E,Key.Enter,
        Key.Key1,Key.Key2,Key.Key3,Key.Key4,Key.Tab,Key.I,Key.T,Key.Space];
    static readonly JoyButton[] PadDefaults=[JoyButton.A,JoyButton.RightShoulder,JoyButton.DpadLeft,
        JoyButton.DpadUp,JoyButton.DpadDown,JoyButton.DpadRight,JoyButton.X,JoyButton.Y,JoyButton.Back,JoyButton.LeftShoulder];
    Key[] keys=(Key[])Defaults.Clone();
    JoyButton[] pads=(JoyButton[])PadDefaults.Clone();
    bool usingPad,controller,bindingPad;
    Vector2 stick;
    int stickDevice=-1;
    int binding=-1,focus;
    bool MenuInput => sheet!=Sheet.None || stage!=Stage.Playing || !(BattleActive || game.Phase==Phase.Travel);
    string MoveHint => controller ? "Left stick" : string.Join("",new[]{0,3,2,1}.Select(i=>OS.GetKeycodeString(keys[i])));
    static string PadName(JoyButton p) => p switch {
        JoyButton.DpadUp=>"D↑",JoyButton.DpadDown=>"D↓",JoyButton.DpadLeft=>"D←",JoyButton.DpadRight=>"D→",
        JoyButton.LeftShoulder=>"LB",JoyButton.RightShoulder=>"RB",_=>p.ToString()
    };
    string KeyName(int action) => controller && action>=4 ? PadName(pads[action-4]) : OS.GetKeycodeString(keys[action]);
    static bool AllowedKey(Key key) => Enum.IsDefined(key) && key is not (Key.None or Key.Escape or Key.Unknown
        or Key.Meta or Key.Ctrl or Key.Alt or Key.Shift or Key.H or Key.M or Key.Left or Key.Up or Key.Right or Key.Down);
    static bool AllowedPad(JoyButton p) => p is >=JoyButton.A and <=JoyButton.DpadRight &&
        p is not (JoyButton.B or JoyButton.Start or JoyButton.Guide or JoyButton.RightStick);
    static string ControlsFile => ProjectSettings.GlobalizePath("user://bindings.bin");
    void LoadControls()
    {
        Input.JoyConnectionChanged+=ControllerConnection;
        GetWindow().FocusExited+=ResetStick;
        if(testing || !File.Exists(ControlsFile)) return;
        try
        {
            using var file=File.OpenRead(ControlsFile);
            if(file.Length!=(keys.Length+pads.Length)*4) return;
            using var reader=new BinaryReader(file);
            var keyboard=keys.Select(_=>(Key)reader.ReadInt32()).ToArray();
            var gamepad=pads.Select(_=>(JoyButton)reader.ReadInt32()).ToArray();
            if(keyboard.All(AllowedKey) && gamepad.All(AllowedPad) &&
                keyboard.Distinct().Count()==keys.Length && gamepad.Distinct().Count()==pads.Length)
                (keys,pads)=(keyboard,gamepad);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) { GD.PushWarning("Using default controls."); }
    }
    void ResetStick() => stick=Vector2.Zero;
    void ControllerConnection(long device,bool connected)
    {
        if(!connected && device==stickDevice) ResetStick();
    }
    public override void _ExitTree()
    {
        Input.JoyConnectionChanged-=ControllerConnection;
        GetWindow().FocusExited-=ResetStick;
    }
    void SaveControls()
    {
        if(testing) return;
        try
        {
            string temp=ControlsFile+"."+Guid.NewGuid().ToString("N")+".tmp";
            using(var writer=new BinaryWriter(new FileStream(temp,FileMode.CreateNew, System.IO.FileAccess.Write)))
            {
                foreach(var k in keys) writer.Write((int)k);
                foreach(var p in pads) writer.Write((int)p);
            }
            File.Move(temp,ControlsFile,true);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) { GD.PushWarning("Could not save controls."); }
    }
    void BindingsMenu()
    {
        Window("Controls",1060,752);
        for(int i=0;i<Actions.Length;i++)
        {
            int n=i,x=i<7?265:742,y=162+i%7*68;
            Text(Actions[i],x,y,21);
            Button(x+238,y,127,44,binding==i && !bindingPad?"...":OS.GetKeycodeString(keys[i]),
                ()=>{binding=n;bindingPad=false;},false,true,17);
            if(i<4) Label("Stick",x+380,y,18,Pale);
            else Button(x+380,y,126,44,binding==i && bindingPad?"...":PadName(pads[i-4]),
                ()=>{binding=n;bindingPad=true;},false,true,17);
        }
        Label(binding>=0 ? bindingPad?"Press a controller button. B to cancel.":"Press a key. Esc to cancel.":
            "Select a binding to change it. Duplicates swap. Esc / B goes back. Start pauses.",720,634,20,Gold);
        Label("Menus: arrows / D-pad, Enter / A to select. H: help. M / right stick click: routes.",720,664,19,Pale);
        Button(550,722,240,52,"Defaults",()=>{
            Defaults.CopyTo(keys,0); PadDefaults.CopyTo(pads,0); SaveControls();
        });
        Button(890,722,240,52,"Back",Back,true);
    }
    static void Rebind<T>(T[] entries,int at,T value)
    {
        int old=Array.IndexOf(entries,value);
        if(old>=0) entries[old]=entries[at];
        entries[at]=value;
    }
    void CaptureBinding(InputEvent input)
    {
        if(input is InputEventKey {Pressed:true,Keycode:Key.Escape} or
            InputEventJoypadButton {Pressed:true,ButtonIndex:JoyButton.B} or InputEventMouseButton {Pressed:true})
        { binding=-1; return; }
        if(!bindingPad && input is InputEventKey {Pressed:true,Echo:false} k && AllowedKey(k.Keycode))
            Rebind(keys,binding,k.Keycode);
        else if(bindingPad && input is InputEventJoypadButton {Pressed:true} b && AllowedPad(b.ButtonIndex))
            Rebind(pads,binding-4,b.ButtonIndex);
        else return;
        binding=-1;
        SaveControls();
    }
    void Activate(int index)
    {
        if(index<0 || index>=buttons.Count) return;
        Sound(510);
        var before=(sheet,stage,game.Phase);
        buttons[index].action();
        if(before!=(sheet,stage,game.Phase)) focus=0;
        buttons.Clear();
    }
    int HeldDirection()
    {
        for(int i=0;i<4;i++)
            if(Input.IsKeyPressed(keys[i])) return i;
        if(Mathf.Max(Math.Abs(stick.X),Math.Abs(stick.Y))<.48f) return -1;
        controller=true;
        return Math.Abs(stick.X)>Math.Abs(stick.Y)? stick.X>0?1:3 : stick.Y>0?2:0;
    }
    void ControlInput(InputEvent input)
    {
        Key key=Key.None;
        JoyButton pad=JoyButton.Invalid;
        if(input is InputEventKey {Pressed:true,Echo:false} k) key=k.Keycode;
        else if(input is InputEventJoypadButton {Pressed:true} b) pad=b.ButtonIndex;
        else return;
        controller=pad!=JoyButton.Invalid;
        usingPad=true;
        if(pad==JoyButton.Start && !MenuInput) { sheet=Sheet.Pause; focus=0; buttons.Clear(); return; }
        if(key==Key.Escape || pad is JoyButton.B or JoyButton.Start) { Back();return; }
        if(MenuInput)
        {
            if(key==Key.H && stage==Stage.Menu && sheet==Sheet.None) { sheet=Sheet.Guide;focus=0;buttons.Clear();return; }
            int count=buttons.Count;
            if(count==0) return;
            if(key==Key.Enter || pad==JoyButton.A) Activate(Math.Min(focus,count-1));
            else if(key is Key.Down or Key.Right or Key.Tab || pad is JoyButton.DpadDown or JoyButton.DpadRight)
                focus=(focus+1)%count;
            else if(key is Key.Up or Key.Left || pad is JoyButton.DpadUp or JoyButton.DpadLeft)
                focus=(focus+count-1)%count;
            return;
        }
        int index=controller ? Array.IndexOf(pads,pad)+4 : Array.IndexOf(keys,key);
        if(key==Key.M || pad==JoyButton.RightStick) { sheet=Sheet.Routes;focus=0;buttons.Clear(); }
        else if(key==Key.H) { sheet=Sheet.Guide;focus=0;buttons.Clear(); }
        else if(index==4) Interact();
        else if(index==5) End();
        else if(index is >=6 and <=9) Select(index-6);
        else if(index==10) NextTarget(1);
        else if(index==11) { sheet=Sheet.Gear;focus=0;buttons.Clear(); }
        else if(index==12 && lesson>=0) FinishLesson();
        else if(index==13) Roll();
    }
}

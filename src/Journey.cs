using Godot;
using System;

namespace Duskroll;

public partial class Battle
{
    readonly AudioStreamPlayer music = new() { VolumeDb = -48 };
    readonly string[] sprites = "vale knight mage strike fire guard goblin loot king skull slime bat".Split();
    AudioStreamOggVorbis ferry = null!, watches = null!;
    int loaded;
    bool skipIntro;
    int LoadCount => sprites.Length+3;

    // Load in small batches so the splash can render and its progress reflects actual work.
    void LoadStep()
    {
        if(loaded<sprites.Length)
        {
            string key=sprites[loaded++];
            art[key]=GD.Load<Texture2D>($"res://art/{key}.png");
        }
        else if(loaded==sprites.Length+2)
        {
            bell.Stream=TowerBell();
            loaded++;
        }
        else if(loaded<LoadCount)
        {
            bool first=loaded==sprites.Length;
            var track=GD.Load<AudioStreamOggVorbis>(first ? "res://art/ferry-lights.ogg" : "res://art/ten-watches.ogg");
            track.Loop=true;
            if(first) ferry=track;
            else watches=track;
            loaded++;
        }
        else if(skipIntro || clock>=1.8) Home();
    }

    static AudioStreamWav TowerBell()
    {
        const int rate=22050;
        byte[] samples=new byte[rate*2*3];
        for(int i=0;i<samples.Length/2;i++)
        {
            double t=i/(double)rate, phase=t*Math.Tau*164.81;
            double wave=Math.Sin(phase)+.65*Math.Sin(2.006*phase)
                + Math.Exp(-2*t)*(.46*Math.Sin(3.19*phase)+.25*Math.Sin(5.43*phase));
            short value=(short)(wave*4800*Math.Min(1,t*200)*Math.Exp(-1.7*t));
            samples[2*i]=(byte)value;
            samples[2*i+1]=(byte)(value>>8);
        }
        return new AudioStreamWav { Format=AudioStreamWav.FormatEnum.Format16Bits, MixRate=rate, Data=samples };
    }

    void UpdateScore(float delta)
    {
        var desired = stage==Stage.Playing && BattleActive ? watches : ferry;
        if(music.Stream!=desired && music.VolumeDb<=-46)
        {
            music.Stream=desired;
            music.Play();
        }
        float volume=music.Stream!=desired ? -48 : sheet!=Sheet.None ? -23 : -13;
        music.VolumeDb=Mathf.MoveToward(music.VolumeDb,volume,delta*72);
        music.StreamPaused=mute || noMusic;
    }
    void ToggleMute()
    {
        mute=!mute;
        audio.Stop();
        bell.Stop();
        Save();
    }
    void Home()
    {
        stage=Stage.Menu;
        sheet=Sheet.None;
        aiming=false;
        lesson=-1;
        rolling=flash=recoil=0;
        buttons.Clear();
    }
    void Intro()
    {
        Box(0,0,1440,810,"0c0c1c");
        float t=Mathf.Min((float)clock/1.1f,1);
        for(int j=0;j<16;j++) Dot(720,336,180-9*j,"6d4cd508");
        for(int i=0;i<12;i++)
        {
            var p=V(720,336)+V(102+12*S(clock*3+i),0).Rotated(i*Mathf.Tau/12+(float)clock*.45f);
            Diamond(p.X,p.Y,i%3==0?5:2,Gold);
        }
        DrawSetTransform(V(720,336),Mathf.Pow(1-t,3)*-Mathf.Tau);
        Sprite("logo",0,0,76+t*58);
        DrawSetTransform(Vector2.Zero);
        Label("Duskroll",720,493,46,Gold,true);
        Line(545,568,895,568,Rim,3);
        Line(545,568,545+350f*loaded/LoadCount,568,Gold,3);
        Diamond(545+350f*loaded/LoadCount,568,6,Cream);
        Label(loaded<LoadCount ? "Loading the vale…" : "The ferry is waiting.",720,610,21,Pale);
    }
    void Corners()
    {
        foreach(int x in new[]{32,1408})
        foreach(int y in new[]{32,778})
        {
            int a=x<720?1:-1,b=y<405?1:-1;
            Line(x,y,x+119*a,y,Brass);
            Line(x,y,x,y+75*b,Brass);
            Line(x+10*a,y+35*b,x+35*a,y+10*b,Gold);
            Diamond(x,y,7,Gold);
            Diamond(x+119*a,y,3,Gold);
            Diamond(x,y+75*b,3,Gold);
        }
    }
    void MainMenu()
    {
        Corners();
        float rise=S(clock*1.65)*4;
        Sprite("logo",720,71+rise,74);
        Rule(560,75,186,Gold);
        Rule(880,75,186,Gold);
        for(int i=0;i<8;i++)
        {
            var p=V(720,72+rise)+V(50+S(clock*2+i)*5,0).Rotated(i*Mathf.Tau/8);
            Diamond(p.X,p.Y,i%2==0?3:1.5f,Gold);
        }
        Label("DUSKROLL",720,172,102,"22142f",true);
        Label("DUSKROLL",720,166,102,"ffe2a1",true);
        Panel(568,233,304,41,"19132ddf",Brass,17);
        Label("The Tenth Bell",720,253,22,Cream,true);
        Diamond(576,253,6,Gold);Diamond(864,253,6,Gold);
        Button(720,471,328,68,"New Game",()=>stage=Stage.Story,true,true,26);
        Button(720,552,304,56,"How to Play",()=>sheet=Sheet.Guide);
        Button(720,621,304,56,"Settings",()=>sheet=Sheet.Settings);
        Button(720,690,304,56,"Quit",()=>GetTree().Quit());
        Label($"v{ProjectSettings.GetSetting("application/config/version")}",720,770,17,Pale);
    }
    void Story(bool ending)
    {
        // Lower the camera to the crossing. The boat drifts downstream after the win.
        Box(0,0,1440,810,"0d0c20");
        DrawTextureRect(art["vale"],new(0,-222,1440,810),false);
        for(int i=0;i<80;i++)
        {
            DrawRect(new(0,3*i,1440,3),new Color(.043f,.04f,.12f,.88f*(1-i/80f)));
            DrawRect(new(0,585-3*i,1440,3),new Color(.05f,.047f,.125f,1-i/80f));
        }
        Ferry(ending);
        Corners();
        Label(ending ? "Chapter I   •   Complete" : "Chapter I",720,87,24,Gold,true);
        Label(ending ? "The Eleventh Bell" : "The Last Ferry",720,153,54,Cream,true);
        Rule(720,208,365,Gold);
        Panel(242,392,956,368,"111022f5",Brass,22);
        Panel(251,401,938,350,"16152bda","483553",16);
        Diamond(720,392,9,Gold);
        if(ending)
        {
            Label("The tenth bell rings. You lift the chain and the ferry slips through.",720,458,25);
            Label("Mira jumps ashore, one fist closed around a second die.",720,501,25);
            Label("“I heard you rolling,” she says. “Who was rolling back?”",720,544,25);
            Label("Far beneath the riverbed, an eleventh bell answers.",720,608,26,Gold);
            Button(720,691,284,60,"Main Menu",Home,true);
        }
        else
        {
            Label("Your sister Mira is on the last ferry out of the vale.",720,446,25);
            Label("A chain across the river holds her boat in the path of the flood.",720,484,25);
            Label("Break through ten waves and lift the chain before the tenth bell.",720,522,25,Gold);
            HeroButtons(597);
            Button(497,708,174,45,"Back",Home,false,true,18);
            Button(884,708,390,45,skipTutorial ? "Enable Tutorial" : "Skip Tutorial",
                ()=>{skipTutorial=!skipTutorial; Save();},false,true,18);
        }
    }
    void Ferry(bool ending)
    {
        float x=678+S(clock*.7)*5+(ending?48:0);
        float y=317+S(clock*1.8)*3;
        DrawSetTransform(V(Mathf.Round(x),Mathf.Round(y)),0,V(3,3));
        const string wood="291633";
        for(int row=0;row<6;row++)
            Box(-27+row,row,54-row*2,1,wood);
        Box(-27,-1,54,1,"ffae6f");
        Box(-20,1,41,1,"824450");
        Box(-15,3,33,1,"5a304a");
        Box(-15,-10,23,10,wood);
        for(int i=0;i<4;i++)
        {
            Box(-13+i*5,-8,3,6,"d87750");
            Box(-13+i*5,-8,3,4,"ffca6e");
        }
        Box(-18,-11,29,2,wood);
        Box(-16,-13,25,2,"643650");
        Box(-16,-14,25,1,"ec955c");
        Box(-12,-28,2,16,wood);
        Box(-21,-27,10,3,"b13955");
        Box(-23,-26,5,3,"b13955");
        Box(17,-20,1,20,wood);
        Box(16,-20,7,1,wood);
        Box(21,-19,1,4,wood);
        Box(19,-16,5,6,wood);
        Box(20,-15,3,4,"ffef99");
        Dot(21,-13,7,"ffc05236");
        Dot(21,-13,5,"ffde632d");
        for(int i=0;i<6;i++)
            Box(17+Mathf.Round(S(clock*2+i)*3),7+2*i,7-i,1,"ffc674aa");
        DrawSetTransform(Vector2.Zero);
        if(ending) return;
        for(int i=-17;i<=17;i++)
        {
            float cx=690+12*i,cy=368-i*i*.12f;
            DrawRect(new(cx,cy,17,9),C("100d23"),false,4);
            Box(cx,cy-2,14,2,"945c65");
        }
    }
    void Options()
    {
        Window("Settings",700,533);
        Text("All audio",460,324,25);
        Button(872,324,215,52,mute?"Muted":"On",ToggleMute);
        Text("Soundtrack",460,408,25);
        Button(872,408,215,52,noMusic?"Off":"On",()=>{noMusic=!noMusic; Save();});
        Text("New game tutorial",460,492,25);
        Button(872,492,215,52,skipTutorial?"Skip":"Show",()=>{skipTutorial=!skipTutorial; Save();});
        Label("Music:  Ferry Lights   /   Ten Watches",720,554,19,Pale);
        Button(720,612,188,54,"Back",Back,true);
    }

    bool Allowed(int card) => lesson<0 || (lesson==1 && card==1) || (lesson==2 && card==0);
    void FinishLesson()
    {
        lesson=-1;
        skipTutorial=true;
        Save();
    }
    void Tutorial()
    {
        // The first turn uses normal mana and damage, even if the player skips halfway.
        string instruction=lesson switch {
            0 => "Roll the die. A higher roll gives you more mana to spend this turn.",
            1 => "Play Firestorm for 2 mana. Sunlight adds 2 damage against every enemy.",
            2 when !aiming => "Choose Strike. The blue gem shows its cost: 1 mana.",
            2 => "Pick a wounded enemy. Defeated enemies can’t hit back.",
            _ => "Guard reduces incoming damage. At zero mana, surviving enemies attack."
        };
        Box(0,675,1440,135,Ink);
        Line(0,675,1440,675,Gold);
        Text($"First turn   •   {lesson+1} / 4",68,718,23,Gold,true);
        Text($"Mana   {game.Mana} / 5",410,718,22,Blue);
        Text($"Incoming   {game.Incoming}",602,718,22,Red);
        Text(instruction,68,761,24,Cream,false,false,1045);
        Button(1260,742,245,59,lesson==3?"Got it":"Skip Tutorial",FinishLesson,lesson==3);
        if(rolling>0 || lesson==3) return;
        int x=lesson==0?720:aiming?958:483;
        int y=lesson==0?510:lesson==1?402:248;
        float angle=lesson==0 ? Mathf.Pi/2 : aiming ? 0 : Mathf.Pi;
        DrawSetTransform(V(x,y)+V(S(clock*6)*6,0).Rotated(angle),angle);
        DrawColoredPolygon([V(-12,-13),V(11,0),V(-12,13)],C(Gold));
        DrawSetTransform(Vector2.Zero);
    }
}

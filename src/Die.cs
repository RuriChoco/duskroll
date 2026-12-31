using Godot;
using System;

namespace Duskroll;

public partial class Battle
{
    void Centerpiece()
    {
        string weather = game.Sky switch {
            Weather.Sunny => "+2 Firestorm",
            Weather.Rain => "-2 Firestorm",
            Weather.Storm => "+2 Strike, -2 Guard",
            _ => "+4 Guard"
        };
        Panel(576,109,288,81,"141429ed",Brass,16);
        Diamond(576,149,5,Gold);
        Diamond(864,149,5,Gold);
        if(game.Sky==Weather.Sunny) Sun(626,149);
        else if(game.Sky==Weather.Storm) DrawColoredPolygon([V(625,129),V(638,129),V(627,145),
            V(640,145),V(614,172),V(623,152),V(612,152)],C(Gold));
        else if(game.Sky==Weather.Rain)
        {
            Dot(626,155,12,Blue);
            DrawColoredPolygon([V(626,130),V(615,150),V(637,150)],C(Blue));
        }
        else for(int i=0;i<6;i++) DrawLine(V(626,149),V(626,149)+V(20,0).Rotated(i*Mathf.Pi/3),C(Blue),3,true);
        Line(664,125,664,174,Rim);
        Label(game.Sky.ToString(),757,133,23,Gold,true);
        Label(weather,757,164,20,Cream,false,170);

        bool ready=game.Phase==Phase.Roll;
        bool hover=Hot(620,296,200,204,Roll,ready && CanInteract && lesson<=0);
        float bob=S(clock*2)*6;
        float scale=hover ? 1.05f : 1;
        if(rolling>0) scale+=.1f*S(rolling*9);
        DrawSetTransform(V(720,401+bob),rolling>0 ? -rolling*10 : 0,V(scale,scale));
        for(int j=0;j<8;j++)
            Dot(0,0,133-j*6,"5515ae0e");
        DrawArc(Vector2.Zero,108,0,Mathf.Tau,96,C("ffdeae9a"),1.5f,true);
        for(int i=0;i<24;i++)
        {
            Vector2 a=V(0,111).Rotated(i*Mathf.Pi/12);
            Diamond(a.X,a.Y,i%6==0 ? 6 : 2,"ffe1a8");
        }
        Vector2[] outer=[V(0,-97),V(84,-49),V(84,49),V(0,97),V(-84,49),V(-84,-49)];
        Vector2[] inner=[V(0,-61),V(54,32),V(-54,32)];
        string[] faces=["8757de","482397","321879","5228a1","6438b8","b88aff"];
        string[] sides=["a26dee","3c2085","7540c0"];
        for(int i=0;i<6;i++)
        {
            int j=(i+1)/2%3;
            DrawColoredPolygon([outer[i],outer[(i+1)%6],inner[j]],C(faces[i]));
            if(i%2==1)
                DrawColoredPolygon([outer[i],inner[j],inner[(j+2)%3]],C(sides[(i-1)/2]));
        }
        DrawColoredPolygon(inner,C("6537bc"));
        DrawColoredPolygon([inner[0],V(0,12),inner[1]],C("7140ca"));
        for(int i=0;i<3;i++)
        {
            int k=i*2;
            DrawPolyline([outer[(k+5)%6],inner[i],outer[k+1]],C("e4b8ff"),2,true);
            DrawLine(outer[k],inner[i],C("edcaff"),2,true);
        }
        DrawPolyline([..inner,inner[0]],C("f9d8ff"),2,true);
        DrawPolyline([..outer,outer[0]],C("3b1c69"),7,true);
        DrawPolyline([..outer,outer[0]],C("ffe1a6"),3,true);
        foreach(var v in outer) Diamond(v.X,v.Y,4,Cream);
        int face=rolling>0 ? 1+(int)(rolling*399)%20 : ready ? 20 : game.Die;
        Label(ready && rolling<=0 ? "d20" : $"{face}",0,6,ready && rolling<=0 ? 33 : 42,"fff6d7",true);
        DrawSetTransform(Vector2.Zero);
        string action=rolling>0 ? "Rolling…" : ready ? "Roll Dice" : aiming ? "Cancel" : "End Turn";
        Button(720,575,258,66,action,()=> {
            if(ready) Roll();
            else if(aiming) aiming=false;
            else End();
        },true,rolling<=0 && (lesson<=0 || aiming),26);
        string hint=ready ? "SPACE   /   Roll" : aiming ? "1 – 3   /   Target" : "1 – 3   /   Play card";
        if (rolling<=0) Label(hint,720,637,18,Pale);
    }
}

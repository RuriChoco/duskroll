using Godot;
using System;

namespace Duskroll;

public partial class Battle
{
	void FieldDie()
	{
		bool ready=game.Phase==Phase.Roll;
		bool hover=Hot(22,283,155,175,Roll,ready && CanInteract);
		float bob=S(clock*2)*4;
		float scale=hover ? .76f : .65f;
		if(rolling>0) scale+=.12f*S(rolling*9);
		DrawSetTransform(V(98,365+bob),rolling>0 ? -rolling*10 : 0,V(scale,scale));
		Dot(0,0,118,"110f28cc");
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
		Panel(41,437,114,32,Ink,Brass,6);
		Label(ready?"Roll":"Mana die",98,453,16,Gold,true);
	}
}

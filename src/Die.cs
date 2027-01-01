using Godot;
using System;
using System.Collections.Generic;

namespace Duskroll;

public partial class Battle
{
	const float RollDuration=1.7f, Landing=.84f, ReturnTime=.24f;
	static readonly Vector2 DieHome=V(1209,732);
	static readonly Vector2 DieCenter=V(720,393);
	bool retry;
	string DieColor => game.EquippedDie switch {
		Relic.Blood=>"d73859", Relic.Frost=>"39bcff", Relic.Cursed=>"d761ee", _=>"a365ff"
	};

	void AdvanceRoll(float delta)
	{
		float before=RollDuration-rolling;
		rolling=Math.Max(0,rolling-delta);
		float now=RollDuration-rolling;
		// Resolve exactly once, just before the last rotation reveals the top face.
		if(before<Landing-.13f && now>=Landing-.13f)
		{
			if(retry) game.Reroll(); else game.Roll();
			NextTarget(0);
			if(lesson>=0) lesson=2;
		}
		if(now<Landing && (int)(before*11)!=(int)(now*11)) Sound(102+(int)(now*11)*13);
		if(before<Landing && now>=Landing) Sound(94);
		if(before<Landing+.12f && now>=Landing+.12f) Sound(game.Die==20?1080:760);
		if(rolling==0 && game.Phase==Phase.Reply) StartMotion(true);
	}

	// Turn a regular icosahedron face-on with its first triangle pointing up.
	readonly record struct Facet(Vector3 A,Vector3 B,Vector3 C);
	static readonly Facet[] Faces=MakeFaces();
	static Facet[] MakeFaces()
	{
		float phi=(1+Mathf.Sqrt(5))/2;
		var vertices=new List<Vector3>();
		for(int a=-1;a<=1;a+=2)
		for(int b=-1;b<=1;b+=2)
		{
			vertices.Add(new(0,a,b*phi));
			vertices.Add(new(a,b*phi,0));
			vertices.Add(new(b*phi,0,a));
		}
		var faces=new List<Facet>();
		Vector3 right=default,down=default,front=default;
		Vector3 Local(Vector3 p) => new(p.Dot(right),p.Dot(down),p.Dot(front));
		for(int i=0;i<vertices.Count;i++)
		for(int j=i+1;j<vertices.Count;j++)
		for(int k=j+1;k<vertices.Count;k++)
		{
			var a=vertices[i];
			var b=vertices[j];
			var c=vertices[k];
			if(a.DistanceSquaredTo(b)>4.01f || a.DistanceSquaredTo(c)>4.01f || b.DistanceSquaredTo(c)>4.01f) continue;
			if(faces.Count==0)
			{
				front=(a+b+c).Normalized();
				right=(c-b).Normalized();
				down=(b+c-2*a).Normalized();
			}
			faces.Add(new(Local(a.Normalized()),Local(b.Normalized()),Local(c.Normalized())));
		}
		return faces.ToArray();
	}

	static Vector2 Project(Vector3 v) => V(v.X,v.Y);
	void RollingDie(Vector2 pos,float radius,float spin,float pulse,int result)
	{
		var rotation=new Quaternion(new Vector3(.74f,.46f,-.6f).Normalized(),spin) *
			new Quaternion(Vector3.Back,spin*.54f);
		var light=new Vector3(-.5f,-.72f,.48f).Normalized();
		for(int i=0;i<Faces.Length;i++)
		{
			var face=Faces[i];
			Vector3 a=rotation*face.A,b=rotation*face.B,c=rotation*face.C;
			var normal=(a+b+c).Normalized();
			if(normal.Z<=.001f) continue;
			Vector2 p=pos+Project(a)*radius,q=pos+Project(b)*radius,r=pos+Project(c)*radius;
			Vector2 mid=(p+q+r)/3;
			float lit=Math.Clamp(normal.Dot(light)*.55f+.46f,0,1);
			var shade=C("241246").Lerp(C(DieColor),lit);
			if(i==0 && spin<.1f) shade=result==20?C("933623"):C(DieColor).Darkened(.44f);
			shade=shade.Lerp(C("ffe696"),pulse*.4f);
			DrawColoredPolygon([p,q,r],shade);
			DrawColoredPolygon([p,q,mid],shade.Lightened(.12f));
			DrawColoredPolygon([p,r,mid],shade.Darkened(.14f));
			DrawPolyline([p,q,r,p],C("f5d7ff"),Math.Max(1,radius*.012f),true);
			if(normal.Z<.32f) continue;
			// Keep every number unique when the gameplay roll is assigned to the front.
			int value=result==0?20:result;
			int number=i==0?value:i==value?20:i;
			bool main=i==0 && spin<.24f && result>0;
			if(radius<70 && !main) continue;
			float scale=radius/150;
			float turn=main?0:(p-mid).Angle()+Mathf.Pi/2;
			DrawSetTransform(mid,turn,V(scale,scale*Math.Max(.58f,normal.Z)));
			Label($"{number}",0,main?4:0,main?(radius<70?86:70):32,main?"fff7d5":"edd5ffb0",true);
			if(main)
			{
				Diamond(0,-47,5,Gold);
				Rule(0,36,54,Gold);
			}
			DrawSetTransform(Vector2.Zero);
		}
	}

	void RollAnimation()
	{
		float time=RollDuration-rolling;
		float travel=Mathf.SmoothStep(0,.43f,time)*Mathf.SmoothStep(0,ReturnTime,rolling);
		float fade=Mathf.SmoothStep(0,.23f,time)*Mathf.SmoothStep(0,ReturnTime,rolling);
		float tumble=Math.Clamp(time/Landing,0,1);
		float impact=Math.Max(0,time-Landing);
		float pulse=impact>0?Math.Max(0,1-impact*5):0;
		float spin=(1-tumble)*(1-tumble)*16;
		var pos=DieHome.Lerp(DieCenter,travel)-V(0,116*S(travel*Math.PI));
		if(time>.43f && time<Landing)
			pos.Y-=58*Math.Abs(S((time-.43f)*Mathf.Tau/(Landing-.43f)))*(1-tumble)*2;
		float radius=Mathf.Lerp(36,154,travel)*(1+S(impact*32)*pulse*.13f);
		if(reducedMotion)
		{
			pos=DieCenter;
			spin*=.16f;
			radius=148;
			pulse=0;
		}
		DrawRect(new(0,0,1440,810),new Color(C("09071d"),fade*.78f));
		if(!reducedMotion && travel>.03f && travel<.99f)
		{
			for(int i=1;i<=8;i++)
			{
				float u=Math.Clamp(travel+(rolling<ReturnTime?1:-1)*i*.025f,0,1);
				var trail=DieHome.Lerp(DieCenter,u)-V(0,116*S(u*Math.PI));
				DrawCircle(trail,radius*(1-i*.08f),new Color(C(DieColor),.095f*fade));
				var star=trail+V(0,radius*.75f).Rotated(i*2.4f+time*7);
				Diamond(star.X,star.Y,2+i%3,Gold);
			}
		}
		for(int j=0;j<14;j++)
			DrawCircle(pos,radius*(2.05f-j*.08f),new Color(C(DieColor),fade*.034f));
		// Two counter-rotating rings, with a brief shock wave when the die lands.
		for(int j=0;j<2;j++)
		{
			float ring=radius*(1.25f+j*.14f);
			float angle=(j==0?1:-1)*(time*.32f+spin*.1f);
			DrawArc(pos,ring,0,Mathf.Tau,128,new Color(C(Gold),fade*.46f),1.5f,true);
			for(int k=0;k<20;k++)
			{
				var dir=Vector2.Up.Rotated(angle+k*Mathf.Tau/20);
				var point=pos+dir*ring;
				if(travel<.14f) continue;
				if(j==0) Diamond(point.X,point.Y,(k%5==0?7:3)*travel,Gold);
				else DrawLine(point,point+dir*(k%5==0?14:6)*travel,new Color(C(Cream),fade*.78f),2,true);
			}
		}
		if(impact>0 && !reducedMotion)
		{
			DrawArc(pos,157+impact*300,0,Mathf.Tau,128,new Color(C(Gold),Math.Max(0,1-impact*2.5f)),3,true);
			for(int i=0;i<42;i++)
			{
				float life=Math.Max(0,1-impact*(1.55f+i%4*.21f));
				var d=Vector2.Up.Rotated(i*2.4f);
				var p=pos+d*(145+(1-life)*(105+i%6*24));
				DrawLine(p,p+d*(3+life*19),new Color(C(i%2==0?Gold:Cream),life),3,true);
			}
		}
		RollingDie(pos,radius,spin,pulse,time<Landing-.13f?0:game.Die);
		if(travel>.92f) Label(retry?"Push your luck":game.Turn==1?"Initiative":"Turn roll",720,89,28,Gold,true);
		if(impact>0 && rolling>ReturnTime)
		{
			float y=662+12*pulse;
			bool initiative=!retry && game.Turn==1;
			string outcome=initiative ? (game.Ambush?"Enemies act first":"You act first") : game.EffectText;
			Panel(471,y-32,498,64,"17112cf2",Gold,26);
			Label(outcome,720,y,31,initiative?(game.Ambush?Red:Cream):EffectColor,initiative,452);
			if(initiative) Label(game.EffectText,720,135,27,EffectColor);
			if(retry) Label(game.Rerolls==1?"−1 mana":$"−{Run.BloodCost} HP",720,135,26,game.Rerolls==1?Blue:Red);
			if(game.Cursed) Label("Cursed: Guard locked",720,y+53,23,Red);
		}
	}

	void FieldDie(float x,float y,bool hover)
	{
		bool ready=game.Phase==Phase.Roll;
		float bob=ready ? S(clock*2)*3 : 0;
		float scale=hover && ready ? .41f : .36f;
		DrawSetTransform(V(x,y+bob),0,V(scale,scale));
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
		DrawColoredPolygon(inner,C(DieColor).Darkened(.38f));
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
		Label(ready ? "d20" : $"{game.Die}",0,6,ready ? 46 : 60,"fff6d7",true);
		DrawSetTransform(Vector2.Zero);
	}
}

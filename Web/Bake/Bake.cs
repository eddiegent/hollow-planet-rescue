using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Text.Json;using System.Threading.Tasks;using HollowPlanet.Core;using UnityEngine;
// Works out the moon, the models and the sounds ahead of time, so the page only has to load them.
static class Bake {
 static readonly MemoryStream data=new(); static readonly BinaryWriter w=new(data); static readonly List<object> list=new(); static float maxC=0;
 static sbyte S(float f)=>(sbyte)Math.Clamp(Math.Round(f*127),-127,127); static byte B(float f){maxC=Math.Max(maxC,f);return (byte)Math.Clamp(Math.Round(f*255),0,255);}
 static MeshData first=null; static long firstCol,firstTri; static void Add(string name,MeshData m,bool step=false){ if(m.Verts.Count==0)return; long at=data.Position; bool wide=m.Verts.Count>65535;
  foreach(var v in m.Verts){w.Write(v.x);w.Write(v.y);w.Write(-v.z);}
  for(int k=0;k<m.Normals.Count;k++){var v=m.Normals[k];w.Write(S(v.x));w.Write(S(v.y));w.Write(S(-v.z));w.Write(S(m.Open==null?1f:m.Open[k]));}
  bool rim=m.Outline.Any(o=>o.sqrMagnitude>.01f); if(rim)foreach(var v in m.Outline){var o=v.sqrMagnitude>.01f?v.normalized:v;w.Write(S(o.x));w.Write(S(o.y));w.Write(S(-o.z));w.Write((sbyte)0);}
  long col=data.Position,tri=0; bool same=step&&first!=null&&first.Tris.SequenceEqual(m.Tris)&&first.Colors.Zip(m.Colors).All(z=>z.First.r==z.Second.r&&z.First.g==z.Second.g&&z.First.b==z.Second.b&&z.First.a==z.Second.a); if(same){col=firstCol;tri=firstTri;}else{
  foreach(var c in m.Colors){w.Write(B(c.r));w.Write(B(c.g));w.Write(B(c.b));w.Write(B(c.a));}
  tri=data.Position; foreach(int i in m.Tris)if(wide)w.Write(i);else w.Write((ushort)i); while(data.Position%4!=0)w.Write((byte)0);} if(step&&!same){first=m;firstCol=col;firstTri=tri;}
  list.Add(new{name,at,verts=m.Verts.Count,tris=m.Tris.Count,rim,wide,col,tri}); }
 static float[] V(Vector3 v)=>new[]{v.x,v.y,-v.z};
 static void Main(string[] a){ var p=new PlanetShape(int.Parse(a[1])); string dir=a[0];
  foreach(var m in Models.Planet(p,32))Add("ground",m); Add("ground",Models.Rocks(p,7));
  foreach(var m in CaveWalls.Build(p))Add(CaveWalls.NearSurface(m)?"ground":"wall",m);
  Add("lights",Models.CaveLights(p)); Add("bands",Models.CaveBands(p)); Add("pad",Occlusion.Bake(Models.Pad(Cave.PadRadius,p.Cave.Halls[0].Floor),3f)); Add("shelter",Occlusion.Bake(Models.Shelter(Cave.ShelterRadius),3f));
  foreach(bool far in new[]{false,true}){string f=far?"Far":"";var still=Occlusion.Bake(Models.Human(false,0,far),.45f);for(int i=0;i<Models.StepFrames;i++){Add("walk"+i+f,Occlusion.Share(Models.Human(false,i,far),still,.45f),true);Add("flail"+i+f,Occlusion.Share(Models.Human(true,i,far),still,.45f),true);}Add("lander"+f,Occlusion.Bake(Models.Lander(far),1.3f));Add("mutant"+f,Occlusion.Bake(Models.Mutant(far),.9f));}
  Add("laser",Models.Laser());Add("eshot",Models.EnemyShot());Add("shadow",Models.Shadow());Add("handOpen",Occlusion.Bake(Models.Hand(true),.5f));Add("handClosed",Occlusion.Bake(Models.Hand(false),.5f));
  var rope=new Solid();rope.Box(Vector3.forward*0.5f,1f,1f,1f,Color.white);Add("rope",rope.Mesh);Add("ball",Models.Ball(3));Add("cockpit",Occlusion.Bake(Models.Cockpit(),.22f));Add("cap",Occlusion.Bake(Models.BombCap(),.03f));Add("lever",Occlusion.Bake(Models.Throttle(),.03f));Add("stars",Models.Stars(11));
  var cv=p.Cave; var places=cv.Halls.Where(h=>h.HasBase).Select(h=>new{mesh="pad",p=V(h.Pad),u=V(h.Dir),f=V(h.Along)}).Concat(cv.Shelters.Select((v,i)=>new{mesh="shelter",p=V(v),u=V(v.normalized),f=V(Geo.Tangent(cv.Halls[i/3].Dir,v.normalized))}));
  long rock=data.Position; w.Write(MoonTexture.Build(512,3)); long hull=data.Position; w.Write(HullTexture.Build(512,4)); File.WriteAllBytes(dir+"/world.bin",data.ToArray());
  File.WriteAllText(dir+"/world.json",JsonSerializer.Serialize(new{meshes=list,places,rock,hull,frames=Models.StepFrames}));
  var all=Enum.GetValues<Sfx>().Distinct().ToArray(); var clips=new float[all.Length][]; Parallel.For(0,all.Length,i=>clips[i]=SoundBank.Create(all[i]));
  using var s=new BinaryWriter(File.Create(dir+"/sounds.bin")); var idx=new Dictionary<string,int[]>(); int at=0; for(int i=0;i<all.Length;i++){idx[all[i].ToString()]=new[]{at,clips[i].Length,SoundBank.IsLoop(all[i])?1:0};at+=clips[i].Length;foreach(float f in clips[i])s.Write((short)(Math.Clamp(f,-1,1)*32767));}
  File.WriteAllText(dir+"/sounds.json",JsonSerializer.Serialize(idx)); Console.WriteLine($"max colour {maxC}, {list.Count} meshes, {data.Length/1e6:0.0} MB, sounds {at*2/1e6:0.0} MB"); } }

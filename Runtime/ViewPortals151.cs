using System;
using UnityEngine;
using System.Collections.Generic;
using V=System.Numerics.Vector3;

internal sealed partial class Visibility97 {
 readonly List<Portals151.Tri> raw151=new();
 Portals151 view151;
 static V Num151(Vector3 v)=>new V(v.x,v.y,v.z);
 internal readonly record struct ShadowBox151(V Centre,V Half,bool Dedicated);
 ShadowBox151[] casters151;
 V[] sweep151;
 bool[] buffer151;
 ulong[] openings151;
 int overlap151;
 readonly Deck155[] decks155={new(8.9f),new(4.2f),new(0f)};
 // All caster depths are measured along the fixed sunlight ray. A second
 // shadow is redundant only downstream of a permanent opaque shadow caster
 // whose complete projected prism contains the padded silhouette.
 void Setup151(List<Face> occluders){
  if(faces.Length==0)return;
  var solids=new Portals151.Tri[faces.Length];
  for(int j=0;j<faces.Length;j++){
   ref readonly var f=ref faces[j];
   solids[j]=new Portals151.Tri(Num151(f.a.p),Num151(f.b.p),Num151(f.d.p),Num151(f.e.p),f.quad);
  }
  solids=Facades151.Extend(Seams151.Continuous(solids),raw151.ToArray());
  foreach(var level in decks155)level.Seal();
  Summary+=" slabArea155="+decks155[0].Area+"/"+decks155[1].Area+"/"+decks155[2].Area;
  view151=new Portals151(solids){Decks=decks155};
  openings151=new ulong[items.Length];
  casters151=clip148.Copy151();
  buffer151=new bool[casters151.Length];
  sweep151=new V[casters151.Length];
  var sun=FixedSky100.Direction;
  var ray=-sun;
  const float span=5f;
  int Column(float x,float y,float axis)=>(int)Math.Floor((x-y*axis/sun.y)/span);
  var bins=new Dictionary<(int,int),List<int>>();
  var centres=new Node[casters151.Length];
  var far=new float[casters151.Length];
  for(int i=0;i<casters151.Length;i++){
   var g=casters151[i];
   var p=g.Centre;
   centres[i]=new Node{c=new Vector3(p.X,p.Y,p.Z),h=new Vector3(g.Half.X+.24f,g.Half.Y+.24f,g.Half.Z+.24f)};
   far[i]=Math.Max(0,(p.Y+g.Half.Y+6)/sun.y);
   var key=(Column(p.X,p.Y,sun.x),Column(p.Z,p.Y,sun.z));
   if(!bins.TryGetValue(key,out var bin))bins.Add(key,bin=new List<int>());
   bin.Add(i);
  }
  foreach(var face in WithJoins152(occluders)){
   float dot=Dot(face.n,sun),d=Math.Abs(dot);
   if(d<.15f||face.area<.12f)continue;
   var away=dot<0?face.n:Scaled(face.n,-1);
   var p=face.a.Parallel(sun,away,d);var q=face.b.Parallel(sun,away,d);
   var r=face.d.Parallel(sun,away,d);
   var s=face.quad?face.e.Parallel(sun,away,d):default;
   int x0=int.MaxValue,z0=int.MaxValue,x1=int.MinValue,z1=int.MinValue;
   void Add(Vector3 v){
    int x=Column(v.x,v.y,sun.x),z=Column(v.z,v.y,sun.z);
    x0=Math.Min(x0,x);x1=Math.Max(x1,x);z0=Math.Min(z0,z);z1=Math.Max(z1,z);
   }
   Add(face.a.p);Add(face.b.p);Add(face.d.p);if(face.quad)Add(face.e.p);
   for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
    if(!bins.TryGetValue((x,z),out var bin))continue;
    foreach(int i in bin){
     ref var node=ref centres[i];
     if(far[i]<=0||p.Side(ref node)!=2||q.Side(ref node)!=2||r.Side(ref node)!=2||(face.quad&&s.Side(ref node)!=2))continue;
     var h=node.h;
     float extent=Math.Abs(away.x)*h.x+Math.Abs(away.y)*h.y+Math.Abs(away.z)*h.z;
     float length=(extent+.04f-Distance(away,node.c,face.c))/d;
     if(length<far[i])far[i]=Math.Max(0f,length);
    }
   }
  }
  for(int i=0;i<far.Length;i++){
   sweep151[i]=Num151(ray)*far[i];
   if(far[i]*sun.y<casters151[i].Centre.Y+casters151[i].Half.Y+5.9f)overlap151++;
  }
  clip148.Limit151(far);
  Summary+=" apertures151="+faces.Length+" blockers151="+overlap151+" shells151="+solids.Length;
 }
 // Only join exact opaque rectangles from the permanent sun-caster
 // list. Window openings, decorative trim and camera chords are not
 // inferred from a renderer bounds or from a street cell.
 static IEnumerable<Face> WithJoins152(List<Face> casters){
  var input=new Portals151.Tri[casters.Count];
  for(int i=0;i<casters.Count;i++){
   var f=casters[i];
   yield return f;
   input[i]=new Portals151.Tri(Num151(f.a.p),Num151(f.b.p),Num151(f.d.p),Num151(f.e.p),f.quad);
  }
  var panels=Seams151.Continuous(input);
  static Vector3 Point(V p)=>new Vector3(p.X,p.Y,p.Z);
  for(int i=input.Length;i<panels.Length;i++){
   var t=panels[i];
   if(!t.Quad||t.Slab!=0)continue;
   var a=Point(t.A);var b=Point(t.B);var c=Point(t.C);var d=Point(t.D);
   var p=(a+c)*.5f;var cross=Vector3.Cross(b-a,d-a);
   float size=cross.magnitude;
   if(size<.12f)continue;
   var n=cross/size;
   yield return new Face{c=p,n=n,area=size,quad=true,
    a=new Edge(a,b,p,n),b=new Edge(b,c,p,n),d=new Edge(c,d,p,n),e=new Edge(d,a,p,n)};
  }
 }
 bool ready151,published151;
 // A camera can turn back towards an older solved position before the
 // next job finishes. These arrays contain only static wall tests. The
 // current frustum, cells, light states and fine masks are never cached.
 sealed class Motion155 {
  const int Capacity=6;
  readonly bool[][] color=new bool[Capacity][],swept=new bool[Capacity][];
  readonly V[] centres=new V[Capacity];
  readonly float[] clips=new float[Capacity];
  int count,cursor;
  internal void Reset(){count=cursor=0;}
  internal void Save(V centre,float near,bool[] hidden,bool[] shadow){
   int i=cursor;
   color[i]??=new bool[hidden.Length];
   swept[i]??=new bool[shadow.Length];
   Array.Copy(hidden,color[i],hidden.Length);
   Array.Copy(shadow,swept[i],shadow.Length);
   centres[i]=centre;clips[i]=near;
   cursor=(cursor+1)%Capacity;
   count=Math.Min(count+1,Capacity);
  }
  internal bool TryGet(V eye,float near,float radius,bool[] hidden,bool[] shadow,out V centre,out float clip){
   int best=-1;
   float limit=radius*radius;
   for(int i=0;i<count;i++){
    if(!(near<=clips[i])||Math.Abs(eye.Y-centres[i].Y)>Portals151.WalkHeight)continue;
    float d=V.DistanceSquared(eye,centres[i]);
    if(d<limit){best=i;limit=d;}
   }
   centre=default;clip=0;
   if(best<0)return false;
   centre=centres[best];clip=clips[best];
   Array.Copy(color[best],hidden,hidden.Length);
   Array.Copy(swept[best],shadow,shadow.Length);
   return true;
  }
 }
 readonly Motion155 motion155=new();
 Camera movingView151;
 void SaveMotion151(Camera cam){
  if(pendingTravel!=Travel||view151==null)return;
  if(cam!=movingView151){motion155.Reset();movingView151=cam;}
  motion155.Save(Num151(pendingEye),pendingNear,hidden,swept145);
 }
 bool Resume151(Camera cam,Vector3 position,float near){
  if(cam!=movingView151||!motion155.TryGet(Num151(position),near,Travel,hidden,swept145,out V p,out float clip))return false;
  last=new Vector3(p.X,p.Y,p.Z);lastNear=clip;lastTravel=Travel;eyeCamera=cam;
  return true;
 }
 // Panorama for one eye neighbourhood. Consume only together with the existing
 // single-flight worker result. Never read or modify Unity objects here.
 void Refine151(Vector3 origin,float near,float margin){
  ready151=false;
  if(view151==null||near>.45f||origin.y< -2.7f||origin.y>12f||Math.Abs(origin.x)>72||Math.Abs(origin.z)>72)return;
  V eye=Num151(origin);
  // A floor may cover a room in every direction even at a cube seam.
  // Test the entire padded light volume through the same openings.
  // Accept a shadow only if its complete swept box is hidden for every
  // eye in the same neighbourhood. Keep local light coverage independent.
  view151.Build(eye,margin,Portals151.WalkHeight+Padding);
  // A skylit opening or its sun's projection onto the cellar floor keeps
  // daylight active. A patch hidden behind a partition cannot admit a
  // visible contribution if the entire shadow path is also behind it.
  foreach(int i in gates){
   ref readonly var gate=ref items[i];
   V c=Num151(gate.c),h=Num151(gate.h);
   if(!result[i])result[i]=view151.Enclosed(c,h,2);
   if(eye.Y<0&&result[i]&&!gate.roof145&&!next145[i]){
    var path=Num151(cast145)*Math.Max(0,c.Y+h.Y+5);
    next145[i]=view151.Shadow(c,h,path,true);
   }
  }
  if(margin>=Travel){
   for(int i=0;i<items.Length;i++){
    ref readonly var it=ref items[i];
    if(it.spill!=null)openings151[i]=ulong.MaxValue;
    if(result[i]||it.gate)continue;
    var c=Num151(it.c);var h=Num151(it.h);
    if(it.spill!=null){
     // Use the room/slab test at every distance, even for the far bank
     // of the courtyard. Skip the subdivision if a whole volume is closed.
     openings151[i]=view151.Covered(c,h)?0:view151.Open(it.spill.beam,c,h,octants[i],tiles[i],true,0);
     result[i]=openings151[i]==0;
    }else if(view151.Enclosed(c,h,it.detail?0:2))result[i]=true;
   }
   for(int i=0;i<casters151.Length;i++){
    var g=casters151[i];
    var halfStep=sweep151[i]*.5f;
    // A diagonal sweep's enclosing box includes neighbouring, visible rooms.
    // Prove the actual swept pieces when that coarse test misses. Keep the
    // same penumbra, receiver depth and eye margin as the stationary path.
    buffer151[i]=view151.Enclosed(g.Centre+halfStep,g.Half+V.Abs(halfStep)+new V(.22f),2)||
     (halfStep.LengthSquared()>1f&&view151.Shadow(g.Centre,g.Half,sweep151[i],g.Dedicated));
   }
   ready151=true;
   return;
  }
  for(int i=0;i<items.Length;i++){
   ref readonly var it=ref items[i];
   if(it.spill!=null)openings151[i]=ulong.MaxValue;
   if(it.gate||result[i])continue;
   var c=Num151(it.c);var h=Num151(it.h);
   if(it.spill!=null){
    openings151[i]=view151.Covered(c,h)?0:view151.Open(it.spill.beam,c,h,octants[i],tiles[i],true);
    result[i]=openings151[i]==0;
   }else if(view151.Enclosed(c,h,it.detail?0:3))result[i]=true;
  }
  for(int i=0;i<casters151.Length;i++){
   var g=casters151[i];
   buffer151[i]=view151.Shadow(g.Centre,g.Half,sweep151[i],g.Dedicated);
  }
  ready151=true;
 }
 void Publish151(bool apply){
  clip148.Accept151(apply?buffer151:null);
  if(openings151==null||!apply&&!published151)return;
  published151=apply;
  for(int i=0;i<items.Length;i++){
   var spill=items[i].spill;
   if(spill!=null)spill.open=apply?openings151[i]:ulong.MaxValue;
  }
 }
}

using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using P=System.Numerics.Vector2;
using Tri=Portals151.Tri;

internal static class Facades151 {
 readonly record struct Panel(P to,float low,float high);
 // Build runs with literal shared edges. A chain has a common vertical
 // interval and a finite thickness. It need not be planar. Never weld a
 // gap by a tolerance, even on the curved facade.
 internal static Tri[] Extend(Tri[] faces,Tri[] raw){
  var diagonal=new Dictionary<(V,V),bool>();
  var spans=new Dictionary<(P,P),List<(float low,float high)>>();
  static P XZ(V p)=>new(p.X,p.Z);
  static V Point(P p,float y)=>new(p.X,y,p.Y);
  static bool Ahead(P a,P b)=>a.X>b.X||a.X==b.X&&a.Y>b.Y;
  foreach(ref readonly var f in raw.AsSpan()){
   V a=f.A,b=f.B,c=f.C;
   if(XZ(a)!=XZ(b)){
    if(XZ(b)==XZ(c))(a,b,c)=(b,c,a);
    else if(XZ(a)==XZ(c))(b,c)=(c,b);
    else continue;
   }
   if(a.Y==b.Y||XZ(a)==XZ(c))continue;
   if(a.Y>b.Y)(a,b)=(b,a);
   if(c.Y!=a.Y&&c.Y!=b.Y)continue;
   bool first=c.Y==b.Y;
   var seam=first?(a,c):(c,b);
   if(!diagonal.TryGetValue(seam,out bool other)){diagonal.Add(seam,first);continue;}
   if(other==first)continue;
   diagonal.Remove(seam);
   var p=XZ(a);var q=XZ(c);if(Ahead(p,q))(p,q)=(q,p);
   if(!spans.TryGetValue((p,q),out var intervals))spans.Add((p,q),intervals=new());
   intervals.Add((a.Y,b.Y));
  }
  var graph=new Dictionary<P,List<Panel>>();
  var result=new List<Tri>(faces);
  void Link(P a,P b,float low,float high){
   if(!graph.TryGetValue(a,out var row))graph.Add(a,row=new());
   row.Add(new Panel(b,low,high));
  }
  foreach(var pair in spans){
   var (a,b)=pair.Key;
   var list=pair.Value;
   list.Sort((x,y)=>x.low.CompareTo(y.low));
   for(int i=0;i<list.Count;){
    int start=i;
    var (lo,hi)=list[i++];
    while(i<list.Count&&list[i].low<=hi)hi=Math.Max(hi,list[i++].high);
    if(hi-lo<.08f)continue;
    Link(a,b,lo,hi);Link(b,a,lo,hi);
    if(i-start>1)result.Add(new Tri(Point(a,lo),Point(a,hi),Point(b,hi),Point(b,lo),true));
   }
  }
  var seen=new HashSet<(P,P,float,float,float)>();
  P[] path=new P[49];
  foreach(var origin in graph)foreach(var first in origin.Value){
   var a=origin.Key;P axis=P.Normalize(first.to-a);
   if(!Ahead(first.to,a))continue;
   float lo=first.low,hi=first.high;
   path[0]=a;path[1]=first.to;
   int count=1;
   void Emit(){
    if(count==1)return;
    var b=path[count];var line=b-a;
    if(line.LengthSquared()<.12f)return;
    var normal=P.Normalize(new P(-line.Y,line.X));
    float thick=0;
    for(int k=1;k<count;k++)thick=Math.Max(thick,Math.Abs(P.Dot(normal,path[k]-a)));
    if(thick>.85f||!seen.Add((a,b,lo,hi,thick)))return;
    result.Add(new Tri(Point(a,lo),Point(a,hi),Point(b,hi),Point(b,lo),true,thick+.0005f));
   }
   while(count<48){
    var p=path[count];var last=P.Normalize(p-path[count-1]);
    float best=.965f;Panel choice=default;
    foreach(var seg in graph[p]){
     var dir=P.Normalize(seg.to-p);
     if(P.Dot(axis,dir)<.68f||Math.Min(hi,seg.high)-Math.Max(lo,seg.low)<.12f)continue;
     float dot=P.Dot(last,dir);
     if(dot<=best)continue;
     best=dot;choice=seg;
    }
    if(choice==default)break;
    if(choice.low>lo||choice.high<hi||(count&(count-1))==0)Emit();
    lo=Math.Max(lo,choice.low);hi=Math.Min(hi,choice.high);
    path[++count]=choice.to;
    if(P.DistanceSquared(a,choice.to)>18*18)break;
   }
   Emit();
  }
  return result.ToArray();
 }
}

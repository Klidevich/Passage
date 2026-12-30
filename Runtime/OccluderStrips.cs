using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed partial class Visibility97 {
 // The cell bake has a stable geometry fingerprint. Extend the worker's
 // blockers separately, preserving that fingerprint and every PVS index.
 // Merge exact rectangular runs in either direction. A hole in a wall
 // splits a run even when the opening is narrower than a pixel.
 readonly struct Strip {
  internal readonly float x,y,r,t;
  internal Strip(float x,float y,float r,float t){this.x=x;this.y=y;this.r=r;this.t=t;}
  internal Strip Transposed()=>new Strip(y,x,t,r);
 }
 static void MoreFaces(List<Face> full,List<Face> trim){
  var runs=new Dictionary<(int axis,float depth),List<Strip>>();
  void Record(Face f){
   if(!f.quad)return;
   var a=f.a.p;var b=f.b.p;var c=f.d.p;var d=f.e.p;
   // Forward and reverse windings are both valid. Require literal equality
   // of the four corners, not a dot-product test on approximate normals.
   for(int axis=0;axis<3;axis++){
    if(a[axis]!=b[axis]||a[axis]!=c[axis]||a[axis]!=d[axis])continue;
    int u=(axis+1)%3,v=(axis+2)%3;
    if(a[u]==c[u]||a[v]==c[v])continue;
    if(!((a[u]==b[u]&&c[u]==d[u]&&a[v]==d[v]&&b[v]==c[v])||
         (a[u]==d[u]&&c[u]==b[u]&&a[v]==b[v]&&d[v]==c[v])))continue;
    var id=(axis,a[axis]);
    if(!runs.TryGetValue(id,out var row))runs.Add(id,row=new List<Strip>());
    row.Add(new Strip(Math.Min(a[u],c[u]),Math.Min(a[v],c[v]),Math.Max(a[u],c[u]),Math.Max(a[v],c[v])));
    break;
   }
  }
  foreach(var f in full)Record(f);
  foreach(var f in trim)Record(f);
  foreach(var pair in runs){
   var rows=pair.Value;
   if(rows.Count<2)continue;
   var seen=new HashSet<Strip>(rows);
   int axis=pair.Key.axis,u=(axis+1)%3,v=(axis+2)%3;
   Vector3 Vertex(float x,float y){
    var p=Vector3.zero;p[axis]=pair.Key.depth;p[u]=x;p[v]=y;return p;
   }
   for(int pass=0;pass<2;pass++){
    var edges=new SortedSet<float>();
    foreach(var r in rows){edges.Add(r.y);edges.Add(r.t);}
    rows.Sort((a,b)=>a.x.CompareTo(b.x));
    float low=float.NegativeInfinity;
    foreach(float high in edges){
     float start=0,end=0,maxWidth=0;
     int count=0;
     void Flush(){
      if(count<2||end-start<=maxWidth||high-low<.09f)return;
      var span=new Strip(start,low,end,high);
      if(pass==1)span=span.Transposed();
      if(!seen.Add(span))return;
      var a=Vertex(span.x,span.y);var b=Vertex(span.r,span.y);
      var c=Vertex(span.r,span.t);var d=Vertex(span.x,span.t);
      var mid=(a+c)*.5f;var n=Vector3.zero;n[axis]=1;
      trim.Add(new Face{n=n,c=mid,area=(end-start)*(high-low),quad=true,
       a=new Edge(a,b,mid,n),b=new Edge(b,c,mid,n),d=new Edge(c,d,mid,n),e=new Edge(d,a,mid,n)});
     }
     foreach(var r in rows){
      if(r.y>low||r.t<high)continue;
      if(count==0||r.x>end){
       Flush();count=0;start=r.x;end=r.r;maxWidth=r.r-r.x;
      }
      end=Math.Max(r.r,end);maxWidth=Math.Max(maxWidth,r.r-r.x);count++;
     }
     Flush();low=high;
    }
    for(int i=0;i<rows.Count;i++)rows[i]=rows[i].Transposed();
   }
  }
 }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

// Layer 0 only. Use full bounds even when the solar index buffer is reduced.
internal sealed class ShadowClip148 {
 sealed class Entry {
  public MeshRenderer renderer;
  public Vector3 c,h;
  public bool prop,cut,local;
 }
 readonly List<Entry> groups=new List<Entry>();
 readonly ShadowHits146 hits=new ShadowHits146();
 readonly Il2CppStructArray<Plane> planes=new(6);
 readonly Stop[] stops=new Stop[6];
 Vector3 origin;
 bool valid;
 internal int Count=>groups.Count;
 internal int Clipped{get;private set;}
 internal void Add(MeshRenderer r,bool prop){
  if(!r||(r.gameObject.layer!=0&&r.gameObject.layer!=11))return;
  var b=r.bounds;
  groups.Add(new Entry{renderer=r,c=b.center,h=b.extents,prop=prop});
 }
 // Single props and wind-padded crowns keep both their colour and shadow
 // passes. Outside() includes t=0 (the source) and the entire shadow path.
 // Only use the independent override for fixed, map-owned renderers.
 internal void AddSource(MeshRenderer r,Vector3 c,Vector3 h){
  if(!r||r.gameObject.layer!=0||r.forceRenderingOff)return;
  groups.Add(new Entry{renderer=r,c=c,h=h,prop=true});
 }

 // Union of all shadow rays from the AABB, including off-screen casters.
 // A point p+t*ray (t>=0) must meet every inward-facing plane at the same t.
 // The cached plane may move at most Shift at the old eye and tilt by Tilt
 // in normal space. Its support error is bounded by Shift + Tilt*(|p-eye|+t).
 const float Shift=.85f,Tilt=.045f;
 // A settled camera can use a tighter envelope. Leave that envelope
 // immediately on a turn, then amortise changes with the moving margin.
 bool precise;
 double changedAt;
 float Roll=>precise?.009f:Tilt;
 float Radius=>precise?.19f:Shift;
 readonly struct Stop {
  readonly float x,y,z,d,slope;
  public Stop(Plane p,Vector3 eye,Vector3 ray,float roll=Tilt){
   var n=p.normal;x=n.x;y=n.y;z=n.z;
   d=x*eye.x+y*eye.y+z*eye.z+p.distance;
   slope=x*ray.x+y*ray.y+z*ray.z+roll+.001f;
  }
  public bool Matches(Plane p,Vector3 eye,float roll=Tilt,float radius=Shift){
   var n=p.normal;
   float a=n.x-x,b=n.y-y,c=n.z-z;
   return a*a+b*b+c*c<=roll*roll&&Math.Abs(n.x*eye.x+n.y*eye.y+n.z*eye.z+p.distance-d)<=radius;
  }
  public bool Intersect(float a,float b,float c,Vector3 h,float pad,ref float start,ref float end){
   float baseValue=x*a+y*b+z*c+d+Math.Abs(x)*h.x+Math.Abs(y)*h.y+Math.Abs(z)*h.z+pad;
   if(slope<0)end=Math.Min(end,-baseValue/slope);
   else if(baseValue<0){
    if(slope==0)return false;
    start=Math.Max(start,-baseValue/slope);
   }
   return !(end<start);
  }
 }
 bool Outside(Entry e){
  var h=e.h;
  float x=e.c.x-origin.x,y=e.c.y-origin.y,z=e.c.z-origin.z;
  float a=Math.Abs(x)+h.x,b=Math.Abs(y)+h.y,c=Math.Abs(z)+h.z;
  float pad=Radius+1f+Roll*(float)Math.Sqrt(a*a+b*b+c*c);
  // The lowest walkable floor is at -2.6. Below the foundations there
  // are no receivers. An infinite extrusion pulls unrelated groups into
  // the frustum, particularly for a camera pitched down from the roof.
  float near=0,far=Math.Max(0f,(e.c.y+h.y+6f)/FixedSky100.Direction.y);
  if(!(far>0f))return false;
  foreach(var s in stops)if(!s.Intersect(x,y,z,h,pad,ref near,ref far))return true;
  return false;
 }
 void MarkLocal(List<ShadowSource146> lights){
  foreach(var e in groups)e.local=false;
  foreach(var l in lights){
   if(!hits.Find(l,out var ids)){
    for(int i=0;i<groups.Count;i++){
     var e=groups[i];
     if(l.Reaches(e.c,e.h))ids.Add(i);
    }
   }
   foreach(int i in ids)groups[i].local=true;
  }
 }
 void Set(Entry e,bool cut){
  if(e.cut==cut||!e.renderer)return;
  // Props use enabled for roof/occlusion. Architecture uses
  // forceRenderingOff for the basement. Leave those two switches intact.
  if(e.prop)e.renderer.forceRenderingOff=cut;
  else e.renderer.enabled=!cut;
  e.cut=cut;Clipped+=cut?1:-1;
 }
 internal void Reset(){
  if(!valid)return;
  foreach(var e in groups)Set(e,false);
  valid=false;
 }
 internal void Update(Camera camera,Vector3 eye,bool changed,List<ShadowSource146> lights){
  GeometryUtility.CalculateFrustumPlanes(camera,planes);
  bool moved=!valid;
  if(!moved)for(int i=0;i<6;i++)if(!stops[i].Matches(planes[i],origin,Roll,Radius)){moved=true;break;}
  double now=Time.realtimeSinceStartupAsDouble;
  if(moved){precise=false;changedAt=now;}
  else if(!precise&&now-changedAt>.38){precise=true;moved=true;}
  if(!moved&&!changed)return;
  if(!valid||changed)MarkLocal(lights);
  if(moved){
   origin=eye;
   var ray=-FixedSky100.Direction;
   for(int i=0;i<6;i++)stops[i]=new Stop(planes[i],eye,ray,Roll);
  }
  valid=true;
  foreach(var e in groups)Set(e,!e.local&&Outside(e));
 }
}

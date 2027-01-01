using System;
using System.Collections.Generic;
using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

// Layer 0 only. Use full bounds even when the solar index buffer is reduced.
internal sealed class ShadowClip148 {
 sealed class Entry {
  public MeshRenderer renderer;
  public Vector3 c,h;
  public bool prop,cut,local,solo;
  public float prismEnd=float.MaxValue;
  public int slot=-1,source=-1;
  public byte l7Side;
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
 internal void AddSource(MeshRenderer r,Vector3 c,Vector3 h,int source){
  if(!r||r.gameObject.layer!=0||r.forceRenderingOff)return;
  groups.Add(new Entry{renderer=r,c=c,h=h,prop=true,solo=true,source=source});
 }

 // Union of all shadow rays from the AABB, including off-screen casters.
 // A point p+t*ray (t>=0) must meet every inward-facing plane at the same t.
 // The cached plane may move at most Shift at the old eye and tilt by Tilt
 // in normal space. Its support error is bounded by Shift + Tilt*(|p-eye|+t).
 const float Shift=.62f,Tilt=.034f;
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
 // Restrict receivers rather than caster centres. An off-screen roof
 // can still cast through the whole projection towards the player.
 Stop end152;
 bool finite152;
 bool Outside(Entry e,Visibility97 view){
  var h=e.h;
  float x=e.c.x-origin.x,y=e.c.y-origin.y,z=e.c.z-origin.z;
  float a=Math.Abs(x)+h.x,b=Math.Abs(y)+h.y,c=Math.Abs(z)+h.z;
  float pad=Radius+.5f+Roll*(float)Math.Sqrt(a*a+b*b+c*c);
  // The lowest walkable floor is at -2.6. Below the foundations there
  // are no receivers. An infinite extrusion pulls unrelated groups into
  // the frustum, particularly for a camera pitched down from the roof.
  float near=0,far=Math.Max(0f,(e.c.y+h.y+6f)/FixedSky100.Direction.y);
  if(!(far>0f))return false;
  // Shadow-only batches may disappear under another caster. For ordinary
  // objects a zero-length sweep still includes their colour bounds.
  if(e.prismEnd<=0f&&!e.solo)return true;
  far=Math.Min(far,e.prismEnd);
  foreach(var s in stops)if(!s.Intersect(x,y,z,h,pad,ref near,ref far))return true;
  // A dual-purpose renderer still owns its colour pass. Only use the
  // extra plane if colour has independent coverage at this exact eye.
  if(finite152&&(!e.solo||view.Hidden152(e.source))&&
     !end152.Intersect(x,y,z,h,pad,ref near,ref far))return true;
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
#if PASSAGE_SURVEY
 internal void Write150(System.IO.BinaryWriter w){
  w.Write(groups.Count);
  foreach(var a in groups){
   foreach(var v in new[]{a.c,a.h}){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
   w.Write(a.prop?1:0);
  }
 }
#endif
 Cells131 street;
 int lastStreet=-1;
 bool[] portal151;
 bool active151,changed151;
 internal void Limit151(float[] distances){
  for(int i=0;i<groups.Count;i++)groups[i].prismEnd=distances[i];
 }
 internal Visibility97.ShadowBox151[] Copy151(){
  var boxes=new Visibility97.ShadowBox151[groups.Count];
  portal151=new bool[groups.Count];
  for(int i=0;i<groups.Count;i++){
   var g=groups[i];
   boxes[i]=new Visibility97.ShadowBox151(new System.Numerics.Vector3(g.c.x,g.c.y,g.c.z),
    new System.Numerics.Vector3(g.h.x,g.h.y,g.h.z),!g.solo);
  }
  return boxes;
 }
 internal void Accept151(bool[] data){
  if(data==null&&!active151)return;
  if(data!=null)Array.Copy(data,portal151,data.Length);
  active151=data!=null;
  changed151=true;
 }
 internal int BindStreet(Cells131 table){
  street=table;
  if(table==null)return 0;
  int count=0;
  var ray=-FixedSky100.Direction;
  foreach(var g in groups){
   g.slot=table.ShadowSlot(g.c,g.h);
   if(g.slot<0)continue;
   count++;
   // Include the complete swept, padded receiver used in StreetBake and RoofBake.
   if(!(ray.y<-.01f))continue;
   var half=ray*(.5f*Math.Max(0f,g.c.y+g.h.y+6f)/-ray.y);
   var swept=g.h+new Vector3(Math.Abs(half.x)+.22f,Math.Abs(half.y)+.22f,Math.Abs(half.z)+.22f);
   g.l7Side=Visibility97.L7Side(g.c+half,swept);
  }
  return count;
 }
 internal void Reset(){
  if(!valid)return;
  foreach(var e in groups)Set(e,false);
  valid=false;
 }
 internal void Update(Camera camera,Vector3 eye,bool changed,List<ShadowSource146> lights,int streetCell,Visibility97 view,bool maskUpdated){
  GeometryUtility.CalculateFrustumPlanes(camera,planes);
  view.RearView(planes[4],eye);
  float reach=QualitySettings.shadowDistance;
  // The range plane bounds solar receivers at any elevation. The street
  // table still requires a street cell, and local lamps always take priority.
  bool use=reach>0&&float.IsFinite(reach);
  var limit=default(Plane);
  if(use){
   var normal=-camera.transform.forward;
   limit.normal=normal;
   limit.distance=reach+2f-Vector3.Dot(normal,eye);
  }
  bool moved=!valid||use!=finite152||(use&&!end152.Matches(limit,origin,Roll,Radius));
  if(!moved)for(int i=0;i<6;i++)if(!stops[i].Matches(planes[i],origin,Roll,Radius)){moved=true;break;}
  double now=Time.realtimeSinceStartupAsDouble;
  if(moved){precise=false;changedAt=now;}
  else if(!precise&&now-changedAt>.38){precise=true;moved=true;}
  if(!moved&&!changed&&lastStreet==streetCell&&!changed151&&!(use&&maskUpdated))return;
  changed151=false;
  lastStreet=streetCell;
  if(!valid||changed)MarkLocal(lights);
  if(moved){
   origin=eye;
   var ray=-FixedSky100.Direction;
   finite152=use;
   if(use)end152=new Stop(limit,eye,ray,Roll);
   for(int i=0;i<6;i++)stops[i]=new Stop(planes[i],eye,ray,Roll);
  }
  valid=true;
  for(int i=0;i<groups.Count;i++){
   var e=groups[i];
   // A shadow from any live local light takes precedence over solar cuts.
   Set(e,!e.local&&(Outside(e,view)||(streetCell>=0&&view.CanUse161(e.l7Side)&&street.Hidden(streetCell,e.slot))||
     (active151&&portal151[i])));
  }
 }
}

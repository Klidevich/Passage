using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using EFT.Interactive;

internal sealed partial class Visibility97 {
 // Only the colour pass is camera-local. Keep the shadow batches under
 // ShadowClip148, and never test a breakable, moving or interactive owner.
 readonly record struct BackBox(int index,Vector3 c,Vector3 h);
 BackBox[] colour=Array.Empty<BackBox>();
 bool rearValid;
 int rearCount;
 Plane previousNear;
 Vector3 rearEye;
 const float Drift=.54f,Angle=.052f;
 void CollectColour(){
  var boxes=new List<BackBox>();
  for(int i=0;i<items.Length;i++){
   ref readonly var it=ref items[i];
   if(it.gate||it.spill!=null||it.detail||it.crown||
      (it.group145==null&&it.shadows!=ShadowCastingMode.Off))continue;
   var r=it.renderer;
   if(!r||r.forceRenderingOff||r.shadowCastingMode!=ShadowCastingMode.Off)continue;
   if(it.group145==null&&(r.GetComponentInParent<Rigidbody>()||r.GetComponentInParent<PassagePane99>()||
      r.GetComponentInParent<WorldInteractiveObject>()||r.GetComponentInParent<Light>()))continue;
   boxes.Add(new BackBox(i,it.c,it.h));
  }
  colour=boxes.ToArray();
  Summary+=" colourOnly="+colour.Length;
 }
 void RearOff(){
  if(!rearValid)return;
  rearValid=false;
  if(rearCount==0)return;
  foreach(ref readonly var box in colour.AsSpan()){
   ref var it=ref items[box.index];
   if(!it.rear)continue;
   it.rear=false;
   if(!it.hidden&&it.renderer)it.renderer.enabled=true;
  }
  rearCount=0;
 }
 internal void RearView(Plane near,Vector3 eye){
  var n=near.normal;
  if(rearValid){
   var p=previousNear.normal;
   float x=n.x-p.x,y=n.y-p.y,z=n.z-p.z;
   // Maximum separation at the cached eye plus the angular error at
   // every corner. A snap turn invalidates the test in this same pre-cull.
   if(x*x+y*y+z*z<=Angle*Angle &&
      Math.Abs(x*rearEye.x+y*rearEye.y+z*rearEye.z+near.distance-previousNear.distance)<=Drift)return;
  }
  rearValid=true;previousNear=near;rearEye=eye;
  float ax=Math.Abs(n.x),ay=Math.Abs(n.y),az=Math.Abs(n.z);
  foreach(ref readonly var box in colour.AsSpan()){
   var c=box.c;var h=box.h;
   float far=n.x*c.x+n.y*c.y+n.z*c.z+near.distance+ax*h.x+ay*h.y+az*h.z;
   ref var it=ref items[box.index];
   bool hide=false;
   if(far< -Drift-.20f){
    float x=Math.Abs(c.x-eye.x)+h.x,y=Math.Abs(c.y-eye.y)+h.y,z=Math.Abs(c.z-eye.z)+h.z;
    float margin=Drift+.20f+Angle*MathF.Sqrt(x*x+y*y+z*z);
    hide=far< -margin-(it.rear?0:.45f);
   }
   if(it.rear==hide)continue;
   it.rear=hide;
   rearCount+=hide?1:-1;
   if(!it.hidden&&it.renderer)it.renderer.enabled=!hide;
  }
 }
}

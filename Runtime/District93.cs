using System;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

// Only owns objects below this map's root. Leave the client sun, UI cameras and unrelated scenes alone.
internal sealed class District93 {
 Props122 bootDetails;
 readonly List<Lamp119> controlled119=new List<Lamp119>();
 sealed class Lamp119 {
  const float ShadowStart=10f,ShadowEnd=16f;
  const float LightStart=30f,LightEnd=38f,BaseStart=10f,BaseEnd=20f;
  readonly Light light;
  readonly Vector3 position;
  readonly float intensity,strength,start,end;
  readonly LightShadows shadows;
  readonly bool fill;
  float prior=-1f,priorShadow=-1f;
  public Lamp119(Light source){
   // Fixed fixtures created under this map's root. Player lights and
   // moving equipment are never registered with this controller.
   position=source.transform.position;
   light=source;intensity=light.intensity;strength=light.shadowStrength;shadows=light.shadows;
   bool small=source.name.EndsWith(" Base",StringComparison.Ordinal);
   fill=IsFill(source);
   start=small?BaseStart:fill?18f:LightStart;end=small?BaseEnd:fill?30f:LightEnd;
  }
  static float Fade(float distance2,float a,float b){
   float t=Mathf.Clamp01((distance2-a*a)/(b*b-a*a));
   return 1f-t*t*(3f-2f*t);
  }
  public void Tick(Vector3 eye){
   float distance=(eye-position).sqrMagnitude;
   if(distance>=end*end&&prior==0f)return;
   if(!light)return;
   float value=fill&&Bounce129.Bypass?0f:Fade(distance,start,end);
   if(value!=prior){
    light.enabled=value>0;light.intensity=intensity*value;prior=value;
   }
   if(shadows==LightShadows.None)return;
   float shade=Fade(distance,ShadowStart,ShadowEnd);
   if(shade!=priorShadow){
    light.shadows=shade>0?shadows:LightShadows.None;
    light.shadowStrength=strength*shade;priorShadow=shade;
   }
  }
 }
 readonly Bounce129 bounce=new Bounce129();
 public void Dispose()=>bounce.Dispose();

 // The visible fixture is a shadowed spot. A separate local point returns
 // the colour of the floor to nearby objects without a cubemap shadow.
 const int DirectMask=(1<<11)|(1<<18)|(1<<9);
 static float FreeRange(Vector3 p,float desired){
  // Character and item colliders must not change the result at spawn.
  float range=desired;
  for(int i=0;i<8;i++){
   float a=i*Mathf.PI*.25f;
   if(Physics.Raycast(p,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),out var hit,range,DirectMask,QueryTriggerInteraction.Ignore))
    range=Mathf.Min(range,hit.distance*1.28f+.24f);
  }
  // Fade down to almost zero at a slab, including staircase landings.
  foreach(var dir in new[]{Vector3.up,Vector3.down})
   if(Physics.Raycast(p,dir,out var hit,range,DirectMask,QueryTriggerInteraction.Ignore))
    range=Mathf.Min(range,hit.distance*1.45f+.21f);
  return Mathf.Max(.48f,range);
 }

 static bool IsFill(Light l)=>l.name.StartsWith("Fill119 ",StringComparison.Ordinal)||
    l.name.StartsWith("Fill120 ",StringComparison.Ordinal)||l.name.StartsWith("Bounce ",StringComparison.Ordinal);

 static void ReturnLight(Light key){
  var p=key.transform.position;
  float drop=1.44f;
  if(Physics.Raycast(p,Vector3.down,out var h,5,DirectMask,QueryTriggerInteraction.Ignore))
   drop=Mathf.Clamp(h.distance*.49f,.25f,1.8f);
  var go=new GameObject("Bounce "+key.name);
  go.transform.SetParent(key.transform,false);
  go.transform.position=p-Vector3.up*drop;
  var fill=go.AddComponent<Light>();
  fill.type=LightType.Point;
  fill.color=Color.Lerp(key.color,new Color(1f,.875f,.742f),.34f);
  fill.intensity=Mathf.Min(.39f,key.intensity*.103f);
  fill.range=4.5f;
  fill.shadows=LightShadows.None;
  fill.cullingMask=key.cullingMask;
 }

 static void ConfigureFill(Light l){
  l.shadows=LightShadows.None;
  bool baseLight=l.name.EndsWith(" Base",StringComparison.Ordinal);
  if(baseLight){
   l.type=LightType.Spot;
   l.transform.rotation=Quaternion.LookRotation(Vector3.up,Vector3.forward);
   l.spotAngle=150f;l.innerSpotAngle=96f;
   l.range=Mathf.Clamp(l.range*3.1f,1.75f,2.4f);
   l.intensity*=2.15f;
  }else{
   var p=l.transform.position;
   bool yard=l.name.StartsWith("Bounce ",StringComparison.Ordinal);
   float desired=yard?l.range:p.y<0?3.3f:4.7f;
   l.range=FreeRange(p,desired);
   if(!yard)l.intensity*=1.49f;
   l.intensity*=Mathf.Lerp(.48f,1f,Mathf.InverseLerp(.48f,2.4f,l.range));
  }
 }

 public District93(GameObject root){
  // A small box around a few cars produced a bright edge halfway across
  // a continuous surface. Feather across the perimeter of the actual lot.
  foreach(var probe in root.GetComponentsInChildren<ReflectionProbe>(true)){
   if(probe.name=="46 · s:13"){
    probe.center=probe.transform.InverseTransformPoint(new Vector3(-13f,2f,-52f));
    probe.size=new Vector3(80f,7f,21f);probe.blendDistance=3.25f;probe.intensity=.29f;
   }else if(probe.name=="46 · r:07"||probe.name=="46 · s:18"){
    probe.blendDistance=2.3f;probe.intensity=.46f;
   }
  }
  Physics.SyncTransforms();
  var direct=new List<Light>();
  int count=0,yard=0;
  foreach(var l in root.GetComponentsInChildren<Light>(true)){
   if(l.name.StartsWith("Passage120 Yard ",StringComparison.Ordinal)&&l.intensity>0f){ReturnLight(l);yard++;}
  }
  foreach(var l in root.GetComponentsInChildren<Light>(true)){
   if(!FixturePlan130.Powered(l.name)||l.intensity<=0f){l.enabled=false;continue;}
   if(IsFill(l)){
    ConfigureFill(l);count++;
    controlled119.Add(new Lamp119(l));
   }else if(l.name=="Теплообменники • боковой отражатель"||
     l.name.StartsWith("Window120 ",StringComparison.Ordinal)||
     l.name.StartsWith("Passage120 ",StringComparison.Ordinal)||
     l.name.StartsWith("Passage119 ",StringComparison.Ordinal)||
     (l.enabled&&l.type==LightType.Spot&&l.shadows==LightShadows.Soft&&l.transform.Find("Светильник"))){
    if(l.type==LightType.Spot)direct.Add(l);
    controlled119.Add(new Lamp119(l));
   }
   if(l.type!=LightType.Directional)l.enabled=false;
  }
  try{
   string status=bounce.Build(root,direct,DirectMask);
   PassageClimate.Log.LogInfo($"PASSAZH LIGHT fills={count} yard={yard} {status}");
  }catch(Exception e){
   bounce.Dispose();
   PassageClimate.Log.LogWarning("Passazh diffuse transport unavailable "+e);
  }
  var ground=0;
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
   if(!r.enabled || r.forceRenderingOff || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh)continue;
   var k=f.sharedMesh.name;
   if((k.Contains("|r:07|")||k.Contains("|terrace|")||k.Contains("|Терраса|"))&&r.sharedMaterial&&
      (k.EndsWith("|flood",StringComparison.Ordinal)||
       (r.name=="stain"&&r.sharedMaterial.name=="wet"))){
    r.enabled=false;continue;
   }
   if(r.name=="stain" && k.StartsWith("s:") && r.sharedMaterial && r.sharedMaterial.name=="wet" && r.sharedMaterial.shader.name=="Standard" && Mathf.Abs(r.bounds.center.y)<.1f){
    r.enabled=false; continue;
   }
   if(k.Contains("|s:") && (r.name=="floor" || r.name=="cap"||r.name=="asphalt"||r.name=="road")){
    r.lightmapIndex=-1;
    r.lightProbeUsage=LightProbeUsage.Off;ground++;
   }
   // Geometry is culled against solids by Visibility97. A screw, a door
   // and the wall belong to the same view regardless of their bounds.
   if(!r.GetComponentInParent<Animator>() && !r.GetComponentInParent<EFT.Interactive.Door>())
    r.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
  }
  bootDetails=root.GetComponent<Props122>();
  Debug.Log("P93_LOCAL lights="+controlled119.Count+" props=full ground="+ground);
 }
 public int FadedCount=>controlled119.Count;
 public void Tick(Camera eye){
  if(!eye||!PassageClimate.Ready93)return;
  if(bootDetails){
   bootDetails.Check("ready",true);
   bootDetails=null;
  }
  var position=eye.transform.position;
  foreach(var controlled in controlled119)controlled.Tick(position);
 }
}

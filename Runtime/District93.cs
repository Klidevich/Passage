using System;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

// Only owns objects below this map's root. Leave the client sun, UI cameras and unrelated scenes alone.
internal sealed class District93 {
 Props122 bootDetails;
 readonly List<Lamp119> controlled119=new List<Lamp119>();
 readonly Subgrade132 under144=new Subgrade132();
 readonly Plane[] view142=new Plane[6];
 readonly List<Lamp119> culled142=new List<Lamp119>();
 sealed class Lamp119 {
  const float ShadowStart=10f,ShadowEnd=16f;
  const float LightStart=30f,LightEnd=38f,BaseStart=10f,BaseEnd=20f;
  readonly Light light,owner;
  readonly bool dependent;
  readonly LocalLibrary.Diffuser130 lens;
  readonly Vector3 position;
  readonly float intensity,strength,start,end;
  readonly LightShadows shadows;
  readonly bool fill,chemical,passage;
  readonly bool fixedSpot,window144;
  bool dim144;
  Subgrade132.Target spill144;
  readonly Vector3 forward;
  readonly float radius,cos,sin;
  float prior=-1f,priorShadow=-1f,uncut;
  public Lamp119(Light source,Light primary=null){
   // Fixed fixtures created under this map's root. Player lights and
   // moving equipment are never registered with this controller.
   position=source.transform.position;
   light=source;intensity=light.intensity;strength=light.shadowStrength;shadows=light.shadows;
   if(shadows!=LightShadows.None && light.type==LightType.Spot && light.spotAngle>0f && light.spotAngle<179f){
    fixedSpot=true;forward=light.transform.forward;radius=light.range;
    float half=light.spotAngle*(Mathf.Deg2Rad*.5f);
    cos=Mathf.Cos(half);sin=Mathf.Sin(half);
    window144=position.y>0f && source.name.StartsWith("Window120 ",StringComparison.Ordinal)
      && !ShadowCells131.Shaft(position,radius+.6f,radius+.6f);
    if(window144)spill144.surface=true;
   }
   owner=primary;dependent=primary!=null;
   lens=LocalLibrary.FindDiffuser130(source);
   bool small=source.name.EndsWith(" Base",StringComparison.Ordinal);
   chemical=IsChemical(source);
   passage=position.y<0 && Mathf.Abs(position.z-11.5f)<1.24f &&
           position.x>=-16f && position.x<46.5f;
   fill=IsFill(source);
   start=chemical?12f:small?BaseStart:fill?18f:LightStart;
   end=chemical?20f:small?BaseEnd:fill?30f:LightEnd;
  }
  static float Fade(float distance2,float a,float b){
   float t=Mathf.Clamp01((distance2-a*a)/(b*b-a*a));
   return 1f-t*t*(3f-2f*t);
  }
  // Support of a range-limited spot along each inward plane normal.
  // Keep the entire cone whenever it might touch the viewport. The extra
  // margin also covers jitter near a frustum edge. No centre-only test.
  bool Outside(Plane[] planes){
   foreach(var plane in planes){
    float d=plane.GetDistanceToPoint(position);
    if(d>=-.25f)continue;
    float t=Vector3.Dot(plane.normal,forward);
    float reach=t>=cos?1f:Mathf.Max(0,t*cos+sin*Mathf.Sqrt(Mathf.Max(0,1-t*t)));
    if(d+reach*radius<-.25f)return true;
   }
   return false;
  }
  public void Restore(){
   if(dim144){
    if(light)light.intensity=intensity*prior;
    dim144=false;
   }
   if(light && priorShadow==0f && uncut>0f){
    priorShadow=uncut;
    light.shadows=shadows;light.shadowStrength=strength*uncut;
   }
  }
  public void Tick(Vector3 eye,Plane[] planes,List<Lamp119> skipped,Subgrade132 under){
   float distance=(eye-position).sqrMagnitude;
   if(distance>=end*end&&prior==0f)return;
   if(!light){lens?.Show(false);return;}
   // Do not undo an independent power cut when the player walks past.
   if(lens!=null&&prior>0f&&(!light.isActiveAndEnabled||light.intensity<=0f)){
    lens.Show(false);
    return;
   }
   bool cut=dependent&&(!owner||!owner.isActiveAndEnabled||owner.intensity<=0f);
   float value=cut||(fill&&Bounce129.Bypass)?0f:Fade(distance,start,end);
   // The entrance test includes all seven open shafts and a padded
   // receiver box over the slab. Retain the light if there is any doubt.
   bool hiddenWindow=false;
   if(window144 && under.Active && value>0f){
    var half=new Vector3(radius+.15f,(position.y+radius+.3f)*.5f,radius+.15f);
    under.Test(ref spill144,new Vector3(position.x,half.y-.1f,position.z),half);
    hiddenWindow=spill144.hidden;
   }
   if(value!=prior || hiddenWindow!=dim144){
    light.enabled=value>0;light.intensity=hiddenWindow?0f:intensity*value;
    prior=value;dim144=hiddenWindow;
   }
   if(lens!=null)lens.Show(value>0f&&light.isActiveAndEnabled&&light.intensity>0f);
   if(shadows==LightShadows.None)return;
   // A shadowed point renders six faces. Only nearby tubes need them.
   float shade=chemical?Fade(distance,4f,7f):passage?Fade(distance,9f,18f):Fade(distance,ShadowStart,ShadowEnd);
   if(hiddenWindow || (fixedSpot&&shade>0f&&planes!=null&&Outside(planes))){
    uncut=shade;skipped.Add(this);shade=0f;
   }
   if(shade!=priorShadow){
    light.shadows=shade>0?shadows:LightShadows.None;
    light.shadowStrength=strength*shade;priorShadow=shade;
   }
  }
 }
 readonly Bounce129 bounce=new Bounce129();
 readonly Light landingSky,entrySky;
 public void Dispose(){
  Restore142();
  if(landingSky)UnityEngine.Object.Destroy(landingSky.gameObject);
  if(entrySky)UnityEngine.Object.Destroy(entrySky.gameObject);
  bounce.Dispose();
 }

 // The curved stair window and the hinged street entrance have no planar
 // window source. Keep their direct term out of the static transport grid.
 static Light Aperture(Transform root,string label,Vector3 from,Vector3 to,float range,float cone){
  var node=new GameObject(label);
  node.transform.SetParent(root,false);
  node.transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
  var sky=node.AddComponent<Light>();
  sky.enabled=false;sky.intensity=0;sky.bounceIntensity=0;
  sky.type=LightType.Spot;sky.color=new Color(.805f,.884f,1f);
  sky.range=range;sky.spotAngle=cone;sky.innerSpotAngle=cone*.50f;
  sky.shadows=LightShadows.Soft;sky.shadowStrength=1f;
  sky.shadowNearPlane=.06f;sky.shadowBias=.009f;sky.shadowNormalBias=.16f;
  sky.shadowCustomResolution=512;
  sky.cullingMask&=~(1<<19);
  return sky;
 }
 static void Transmit(Light aperture,Vector3 observer,float gain){
  if(!aperture)return;
  float distance2=(observer-aperture.transform.position).sqrMagnitude;
  float weight=Mathf.SmoothStep(1,0,Mathf.InverseLerp(12f*12f,19f*19f,distance2));
  float value=gain*weight;
  if(!Mathf.Approximately(aperture.intensity,value))aperture.intensity=value;
  if(aperture.enabled!=(value>0))aperture.enabled=value>0;
 }

 // The visible fixture is a shadowed spot. A separate local point returns
 // the colour of the floor to nearby objects without a cubemap shadow.
 const int DirectMask=(1<<11)|(1<<18)|(1<<9);
 static float FreeRange(Vector3 p,float desired){
  // Return light is unshadowed. Stop on this side of the nearest
  // partition, including oblique corners between the old radial samples.
  if(!Physics.CheckSphere(p,desired,DirectMask,QueryTriggerInteraction.Ignore))return desired;
  float clear=0;
  for(int i=0;i<7;i++){
   float mid=(clear+desired)*.5f;
   if(Physics.CheckSphere(p,mid,DirectMask,QueryTriggerInteraction.Ignore))desired=mid;
   else clear=mid;
  }
  return Mathf.Max(.01f,clear);
 }

 internal static bool IsFill(Light l)=>l.name.StartsWith("Fill119 ",StringComparison.Ordinal)||
    l.name.StartsWith("Fill120 ",StringComparison.Ordinal)||l.name.StartsWith("Bounce ",StringComparison.Ordinal);
 internal static bool IsChemical(Light l)=>l.name.StartsWith("Passage120 Chemical ",StringComparison.Ordinal);
 internal static bool IsPractical(Light l){
  string name=l.name;
  if(name.StartsWith("Passage120 Emergency ",StringComparison.Ordinal))return true;
  if(name.StartsWith("Window120 ",StringComparison.Ordinal)||name.StartsWith("Passage120 Yard ",StringComparison.Ordinal))return false;
  var room=FixturePlan130.Room(name);
  return room!=null&&room[0]!='r'&&room!="b:11";
 }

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
   l.range=FreeRange(l.transform.position,Mathf.Clamp(l.range*3.1f,1.75f,2.4f));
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
  var secondary=new List<Lamp119>();
  void Register(Light l){
   Light owner=null;
   if(IsFill(l)||l.name.EndsWith(" Base",StringComparison.Ordinal)){
    var p=l.transform.parent;
    if(p&&!p.TryGetComponent<Light>(out owner)&&p.name.StartsWith("Plafond119 ",StringComparison.Ordinal))
     foreach(var other in p.GetComponentsInChildren<Light>(true))
      if(other.type==LightType.Spot&&other.name.EndsWith(" MainSpot",StringComparison.Ordinal)){owner=other;break;}
   }
   if(owner)secondary.Add(new Lamp119(l,owner));
   else controlled119.Add(new Lamp119(l));
  }
  foreach(var l in root.GetComponentsInChildren<Light>(true)){
   if(l.name.StartsWith("Passage120 Yard ",StringComparison.Ordinal)&&l.isActiveAndEnabled&&l.intensity>0f){ReturnLight(l);yard++;}
  }
  foreach(var l in root.GetComponentsInChildren<Light>(true)){
   if(!FixturePlan130.Powered(l.name)||l.intensity<=0f||!l.isActiveAndEnabled){l.enabled=false;continue;}
   if(IsFill(l)){
    ConfigureFill(l);count++;
    Register(l);
   }else if(l.name=="Теплообменники • боковой отражатель"||
     l.name.StartsWith("Window120 ",StringComparison.Ordinal)||
     l.name.StartsWith("Passage120 ",StringComparison.Ordinal)||
     l.name.StartsWith("Passage119 ",StringComparison.Ordinal)||
     (l.enabled&&l.type==LightType.Spot&&l.shadows==LightShadows.Soft&&l.transform.Find("Светильник"))){
    if(l.type==LightType.Spot){
     if(IsPractical(l)){
      // Trade some axial intensity for a wider penumbra, keeping the
      // authored hot spot and the original throw of window/yard lights.
      l.range*=Mathf.Lerp(1.075f,1.04f,Mathf.InverseLerp(2f,4.6f,l.intensity));
      l.intensity*=.90f;
      l.spotAngle=Mathf.Min(l.spotAngle+4f,150f);
     }
     direct.Add(l);
    }else if(l.type==LightType.Point&&IsChemical(l)){
     l.shadows=LightShadows.Soft;l.shadowStrength=.64f;
     l.shadowNearPlane=.045f;l.shadowBias=.009f;l.shadowNormalBias=.16f;
     l.shadowCustomResolution=256;
     direct.Add(l);
    }
    Register(l);
   }
   if(l.type!=LightType.Directional)l.enabled=false;
  }
  // Tick spill only after its source, including on the first frame in range.
  controlled119.AddRange(secondary);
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
  // Graze the tile strip alongside the well from the western glazing.
  // The return flight is on the other side of the solid parapet.
  landingSky=Aperture(root.transform,"L2 landing daylight",new Vector3(-39.82f,6.12f,-30.42f),
     new Vector3(-35.82f,4.2f,-25.40f),9.2f,58f);
  // Just outside D057, so a shut leaf or the lintel occludes the beam.
  entrySky=Aperture(root.transform,"D057 street daylight",new Vector3(50.49f,1.94f,7.99f),
     new Vector3(48.35f,.04f,10.94f),6.6f,99f);
  Debug.Log("P93_LOCAL lights="+controlled119.Count+" props=full ground="+ground);
 }
 public int FadedCount=>controlled119.Count;
 public void Restore142(){
  foreach(var source in culled142)source.Restore();
  culled142.Clear();
 }
 public void Tick(Camera eye){
  if(!eye||!PassageClimate.Ready93){Restore142();return;}
  if(bootDetails){
   bootDetails.Check("ready",true);
   bootDetails=null;
  }
  var position=eye.transform.position;
  culled142.Clear();
  Plane[] frustum=null;
  if(!eye.stereoEnabled){
   GeometryUtility.CalculateFrustumPlanes(eye,view142);
   frustum=view142;
  }
  bool deep=frustum!=null&&position.y>=-2.85f&&ShadowCells131.Mask(position)==(ShadowCells131.Second|ShadowCells131.Third);
  under144.Select(position,deep,false);
  foreach(var controlled in controlled119)controlled.Tick(position,frustum,culled142,under144);
  bounce.Sync();
  float daylight=Bounce129.Bypass?0f:Bounce129.Beam;
  Transmit(landingSky,position,2.38f*daylight);
  Transmit(entrySky,position,2.38f*daylight*bounce.StreetOpening);
 }
}

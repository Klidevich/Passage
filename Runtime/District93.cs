using System;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

// Only owns objects below this map's root. Leave the client sun, UI cameras and unrelated scenes alone.
internal sealed class District93 {
 internal static int PowerRevision {get;private set;}
 internal static float RelativePower(Light source,float baseIntensity,float baseRange){
  if(!source||!source.isActiveAndEnabled||baseIntensity<=0f||baseRange<=0f)return 0f;
  float intensity=source.intensity;
  if(intensity<=0f)return 0f;
  float reach=Mathf.Clamp01(source.range/baseRange);
  return Mathf.Clamp01(intensity/baseIntensity)*reach*reach;
 }
 Props122 bootDetails;
 readonly List<Lamp119> controlled119=new List<Lamp119>();
 readonly Subgrade132 under144=new Subgrade132();
 readonly Plane[] view142=new Plane[6];
 readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Plane> planes142=new(6);
 readonly List<Lamp119> culled142=new List<Lamp119>();
 internal Visibility97 Sight;
 // Bounds are built once from the reach of fixed, map-owned sources.
 // Dynamic equipment and the main directional light never enter this list.
 internal sealed class Spill {
  public Vector3 c,h;
  public Portals151.Lamp beam;
  public ulong open=ulong.MaxValue;
  // The lens may lie behind the camera while the beam lights the ground
  // ahead. Reject only a completely separated, padded influence volume.
  public bool Outside(Plane plane){
   var n=plane.normal;
   return n.x*c.x+n.y*c.y+n.z*c.z+plane.distance+
          Math.Abs(n.x)*h.x+Math.Abs(n.y)*h.y+Math.Abs(n.z)*h.z<-.30f;
  }
  // Intersect the live frustum with the portions of the light still
  // visible through walls. Returning false on the first possible hit
  // preserves both the direct term and its local shadows.
  public bool OutsideOpenings(Plane[] planes){
   if(open==ulong.MaxValue)return false;
   var e=new System.Numerics.Vector3(h.x*.25f,h.y*.25f,h.z*.25f);
   for(ulong bits=open;bits!=0;bits&=bits-1){
    var offset=Portals151.Tile(System.Numerics.BitOperations.TrailingZeroCount(bits))*e;
    float x=c.x+offset.X,y=c.y+offset.Y,z=c.z+offset.Z;
    bool outside=false;
    foreach(var plane in planes){
     var n=plane.normal;
     float far=n.x*x+n.y*y+n.z*z+plane.distance+
      Math.Abs(n.x)*e.X+Math.Abs(n.y)*e.Y+Math.Abs(n.z)*e.Z;
     if(far<-.22f){outside=true;break;}
    }
    if(!outside)return false;
   }
   return true;
  }
  public bool hidden;
 }
 internal IEnumerable<Spill> Spills(){
  foreach(var source in controlled119)if(source.spill!=null)yield return source.spill;
 }
 static readonly int Club155=Shader.PropertyToID("_PassageClub155");
 sealed class Lamp119 {
  internal readonly Spill spill;
  const float ShadowStart=10f,ShadowEnd=16f;
  readonly Light light,owner;
  readonly bool dependent;
  readonly float ownerPower,ownerRange;
  readonly Color ownerTint,fillTint;
  Color lastTint;
  bool interrupted;
  readonly LocalLibrary.Diffuser130 lens;
  readonly Vector3 position;
  readonly float intensity,strength;
  readonly LightShadows shadows;
  readonly bool fill,chemical,passage;
  readonly bool fixedSpot,window144,club155;
  readonly bool window;
  readonly bool mains164;
  readonly float fillEnd;
  float sheen155=-1;
  void ClubPower155(float amount){
   if(sheen155==amount)return;
   sheen155=amount;
   Shader.SetGlobalVector(Club155,new Vector4(position.x,position.y,position.z,amount));
  }
  readonly int lampSide;
  int savedMask;
  bool masked;
  bool dim144;
  Subgrade132.Target spill144;
  readonly Vector3 forward;
  readonly float radius,cos,sin;
  float prior=-1f,priorShadow=-1f,uncut;
  public Lamp119(Light source,Light primary=null){
   // Fixed fixtures created under this map's root. Player lights and
   // moving equipment are never registered with this controller.
   position=source.transform.position;
   club155=source.name=="2:33-19"&&source.type==LightType.Spot;
   light=source;intensity=light.intensity;strength=light.shadowStrength;shadows=light.shadows;
   window=source.name.StartsWith("Window120 ",StringComparison.Ordinal);
   mains164=Power164.Electric(primary?primary:source);
   radius=light.range;
   lampSide=Subgrade132.LampSide(position,radius);
   if(shadows!=LightShadows.None && light.type==LightType.Spot && light.spotAngle>0f && light.spotAngle<179f){
    fixedSpot=true;forward=light.transform.forward;
    float half=light.spotAngle*(Mathf.Deg2Rad*.5f);
    cos=Mathf.Cos(half);sin=Mathf.Sin(half);
    window144=position.y>0f && window
      && !ShadowCells131.Shaft(position,radius+.6f,radius+.6f);
    if(window144)spill144.surface=true;
   }
   owner=primary;dependent=primary!=null;
   if(dependent){
    ownerPower=owner.intensity;ownerRange=owner.range;
    ownerTint=lastTint=owner.color;fillTint=light.color;
   }
   lens=LocalLibrary.FindDiffuser130(source);
   chemical=IsChemical(source);
   passage=position.y<0 && Mathf.Abs(position.z-11.5f)<1.24f &&
           position.x>=-16f && position.x<46.5f;
   fill=IsFill(source);
   // Sub-metre contact lights augment the stable grid. Give larger
   // footprints a longer blend. Real fixtures and their lenses never fade.
   fillEnd=dependent?Mathf.Clamp(23f+6f*light.range,28f,52f):0f;
   if(light.type==LightType.Point||light.type==LightType.Spot){
    float r=light.range;
    var low=Vector3.one*(-r);var high=Vector3.one*r;
    if(fixedSpot){
     for(int axis=0;axis<3;axis++){
      float dot=forward[axis];
      float across=sin*(float)Math.Sqrt(Math.Max(0,1-dot*dot));
      high[axis]=r*(dot>=cos?1f:Math.Max(0,dot*cos+across));
      low[axis]=-r*(-dot>=cos?1f:Math.Max(0,-dot*cos+across));
     }
    }
    spill=new Spill{c=position+(low+high)*.5f,h=(high-low)*.5f+Vector3.one*.2f};
    var direction151=light.transform.forward;
    var angle=light.type==LightType.Spot?light.spotAngle:0f;
    float half=angle>0&&angle<170?(angle*.5f+1f)*Mathf.Deg2Rad:0;
    spill.beam=new Portals151.Lamp(
     new System.Numerics.Vector3(position.x,position.y,position.z),
     new System.Numerics.Vector3(direction151.x,direction151.y,direction151.z),r+.20f,
     half>0?Mathf.Cos(half):0,Mathf.Sin(half));
   }
  }
  static float Fade(float distance2,float a,float b){
   if(distance2<=a*a)return 1f;
   if(distance2>=b*b)return 0f;
   float t=(distance2-a*a)/(b*b-a*a);
   return 1f-t*t*(3f-2f*t);
  }
  // Support of a range-limited spot along each inward plane normal.
  // Keep the entire cone whenever it might touch the viewport. The extra
  // margin also covers jitter near a frustum edge. No centre-only test.
  bool Outside(Plane[] planes){
   foreach(var plane in planes){
    var n=plane.normal;
    float d=n.x*position.x+n.y*position.y+n.z*position.z+plane.distance;
    if(d>=-.25f)continue;
    float t=n.x*forward.x+n.y*forward.y+n.z*forward.z;
    float reach=t>=cos?1f:Math.Max(0,t*cos+sin*(float)Math.Sqrt(Math.Max(0,1-t*t)));
    if(d+reach*radius<-.25f)return true;
   }
   return false;
  }
  void Mask(bool hide){
   if(hide==masked)return;
   if(hide){savedMask=light.cullingMask;light.cullingMask=0;}
   else if(light && light.cullingMask==0)light.cullingMask=savedMask;
   masked=hide;
  }
  public void Restore(){
   if(mains164&&Power164.Blackout)return;
   Mask(false);
   if(dim144){
    if(light)light.intensity=intensity*prior;
    dim144=false;
   }
   if(light && priorShadow==0f && uncut>0f){
    priorShadow=uncut;
    light.shadows=shadows;light.shadowStrength=strength*uncut;
   }
  }
  public void Tick(Vector3 eye,Plane[] planes,List<Lamp119> skipped,Subgrade132 under,int eyeSide,bool useSpill){
   if(mains164&&Power164.Blackout){
    if(light&&light.enabled){light.intensity=0;light.enabled=false;}
    if(!interrupted){interrupted=true;PowerRevision++;lens?.Show(false);if(club155)ClubPower155(0);}
    return;
   }
   // The map owns hundreds of lights. Do the early-out in managed
   // arithmetic before consulting any Unity object through IL2CPP.
   float dx=eye.x-position.x,dy=eye.y-position.y,dz=eye.z-position.z;
   float distance=dx*dx+dy*dy+dz*dz;
   // Static skylight from every window is already stored by Bounce129.
   // The extra near-field projection must have a shadow. Beyond its shadow
   // range an unshadowed cone would project through walls and ceilings.
   float local=window?Fade(distance,9f,15f):
    dependent?Fade(distance,fillEnd*.55f,fillEnd):1f;
   if(local<=0&&prior==0&&!masked&&!dim144)return;
   // Evaluate visibility before doing per-light native calls. Plane 4 is
   // the actual near plane, including oblique projections. Re-test on the
   // current view, never on a view cached before a turn.
   bool obscured=spill!=null&&((planes!=null&&spill.Outside(planes[4]))||(useSpill&&spill.hidden));
   if(!obscured&&planes!=null&&spill!=null){
    if(fixedSpot)obscured=Outside(planes);
    else foreach(var plane in planes)if(spill.Outside(plane)){obscured=true;break;}
    if(!obscured&&useSpill)obscured=spill.OutsideOpenings(planes);
   }
   // Even unshadowed return lights must pass through one of the
   // seven basement mouths. Test the complete sphere, never the bulb.
   if(!obscured&&lampSide*eyeSide<0&&Subgrade132.HiddenLamp(eye,position,radius,planes)&&
      light&&light.range<=radius)obscured=true;
   if(obscured&&masked&&!window&&priorShadow<=0&&!dim144&&!club155&&lens==null&&!dependent&&!interrupted){
    uncut=shadows==LightShadows.None?0:chemical?Fade(distance,4f,7f):passage?Fade(distance,14f,23f):Fade(distance,ShadowStart,ShadowEnd);
    skipped.Add(this);
    return;
   }
   // The mask excludes direct rendering only. Lens, parent, reflected
   // irradiance and light controls retain their real electrical state.
   bool cut=!light||(!dependent&&!dim144&&prior>0f&&(!light.isActiveAndEnabled||light.intensity<=0f));
   if(cut!=interrupted){interrupted=cut;PowerRevision++;}
   if(cut){if(club155)ClubPower155(0);Mask(false);lens?.Show(false);return;}
   float value=fill&&Bounce129.Bypass?0f:local;
   if(dependent&&value>0f){
    value*=RelativePower(owner,ownerPower,ownerRange);
    if(value>0f){
     var tint=owner.color;
     if(tint!=lastTint){light.color=tint==ownerTint?fillTint:tint;lastTint=tint;}
    }
   }
   // The entrance test includes all seven open shafts and a padded
   // receiver box over the slab. Retain the light if there is any doubt.
   bool hiddenWindow=false;
   if(window144 && under.Active && value>0f){
    var half=new Vector3(radius+.15f,(position.y+radius+.3f)*.5f,radius+.15f);
    under.Test(ref spill144,new Vector3(position.x,half.y-.1f,position.z),half);
    hiddenWindow=spill144.hidden;
   }
   if(value!=prior || hiddenWindow!=dim144){
    // The primary circuit is independent of the contact-light blend.
    if(prior<0f||(prior>0f)!=(value>0f))light.enabled=value>0;
    light.intensity=hiddenWindow?0f:intensity*value;
    prior=value;dim144=hiddenWindow;
   }
   if(club155)ClubPower155(value>0?RelativePower(light,intensity,radius):0);
   if(lens!=null)lens.Show(value>0f&&light.isActiveAndEnabled&&light.intensity>0f);
   obscured&=value>0;
   if(shadows==LightShadows.None){
    Mask(obscured);
    if(obscured)skipped.Add(this);
    return;
   }
   // A shadowed point renders six faces. Only nearby tubes need them.
   float shade=window?(value>0f?1f:0f):chemical?Fade(distance,4f,7f):passage?Fade(distance,14f,23f):Fade(distance,ShadowStart,ShadowEnd);
   // Exclude the direct term together with its shadow. Keep source power,
   // linked fills and the indirect transport independent of the viewpoint.
   // The fallback stays visible if any part of the footprint is in view.
   // Fixed sample rays cannot establish invisibility through a narrow opening.
   Mask(obscured);
   if(obscured || hiddenWindow){
    uncut=shade;skipped.Add(this);shade=0f;
   }
   if(shade!=priorShadow){
    if(priorShadow<0f||(priorShadow>0f)!=(shade>0f))light.shadows=shade>0?shadows:LightShadows.None;
    light.shadowStrength=strength*shade;priorShadow=shade;
   }
  }
 }
 readonly Bounce129 bounce=new Bounce129();
 readonly Light landingSky,entrySky;
 public void Dispose(){
  Restore142();
  Shader.SetGlobalVector(Club155,Vector4.zero);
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
 static void Transmit(Light aperture,float value,Plane[] planes){
  if(!aperture)return;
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
  var at=p-Vector3.up*drop;
  bool porch=key.name.StartsWith("Passage120 Yard YardPorch_",StringComparison.Ordinal);
  if(porch){
   // The bounce belongs to the illuminated threshold. Under a flush fitting,
   // a point directly below the lens has almost no clearance from the wall.
   // The rear garage faces the other way. Never cross a nearby obstacle.
   var outward=key.name.EndsWith("_200",StringComparison.Ordinal)?Vector3.forward:Vector3.back;
   float shift=key.transform.forward.z<-.1f?.48f:.28f;
   if(!Physics.Raycast(at,outward,shift,DirectMask,QueryTriggerInteraction.Ignore))
    at+=outward*shift;
  }
  go.transform.position=at;
  var fill=go.AddComponent<Light>();
  fill.type=LightType.Point;
  fill.color=porch?Color.Lerp(key.color,Color.white,.20f):Color.Lerp(key.color,new Color(1f,.875f,.742f),.34f);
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
  // The legacy realtime boxes brighten diffuse surfaces in Factory Day.
  // Setting the loading bay probe intensity to zero left the box visible.
  // Limit this to the two legacy sets on this map. Keep authored cubemaps.
  int retired=0;
  foreach(var probe in root.GetComponentsInChildren<ReflectionProbe>(true)){
   if(probe.mode!=UnityEngine.Rendering.ReflectionProbeMode.Realtime||!probe.enabled)continue;
   switch(probe.name){
    case "27 · local":case "46 · b:27":case "46 · r:07":
    case "46 · s:11":case "46 · s:13":case "46 · s:18":
     probe.enabled=false;retired++;break;
   }
  }
  PassageClimate.Log.LogInfo("Passage daylight: retired legacy reflection volumes="+retired);
  Physics.SyncTransforms();
  var direct=new List<Light>();
  int count=0,yard=0;
  var secondary=new List<(Light fill,Light key)>();
  void Register(Light l){
   Light owner=null;
   if(IsFill(l)||l.name.EndsWith(" Base",StringComparison.Ordinal)){
    var p=l.transform.parent;
    if(p&&!p.TryGetComponent<Light>(out owner)&&p.name.StartsWith("Plafond119 ",StringComparison.Ordinal))
     foreach(var other in p.GetComponentsInChildren<Light>(true))
      if(other.type==LightType.Spot&&other.name.EndsWith(" MainSpot",StringComparison.Ordinal)){owner=other;break;}
   }
   if(owner)secondary.Add((l,owner));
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
      // Pick out the staggered work stations and the ends of the side hall.
      // Reuse switched ceiling lights so a blackout still cuts every pool.
      if(l.name.StartsWith("Passage120 2:01 service ",StringComparison.Ordinal)||
         l.name.StartsWith("Passage120 2:02 service ",StringComparison.Ordinal)){
       l.intensity*=1.44f;
       l.spotAngle=Mathf.Min(148f,l.spotAngle+13f);
      }
      if(l.name=="2:33-19")l.intensity*=1.17f;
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
  // Capture calibrated parent intensity even if a fill came first.
  foreach(var pair in secondary)controlled119.Add(new Lamp119(pair.fill,pair.key));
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
  if(landingSky&&landingSky.intensity>0&&!landingSky.enabled)landingSky.enabled=true;
  if(entrySky&&entrySky.intensity>0&&!entrySky.enabled)entrySky.enabled=true;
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
   GeometryUtility.CalculateFrustumPlanes(eye,planes142);
   for(int i=0;i<6;i++)view142[i]=planes142[i];
   frustum=view142;
  }
  bool deep=frustum!=null&&eye.nearClipPlane<=.45f&&Subgrade132.Sheltered(position);
  under144.Select(position,deep,false);
  int eyeSide=frustum==null?0:Subgrade132.EyeSide(position);
  bool useSpill=frustum!=null&&Sight!=null&&Sight.Covers(eye,position);
  foreach(var controlled in controlled119)controlled.Tick(position,frustum,culled142,under144,eyeSide,useSpill);
  bounce.Sync();
  float daylight=Bounce129.Bypass?0f:Bounce129.Beam;
  Transmit(landingSky,2.38f*daylight,frustum);
  Transmit(entrySky,2.38f*daylight*bounce.StreetOpening,frustum);
 }
}

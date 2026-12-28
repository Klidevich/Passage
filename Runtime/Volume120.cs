using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Use the client's existing deferred light renderer. Creating another one
// would clear its shared list and install a second camera command buffer.
internal static class Volume120 {
 sealed class Spot {
  internal Vector3 position;
  internal Light source;
  internal VolumetricLight effect;
  internal bool refused,work,cellar,boiler;
 }
 static readonly List<Spot> spots=new List<Spot>();
 static readonly Plane[] planes=new Plane[6];
 static GameObject owner;
 static Camera drawing;
 static int handle=-1,ready,active,rendered,errors;
 static string state="idle";
 internal static bool Bypass {get;set;}
 internal static string Status=>$"Volume120 {state} bypass={Bypass} candidates={spots.Count} initialized={ready} active={active} frames={rendered} errors={errors}";
 internal static string Install(GameObject root){
  Clear();
  if(!root || !string.Equals(root.scene.name,"passazh",StringComparison.OrdinalIgnoreCase))return Status;
  owner=root;handle=root.scene.handle;
  foreach(var l in root.GetComponentsInChildren<Light>(true)){
   if(l.gameObject.scene.handle!=handle || l.type!=LightType.Spot ||
      l.shadows==LightShadows.None || l.GetComponent<VolumetricLight>())continue;
   string id=l.name;
   bool main=(id.StartsWith("Passage119 ",StringComparison.Ordinal)||id.StartsWith("Passage120 ",StringComparison.Ordinal)) &&
              id.EndsWith(" MainSpot",StringComparison.Ordinal);
   // Only the surgical lamp gets a short shaft. Keep all other cellar
   // emergency fixtures out of the volumetric renderer.
   bool work=id.StartsWith("Passage120 Emergency ",StringComparison.Ordinal)
       && (l.transform.position-new Vector3(-21.26f,-.327f,5.79f)).sqrMagnitude<.01f;
   // A single pendant over the boiler aisle. Its siblings also illuminate
   // the tanks, but overlapping volumes would wash out their silhouettes.
   bool boiler=id=="Passage120 Yard HallLight_1";
   if(!work && !main && !boiler && !(l.transform.Find("Светильник") &&
      (id.StartsWith("b:",StringComparison.Ordinal)||id.StartsWith("1:",StringComparison.Ordinal)||id.StartsWith("2:",StringComparison.Ordinal))))continue;
   var room=FixturePlan130.Room(id);
   spots.Add(new Spot{source=l,position=l.transform.position,work=work,boiler=boiler,
     cellar=l.transform.position.y<0f || (room!=null && room[0]=='b')});
  }
  state="waiting";
  // District93 registers later in sceneLoaded. Append our handler after
  // that registration, so the lamp is already faded for this frame.
  Camera.onPreCull+=Arm;
  Camera.onPostRender+=End;
  SceneManager.sceneUnloaded+=Unloaded;
  return Status;
 }
 static void Arm(Camera _){Camera.onPreCull-=Arm;Camera.onPreCull+=Begin;}
 static void Unloaded(Scene scene){if(scene.handle==handle)Clear();}
 static void End(Camera cam){
  if(drawing!=cam)return;
  Suspend();
 }
 static void Suspend(){
  drawing=null;
  // EFT's native OnDisable clears this spot's command buffer and removes
  // only our component from the shared list. No change to the actual Light.
  foreach(var spot in spots)if(spot.effect && spot.effect.enabled){
   spot.effect.NeedToPrerender=false;
   spot.effect.enabled=false;
  }
 }
 static void Begin(Camera cam){
  if(drawing)Suspend();
  if(!owner){Clear();return;}
  if(!cam || cam.cameraType!=CameraType.Game || cam.orthographic || cam!=Camera.main)return;
  active=0;
  if(Bypass || !PassageClimate.Ready93 || SceneManager.GetActiveScene().handle!=handle){
   state=Bypass?"bypassed":"waiting";return;
  }
  var renderer=cam.GetComponent<VolumetricLightRenderer>();
  if(!renderer || !renderer.isActiveAndEnabled || !renderer.IsOn || renderer.IsOptic){
   state="renderer-off";return;
  }
  var mat=VolumetricLightRenderer.GetLightMaterial();
  if(!mat || !mat.shader || !mat.shader.isSupported || !VolumetricLightRenderer.GetSpotLightMesh()){
   state="resources-unavailable";return;
  }
  drawing=cam;
  var eye=cam.transform.position;
  GeometryUtility.CalculateFrustumPlanes(cam,planes);
  state="native";
  foreach(var spot in spots){
   Vector3 p=spot.position;
   float d2=(p-eye).sqrMagnitude;
   if(d2>=196f)continue;
   var l=spot.source;
   // Light cones on the other floors used to be queued even in the middle
   // of the underground corridor. Preserve cross-floor views at all stairs.
   // Between the upper floor and the basement there are two slabs.
   // Preserve the single-floor views into the stairwell from either end.
   // Some cellar wall fittings sit a few cm above zero at a stair head.
   if(spot.cellar){
    if(eye.y>4.2f)continue;
    if(eye.y>.74f && !ShadowCells131.Shaft(eye,3f,3f) &&
       !ShadowCells131.Shaft(p,1f,1f))continue;
   }else if(eye.y<-.3f && p.y>0 &&
      (p.y>4.2f || (!ShadowCells131.Shaft(eye,0,0) && !ShadowCells131.Shaft(p,1f,1f))))continue;
   if(spot.refused || !l || !l.enabled || !l.gameObject.activeInHierarchy ||
      l.gameObject.scene.handle!=handle || l.shadows==LightShadows.None ||
      l.intensity<.001f || l.shadowStrength<=.001f)continue;
   float extent=l.range/Mathf.Max(.01f,Mathf.Cos((l.spotAngle+1f)*.5f*Mathf.Deg2Rad));
   if(!GeometryUtility.TestPlanesAABB(planes,new Bounds(p,Vector3.one*(2f*extent))))continue;
   try {
    var v=spot.effect;
    if(!v){
     if(l.GetComponent<VolumetricLight>()){spot.refused=true;continue;}
     v=spot.effect=l.gameObject.AddComponent<VolumetricLight>();
     if(!v || !v.VolumetricMaterial || v.Light!=l){
      spot.refused=true;errors++;Release(spot);continue;
     }
     v.SampleCount=8;v.ExtinctionCoef=.01f;v.MieG=.1f;
     v.HeightFog=false;v.Noise=false;
     v.SetDefaultLightValues();v.SetDynamicLightValues();
     ready++;
    }
    // Lighthouse-style homogeneous scattering fades with the shadow.
    // SetDefaultValues uploads the material parameters cached in Awake.
    float scattering=.082f*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(64f,196f,d2)));
    if(spot.work)scattering*=.45f;
    if(spot.boiler)scattering*=.34f;
    if(v.ScatteringCoef!=scattering){v.ScatteringCoef=scattering;v.SetDefaultValues();}
    if(!v.enabled)v.enabled=true;
    v.CheckIntensity();
    if(v.NeedToPrerender && renderer.Lights.Contains(v))active++;
   }catch(Exception e){
    errors++;spot.refused=true;Release(spot);
    Debug.LogWarning("Volume120 disabled for "+l.name+" "+e.Message);
   }
  }
  if(active>0)rendered++;
 }
 static void Release(Spot spot){
  var v=spot.effect;spot.effect=null;
  if(!v)return;
  v.enabled=false;
  if(v.Light)v.ClearCommandBuffer();
  UnityEngine.Object.Destroy(v);
 }
 internal static void Clear(){
  Camera.onPreCull-=Arm;Camera.onPreCull-=Begin;Camera.onPostRender-=End;
  SceneManager.sceneUnloaded-=Unloaded;
  foreach(var s in spots)Release(s);
  spots.Clear();drawing=null;owner=null;handle=-1;
  state="idle";active=ready=errors=rendered=0;Bypass=false;
 }
}

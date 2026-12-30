using System;
using System.Collections.Generic;
using RenderStackStructure.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using NativeSpot = RenderStackStructure.VolumetricsStructure.VolumetricLight;
using VolumeFeature = RenderStackStructure.VolumetricsStructure.VolumetricLighting;
using GameSettings = Comfort.Common.Singleton<EFT.Settings.SettingsManager>;

// The map owns only the spot components it adds. RenderStack owns registration,
// quality, dynamic light data, camera buffers and all draw calls.
internal static class Volume120 {
 sealed class Spot {
  internal Vector3 position;
  internal Light source;
  internal NativeSpot effect;
  internal bool refused,work,cellar,boiler,live;
  internal float scattering;
 }
 static readonly List<Spot> spots=new List<Spot>();
 // Use a native array so the fill overload writes all six planes in place.
 static readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Plane> planes=new(6);
 static GameObject owner;
 static Scene map;
 static int ready,active,errors,lastFrame=-1;
 static string state="idle";
 internal static bool Bypass {get;set;}
 internal static string Status=>$"Volume120 {state} bypass={Bypass} candidates={spots.Count} initialized={ready} active={active} errors={errors}";

 internal static string Install(GameObject root){
  Clear();
  if(!root || !string.Equals(root.scene.name,"passazh",StringComparison.OrdinalIgnoreCase))return Status;
  owner=root;map=root.scene;
  foreach(var l in root.GetComponentsInChildren<Light>(true)){
   if(l.gameObject.scene!=map || l.type!=LightType.Spot ||
      l.shadows==LightShadows.None || l.GetComponent<NativeSpot>() || l.GetComponent<global::VolumetricLight>())continue;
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
  return Status;
 }

 static void Hide(Spot spot){
  if(!spot.live)return;
  spot.live=false;
  if(spot.effect)spot.effect.enabled=false;
 }

 static void Suspend(string reason){
  if(active>0)foreach(var spot in spots)Hide(spot);
  active=0;
  state=reason;
 }

 // Called from the map's existing main-camera pass, after District93 and
 // Rect120 have resolved each lamp's visibility, switch and shadow state.
 internal static void Tick(Camera cam){
  if(!owner || !cam || spots.Count==0 || lastFrame==Time.frameCount)return;
  lastFrame=Time.frameCount;
  if(Bypass || !PassageClimate.Ready93){Suspend(Bypass?"bypassed":"waiting-world");return;}
  if(SceneManager.GetActiveScene()!=map){
   var world=Comfort.Common.Singleton<EFT.GameWorld>.Instantiated?Comfort.Common.Singleton<EFT.GameWorld>.Instance:null;
   if(!world || !PassageTime.Here(world.LocationId)){Suspend("waiting-scene");return;}
  }

  // This is the game's live setting, including the Off preset. Do not enable
  // a disabled feature or manufacture a renderer for a different profile.
        if(!RenderStackInstance.IsInitialized){Suspend("waiting-stack");return;}
        try {
            // During a settings change the requested quality can switch off before
            // the active camera feature does. Either off switch vetoes a shaft.
            if(GameSettings.Instantiated &&
                GameSettings.Instance?.Graphics?.Settings?.VolumetricLight?.Value==EFT.Settings.Graphics.ESSRMode.Off){
                Suspend("off-settings");return;
            }
            var host=NativeSpot.Host;
            if(host==null || !host.IsEnabled){Suspend(host==null?"waiting-stack":"off");return;}
            var feature=host.TryCast<VolumeFeature>();
            if(feature==null || feature.Storage==null){Suspend("waiting-storage");return;}
        }catch(Exception e){
            if(state!="stack-unavailable"){
                errors++;
                Debug.LogWarning("Volume120 unavailable: "+e.Message);
            }
            Suspend("stack-unavailable");return;
        }

  var eye=cam.transform.position;
  GeometryUtility.CalculateFrustumPlanes(cam,planes);
  state="native";active=0;
  foreach(var spot in spots){
   if(spot.refused)continue;
   var d2=(spot.position-eye).sqrMagnitude;
   try {
    if(d2>=196f || !Visible(spot,eye)){Hide(spot);continue;}
    float scattering=.082f*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(64f,196f,d2)));
    if(spot.work)scattering*=.45f;
    if(spot.boiler)scattering*=.34f;
    if(scattering<=0f){Hide(spot);continue;}
    Show(spot,scattering);
    if(spot.live)active++;
   }catch(Exception e){
    errors++;spot.refused=true;Release(spot);
    Debug.LogWarning("Volume120 disabled for "+(spot.source?spot.source.name:"removed lamp")+" "+e.Message);
   }
  }
 }

 static bool Visible(Spot spot,Vector3 eye){
  var p=spot.position;
  var l=spot.source;
  // Light cones on the other floors used to be queued even in the middle
  // of the underground corridor. Preserve cross-floor views at all stairs.
  // Between the upper floor and the basement there are two slabs.
  // Preserve the single-floor views into the stairwell from either end.
  // Some cellar wall fittings sit a few cm above zero at a stair head.
  if(spot.cellar){
   if(eye.y>4.2f)return false;
   if(eye.y>.74f && !ShadowCells131.Shaft(eye,3f,3f) &&
      !ShadowCells131.Shaft(p,1f,1f))return false;
  }else if(eye.y<-.3f && p.y>0 &&
     (p.y>4.2f || (!ShadowCells131.Shaft(eye,0,0) && !ShadowCells131.Shaft(p,1f,1f))))return false;
  if(!l || !l.enabled || !l.gameObject.activeInHierarchy ||
     l.gameObject.scene!=map || l.shadows==LightShadows.None ||
     l.intensity<.001f || l.shadowStrength<=.001f)return false;
  float extent=l.range/Mathf.Max(.01f,Mathf.Cos((l.spotAngle+1f)*.5f*Mathf.Deg2Rad));
  return GeometryUtility.TestPlanesAABB(planes,new Bounds(p,Vector3.one*(2f*extent)));
 }

 static void Show(Spot spot,float scattering){
  var v=spot.effect;
  if(!v){
   var light=spot.source;
   if(light.GetComponent<NativeSpot>()){spot.refused=true;return;}
   v=spot.effect=light.gameObject.AddComponent<NativeSpot>();
   // AddComponent on an active fixture may already have run OnEnable.
   // Rebind after setting the source and all static light parameters.
   v.enabled=false;
   v._light=light;
   v._sampleCount=8;
   v._extinctionCoef=.01f;
   v._mieG=.1f;
   v._heightFog=false;
   v._noise=false;
   ready++;
  }
  bool changed=spot.scattering!=scattering;
  if(changed)v._scatteringCoef=spot.scattering=scattering;
  if(!v.enabled)v.enabled=true;
  else if(changed)v.Refresh();
  v.CheckIntensity();
  spot.live=v.enabled;
 }

 static void Release(Spot spot){
  var v=spot.effect;spot.effect=null;spot.live=false;
  if(!v)return;
  v.enabled=false;
  UnityEngine.Object.Destroy(v);
 }

 internal static void Clear(){
  foreach(var s in spots)Release(s);
  spots.Clear();owner=null;map=default;
  state="idle";active=ready=errors=0;lastFrame=-1;Bypass=false;
 }
}

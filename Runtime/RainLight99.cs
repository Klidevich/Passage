using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// One map-owned sun. Nothing is installed on UI cameras or on other levels.
[DefaultExecutionOrder(31700)]
public sealed class RainLight99:MonoBehaviour {
    public RainLight99(System.IntPtr pointer) : base(pointer) { }
 public static int Probe;
 Light sun;
 readonly PassageDynamicSky dynamicSky=new PassageDynamicSky();
 float lookup;
 int actorFrame=-1;
 readonly Loot130 loot=new Loot130();
 readonly RaidActors127 actors=new RaidActors127();
 bool inventoryLogged;
 readonly Dictionary<Renderer,LightProbeUsage> preview=new Dictionary<Renderer,LightProbeUsage>();
 readonly Il2CppSystem.Collections.Generic.List<Renderer> portraitParts=new();
 Transform menuRoot;
 int portraitFrame;
 bool configured;
 static readonly Quaternion Day=FixedSky100.Rotation;
 static readonly Color Warm=new Color(1f,.796f,.600f,1f);
 void OnEnable(){
  // The scene can already supply baked probes while the level is being built.
  Camera.onPreCull+=(beforeCull??=(Camera.CameraCallback)Begin);
  foreach(var cam in Camera.allCameras)if(IsPortrait(cam))ProtectPreview(cam);
 }
 public void Setup(){
  actors.Setup(gameObject);
  // District93 and the fixtures own local ranges and occlusion.
  configured=true;
 }
 static bool IsPortrait(Camera cam){
  return cam && cam.cullingMask==(1<<19) &&
   (cam.name.StartsWith("Camera_timehascome",System.StringComparison.Ordinal)
    || cam.name.StartsWith("Camera_inventory",System.StringComparison.Ordinal));
 }
 void ProtectPreview(Camera cam){
  // The deployment model sits outside the probe volume. Check only its UI
  // hierarchy before each draw, including new equipment and re-enabled parts.
  portraitFrame=Time.frameCount;
  bool inventory=cam.name.StartsWith("Camera_inventory",System.StringComparison.Ordinal);
  string expected=inventory?"Common UI":"Menu UI";
  if(menuRoot && menuRoot.name!=expected)RestorePreview();
  if(!menuRoot){
   var root=cam.transform.root;
   if(root.name==expected)menuRoot=root;
   else{
    // Some UI setups keep the preview camera on a separate persistent root.
    foreach(var part in Object.FindObjectsOfType<SkinnedMeshRenderer>()){
     if(!part || part.gameObject.layer!=19 || part.transform.root.name!=expected)continue;
     menuRoot=part.transform.root;break;
    }
    if(!menuRoot)return;
   }
  }
  menuRoot.GetComponentsInChildren<Renderer>(false,portraitParts);
  foreach(var r in portraitParts){
    if(!r || r.gameObject.layer!=19 || (!r.TryCast<SkinnedMeshRenderer>() && !r.TryCast<MeshRenderer>()))continue;
   if(r.lightProbeUsage==LightProbeUsage.Off)continue;
   if(!preview.ContainsKey(r))preview.Add(r,r.lightProbeUsage);
   r.lightProbeUsage=LightProbeUsage.Off;
  }
  portraitParts.Clear();
  if(inventory&&!inventoryLogged&&preview.Count>0){
   Debug.Log("P126 inventory preview probes off="+preview.Count);
   inventoryLogged=true;
  }
 }
 void RestorePreview(){
  foreach(var item in preview)if(item.Key && item.Key.lightProbeUsage==LightProbeUsage.Off)item.Key.lightProbeUsage=item.Value;
  preview.Clear();menuRoot=null;
 }
 void LateUpdate(){
  // Raid readiness and closure of the deployment screen are independent.
  if((menuRoot || preview.Count>0) && Time.frameCount-portraitFrame>1)RestorePreview();
  if(!configured)return;
  if(!PassageClimate.Ready93)PassageClimate.PrepareDay(gameObject.scene);
  if(!PassageClimate.Ready93)return;
  ApplyDay();
 }
 Camera.CameraCallback beforeCull;
 void Begin(Camera cam){
  if(IsPortrait(cam)){ProtectPreview(cam);return;}
  if(!configured || !PassageClimate.Ready93 || !cam || cam.cameraType!=CameraType.Game)return;
  if(cam.orthographic||cam!=Camera.main)return;
  ApplyDay();
 }
 // Sample the active light set after the district and fixture tick for this camera.
 internal void UpdateActor(Camera cam){
  if(!configured || !PassageClimate.Ready93 || actorFrame==Time.frameCount ||
     !Comfort.Common.Singleton<EFT.GameWorld>.Instantiated)return;
  actorFrame=Time.frameCount;
  if(!cam||cam.orthographic){actors.Restore();return;}
  if(Probe==127)actors.Restore();
  else actors.Update(Comfort.Common.Singleton<EFT.GameWorld>.Instance,cam);
  loot.Tick();
 }
 void ApplyDay(){
  if(!gameObject.scene.isLoaded || !PassageClimate.attached)return;
  PassageClimate.Dry101();
  if(!sun){
   // The weather rig may finish creating its light between two fallback scans.
   var sky=TOD_Sky.Instance;
   var lightTransform=sky && sky.Components ? sky.Components.LightTransform : null;
   if(lightTransform && lightTransform.gameObject.scene==gameObject.scene &&
      lightTransform.TryGetComponent<Light>(out var main) && main.type==LightType.Directional)
    sun=main;
   if(!sun && Time.unscaledTime>=lookup){
    lookup=Time.unscaledTime+1f;
    dynamicSky.Release();
    sun=dynamicSky.Bind(gameObject.scene);
    if(!sun)foreach(var l in Object.FindObjectsOfType<Light>()){
     if(!l || l.gameObject.scene!=gameObject.scene || l.type!=LightType.Directional || l.name!="Light" || l.transform.root.name!="SDK_Weather")continue;
     sun=l;break;
    }
   }
   if(sun)Debug.Log("Passage100: Factory day lighting active frame="+Time.frameCount);
  }
  if(!sun)return;
  if(dynamicSky.Bound && !dynamicSky.Aligned(sun)){
   if(dynamicSky.Factory){sun=null;dynamicSky.Release();}
   return;
  }
  if(dynamicSky.Factory){
   // The native renderer owns the sun rotation, intensity, ambient harmonics
   // and reflections. Keep the map layers and its separate shadow geometry.
   if(SceneManager.GetActiveScene()==gameObject.scene && RenderSettings.sun!=sun)
    RenderSettings.sun=sun;
   if(sun.cullingMask!=-36176105)sun.cullingMask=-36176105;
   Bounce129.Daylight(sun.isActiveAndEnabled?sun.intensity:0f);
   Shader.SetGlobalVector("_CloudLight98",-sun.transform.forward);
   return;
  }
  // Do not fight the raid camera's live 60 m shadow distance every frame.
  if(!dynamicSky.Bound && SceneManager.GetActiveScene()==gameObject.scene){
   if(RenderSettings.ambientMode!=AmbientMode.Flat)RenderSettings.ambientMode=AmbientMode.Flat;
   RenderSettings.ambientLight=new Color(.288f,.315f,.35f);
   RenderSettings.ambientIntensity=.6f;
   RenderSettings.reflectionIntensity=0;
  }
  if(!dynamicSky.Bound)FixedSky100.Align(TOD_Sky.Instance);
  sun.transform.rotation=Day;
  sun.color=Warm;
  sun.cullingMask=-36176105;
  // Only the isolated review observer sets a nonzero probe.
  sun.shadows=Probe==6?LightShadows.Hard:Probe==7?LightShadows.None:LightShadows.Soft;
  sun.shadowResolution=LightShadowResolution.VeryHigh;
  // Keep the solar projection fixed. A small depth offset limits self
  // shadowing on flat paving without moving wall silhouettes sideways.
  sun.shadowBias=.095f;sun.shadowNormalBias=0;sun.shadowNearPlane=.2f;
  sun.shadowStrength=.97f;
  sun.intensity=Probe==2?0f:Probe==1?.226f:1.2f;
  Bounce129.Daylight(sun.isActiveAndEnabled?sun.intensity:0f);
  Shader.SetGlobalVector("_CloudLight98",-(Day*Vector3.forward));
 }
 void OnDisable(){
  dynamicSky.Release();
  sun=null;
  if(beforeCull!=null)Camera.onPreCull-=beforeCull;
  loot.Restore();
  actors.Restore();
  RestorePreview();
 }
 void OnDestroy(){
  Probe=0;
 }
}

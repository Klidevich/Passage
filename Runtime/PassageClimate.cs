using System;
using EFT;
using EFT.Weather;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only the weather instance owned by this map may use this preset.
internal static class PassageClimate {
 internal static BepInEx.Logging.ManualLogSource Log;
 internal static bool attached;
 internal static bool factoryDay;
 static bool observed;
 static int skipped;
 internal static void Awake(Harmony h, BepInEx.Logging.ManualLogSource log){
   Log=log;
   // Optional. Harmony's name fallback enumerates every type in unrelated
   // interop assemblies when Waypoints isn't installed.
   Type type = null;
   foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
    type = assembly.GetType("DrakiaXYZ.Waypoints.Patches.DoorLinkPatch", false);
    if (type != null) break;
   }
   if(type==null)return;
   var check=AccessTools.Method(type,"IsValidDoor",new[]{typeof(EFT.Interactive.Door),typeof(AICoversData)});
   if(check==null || check.ReturnType!=typeof(bool))return;
   h.Patch(check,prefix:new HarmonyMethod(typeof(PassageClimate),nameof(FilterDoor)));
   log.LogInfo("Waypoints door guard enabled for passazh without a voxel grid");
 }
 static bool FilterDoor(EFT.Interactive.Door __0,AICoversData __1,ref bool __result){
   if(!__0||!string.Equals(__0.gameObject.scene.name,"passazh",StringComparison.OrdinalIgnoreCase))return true;
   if(__1!=null && __1.Voxels!=null && __1.VoxelesArray?.TryCast<Il2CppSystem.Array>()?.Length>0)return true;
   if(++skipped==1)Log.LogInfo("Passazh has no AI cells. Skipping Waypoints door links only for this scene.");
   __result=false;
   return false;
 }
 static IWeatherController owner;
 static IWeatherDebug original, local;
 static bool started, initialized;
 internal static bool Ready93=>started&&attached;
 static float reportAt;

 // In 48982 the weather singleton exposes an interface. The builtin and RenderStack
 // controllers have different implementations. Keep references local to this scene.
 static IRainController rain101;
 static float priorFilm101, priorWater101, priorIntensity101;
 static MonoBehaviour weather101;
 static WetRenderer surface101;

 static void ReleaseDry101(){
   if(weather101){
     if(weather101 is WeatherControllerMono mono)mono.MinLyingWater=priorWater101;
     else if(weather101 is WeatherControllerRs rs)rs._minLyingWater=priorWater101;
     if(rain101!=null && rain101.Wetting!=priorFilm101){
       var curve=owner?.WeatherCurve;
       rain101.SetWetting(priorFilm101,curve?.Fog??0f,curve?.Wind??Vector2.zero,curve?.CurrentNormalizedTimeValue??0f);
     }
   }
   if(surface101)surface101.Intensity=priorIntensity101;
   weather101=null;rain101=null;surface101=null;
 }
 internal static void Dry101(){
   if(!Ready93||owner==null||owner.Pointer!=WeatherController.Instance?.Pointer)return;
   var mono=owner.TryCast<WeatherControllerMono>();
   var rs=mono?null:owner.TryCast<WeatherControllerRs>();
   MonoBehaviour controller=mono?(MonoBehaviour)mono:rs;
   if(!controller||controller.gameObject.scene!=SceneManager.GetActiveScene())return;
   var rc=owner.RainController;
   if(rc==null)return;
   if(weather101!=controller||rain101?.Pointer!=rc.Pointer){
     if(!ReferenceEquals(weather101,null))ReleaseDry101();
     weather101=controller;rain101=rc;
     surface101=mono?mono.GetComponentInChildren<WetRenderer>(true):null;
     priorFilm101=rc.Wetting;
     priorWater101=mono?mono.MinLyingWater:rs._minLyingWater;
     priorIntensity101=surface101?surface101.Intensity:0f;
     Log.LogInfo($"[Passage101] dry start film={priorFilm101} water={priorWater101} renderer={priorIntensity101}");
   }
   if(mono)mono.MinLyingWater=0f;
   else rs._minLyingWater=0f;
   if(rc.Wetting!=0f)rc.SetWetting(0f,.016f,Vector2.zero,owner.WeatherCurve?.CurrentNormalizedTimeValue??0f);
   if(surface101)surface101.Intensity=0f;
 }

 static RenderStackStructure.CloudsStructure.CloudSystem.CloudLayer.CloudLayer layer98;
 static float origExposure98;
 static void Restore98(){
   if(layer98!=null && layer98.LayerA!=null)layer98.LayerA.Exposure=origExposure98;
   layer98=null;
 }
 static void Sky98(IWeatherController w){
   if(!Ready93||w.CloudController==null)return;
   var builtin=w.CloudController.TryCast<CloudController>();
   if(builtin&&!builtin.IsInitialized)return;
   var s=w.CloudController.Settings;
   if(s==null||s.LayerA==null)return;
   if(layer98?.Pointer!=s.Pointer){
     Restore98();layer98=s;
     origExposure98=s.LayerA.Exposure;
     Log.LogInfo("[Passage98] native cloud map EV="+origExposure98+" shadow="+s.ShadowMultiplier);
   }
   s.LayerA.Exposure=Mathf.Min(origExposure98,-.38f);
 }
 internal static bool Here(IWeatherController w){
   var host=w?.TryCast<MonoBehaviour>();
   if(!host||!host.gameObject.scene.IsValid())return false;
   return PassageTime.Here(host.gameObject.scene.name)
      || (attached && w.Pointer==WeatherController.Instance?.Pointer && SceneManager.GetSceneByName("passazh").isLoaded);
 }
 static void RestoreWeather(){
   var host=owner?.TryCast<MonoBehaviour>();
   if(host && local!=null && owner.WeatherDebug?.Pointer==local.Pointer){
     var mono=owner.TryCast<WeatherControllerMono>();
     if(mono)mono._weatherDebug=original.TryCast<WeatherDebug>();
     else {
       var rs=owner.TryCast<WeatherControllerRs>();
       if(rs)rs._weatherDebug=original.TryCast<EmptyWeatherDebugController>();
     }
   }
   local=null;original=null;owner=null;
 }
 internal static void Apply(IWeatherController w) {
   if(!Here(w) || w.WeatherDebug==null) return;
   if(owner?.Pointer!=w.Pointer||local==null||w.WeatherDebug.Pointer!=local.Pointer) {
     if(!ReferenceEquals(weather101,null))ReleaseDry101();
     Restore98();
     RestoreWeather();
     var mono=w.TryCast<WeatherControllerMono>();
     var rs=mono?null:w.TryCast<WeatherControllerRs>();
     if(!mono&&!rs)return;
     original=w.WeatherDebug;
     owner=w;
     if(mono) {
       var debug=new WeatherDebug().Clone(mono._weatherDebug);
       debug.TopWindDirection=new Vector2(0f,.15f);
       debug.Temperature=9f;
       mono._weatherDebug=debug;
       local=debug;
     } else {
       var debug=new EmptyWeatherDebugController(EWindDirection.North,.15f);
       debug.CopyParams(rs._weatherDebug);
       debug.TopWindDirection=new Vector2(0f,.15f);
       debug.Temperature=9f;
       debug.Cloudiness=-.2f;
       rs._weatherDebug=debug;
       local=debug;
     }
   }
   local.CloudDensity=-.2f;
   if(!factoryDay)Sky98(w);
   local.WindMagnitude=.15f;
   local.WindDirection=EWindDirection.North;
   local.Rain=0f;
   local.Fog=.016f;
   local.LightningThunderProbability=0;
   local.Enabled=true;
 }

 internal static void PrepareDay(Scene scene) {
  if(started||!attached||!scene.isLoaded)return;
  var w=WeatherController.Instance;
  var sky=TOD_Sky.Instance;
  var host=w?.TryCast<MonoBehaviour>();
   if(!PassageTime.Here(scene.name))return;
   bool legacy=sky&&sky.gameObject.scene==scene&&sky.isActiveAndEnabled&&sky.Components;
   if(!legacy&&(!PassageDynamicSky.ForScene(scene)||!Here(w)))return;
   if(host&&host.gameObject.scene==scene&&!host.isActiveAndEnabled)return;
  started=true;
  Tick(w);
  if(legacy)FixedSky100.Align(sky);
  Log.LogInfo("[Passage] day prepared during deployment frame="+Time.frameCount);
 }
 internal static void StartTime(GameWorld world) {
  var w=WeatherController.Instance;
   if(!world||!attached||(!string.IsNullOrEmpty(world.LocationId)&&!PassageTime.Here(world.LocationId)))return;
   worldClock=world.GameDateTime;
  started=true;
  Tick(w);
  Log.LogInfo("[Passage] raid started frame="+Time.frameCount);
 }
 internal static void Tick(IWeatherController w) {
  if(!Ready93||!SceneManager.GetSceneByName("passazh").isLoaded)return;
  bool weather=Here(w);
  if(weather){
    if(!observed){observed=true;Log.LogInfo("Weather owner "+w.TryCast<MonoBehaviour>().gameObject.scene.name+" attached="+attached);}
    Apply(w);
  }
  // The legacy scene may have a TOD sky but no usable 5.x weather component.
  // Never borrow a global menu/other map clock in that case.
  var sky=TOD_Sky.Instance;
  var clock=sky&&PassageTime.Here(sky.gameObject.scene.name)?sky.CurrentTime?.GameDateTime:null;
  if(clock==null&&weather&&TODSkyProvider.IsAvailable)
    clock=TODSkyProvider.Instance?.CurrentTime?.GameDateTime;
  clock??=worldClock;
  if(clock==null)return;
  if(heldClock?.Pointer!=clock.Pointer){
    ReleaseClock();
    heldClock=clock;
    previousMultiplier=clock.TimeFactorMod;
    initialTime=clock.Calculate();
    since=DateTime.UtcNow;
    initialized=false;
  }
  // Use the very same time as the single slot in the map selection panel.
  // Do not change the raid timer or Unity's time scale.
  var afternoon=initialTime.Date.AddMinutes(PassageTime.Minutes);
  if(!initialized || clock.TimeFactorMod!=0f || clock.Calculate()!=afternoon){
    clock.TimeFactorMod=0f;
    clock.Reset(afternoon);
    initialized=true;
    Log.LogInfo("[Passage100] static day "+afternoon.ToString("HH:mm:ss")+" weather="+(weather?"local":"clock only"));
  }
  if(weather&&Time.realtimeSinceStartup>=reportAt) {
    reportAt=Time.realtimeSinceStartup+12f;
    var c=w.WeatherCurve;
   if(c==null)return;
    Log.LogInfo("[Passage92] actual "+clock.Calculate().ToString("HH:mm:ss")+" clouds="+c.Cloudiness+" rain="+c.Rain+" wind="+c.Wind.magnitude+" scene="+w.TryCast<MonoBehaviour>().gameObject.scene.name);
  }
 }
 static GameDateTime heldClock,worldClock;
 static Il2CppSystem.DateTime initialTime;
 static DateTime since;
 static float previousMultiplier;
 static void ReleaseClock(){
   if(heldClock==null)return;
   heldClock.TimeFactorMod=previousMultiplier;
   heldClock.Reset(initialTime.AddSeconds((DateTime.UtcNow-since).TotalSeconds*heldClock.TimeFactor*previousMultiplier));
   heldClock=null;
 }
 internal static void Clear(){
   factoryDay=false;
   worldClock=null;
   if(!ReferenceEquals(weather101,null))ReleaseDry101();
   ReleaseClock();
   Restore98();
   RestoreWeather();
   Log.LogInfo("Passazh unloaded. Ignored AI links "+skipped);
   attached=false;observed=false;skipped=0;owner=null;original=null;local=null;started=false;initialized=false;reportAt=0;
 }
 // Foliage and surfaces are autumn variants in the scene. The retail seasonal
 // material swapper has no lookup set for this addon.
[HarmonyPatch(typeof(SeasonsController), nameof(SeasonsController.Run),
    new[] { typeof(ESeason), typeof(SeasonsSettings), typeof(bool) })]
 internal static class Season {
static void Prefix(ref ESeason __0) {
    // Keep the native season setup, including visual and precipitation dependencies.
    if (Here(WeatherController.Instance)||(attached&&SceneManager.GetSceneByName("passazh").isLoaded))
      __0 = ESeason.Autumn;
  }
 }
 [HarmonyPatch(typeof(GameWorld),nameof(GameWorld.OnGameStarted))]
 internal static class Clock {
   static void Postfix(GameWorld __instance){
     StartTime(__instance);
     PassazhSearchSelection.Apply(__instance);
   }
 }
}

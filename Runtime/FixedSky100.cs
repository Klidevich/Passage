using UnityEngine;
using HarmonyLib;

// Align both the sky shader's celestial direction and the shadow caster.
// The stock provider recomputes its directions before updating shader globals.
[HarmonyPatch(typeof(TOD_Sky),nameof(TOD_Sky.UpdateCelestials))]
internal static class FixedSky100 {
 internal static readonly Quaternion Rotation=Quaternion.Euler(27.19f,147.85f,27.84f);
 internal static readonly Vector3 Direction=-(Rotation*Vector3.forward);
 static void Postfix(TOD_Sky __instance){
  if(PassageClimate.Ready93)Align(__instance);
 }
 internal static void Align(TOD_Sky sky){
  if(!sky || !sky.gameObject.scene.name.Equals("passazh",System.StringComparison.OrdinalIgnoreCase))return;
  var c=sky.Components;
  if(!c||!c.DomeTransform||!c.LightTransform||!c.SunTransform)return;
  var local=c.DomeTransform.InverseTransformDirection(Direction);
  sky.SunZenith=62.81f;
  sky.SunDirection=sky.LightDirection=Direction;
  sky.LocalSunDirection=sky.LocalLightDirection=local;
  if((c.SunTransform.localPosition-local).sqrMagnitude>1e-8f){
   c.SunTransform.localPosition=local;
   c.SunTransform.rotation=Rotation;
  }
  c.LightTransform.rotation=Rotation;
  var ids=sky.Resources;
  if(!ids)return;
  Shader.SetGlobalVector(ids.ID_SunDirection,Direction);
  Shader.SetGlobalVector(ids.ID_LightDirection,Direction);
  Shader.SetGlobalVector(ids.ID_LocalSunDirection,local);
  Shader.SetGlobalVector(ids.ID_LocalLightDirection,local);
 }
}

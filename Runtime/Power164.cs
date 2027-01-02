using System;
using UnityEngine;
using EFT.Interactive;
using EFT;
using HarmonyLib;
using V=UnityEngine.Vector3;

internal static class Interaction164 {
 static Door Target(EFT.UI.ActionPanel panel){
  if(!PassageClimate.attached||!panel)return null;
  var door=Comfort.Common.Singleton<GameWorld>.Instance?.MainPlayer?.InteractableObject?.TryCast<Door>();
  return door&&door.Id!=null&&door.Id.StartsWith("passazh_",StringComparison.Ordinal)?door:null;
 }
 // ShowHandCursor is inlined on 48982. Let the native panel update the menu first.
 [HarmonyPatch(typeof(EFT.UI.ActionPanel),"Update")]
 internal static class Cursor {
  static void Postfix(EFT.UI.ActionPanel __instance){
   if(PassageClimate.attached&&__instance._cursorIsOn&&Target(__instance))__instance.HideCursor();
  }
 }
 [HarmonyPatch(typeof(EFT.UI.ActionPanel),"AvailableInteractionStateChangedHandler")]
 internal static class Actions {
  static void Prefix(EFT.UI.ActionPanel __instance,EFT.UI.AvailableInteractionState __0){
   var d=Target(__instance);
   if(!d||__0?.Actions==null||d.DoorState!=EDoorState.Shut||!d.CanBeBreached||!d.CanInteractWithBreach)return;
   foreach(var a in __0.Actions)
    if(a!=null&&a.Action!=null&&a.Disabled&&string.Equals(a.Name,"Breach",StringComparison.OrdinalIgnoreCase))a.Disabled=false;
  }
 }
}

// The game owns interaction, range, the prompt and the player animation.
// No scene-wide Light search per frame. The district owns all Passage fixtures.
public sealed class Power164 : MonoBehaviour {
 public Power164(IntPtr p):base(p){}
 internal static bool Blackout {get; private set;}
 internal static bool Electric(Light source){
  if(!source||source.type==LightType.Directional)return false;
  var n=source.name;
  return !(n.StartsWith("Window120 ",StringComparison.Ordinal)||n.EndsWith(" daylight",StringComparison.Ordinal)||n.StartsWith("Passage120 Wax ",StringComparison.Ordinal)||District93.IsChemical(source));
 }
 EFT.Interactive.Switch panel;
 internal string Bind(GameObject root){
  Blackout=false;
  var g=new GameObject("Passage • ГРЩ");
  g.SetActive(false);g.layer=22;
  g.transform.SetParent(root.transform,false);
  g.transform.position=new V(-16.84f,10.557f,16.375f);
  var hit=g.AddComponent<BoxCollider>();hit.size=new V(.20f,.77f,.58f);
  panel=g.AddComponent<EFT.Interactive.Switch>();
  panel.Id="passazh_main_power";panel.KeyId="";panel.Operatable=true;
  panel._maxAllowedDistance=1.6f;panel.Collider=hit;
  panel.InitialDoorState=panel._doorState=EDoorState.Shut;
  panel.DontAnimateRotation=true;panel.ContextMenuTip="toggle_light";
  panel.NextSwitches=new EFT.Interactive.Switch.SwitchAndOperation[0];
  panel.TriggersMap=new WorldInteractiveObject.TriggerOnStatePair[0];
  panel._mboitRenderers=new WorldInteractiveObject.MBOITRenderer[0];
  panel.ConditionStatus=new EExfiltrationStatus[0];
  panel.Lamps=new LampController[0];panel.Grips=new GripPose[0];
  panel.ShutSound=panel.OpenSound=panel.SqueakSound=new AudioClip[0];
  panel.CustomProgressCurve=AnimationCurve.Linear(0,0,.25f,1);
  panel.OpenAngle=1;panel.CloseAngle=0;
  panel.ShutPosition=panel.OpenPosition=g.transform.position;
  panel.DoorAxis=WorldInteractiveObject.EDoorAxis.Y;
  panel.DoorForward=WorldInteractiveObject.EDoorAxis.XNegative;
  g.SetActive(true);
  return "P164 power Switch "+panel.Id+" "+panel.DoorState;
 }
 public void Update(){
  if(!panel||Blackout||panel.DoorState!=EDoorState.Open)return;
  Blackout=true;
  PassageClimate.Log.LogInfo("P164 mains off");
 }
 public void OnDestroy(){Blackout=false;}
}

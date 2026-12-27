using System;
using System.Collections.Generic;
using UnityEngine;
using EFT.Interactive;
using HarmonyLib;

// Open leaves stand beside the frame. The generated pair of hypothetical
// swing positions must not cut two permanent holes in the baked aisle.
// Dynamic avoidance and player/ballistic colliders remain enabled. The
// closed-state obstacle belongs to the door controller and is never edited.
internal sealed class PassageDoorways128 : MonoBehaviour {
 static PassageDoorways128 current;
 readonly List<NavMeshDoorLink> links=new List<NavMeshDoorLink>(160);
 float next;
 int seen;

 bool Belongs(NavMeshDoorLink link){
  var door=link.Door;
  return door && door.gameObject.scene==gameObject.scene &&
         door.Id!=null && door.Id.StartsWith("passazh_",StringComparison.Ordinal);
 }
 void OnEnable(){
  current=this;
  // Collect any serialized bindings once. EFT binds runtime links in SetDoor.
  GetComponentsInChildren<NavMeshDoorLink>(true,links);
  links.RemoveAll(link=>!link||!Belongs(link));
  next=0;
  seen=0;
 }
 void OnDisable(){
  if(current==this)current=null;
  links.Clear();
 }
 [HarmonyPatch(typeof(NavMeshDoorLink),nameof(NavMeshDoorLink.SetDoor))]
 internal static class Binding {
  static void Postfix(NavMeshDoorLink __instance){
   var owner=current;
   if(!owner||!__instance)return;
   if(!owner.Belongs(__instance))owner.links.Remove(__instance);
   else if(!owner.links.Contains(__instance))owner.links.Add(__instance);
  }
 }

 void LateUpdate(){
  float now=Time.unscaledTime;
  if(now<next)return;
  next=now+.2f;
  for(int i=links.Count-1;i>=0;i--){
   var l=links[i];
   if(!l||!l.Door){links.RemoveAt(i);continue;}
   if(l.Door.DoorState!=EDoorState.Open)continue;
   if(l.Carver_Opened&&l.Carver_Opened.carving)l.Carver_Opened.carving=false;
   if(l.Carver_Breached&&l.Carver_Breached.carving)l.Carver_Breached.carving=false;
  }
  if(seen!=links.Count){
   seen=links.Count;
   PassageClimate.Log.LogInfo("P128 Passage door links="+seen);
  }
 }
}

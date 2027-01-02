using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

internal static class Landings164 {
 // The wall, outer deck perimeter, west turns and all door pivots are fixed.
 // Only the east ends retract. Contract the stairwell cut by the same amount.
 static V Plan(V p,int flight){
  float east=flight==4?-17.84f:flight==5?6.71f:37.71f;
  float u=p.x-east;
  if(u<.55f)p.x-=(flight==4?.29f:.26f)*Mathf.Clamp01(1+u/(flight==4?2.61f:2.31f));
  return p;
 }
 static Mesh Remap(Mesh m,Transform t,int flight,Models126 owner){
  var pts=m.vertices;
  var world=t.localToWorldMatrix;var local=t.worldToLocalMatrix;
  bool changed=false;
  for(int j=0;j<pts.Length;j++){
   var p=world.MultiplyPoint3x4(pts[j]);var q=Plan(p,flight);
   if(p==q)continue;
   changed=true;pts[j]=local.MultiplyPoint3x4(q);
  }
  if(!changed)return m;
  var copy=owner.Own(UnityEngine.Object.Instantiate(m));
  copy.name=m.name;copy.vertices=pts;copy.RecalculateBounds();
  return copy;
 }
 internal static string Fit(GameObject root,List<MeshFilter> all){
  var owner=root.GetComponent<Models126>();
  int strips=0,rails=0,surfaces=0;
  if(!owner)return "landings skipped";
  for(int k=4;k<=6;k++){
   string id=":Л"+k+"|";
   var batch=new List<MeshFilter>();
   var ramps=new List<BoxCollider>();
   bool valid=true;
   foreach(var f in all){
    var m=f.sharedMesh;
    if(!m||!m.name.Contains(id)||f.name is not ("floor" or "soffit" or "railing" or "stairs"))continue;
    if(!m.isReadable||f.TryGetComponent<MeshCollider>(out var c)&&c.sharedMesh&&!c.sharedMesh.isReadable)valid=false;
    batch.Add(f);
    if(f.name=="stairs")foreach(var box in f.GetComponentsInChildren<BoxCollider>())
     if(box.enabled&&box.name=="flight63"&&Mathf.Abs(box.transform.forward.y)>.01f)ramps.Add(box);
   }
   if(!valid||ramps.Count!=(k==5?4:6))continue;
   foreach(var f in batch){
    var before=f.sharedMesh;
    var after=Remap(before,f.transform,k,owner);
    if(after==before)continue;
    f.sharedMesh=after;
    if(f.name=="railing")rails++;
    if(f.name is "floor" or "soffit"){
     // As with other infills the original, larger aperture is conservative
     // for visibility. Persist the original layout for the bake integrity check.
     owner.originalOpening160[after]=before;
     surfaces++;
    }
    if(f.TryGetComponent<MeshCollider>(out var c)&&c.sharedMesh)
     c.sharedMesh=c.sharedMesh==before?after:Remap(c.sharedMesh,f.transform,k,owner);
   }
   foreach(var box in ramps){
    var t=box.transform;var v=box.size;
    V top=box.center+V.up*(v.y*.5f),half=V.forward*(v.z*.5f);
    var a=Plan(t.TransformPoint(top-half),k);var b=Plan(t.TransformPoint(top+half),k);
    v.z=(b-a).magnitude/Mathf.Abs(t.lossyScale.z);
    t.rotation=Quaternion.LookRotation(b-a,V.up);
    t.position=(a+b)*.5f-t.TransformVector(top);
    box.size=v;strips++;
   }
  }
  Physics.SyncTransforms();
  return $"ramps={strips}/16 rails={rails}/11 decks={surfaces}";
 }
}

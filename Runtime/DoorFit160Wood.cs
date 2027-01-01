using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using TarkovSDK.Editor;
using PassagePreview;
using V=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 internal static bool DoorTimber160(out Mesh mesh,out Material material,out Material secondSteel) {
  mesh=null;material=null;secondSteel=null;
  if(linkSet==null)return false;
  try {
   // Use the LOD0 transform itself. Its parent also has broken and grille variants.
   using var files=new GameFiles(Path.GetFullPath(Path.Combine(stock,"../..")));
   return linkSet.ReadTimber160(files,out mesh,out material,out secondSteel);
  } catch(Exception e) {
   Debug.LogWarning("P160 retaining authored leaves: "+e.Message);
   return false;
  } finally {GameSceneCache.Clear();}
 }
 sealed partial class LocalSet09 {
  internal bool ReadTimber160(GameFiles files,out Mesh mesh,out Material material,out Material secondSteel) {
   mesh=null;material=null;secondSteel=null;
   const string title="Inside_Door_Wood_21_L_210-110_Door_LOD0";
   const int key=100908;
   var tree=GameSceneTree.ForPlacement(files,43,new long[]{key,107839});
   var node=tree.Get(key);
   if(node==null||node.Name!=title)return false;
   var model=GameModelReader.Model(files,tree,node,1024);
   if(model.Parts.Count!=1)return false;
   var part=model.Parts[0];
   if(part.Mesh==null||part.Mesh.Name!=title||part.Mesh.VertexCount!=1439||
      part.MeshKey!="sharedassets39.assets:292"||part.Materials.Length!=1||
      part.Materials[0]?.Key!="sharedassets39.assets:26"||
      part.Materials[0].Main==null||part.Materials[0].Normal27==null)return false;
   var shape=Temp(RuntimeMesh.CreateMesh(part.Mesh));
   if(!shape.HasVertexAttribute(VertexAttribute.Tangent)&&shape.HasVertexAttribute(VertexAttribute.Normal)&&
      shape.HasVertexAttribute(VertexAttribute.TexCoord0))shape.RecalculateTangents();
   material=Paint(part.Materials[0],"yard",title);
   if(!material||!material.mainTexture)return false;
   mesh=shape;
   secondSteel=DoorEnamel161(files,tree);
   return true;
  }
 }
}

internal static partial class DoorFit160 {
 // The short and long axes of a closed donor are +Y (span), +Z (up);
 // its stile faces, not handle or hinge bounds, define the 63.52 mm panel.
 static MeshFilter Timber(Transform target,Mesh shape,Material skin,V start,V along,float width,float height){
  var obj=new GameObject("Passage timber 160"){layer=target.gameObject.layer};
  var tr=obj.transform;tr.SetParent(target,false);
  float x=.058f/.06352f,y=width/.99992f,z=height/2.04273f;
  tr.localRotation=Quaternion.LookRotation(V.up,along);
  tr.localScale=new V(x,y,z);
  tr.localPosition=start-tr.localRotation*new V(.03224f*x,.00519f*y,-1.04965f*z);
  var filter=obj.AddComponent<MeshFilter>();filter.sharedMesh=shape;
  var rr=obj.AddComponent<MeshRenderer>();rr.sharedMaterial=skin;rr.shadowCastingMode=ShadowCastingMode.TwoSided;
  return filter;
 }
 static void Retire(MeshRenderer rr) {
  if(!rr)return;
  rr.enabled=false;rr.forceRenderingOff=true;
 }
 static bool Swing(Transform door,int id,bool paired,Mesh mesh,Material mat,DoorFinish161 finishes) {
  if(id==170||id==171||!door.gameObject.activeInHierarchy)return false;
  MeshRenderer old=null,lever=null,hardware=null;
  foreach(var renderer in door.GetComponentsInChildren<MeshRenderer>(true)){
   if(renderer.name=="doorleaf")old=renderer;
   else if(renderer.name=="hinge")lever=renderer;
   else if(renderer.name.StartsWith("Hardware ",StringComparison.Ordinal))hardware=renderer;
  }
  var path=door.Find("HighPoly");
  if(!old||!path||!path.TryGetComponent<BoxCollider>(out var box))return false;
  float width=box.size.x,sgn=Mathf.Sign(box.center.x);
  float scale=Mathf.Abs(door.lossyScale.x);
  if(Mathf.Abs(width-1.028f)>.001f||scale<.7f||scale>1.8f)return false;
  // All 112 rebated public frames have a measured 8 mm hinge/head
  // clearance. A pair meets 11 mm beyond each box. The eight older
  // PZ doors already have their own fitted 27/37 timber jambs.
  V axis=V.right*sgn;
  float heel=.010f/scale;
  float toe=(paired?.01125f:.0095f)/scale;
  finishes.Add(id,Timber(door,mesh,mat,-axis*heel-V.up*.0325f,axis,width+heel+toe,box.size.y+.0425f));
  Retire(old);Retire(lever);Retire(hardware);
  return true;
 }

 static bool Fixed(MeshFilter body,MeshFilter handle,MeshFilter frame,MeshFilter metal,int id,DoorFinish161 finishes) {
  if(!body||!handle||!frame||!body.gameObject.activeInHierarchy||!body.sharedMesh.isReadable)return false;
  var tr=body.transform;
  var center=body.sharedMesh.bounds.center;
  var along=tr.InverseTransformPoint(handle.transform.TransformPoint(handle.sharedMesh.bounds.center))-center;
  along.y=0;
  if(along.sqrMagnitude<.03f)return false;
  along=along.normalized;
  float min=10,max=-10;
  foreach(var a in body.sharedMesh.vertices){
   float u=V.Dot(a-center,along);
   min=Mathf.Min(min,u);max=Mathf.Max(max,u);
  }
  if(min>-.41f||max<.41f||max-min>1.32f)return false;
  // Static doors are already baked at the final angle, including ones whose
  // pivot belongs to the neighbouring room. Fit from world geometry.
  var offset=tr.InverseTransformPoint(frame.transform.TransformPoint(frame.sharedMesh.bounds.center))-center;
  offset.y=0;
  bool shut=offset.sqrMagnitude<.015f;
  float hinge=shut?.020f:.053f;
  float far=shut?.020f:0;
  V start=new V(center.x,shut?-.0205f:-.016f,center.z)+along*(min-hinge);
  // The only shut static door (D024) has the original 2.154 m jamb head.
  // The original fixed leaves all have zinc skins and metal ballistics.
  finishes.Add(id,Steel(tr,metal,start,along,max-min+hinge+far,shut?2.1495f:2.104f,.066f));
  Retire(body.GetComponent<MeshRenderer>());Retire(handle.GetComponent<MeshRenderer>());
  return true;
 }
}

using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

internal static partial class DoorFit160 {
 // Replace the three box renders on each legacy service door with the same
 // seven folded sections used by an adjacent leaf. The scene keeps all of
 // its original physics and interaction objects under their existing roots.
 static int Staff(Models126 owner,MeshFilter src,MeshFilter[] frames,List<(Transform door,int id)> arms){
  if(!src||!src.sharedMesh.isReadable||src.sharedMesh.vertexCount!=336)return 0;
  var profile=owner.Own(UnityEngine.Object.Instantiate(src.sharedMesh));
  profile.name="Passage staff rebate 160";
  var v=profile.vertices;
  for(int i=0;i<v.Length;i++){
   var p=v[i];
   // 1.028 m aperture with a 6 mm rebate on either side. Widen only
   // the buried edge to reach the widest opening, D109.
   float u=Mathf.Abs(p.z);
   if(u>.60f)p.z=Mathf.Sign(p.z)*(.520f+u-.631f+Mathf.Max(0,u-.68f)*.88f);
   v[i]=p;
  }
  profile.vertices=v;profile.RecalculateBounds();
  int replaced=0;
  foreach(var arm in arms){
   if(arm.id!=45&&arm.id!=46&&(arm.id<107||arm.id>112))continue;
   var f=frames[arm.id];
   if(!f)continue;
   var service=arm.door.parent;
   if(!service)continue;
   var trims=new List<MeshRenderer>(3);
   foreach(var filter in service.GetComponentsInChildren<MeshFilter>(true))
    if(filter.name=="Trim iron"&&filter.sharedMesh&&filter.sharedMesh.name=="Cube"&&
       filter.TryGetComponent<MeshRenderer>(out var renderer))trims.Add(renderer);
   if(trims.Count!=3)continue;
   var go=new GameObject(profile.name){layer=f.gameObject.layer};
   go.transform.SetParent(f.transform,false);
   var size=f.sharedMesh.bounds.size;
   go.transform.localRotation=Quaternion.LookRotation(size.x>size.z?V.right:V.forward,V.up);
   go.transform.localPosition=f.sharedMesh.bounds.center;
   go.AddComponent<MeshFilter>().sharedMesh=profile;
   var rr=go.AddComponent<MeshRenderer>();
   rr.sharedMaterial=src.GetComponent<MeshRenderer>().sharedMaterial;
   rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
   foreach(var old in trims)Retire(old);
   replaced++;
  }
  return replaced;
 }

 static MeshFilter ServiceSteel(Transform donor){
  if(!donor)return null;
  foreach(var src in donor.GetComponentsInChildren<MeshFilter>(true)){
   if(!src.sharedMesh||src.sharedMesh.name!="Outside_Door_Metal_17_R_210-100_Door_LOD0")continue;
   if(src.TryGetComponent<MeshRenderer>(out var rr)&&rr.sharedMaterial)return src;
  }
  return null;
 }
 static MeshFilter Steel(Transform target,MeshFilter src,V start,V along,float width,float height,float thickness){
  float x=thickness/.059f,y=width/.92061f,z=height/2.03739f;
  var go=new GameObject("Passage steel 160"){layer=target.gameObject.layer};
  var tr=go.transform;tr.SetParent(target,false);
  tr.localRotation=Quaternion.LookRotation(V.up,-along);
  tr.localScale=new V(x,y,z);
  tr.localPosition=start-tr.localRotation*new V(.04498f*x,-.00240f*y,-.85823f*z);
  var filter=go.AddComponent<MeshFilter>();filter.sharedMesh=src.sharedMesh;
  var renderer=go.AddComponent<MeshRenderer>();
  renderer.sharedMaterials=src.GetComponent<MeshRenderer>().sharedMaterials;
  renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
  return filter;
 }
 static bool Post(MeshFilter donor,MeshFilter target,DoorFinish161 finishes){
  if(!donor||!target)return false;
  // Seat on the authored 112-degree stop, preserving the ballistic collider.
  finishes.Add(75,Steel(target.transform,donor,V.zero,V.right,1.035f,2,.045f));
  Retire(target.GetComponent<MeshRenderer>());
  return true;
 }

 static readonly V street57=new V(50.25f,0,8.25f);
 // Two earlier art passes stored the jamb liners, caps, and bolts in
 // room-wide batches separate from the D057 door. Limit the edit to the
 // original 3.2 m head of this diagonal opening. These are non-solid.
 static int LowerSecondary57(Models126 owner,List<MeshFilter> layers){
  int total=0;
  foreach(var f in layers){
   if(!f.sharedMesh.isReadable)continue;
   V[] v=f.sharedMesh.vertices;
   var matrix=f.transform.localToWorldMatrix;
   int moved=0;
   for(int i=0;i<v.Length;i++){
    var p=matrix.MultiplyPoint3x4(v[i])-street57;
    if(p.y<3.04f||p.y>3.33f||Mathf.Abs(p.x+p.z)>2.02f||Mathf.Abs(p.x-p.z)>.20f)continue;
    v[i].y-=1;moved++;
   }
   if(moved>0){Copy(owner,f,v);total+=moved;}
  }
  return total;
 }
 static bool Header57(V p){
  var delta=p-street57;
  return Mathf.Abs(delta.x-delta.z)<.21f&&Mathf.Abs(delta.y-3.20f)<.001f;
 }

 // The old opening was 3.2 m high but the doors are 2 m. Bring the
 // full wall and the exterior brick coursing down to the actual head.
 // Drop the now zero-area side strips on both the render and contact mesh.
 static Mesh Masonry(Models126 owner,Mesh src,Matrix4x4 matrix){
  if(!src||!src.isReadable||src.subMeshCount!=1)return null;
  V[] v=src.vertices;
  int moved=0;
  for(int i=0;i<v.Length;i++){
   if(!Header57(matrix.MultiplyPoint3x4(v[i])))continue;
   v[i].y-=1;moved++;
  }
  if(moved<2)return null;
  int[] t=src.triangles;
  var kept=new List<int>(t.Length);
  for(int i=0;i<t.Length;i+=3){
   V a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];
   if(V.Cross(b-a,c-a).sqrMagnitude<1e-12f)continue;
   kept.Add(t[i]);kept.Add(t[i+1]);kept.Add(t[i+2]);
  }
  var mesh=owner.Own(UnityEngine.Object.Instantiate(src));
  mesh.name=src.name;mesh.vertices=v;mesh.SetTriangles(kept,0);
  return mesh;
 }

 static bool East(Models126 owner,MeshFilter frame,MeshFilter ret,MeshFilter board,MeshFilter skin,
      MeshFilter wall,MeshFilter front,MeshFilter back){
  if(!frame||!ret||!skin||!wall||!frame.sharedMesh.isReadable||!ret.sharedMesh.isReadable||
     frame.sharedMesh.vertexCount!=900||ret.sharedMesh.vertexCount!=432)return false;
  var filters=new[]{skin,wall};
  var faces=new Mesh[2];var contacts=new Mesh[2];
  for(int i=0;i<2;i++){
   var f=filters[i];
   var matrix=f.transform.localToWorldMatrix;
   faces[i]=Masonry(owner,f.sharedMesh,matrix);
   if(!faces[i])return false;
   if(f.TryGetComponent<MeshCollider>(out var c)&&c.sharedMesh){
    contacts[i]=c.sharedMesh==f.sharedMesh?faces[i]:Masonry(owner,c.sharedMesh,matrix);
    if(!contacts[i])return false;
   }
  }
  for(int i=0;i<2;i++){
   var f=filters[i];owner.originalOpening160.Add(faces[i],f.sharedMesh);
   f.sharedMesh=faces[i];
   if(contacts[i])f.GetComponent<MeshCollider>().sharedMesh=contacts[i];
  }
  V[] v=frame.sharedMesh.vertices;
  for(int i=0;i<v.Length;i++)if(v[i].y>3.1f)v[i].y-=1;
  Copy(owner,frame,v,true);
  v=ret.sharedMesh.vertices;
  for(int i=0;i<v.Length;i++){
   if(i>=336)v[i]=v[0]; // two obsolete vertical transom bars, removed below
   else if(v[i].y+ret.transform.position.y>3.1f)v[i].y-=1;
  }
  var trim=Copy(owner,ret,v);
  int[] t=trim.triangles;
  var kept=new List<int>(t.Length);
  for(int i=0;i<t.Length;i+=3){
   if(t[i]>=336||t[i+1]>=336||t[i+2]>=336)continue;
   kept.Add(t[i]);kept.Add(t[i+1]);kept.Add(t[i+2]);
  }
  trim.SetTriangles(kept,0);
  if(board)Retire(board.GetComponent<MeshRenderer>());
  if(front)Retire(front.GetComponent<MeshRenderer>());
  if(back)Retire(back.GetComponent<MeshRenderer>());
  return true;
 }
}

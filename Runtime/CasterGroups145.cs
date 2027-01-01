using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using EFT.Interactive;

// Only the shadow pass is shared. The regular renderers keep their materials,
// interactions, visibility-cell bindings and original transforms.
internal sealed partial class Visibility97 {
 sealed class DepthGroup145 {
  public MeshRenderer renderer;
  public Mesh mesh;
  public bool enabled,wanted;
 }
 readonly List<DepthGroup145> groups145=new List<DepthGroup145>();
 // The depth groups have already rejected interactives, physics, moving
 // parts, cutouts, wind and property blocks. Keep individual renderers.
 // Local09's tree path adds a world-space sway, transformed back to object
 // space, so baking its rigid transform keeps both wind and alpha tests.
 // The grass (ParkSurface) path uses local-space sway and stays separate.
 static bool TreeBatch(MeshRenderer r){
  if(!r||!r.transform.parent||r.transform.parent.name!="pose"||r.HasPropertyBlock()||
     r.localToWorldMatrix.determinant<=0||!r.TryGetComponent<MeshFilter>(out var f)||
     !f.sharedMesh||!f.sharedMesh.isReadable||f.sharedMesh.vertexCount>=65000||
     f.sharedMesh.subMeshCount!=1||r.sharedMaterials.Length!=1)return false;
  return true;
 }
 // Retain every original renderer and its mask slot. Static batching
 // only shares the vertex buffers of immutable, compatible neighbours.
 static bool More156(in Item it){
  var r=it.renderer;
  if(!r||it.detail||r.isPartOfStaticBatch||!r.enabled||r.forceRenderingOff||
     !r.sharedMaterial||!r.sharedMaterial.shader||r.HasPropertyBlock())return false;
  bool residue=r.sharedMaterial.shader.name=="Passage/Residue27"&&
      it.shadows==ShadowCastingMode.Off&&r.name.EndsWith("/soil",StringComparison.Ordinal);
  if(!residue&&(!(it.crown||it.fixed145)||!r.transform.parent||r.transform.parent.name!="pose"))return false;
  if(r.localToWorldMatrix.determinant<=0||r.GetComponentInParent<Light>()||
     r.GetComponentInParent<WorldInteractiveObject>()||r.GetComponentInParent<Rigidbody>()||
     !r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)return false;
  var mesh=f.sharedMesh;
  if(!mesh.isReadable||mesh.vertexCount<3||mesh.vertexCount>16000)return false;
  var slots=r.sharedMaterials;
  if(mesh.subMeshCount!=slots.Length||slots.Length==0)return false;
  for(int i=0;i<slots.Length;i++){
   var m=slots[i];
   if(!m||!m.shader||mesh.GetTopology(i)!=MeshTopology.Triangles||mesh.GetIndexCount(i)==0)return false;
   if(residue){
    if(m.shader.name!="Passage/Residue27"||m.GetFloat("_Gloss")>.01f)return false;
   }else if(m.shader.name!="Passage/Local09"||m.renderQueue>2450||m.GetFloat("_ParkSurface")!=0||
      m.GetFloat("_Fleet78")!=0||(!it.crown&&!m.IsKeywordEnabled("PASSAGE_RIGID102")))return false;
  }
  return true;
 }
 internal string BatchColour(GameObject root){
  int multi=0,stains=0,trees=0,verts=0;
  var byMaterial=new Dictionary<Material,List<GameObject>>();
  foreach(ref readonly var item in items.AsSpan()){
   if(item.group145==null&&(!item.crown||!TreeBatch(item.renderer))){
    if(!More156(item))continue;
    if(item.crown)trees++;else if(item.fixed145)multi++;else stains++;
    verts+=item.renderer.GetComponent<MeshFilter>().sharedMesh.vertexCount;
   }
   var r=item.renderer;
   if(!r||r.isPartOfStaticBatch||r.forceRenderingOff||!r.enabled)continue;
   var material=r.sharedMaterial;
   if(!byMaterial.TryGetValue(material,out var list))
    byMaterial.Add(material,list=new List<GameObject>());
   // Items are already spatially sorted by the visibility tree.
   list.Add(r.gameObject);
  }
  var objects=new List<GameObject>();
  foreach(var list in byMaterial.Values)if(list.Count>1)objects.AddRange(list);
  if(objects.Count>1)StaticBatchingUtility.Combine(objects.ToArray(),root);
  int batched=0;
  foreach(var o in objects)if(o.GetComponent<MeshRenderer>().isPartOfStaticBatch)batched++;
  var depth=new List<GameObject>(groups145.Count);
  int depthCount=0;
  try{
   foreach(var g in groups145)
    if(g.mesh.vertexCount<65000)depth.Add(g.renderer.gameObject);
   if(depth.Count>1)StaticBatchingUtility.Combine(depth.ToArray(),root);
   foreach(var g in groups145)if(g.renderer.isPartOfStaticBatch)depthCount++;
  }finally{
   foreach(var g in groups145)if(g.mesh&&g.mesh.isReadable)g.mesh.UploadMeshData(true);
  }
  return $"Passage static props batched={batched}/{objects.Count} materials={byMaterial.Count} prop depth batch={depthCount}/{depth.Count}"+depth145?.BatchDepth(root)+$" extra156={multi}/{stains}/{trees} vertices={verts}";
 }
 void Join145(GameObject root){
  var bins=new Dictionary<(int x,int y,int z,int room),List<int>>();
  var parts=new Il2CppSystem.Collections.Generic.List<Material>();
  for(int i=0;i<items.Length;i++){
   ref var it=ref items[i];
   var r=it.renderer;
   if(!it.fixed145||it.shadows!=ShadowCastingMode.TwoSided||it.detail||
      it.h.x>2.3f||it.h.y>2.3f||it.h.z>2.3f||r.isPartOfStaticBatch||r.HasPropertyBlock()||
      !r.transform.parent||r.transform.parent.name!="pose"||r.localToWorldMatrix.determinant<=0||
      r.GetComponentInParent<Light>()||r.GetComponentInParent<LootableContainer>()||
      !r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)continue;
   var mesh=f.sharedMesh;
   if(!mesh.isReadable||mesh.subMeshCount!=1||mesh.GetTopology(0)!=MeshTopology.Triangles||
      mesh.GetIndexCount(0)>18000||mesh.GetIndexCount(0)==0||mesh.vertexCount>16000)continue;
   r.GetSharedMaterials(parts);
   if(parts.Count!=1)continue;
   var mat=parts[0];
   // In the rigid variant the shadow shader neither moves vertices nor
   // clips pixels. Alpha tests, wind, glass and custom vehicles stay separate.
   if(!mat||!mat.shader||mat.shader.name!="Passage/Local09"||
      !mat.IsKeywordEnabled("PASSAGE_RIGID102")||mat.renderQueue>2450||
      mat.GetFloat("_Cut")>=0||mat.GetFloat("_ParkSurface")!=0||mat.GetFloat("_Fleet78")!=0||
      mat.GetFloat("_Tree")!=0||mat.GetFloat("_Foliage")!=0)continue;
   int room=RoomShadows146.Key(it.c);
   float span=room==0?7f:5.5f;
   var key=(Mathf.FloorToInt(it.c.x/span),Mathf.FloorToInt((it.c.y+.12f)/4.3f),Mathf.FloorToInt(it.c.z/span),room);
   if(!bins.TryGetValue(key,out var bin))bins[key]=bin=new List<int>();
   bin.Add(i);
  }
  int members=0;
  long triangles=0;
  foreach(var bucket in bins.Values){
   if(bucket.Count<2)continue;
   var batch=new CombineInstance[bucket.Count];
   long count=0;int vertices=0;
   for(int i=0;i<batch.Length;i++){
    var r=items[bucket[i]].renderer;
    var m=r.GetComponent<MeshFilter>().sharedMesh;
    count+=m.GetIndexCount(0);vertices+=m.vertexCount;
    batch[i]=new CombineInstance{mesh=m,subMeshIndex=0,transform=r.localToWorldMatrix};
   }
   var merged=new Mesh{name="Passage static prop shadows"};
   GameObject go=null;
   try{
    if(vertices>=65535)merged.indexFormat=IndexFormat.UInt32;
    merged.CombineMeshes(batch,true,true,false);
    if(merged.subMeshCount!=1||merged.GetIndexCount(0)!=count)throw new InvalidOperationException("prop shadow triangle count");
    var first=items[bucket[0]].renderer;
    go=new GameObject("Depth145"){layer=first.gameObject.layer};
    go.transform.SetParent(root.transform,true);
    go.AddComponent<MeshFilter>().sharedMesh=merged;
    var only=go.AddComponent<MeshRenderer>();
    only.enabled=false;
    only.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
    only.receiveShadows=false;only.allowOcclusionWhenDynamic=false;
    only.lightProbeUsage=LightProbeUsage.Off;only.reflectionProbeUsage=ReflectionProbeUsage.Off;
    // The eligibility checks above guarantee identical opaque depth passes.
    only.sharedMaterial=groups145.Count==0?first.sharedMaterial:groups145[0].renderer.sharedMaterial;
    var group=new DepthGroup145{renderer=only,mesh=merged,enabled=true};
    groups145.Add(group);
    foreach(var i in bucket){
     items[i].group145=group;
     items[i].renderer.shadowCastingMode=ShadowCastingMode.Off;
    }
    only.enabled=true;
    members+=bucket.Count;triangles+=count/3;
   }catch{
    if(go)UnityEngine.Object.Destroy(go);
    UnityEngine.Object.Destroy(merged);
    throw;
   }
  }
  Summary+=$" fixedProps145={members}/{groups145.Count} tris={triangles}";
 }
 void Release145(){
  foreach(var item in items)
   if(item.group145!=null&&item.renderer)item.renderer.shadowCastingMode=item.shadows;
  for(int i=0;i<items.Length;i++)items[i].group145=null;
  foreach(var g in groups145){
   if(g.renderer){g.renderer.enabled=false;UnityEngine.Object.Destroy(g.renderer.gameObject);}
   if(g.mesh)UnityEngine.Object.Destroy(g.mesh);
  }
  groups145.Clear();
 }
}

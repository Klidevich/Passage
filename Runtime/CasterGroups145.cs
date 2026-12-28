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
 void Join145(GameObject root){
  var bins=new Dictionary<(int x,int y,int z,int room),List<int>>();
  var parts=new List<Material>();
  for(int i=0;i<items.Length;i++){
   ref var it=ref items[i];
   var r=it.renderer;
   if(!it.fixed145||it.shadows!=ShadowCastingMode.TwoSided||it.detail||
      it.h.x>1.45f||it.h.y>1.45f||it.h.z>1.45f||r.isPartOfStaticBatch||r.HasPropertyBlock()||
      !r.transform.parent||r.transform.parent.name!="pose"||r.localToWorldMatrix.determinant<=0||
      r.GetComponentInParent<Light>()||r.GetComponentInParent<LootableContainer>()||
      !r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)continue;
   var mesh=f.sharedMesh;
   if(!mesh.isReadable||mesh.subMeshCount!=1||mesh.GetTopology(0)!=MeshTopology.Triangles||
      mesh.GetIndexCount(0)>4800||mesh.GetIndexCount(0)==0||mesh.vertexCount>6400)continue;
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
   var key=(Mathf.FloorToInt(it.c.x/4f),Mathf.FloorToInt((it.c.y+.12f)/4.3f),Mathf.FloorToInt(it.c.z/4f),room);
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
    only.sharedMaterial=first.sharedMaterial;
    merged.UploadMeshData(true);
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

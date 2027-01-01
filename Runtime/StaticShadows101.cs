using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using EFT.Interactive;

// For fixed, opaque architecture only. All Faceted materials have the same
// two-sided shadow pass. The only clipping in this pass is in world space.
// The full mesh stays available for local lights and the pre-raid scene.
internal sealed class StaticShadows101 : IDisposable {
 sealed class Block {
  public readonly List<MeshRenderer> parts=new List<MeshRenderer>();
  public readonly List<Vector3> coords=new List<Vector3>();
  public readonly List<int> indices=new List<int>();
  public readonly List<(int first,int end)> covers=new List<(int,int)>();
  public readonly Dictionary<Vector3,int> ids=new Dictionary<Vector3,int>();
  public int input;
  public int Vertex(Vector3 p){
   if(!ids.TryGetValue(p,out int id)){
    id=coords.Count;ids.Add(p,id);coords.Add(p);
   }
   return id;
  }
  public void Add(MeshRenderer r,Mesh m,List<Vector3> vs,List<int> ix,List<int> remap){
   Depth103.Read(m,vs,ix);remap.Clear();
   var matrix=r.localToWorldMatrix;
   foreach(var vert in vs)remap.Add(Vertex(matrix.MultiplyPoint3x4(vert)));
   int first=indices.Count;
   for(int i=0;i<ix.Count;i++)indices.Add(remap[ix[i]]);
   if(Sun108.Cover(r))covers.Add((first,indices.Count));
   input+=vs.Count; parts.Add(r);
  }
 }
 // The centre of a long combined object can be several rooms away from
 // its triangles. Partition only depth indices. Do not cut or move faces.
 // The full AABB of each cell, including overhanging faces, goes to Unity.
 static void Scatter(MeshRenderer source,int layer,List<Vector3> points,List<int> ix,
                     Dictionary<(int,int,int,bool,int,int),Block> bins){
  // Only keep the current source mesh in scratch storage. Do not weld
  // the entire map first or ask Unity for the layer on every triangle.
  var transform=source.localToWorldMatrix;
  for(int i=0;i<points.Count;i++)points[i]=transform.MultiplyPoint3x4(points[i]);
  for(int i=0;i<ix.Count;i+=3){
   var a=points[ix[i]];var b=points[ix[i+1]];var c=points[ix[i+2]];
   var p=(a+b+c)*(1f/3f);
   bool wide=(a-b).sqrMagnitude>16f||(a-c).sqrMagnitude>16f||(b-c).sqrMagnitude>16f;
   // Only the detail layer benefits from tight local-light bounds.
   // Keep the continuous slabs and structural walls on their original tiles.
   int room=wide||layer!=0?0:RoomShadows146.Key(p);
   float span=wide?25f:layer==11?18f:room!=0?3.5f:4.5f;
   int floor=Mathf.FloorToInt((p.y+.2f)/4.3f);
   var key=(Mathf.FloorToInt(p.x/span+.5f),floor,Mathf.FloorToInt(p.z/span+.5f),wide,layer,room);
   if(!bins.TryGetValue(key,out var bin)){
    bin=new Block();bin.parts.Add(source);bins.Add(key,bin);
   }
   bin.indices.Add(bin.Vertex(a));bin.indices.Add(bin.Vertex(b));bin.indices.Add(bin.Vertex(c));
  }
 }
 readonly List<MeshRenderer> originals=new List<MeshRenderer>();
 readonly List<ShadowCastingMode> modes=new List<ShadowCastingMode>();
 readonly List<MeshRenderer> combined=new List<MeshRenderer>();
 readonly List<(MeshRenderer renderer, Mesh mesh)> immutable=new();
 // These depth meshes can change indices with local lights. They can still
 // share the opaque caster pass but must never enter a static batch.
 readonly List<MeshRenderer> switching152=new();
 Material solidDepth;
 // Only depth renderers with a constant index buffer can be batched.
 // The smaller solar mesh is still swappable whenever a local light moves.
 internal string BatchDepth(GameObject root){
  if(immutable.Count==0)return "";
  var objects=new List<GameObject>(immutable.Count);
  int batched=0;
  try{
   solidDepth=new Material(immutable[0].renderer.sharedMaterial){name="Passage opaque depth",hideFlags=HideFlags.HideAndDontSave};
   solidDepth.DisableKeyword("PASSAGE_SIMPLE108");
   solidDepth.DisableKeyword("PASSAGE_DRY109");
   solidDepth.EnableKeyword("PASSAGE_SOLID102");
   foreach(var renderer in switching152)renderer.sharedMaterial=solidDepth;
   switching152.Clear();
   foreach(var (renderer,mesh) in immutable){
    renderer.sharedMaterial=solidDepth;
    if(mesh.vertexCount<65000)objects.Add(renderer.gameObject);
   }
   if(objects.Count>1)StaticBatchingUtility.Combine(objects.ToArray(),root);
   foreach(var (renderer,_) in immutable)if(renderer.isPartOfStaticBatch)batched++;
  }finally{
   foreach(var (_,mesh) in immutable)if(mesh&&mesh.isReadable)mesh.UploadMeshData(true);
   immutable.Clear();
  }
  return $" architecture depth batch={batched}/{objects.Count}";
 }
 readonly List<Mesh> owned=new List<Mesh>();
 readonly Sun108 sunlight=new Sun108();
 internal void Solar145(bool fixedSun,List<ShadowSource146> sources)=>sunlight.Solar145(fixedSun,sources);
 internal string SunStats=>sunlight.Summary;
#if PASSAGE_BAKE145
 internal int Count146()=>sunlight.Count146();
#endif
 internal int Objects=>originals.Count;
 internal int Cells=>combined.Count;
 internal void Register148(ShadowClip148 clip){
  foreach(var renderer in combined)clip.Add(renderer,false);
 }
 internal HashSet<MeshRenderer> Sources102()=>new HashSet<MeshRenderer>(originals);
 public int Input,Output,RoomBins146;
 public StaticShadows101(GameObject root){
  var coverage=new Sun108.SolarDepth145();
  var groups=new Dictionary<(int layer,int x,int y,int z),Block>();
  var bins=new Dictionary<(int,int,int,bool,int,int),Block>();
  long inputIndices=0,outputIndices=0;
  var vs=new List<Vector3>();var ix=new List<int>();var remap=new List<int>();
  try{
   foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
    if(!r.enabled || r.forceRenderingOff || r.isPartOfStaticBatch || r.gameObject.layer==22 ||
       r.shadowCastingMode==ShadowCastingMode.Off || r.shadowCastingMode==ShadowCastingMode.ShadowsOnly ||
       !r.sharedMaterial || r.sharedMaterial.shader.name!="Passage/Faceted" ||
       !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh || !f.sharedMesh.isReadable ||
       f.sharedMesh.subMeshCount!=1 || f.sharedMesh.GetTopology(0)!=MeshTopology.Triangles ||
       r.HasPropertyBlock() || r.GetComponentInParent<Door>() || r.GetComponentInParent<Animator>() ||
       r.GetComponentInParent<LODGroup>() || r.GetComponentInParent<Rigidbody>())continue;
    var box=r.bounds;
    if(box.center.sqrMagnitude>140*140)continue;
    int layer=r.gameObject.layer;
    bool small=box.size.x<=3.9f&&box.size.y<=3.9f&&box.size.z<=3.9f;
    if(small){
     if((layer!=0&&layer!=11)||r.sharedMaterial.renderQueue>2450)continue;
     // Keep every interactive, replaceable or individually powered part independent.
     if(r.name=="window"||r.name=="chipped"||r.name=="shards08"||r.GetComponentInParent<Light>())continue;
    }
    if(layer==0||(layer==11&&!Sun108.Build)){
     var mesh=f.sharedMesh;
     Depth103.Read(mesh,vs,ix);
     if(ix.Count==0)continue;
     Scatter(r,layer,vs,ix,bins);
     if(layer==11)coverage.Add(r,vs,ix);
     originals.Add(r);modes.Add(r.shadowCastingMode);
     Input+=vs.Count;inputIndices+=ix.Count;
     continue;
    }
    // Keep independently masked layers and optional sun-test occluders
    // on their original grid, with their original contiguous index spans.
    var c=box.center;
    var key=(layer,Mathf.FloorToInt(c.x/9),Mathf.FloorToInt((c.y+.2f)/4.3f),Mathf.FloorToInt(c.z/9));
    if(!groups.TryGetValue(key,out var block))groups[key]=block=new Block();
    block.Add(r,f.sharedMesh,vs,ix,remap);
   }
   var ready=new List<Block>();
   foreach(var b in groups.Values){
    if(b.parts.Count<3 || b.coords.Count==0 || b.indices.Count==0)continue;
    foreach(var item in b.parts){
     originals.Add(item);modes.Add(item.shadowCastingMode);
    }
    Input+=b.input;inputIndices+=b.indices.Count;
    ready.Add(b);
   }
   // Sparse cells cost a draw apiece in every intersecting shadow pass.
   // Merge only those cells within a coarser tile on this layer and storey.
   var merged=new Dictionary<(int,int,int,int,int),Block>();
   foreach(var entry in bins){
    var small=entry.Value;
    if(entry.Key.Item6!=0)RoomBins146++;
    var (_,y,_,_,layer,room)=entry.Key;
    if(small.indices.Count>=(room!=0?3600:layer==11?9200:4500)){ready.Add(small);continue;}
    var c=small.coords[0];
    float scale=layer==11?28f:room!=0?7f:11f;
    var id=(Mathf.FloorToInt(c.x/scale+.5f),y,Mathf.FloorToInt(c.z/scale+.5f),layer,room);
    if(!merged.TryGetValue(id,out var bin)){
     bin=new Block();bin.parts.Add(small.parts[0]);merged.Add(id,bin);
    }
    foreach(int k in small.indices)bin.indices.Add(bin.Vertex(small.coords[k]));
   }
   ready.AddRange(merged.Values);
   coverage.Seal();
   foreach(var b in ready){
    var first=b.parts[0];
    var mesh=new Mesh{name="Passage101 static depth"};
    owned.Add(mesh);
    if(b.coords.Count>65534)mesh.indexFormat=IndexFormat.UInt32;
    mesh.SetVertices(b.coords.ToArray());mesh.SetTriangles(b.indices.ToArray(),0,true);
    // Vertices are in world space. Keep the transform identity after parenting.
    var go=new GameObject("Depth101"){layer=first.gameObject.layer};
    go.transform.SetParent(root.transform,true);
    var filter=go.AddComponent<MeshFilter>();
    filter.sharedMesh=mesh;
    int before=owned.Count;
    if(first.gameObject.layer==0&&!Sun108.Build)coverage.Prepare(sunlight,filter,b.coords,b.indices,owned);
    if(b.covers.Count!=0)sunlight.Prepare(filter,b.coords,b.indices,b.covers,owned);
    var caster=go.AddComponent<MeshRenderer>();
    combined.Add(caster);
    caster.enabled=false;
    var box=mesh.bounds;
    var target=Subgrade132.Bind(box.center,box.extents+Vector3.one*.08f);
    if(target.surface&&!target.keepShadow)
     above.Add(new Surface{caster=caster,center=box.center,half=box.extents,target=target});
    caster.sharedMaterial=first.sharedMaterial;
    caster.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
    caster.receiveShadows=false;caster.lightProbeUsage=LightProbeUsage.Off;
    caster.reflectionProbeUsage=ReflectionProbeUsage.Off;
    caster.allowOcclusionWhenDynamic=false;
    // Keep the van's world-space cut and any non-default shadow layers.
    bool opaque=(go.layer==0||go.layer==11)&&
       !box.Intersects(new Bounds(new Vector3(14.68f,1.52f,-10.77f),new Vector3(.65f,1.2f,2.1f)));
    if(opaque&&before==owned.Count)immutable.Add((caster,mesh));
    else{
     if(opaque)switching152.Add(caster);
     mesh.UploadMeshData(true);
    }
    outputIndices+=b.indices.Count;Output+=b.coords.Count;
   }
#if PASSAGE_BAKE145
   coverage.Export();
#endif
   if(inputIndices!=outputIndices)throw new InvalidOperationException("Static shadow index count mismatch");
   // Commit after every cell is ready. Do not mix the two sets of casters.
   foreach(var item in originals)item.shadowCastingMode=ShadowCastingMode.Off;
   foreach(var item in combined)item.enabled=true;
   sunlight.Start(root);
   Camera.onPreCull+=(beforeCull??=(Camera.CameraCallback)Before144);
  }catch{Dispose();throw;}
 }
 sealed class Surface {
  public MeshRenderer caster;
  public Vector3 center,half;
  public Subgrade132.Target target;
 }
 readonly List<Surface> above=new List<Surface>();
 readonly Subgrade132 deep144=new Subgrade132();
 Camera.CameraCallback beforeCull;
 void Before144(Camera cam){
  if(!cam)return;
  Vector3 eye=cam.transform.position;
  bool active=PassageClimate.Ready93&&cam.cameraType==CameraType.Game&&!cam.orthographic&&!cam.stereoEnabled&&
   cam==Camera.main&&cam.nearClipPlane<=.45f&&Subgrade132.Sheltered(eye);
  if(!deep144.Select(eye,false,active))return;
  foreach(var entry in above){
   bool previous=entry.target.cut;
   deep144.Test(ref entry.target,entry.center,entry.half);
   if(previous!=entry.target.cut&&entry.caster)entry.caster.forceRenderingOff=entry.target.cut;
  }
 }
 public void Dispose(){
  if(beforeCull!=null)Camera.onPreCull-=beforeCull;
  above.Clear();
  sunlight.Dispose();
  for(int i=0;i<originals.Count;i++)if(originals[i])originals[i].shadowCastingMode=modes[i];
  foreach(var item in combined)if(item){item.enabled=false;UnityEngine.Object.Destroy(item.gameObject);}
  foreach(var mesh in owned)if(mesh)UnityEngine.Object.Destroy(mesh);
  if(solidDepth)UnityEngine.Object.Destroy(solidDepth);
  immutable.Clear();owned.Clear();combined.Clear();originals.Clear();modes.Clear();
 }
}

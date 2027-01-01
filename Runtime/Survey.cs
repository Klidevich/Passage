#if PASSAGE_SURVEY
using UnityEngine;
using EFT.Interactive;
using System;
using System.Collections.Generic;
using System.IO;
internal sealed partial class Visibility97 {
 readonly List<Vector3> opaque150=new();
 void Survey150(){
  var destination=System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath,"StreetSurvey.bin");
  using var w=new BinaryWriter(File.Create(destination));
  void Put(Vector3 a){w.Write(a.x);w.Write(a.y);w.Write(a.z);}
  w.Write(opaque150.Count/3);w.Write(items.Length);w.Write(LayoutHash(faces));
  foreach(var a in opaque150)Put(a);
  opaque150.Clear();
  foreach(var it in items){Put(it.c);Put(it.h);w.Write(it.spill!=null?2:it.gate?3:it.cellId<0?1:0);}
  var bins=new Dictionary<(int,int,int),(Vector3 lo,Vector3 hi)>();
  var points=new List<Vector3>();var indices=new List<int>();
  foreach(ref readonly var it in items.AsSpan()){
   var r=it.renderer;
   if(!r||it.crown||it.h.sqrMagnitude<2.8f||r.isPartOfStaticBatch||r.HasPropertyBlock()||
      r.GetComponentInParent<Rigidbody>()||r.GetComponentInParent<WorldInteractiveObject>()||
      !r.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh||!filter.sharedMesh.isReadable||
      filter.sharedMesh.subMeshCount!=1||filter.sharedMesh.GetTopology(0)!=MeshTopology.Triangles||
      r.sharedMaterials.Length!=1||r.sharedMaterial.shader.name!="Passage/Faceted"){
    w.Write(0);continue;
   }
   bins.Clear();
   Depth103.Read(filter.sharedMesh,points,indices);
   var m=r.localToWorldMatrix;
   for(int j=0;j<points.Count;j++){
    var p=points[j];
    points[j]=new Vector3(m.m00*p.x+m.m01*p.y+m.m02*p.z+m.m03,
                         m.m10*p.x+m.m11*p.y+m.m12*p.z+m.m13,
                         m.m20*p.x+m.m21*p.y+m.m22*p.z+m.m23);
   }
   for(int j=0;j+2<indices.Count;j+=3){
    var a=points[indices[j]];var b=points[indices[j+1]];var c=points[indices[j+2]];
    var x=(a+b+c)*(1f/6f);
    var key=((int)Math.Floor(x.x),(int)Math.Floor(x.y),(int)Math.Floor(x.z));
    var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
    if(bins.TryGetValue(key,out var old)){lo=Vector3.Min(lo,old.lo);hi=Vector3.Max(hi,old.hi);}
    bins[key]=(lo,hi);
   }
   if(bins.Count<2){w.Write(0);continue;}
   w.Write(bins.Count);
   foreach(var b in bins.Values){Put((b.lo+b.hi)*.5f);Put((b.hi-b.lo)*.5f+Vector3.one*.07f);}
  }
  Put(-FixedSky100.Direction);
  clip148.Write150(w);
 }
}
#endif

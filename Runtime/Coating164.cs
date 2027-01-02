using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;

internal static class Coating164 {
 // Edges47 has three circular covers. Each cap sector ABC was exported as
 // ABC + ACD, with D inside ABC at barycentric coordinates (.92,.04,.04).
 // ACD faces the other way on the same plane. Keep ABC and both rim faces.
 internal static int TerraceCaps(MeshFilter f,Models126 owner,float crossY){
  var src=f.sharedMesh;
  if(!owner||!src||!src.isReadable||src.subMeshCount!=1||src.vertexCount!=432)return 0;
  var t=src.triangles;
  if(t.Length!=648)return 0;
  var pts=src.vertices;
  var keep=new List<int>(432);
  int overlaps=0;
  for(int i=0;i<t.Length;i+=6){
   if(t[i+3]!=t[i]||t[i+4]!=t[i+2])return 0;
   V a=pts[t[i]],b=pts[t[i+1]],c=pts[t[i+2]],d=pts[t[i+5]];
   V u=b-a,v=c-a;
   bool cap=Mathf.Abs(u.y)<.00001f&&Mathf.Abs(v.y)<.00001f&&Mathf.Abs(d.y-a.y)<.00001f
            &&Mathf.Abs(Mathf.Abs(V.Cross(u,v).y)-crossY)<.0001f
            &&(d-a-.04f*(u+v)).sqrMagnitude<1e-8f;
   if(cap)overlaps++;
   for(int j=0;j<(cap?3:6);j++)keep.Add(t[i+j]);
  }
  if(overlaps!=3*2*12)return 0;
  var mesh=owner.Own(UnityEngine.Object.Instantiate(src));mesh.name=src.name;
  mesh.SetTriangles(keep.ToArray(),0);
  f.sharedMesh=mesh;
  return overlaps;
 }

 // The cabinet's large end plates share an atlas with the meters. Recoat
 // only those faces. The front labels, key, meter glass and hinges stay intact.
 internal static bool Enamel(MeshFilter f,MeshRenderer renderer,Models126 owner){
  var src=f.sharedMesh;
  if(!owner||!src.isReadable||src.subMeshCount!=1||renderer.sharedMaterials.Length!=1)return false;
  var pts=src.vertices;var t=src.triangles;
  var rest=new List<int>();var panels=new List<int>();
  var mat=f.transform.localToWorldMatrix;
  var b=renderer.bounds;bool across=b.size.x>b.size.z;
  for(int i=0;i<t.Length;i+=3){
   V a=mat.MultiplyPoint3x4(pts[t[i]]),u=mat.MultiplyPoint3x4(pts[t[i+1]]),v=mat.MultiplyPoint3x4(pts[t[i+2]]);
   var n=V.Cross(u-a,v-a);var off=(a+u+v)/3-b.center;
   bool end=across?Mathf.Abs(n.normalized.x)>.97f&&Mathf.Abs(off.x)>.43f*b.size.x:
                   Mathf.Abs(n.normalized.z)>.97f&&Mathf.Abs(off.z)>.43f*b.size.z;
   var target=end?panels:rest;
   target.Add(t[i]);target.Add(t[i+1]);target.Add(t[i+2]);
  }
  if(rest.Count==0||panels.Count==0)return false;
  var m=owner.Own(UnityEngine.Object.Instantiate(src));m.name=src.name;
  var original=renderer.sharedMaterial;
  var paint=owner.Own(new Material(original));
  paint.name="ГРЩ • эмаль";
  paint.SetFloat("_Mix",.92f);paint.SetColor("_Tint",new Color(.39f,.49f,.435f,1));
  m.subMeshCount=2;m.SetTriangles(rest.ToArray(),0);m.SetTriangles(panels.ToArray(),1);
  f.sharedMesh=m;renderer.sharedMaterials=new[]{original,paint};
  return true;
 }

 // The thin folds, locks and frame use distinct meshes. Give the hardware
 // a real stand-off. Move coincident copies of a vertex together so the
 // side triangles stay connected to the face, including at the UV seams.
 internal static bool Hardware(MeshFilter f,Models126 owner){
  var src=f.sharedMesh;
  float separation=src.name switch{
   "Plant_cargo_iron"=>.0036f,"Plant_cargo_fittings"=>.0068f,
   "Plant_cargo_locks"=>.009f,"Plant_cargo_zinc"=>.0045f,_=>0};
  if(!owner||!src.isReadable||separation==0)return false;
  var vertices=src.vertices;var t=src.triangles;
  var offset=new Dictionary<V,V>();
  for(int i=0;i<t.Length;i+=3){
   V a=vertices[t[i]],b=vertices[t[i+1]],c=vertices[t[i+2]];
   var n=V.Cross(b-a,c-a);
   if(n.sqrMagnitude<1e-10f)continue;
   n.Normalize();
   for(int j=0;j<3;j++){
    var p=vertices[t[i+j]];
    offset.TryGetValue(p,out var prior);
    offset[p]=prior+n;
   }
  }
  for(int i=0;i<vertices.Length;i++)
   if(offset.TryGetValue(vertices[i],out V n))vertices[i]+=n.normalized*separation;
  var m=owner.Own(UnityEngine.Object.Instantiate(src));m.name=src.name;
  m.vertices=vertices;m.RecalculateBounds();f.sharedMesh=m;
  return true;
 }
}

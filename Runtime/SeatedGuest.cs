using UnityEngine;
using System.Text.RegularExpressions;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // At the fitted size the shoulder blades already touch the operating table.
  // Relax the neck, pelvis and legs by the clearances measured along its axis.
  void RestOnTable(Transform at,MeshFilter[] parts){
   var frame=Matrix4x4.TRS(at.position,at.rotation,Vector3.one).inverse;
   float Drop(float x){
    float head=.031f*Mathf.SmoothStep(0,1,(-x-.48f)/.22f);
    float hips=.014f*Mathf.SmoothStep(0,1,(x+.40f)/.36f);
    float heels=.027f*Mathf.SmoothStep(0,1,(x-.06f)/.62f);
    return head+hips+heels;
   }
   float headGap=1,heelGap=1,hipGap=1;
   foreach(var f in parts){
    var src=f.sharedMesh;
    var m=Temp(UnityEngine.Object.Instantiate(src));m.name=src.name;
    var space=frame*f.transform.localToWorldMatrix;var back=space.inverse;
    var points=m.vertices;var normals=m.normals;
    var normalToFrame=back.transpose;var normalToMesh=space.transpose;
    for(int i=0;i<points.Length;i++){
     var p=space.MultiplyPoint3x4(points[i]);
     p.y-=Drop(p.x);
     // Table top is 5 mm above this anchor. Avoid hard cuts in the clothing.
     p.y=Mathf.Max(-.001f,p.y);
     if(p.x<-.68f)headGap=Mathf.Min(headGap,p.y-.005f);
     if(p.x>.6f)heelGap=Mathf.Min(heelGap,p.y-.005f);
     if(Mathf.Abs(p.x)<.16f)hipGap=Mathf.Min(hipGap,p.y-.005f);
     points[i]=back.MultiplyPoint3x4(p);
     if(normals.Length==points.Length){
      var n=normalToFrame.MultiplyVector(normals[i]);
      n.x+=n.y*(Drop(p.x+.001f)-Drop(p.x-.001f))/.002f;
      normals[i]=normalToMesh.MultiplyVector(n).normalized;
     }
    }
    m.vertices=points;if(normals.Length==points.Length)m.normals=normals;
    m.RecalculateBounds();f.sharedMesh=m;
   }
   PassageClimate.Log.LogInfo($"Passazh table clearance mm head={headGap*1000:F1} hips={hipGap*1000:F1} heels={heelGap*1000:F1}");
  }

  // A single seated guest. Work on instance copies after fitting the original
  // bounds so that other occurrences of the same mesh keep their source pose.
  void SeatedGuest(Transform at,MeshFilter[] parts){
   var omit=new Regex("USEC_head|glasses_m_frame|mask_skull|backpack_Takedown|USEC.face",RegexOptions.IgnoreCase);
   var frame=Matrix4x4.TRS(at.position,at.rotation,Vector3.one).inverse;
   int removed=0,bent=0;
   foreach(var f in parts){
    var src=f.sharedMesh;
    var m=Temp(UnityEngine.Object.Instantiate(src));m.name=src.name;
    var materials=f.GetComponent<MeshRenderer>().sharedMaterials;
    var space=frame*f.transform.localToWorldMatrix;var back=space.inverse;
    var points=m.vertices;
    for(int i=0;i<points.Length;i++){
     var p=space.MultiplyPoint3x4(points[i]);
     if(p.x>=-.055f)continue;
     // Rotate the shins about the transverse knee axis. Smooth the bend
     // across a short band of fabric and keep the soles on the floor.
     float u=Mathf.SmoothStep(0,1,(-p.x-.055f)/.23f);
     float a=.633f*u,c=Mathf.Cos(a),s=Mathf.Sin(a);
     float x=p.x+.132f,y=p.y-.234f;
     p.x=-.132f+c*x-s*y;
     p.y=Mathf.Max(-.34f,.234f+s*x+c*y);
     points[i]=back.MultiplyPoint3x4(p);bent++;
    }
    m.vertices=points;
    for(int j=0;j<m.subMeshCount;j++){
     string name=j<materials.Length&&materials[j]?materials[j].name:"";
     if(omit.IsMatch(name)||omit.IsMatch(src.name)){
      m.SetTriangles(System.Array.Empty<int>(),j);removed++;
     }
    }
    m.RecalculateBounds();m.RecalculateNormals();
    if(m.uv.Length==m.vertexCount)m.RecalculateTangents();
    f.sharedMesh=m;
   }
   PassageClimate.Log.LogInfo("Passazh guest pose vertices="+bent+" masked="+removed);
  }
 }
}

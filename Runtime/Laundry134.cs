using System.Collections.Generic;
using UnityEngine;
using V134=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // The door cuts and windows are already in the interior wall triangles.
  // Clip those faces to the coat of paint, without filling any opening.
  void Laundry134(Transform host){
   if(byId==null)return;
   void Stripe(string room,int seed,float x0,float x1,float z0,float z1){
    if(!byId.TryGetValue(room,out var renderers))return;
    const float low=1.245f,high=1.352f;
    var pts=new List<V134>();
    var uv=new List<Vector2>();
    var tri=new List<int>();
    var a=new List<V134>(6);
    var b=new List<V134>(6);
    void Cut(List<V134> input,List<V134> output,float y,bool above){
     output.Clear();
     if(input.Count==0)return;
     var prev=input[input.Count-1];
     bool keep=above?prev.y>=y:prev.y<=y;
     foreach(var p in input){
      bool inside=above?p.y>=y:p.y<=y;
      if(inside!=keep)output.Add(V134.Lerp(prev,p,(y-prev.y)/(p.y-prev.y)));
      if(inside)output.Add(p);
      prev=p;keep=inside;
     }
    }
    foreach(var r in renderers){
     if(!r||!r.enabled)continue;
     var f=r.GetComponent<MeshFilter>();
     if(!f||!f.sharedMesh||!f.sharedMesh.isReadable||f.sharedMesh.name!=room+"|"+room+"|wall")continue;
     var m=host.worldToLocalMatrix*f.transform.localToWorldMatrix;
     var p=f.sharedMesh.vertices;
     var ix=f.sharedMesh.triangles;
     for(int j=0;j<p.Length;j++)p[j]=m.MultiplyPoint3x4(p[j]);
     for(int i=0;i+2<ix.Length;i+=3){
      var u=p[ix[i]];var v=p[ix[i+1]];var w=p[ix[i+2]];
      var n=V134.Cross(v-u,w-u).normalized;
      bool end=Mathf.Abs(n.z)>.999f;
      if(!end&&Mathf.Abs(n.x)<.999f)continue;
      // Only the four room-facing planes, never the outer side or a reveal.
      float plane=end?(n.z>0?z0:z1):(n.x>0?x0:x1);
      if(Mathf.Abs((end?u.z:u.x)-plane)>.002f)continue;
      a.Clear();a.Add(u);a.Add(v);a.Add(w);
      Cut(a,b,low,true);Cut(b,a,high,false);
      if(a.Count<3)continue;
      bool splash=room=="a:08"&&n.z>.999f;
      int first=pts.Count;
      foreach(var pt in a){
       pts.Add(pt+n*.0022f);
       float along=end?pt.x-x0:pt.z-z0;
       uv.Add(new Vector2(along/12f,((splash?33f:1f)+30f*(pt.y-low)/(high-low))/64f));
      }
      for(int j=2;j<a.Count;j++){tri.Add(first);tri.Add(first+j-1);tri.Add(first+j);}
     }
    }
    if(tri.Count==0)return;
    var paint=new ScuffMask(1536,64,seed);
    for(int col=0;col<paint.width;col++){
     float x=x0+(col+.5f)/128f;
     for(int row=1;row<63;row++){
      int y=row%32;
      if(y==0||y==31)continue;
      float edge=Mathf.Min(y,31-y);
      if(edge<3&&paint.Range(0,1)<.23f)continue;
      if(row>=32){
       // Water beside the washer bank and its existing upright at X 8.77.
       float drift=.009f*Mathf.Sin(y*.27f+x*3);
       float gap=Mathf.Min(Mathf.Abs(x-7.536f+drift)*.42f,Mathf.Abs(x-8.77f+drift));
       if(gap<.012f+.048f*(1-y/32f)+paint.Range(0,.024f))continue;
      }
      int grey=(int)paint.Range(91,106);
      paint.pixels[row*paint.width+col]=new Color32((byte)(grey-29),(byte)grey,(byte)(grey-5),222);
     }
    }
    string label="Прачечная · эмаль "+room;
    var mat=Mask132(paint,label,.29f);
    mat.SetFloat("_Wet",.226f);
    var mesh=Temp(new Mesh{name=label});
    mesh.SetVertices(pts);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
    mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
    var band=Node(label,host);
    band.AddComponent<MeshFilter>().sharedMesh=mesh;
    var mr=band.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
    mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    PassageClimate.Log.LogInfo("Passazh enamel 304 "+room+" faces="+tri.Count/3);
   }
   Stripe("a:05",3045,5.103f,14.897f,59.103f,65.897f);
   Stripe("a:08",3048,5.103f,16.897f,51.103f,58.897f);
   Stripe("a:10",30410,22.103f,27.897f,51.103f,58.897f);
  }
 }
}

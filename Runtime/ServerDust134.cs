using System.Collections.Generic;
using UnityEngine;
using V134=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // Cabinet B has a single submesh. The horizontal slots are in the
  // original diffuse atlas, mirrored across its two lateral panels.
  void ServerDust134(Transform host){
   if(!loose)return;
   var item=loose.transform.Find("V19_2:16_1293 · Lab_Server_Cabinet_B");
   if(!item)return;
   foreach(var f in item.GetComponentsInChildren<MeshFilter>(true)){
    var src=f.sharedMesh;
    if(!src||!src.isReadable||src.name!="Lab_Server_Cabinet_B_LOD0"||
       src.vertexCount!=398||src.subMeshCount!=1)continue;
    var ix=src.triangles;var v=src.vertices;var uv=src.uv;
    if(ix.Length!=948||uv.Length!=v.Length)continue;
    var pos=new List<V134>();
    var map=new List<Vector2>();
    var local=host.worldToLocalMatrix*f.transform.localToWorldMatrix;
    // Restrict the transfer to the lower cheeks. The grip at U .38,
    // the lock at .45 and the front panel are outside this UV window.
    const float left=.706f,bottom=.073f,width=.218f,height=.155f;
    for(int k=0;k<ix.Length;k+=3){
     int a=ix[k],b=ix[k+1],c=ix[k+2];
     if(Mathf.Abs(Mathf.Abs(v[a].x)-.5f)>.001f||Mathf.Abs(v[a].x-v[b].x)>.001f||
        Mathf.Abs(v[a].x-v[c].x)>.001f)continue;
     if(Mathf.Max(uv[a].x,Mathf.Max(uv[b].x,uv[c].x))<left||
        Mathf.Min(uv[a].x,Mathf.Min(uv[b].x,uv[c].x))>left+width||
        Mathf.Min(uv[a].y,Mathf.Min(uv[b].y,uv[c].y))>bottom+height||
        Mathf.Max(uv[a].y,Mathf.Max(uv[b].y,uv[c].y))<bottom)continue;
     var shift=local.MultiplyVector(V134.right).normalized*(Mathf.Sign(v[a].x)*.0015f);
     void Point(int j){
      pos.Add(local.MultiplyPoint3x4(v[j])+shift);
      map.Add(new Vector2((uv[j].x-left)/width,(uv[j].y-bottom)/height));
     }
     Point(a);Point(local.determinant>0?b:c);Point(local.determinant>0?c:b);
    }
    if(pos.Count==0)return;
    var dust=new ScuffMask(224,160,16033);
    for(int j=5;j<dust.height-5;j++)for(int i=5;i<dust.width-5;i++){
     float x=(left+width*(i+.5f)/dust.width)*730f;
     float y=(1-bottom-height*(j+.5f)/dust.height)*730f;
     float amount=0;
     for(int row=0;row<5;row++){
      float dy=y-(589.5f+row*13.4f);
      float dx=Mathf.Abs(x-593.5f);
      if(dx>(row==0||row==4?23:57)||row>0&&row<4&&dx<6)continue;
      if(Mathf.Abs(dy)<4.2f){amount=0;break;}
      if(dy>4.2f&&dy<9.2f)amount=Mathf.Max(amount,(9.2f-dy)*.156f);
     }
     if(amount<.14f||dust.Range(0,1)>amount)continue;
     dust.pixels[j*dust.width+i]=new Color32(130,113,91,(byte)dust.Range(62,137));
    }
    var mat=Mask132(dust,"Серверная · налёт под щелями 1293",.21f);
    var overlay=Temp(new Mesh{name=mat.name});
    var triangles=new int[pos.Count];
    for(int j=0;j<triangles.Length;j++)triangles[j]=j;
    overlay.SetVertices(pos);overlay.SetUVs(0,map);overlay.SetTriangles(triangles,0);
    overlay.RecalculateNormals();overlay.RecalculateTangents();overlay.RecalculateBounds();
    var obj=Node(mat.name,host);
    obj.AddComponent<MeshFilter>().sharedMesh=overlay;
    var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
    mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    PassageClimate.Log.LogInfo("Passazh rack 1603 cheeks="+triangles.Length/3);
    return;
   }
  }
 }
}

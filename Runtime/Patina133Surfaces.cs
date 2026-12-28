using System;
using UnityEngine;
using Pt133=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  sealed partial class ScuffMask {
   public void Patch133(){
    // Oxidised joints and a worn perimeter. The centre remains permeable
    // to the existing high-frequency floor pattern.
    for(int y=1;y<height-1;y++)for(int x=1;x<width-1;x++){
     int edge=Mathf.Min(Mathf.Min(x,width-1-x),Mathf.Min(y,height-1-y));
     if(edge==1&&Range(0,1)<.54f||edge>4&&Range(0,1)<.64f)continue;
     int grey=edge<4?(int)Range(57,86):(int)Range(112,147);
     pixels[y*width+x]=new Color32((byte)grey,(byte)(grey*.943f),(byte)(grey*.852f),(byte)Range(64,163));
    }
   }
   public void Patina133(bool cloth){
    for(int y=2;y<height-2;y++)for(int x=2;x<width-2;x++){
     float u=(x+.5f)/width,v=(y+.5f)/height;
     float f=cloth?Mathf.Sin(v*Mathf.PI):Mathf.Clamp01((.144f-v+.017f*Mathf.Sin(29*u))*9);
     f*=Mathf.Sin(u*Mathf.PI);
     if(Range(.02f,1)>.57f*f)continue;
     float fade=Range(.76f,1.12f);
     var colour=cloth?new Color32(145,133,117,129):new Color32(139,105,71,196);
     colour.r=(byte)(colour.r*fade);colour.g=(byte)(colour.g*fade);colour.b=(byte)(colour.b*fade);
     pixels[y*width+x]=colour;
    }
   }
  }

  // This is a conforming decal. Retain the source triangle boundaries
  // and leave all imported materials, normals, and hit meshes untouched.
  void TopPrint133(Transform host,string name,bool cloth,Pt133 centre,float yaw,float w,float d){
   if(!loose)return;
   var item=loose.transform.Find(name);
   if(!item)return;
   var undo=Quaternion.Euler(0,-yaw,0);
   var vertices=new System.Collections.Generic.List<Pt133>();
   var uv=new System.Collections.Generic.List<Vector2>();
   foreach(var f in item.GetComponentsInChildren<MeshFilter>(true)){
    var mesh=f.sharedMesh;
    if(!mesh||!mesh.isReadable)continue;
    var m=host.worldToLocalMatrix*f.transform.localToWorldMatrix;
    var sign=Mathf.Sign(m.determinant);
    var pts=mesh.vertices;
    for(int k=0;k<pts.Length;k++)pts[k]=m.MultiplyPoint3x4(pts[k]);
    var tri=mesh.triangles;
    void Add(Pt133 p){
     var q=undo*(p-centre);
     vertices.Add(p+Pt133.up*.0018f);
     uv.Add(new Vector2(q.x/w+.5f,q.z/d+.5f));
    }
    for(int k=0;k+2<tri.Length;k+=3){
     var a=pts[tri[k]];var b=pts[tri[k+1]];var c=pts[tri[k+2]];
     if(Pt133.Cross(b-a,c-a).normalized.y*sign<(cloth?.58f:.981f))continue;
     if(Mathf.Min(a.y,Mathf.Min(b.y,c.y))<centre.y-(cloth?.088f:.009f))continue;
     Add(a);Add(sign>0?b:c);Add(sign>0?c:b);
    }
   }
   if(vertices.Count==0)return;
   var ix=new int[vertices.Count];for(int i=0;i<ix.Length;i++)ix[i]=i;
   var stamp=new ScuffMask(384,cloth?75:165,cloth?1610:807);
   stamp.Patina133(cloth);
   var material=Mask132(stamp,cloth?"Налёт на рулоне":"Стойка · кромка",.235f);
   var overlay=Temp(new Mesh{name=material.name});
   overlay.SetVertices(vertices);overlay.SetUVs(0,uv);overlay.SetTriangles(ix,0);
   overlay.RecalculateNormals();overlay.RecalculateTangents();overlay.RecalculateBounds();
   var obj=Node(material.name,host);
   obj.AddComponent<MeshFilter>().sharedMesh=overlay;
   var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=material;
   mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   PassageClimate.Log.LogInfo("Passazh contact "+name+" triangles="+ix.Length/3);
  }

  void Pharmacy133(Transform host){
   if(byId==null||papers==null||papers.Length<2||!byId.TryGetValue("1:24",out var surfaces))return;
   foreach(var renderer in surfaces){
    var f=renderer.GetComponent<MeshFilter>();
    if(!f||!f.sharedMesh||!f.sharedMesh.isReadable||f.sharedMesh.name!="1:24|1:24|wall")continue;
    var m=host.worldToLocalMatrix*f.transform.localToWorldMatrix;
    var pts=f.sharedMesh.vertices;var ix=f.sharedMesh.triangles;
    for(int j=0;j<pts.Length;j++)pts[j]=m.MultiplyPoint3x4(pts[j]);
    void Sheet(float x,float z,int index,Pt133 n){
     var wall=new Support132(z-.22f,1.999f,45,73);
     for(int j=0;j+2<ix.Length;j+=3){
      var a=pts[ix[j]];var b=pts[ix[j+1]];var c=pts[ix[j+2]];
      if(Mathf.Abs(a.x-x)>.06f||Mathf.Abs(a.x-b.x)>.001f||Mathf.Abs(a.x-c.x)>.001f)continue;
      wall.Face(a.x,new Vector2(a.z,a.y),new Vector2(b.z,b.y),new Vector2(c.z,c.y));
     }
     if(!wall.Fit(true,out var patch))return;
     var side=Pt133.Cross(n,Pt133.up).normalized;
     var low=patch.center+n*.003f-Pt133.up*(index==0?.21f:.118f);
     PrintOn(host,"Аптека · листок "+index,new Island(papers[index]),index==0?.21f:.149f,index==0?.277f:.189f,Pt133.up,p=>low+p*side);
     PassageClimate.Log.LogInfo("Passazh pharmacy "+index+" at="+low);
    }
    Sheet(27.1f,7.83f,0,Pt133.right);
    Sheet(32.9f,5.878f,1,Pt133.left);
    break;
   }
  }

  // Keep original colour, relief, lighting and existing wet meshes.
  // Only the named renderer gets a roughness map, never its shared material.
  void Rough134(MeshRenderer target,string label,int rough,int seed){
   var surface=Temp(new Texture2D(64,64,TextureFormat.RGBA32,true,true){
    name=label,wrapMode=TextureWrapMode.Repeat});
   var values=new Color32[64*64];
   var noise=new System.Random(seed);
   for(int k=0;k<values.Length;k++){
    var g=(byte)(rough+noise.Next(-8,9));
    values[k]=new Color32(g,g,g,255);
   }
   surface.SetPixels32(values);surface.Apply(true,true);
   var settings=new MaterialPropertyBlock();
   target.GetPropertyBlock(settings);
   settings.SetTexture("_Rough",surface);
   target.SetPropertyBlock(settings);
  }
  void Passage44Finish134(){
   // The tunnel itself is one continuous slab with repeating XZ UVs.
   // Its two adjoining rooms have distinct floor renderers.
   void End(string id,int rough,int seed){
    if(byId==null||!byId.TryGetValue(id,out var room))return;
    string key=id+"|"+id+"|floor";
    foreach(var target in room){
     if(!target||!target.sharedMaterial||!target.sharedMaterial.HasProperty("_Rough"))continue;
     var filter=target.GetComponent<MeshFilter>();
     if(!filter||!filter.sharedMesh||filter.sharedMesh.name!=key)continue;
     Rough134(target,"Переход 44 · "+id,rough,seed);
     PassageClimate.Log.LogInfo("Passazh tile 1907 "+key+" rough="+rough);
     return;
    }
   }
   End("b:35",158,190735);
   End("b:37",214,190737);
  }
  void Shower133(){
   Passage44Finish134();
   if(byId==null||!byId.TryGetValue("a:07",out var bath))return;
   foreach(var target in bath){
    if(!target||!target.sharedMaterial||!target.sharedMaterial.HasProperty("_Rough"))continue;
    var f=target.GetComponent<MeshFilter>();
    if(!f||!f.sharedMesh)continue;
    bool floor=f.sharedMesh.name=="a:07|a:07|floor";
    if(!floor&&f.sharedMesh.name!="a:07|a:07|wall")continue;
    Rough134(target,floor?"Душевая · матовый пол":"Душевая · глазурь",floor?210:167,floor?8061:8062);
    PassageClimate.Log.LogInfo("Passazh tile 806 "+f.sharedMesh.name);
   }
  }
 }
}

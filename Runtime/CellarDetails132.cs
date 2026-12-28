using System;
using UnityEngine;
using V132=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  sealed partial class ScuffMask {
   // Two scuffed runners; the print breaks up as their weight shifts.
   public void Skid132(){
    var bare=new Color32(112,91,67,255);
    float verge=Width*.49f;
    for(int side=-1;side<=1;side+=2){
     for(int k=0;k<8;k++){
      float z=side*.178f+Range(-.034f,.036f);
      float load=Range(.22f,.62f);
      for(float x=-verge;x<verge;x+=.011f){
       float edge=Mathf.Clamp01((verge-Mathf.Abs(x))*7f);
       if(Range(0,1)<.23f)continue;
       float y=z+.017f*Mathf.Sin(3.2f*x)+Range(-.0021f,.0021f);
       Mark(x,y,Range(.009f,.038f),Range(.002f,.012f),0,k<4?mud:bare,load*edge);
      }
     }
    }
   }
   public void BrickDust132(){
    var powder=new Color32(151,133,108,255);
    var chips=new Color32(138,79,51,255);
    for(int i=0;i<650;i++){
     float x=Range(-1,1);
     float u=Mathf.Abs(x);
     float y=Range(-.244f,.25f)*(1-u*.35f);
     float k=(1-u*u)*Mathf.Clamp01(1.16f-Mathf.Abs(y)*2.65f);
     float s=Range(.004f,.064f);
     Mark(x,y,s,s*Range(.18f,.89f),Range(0,6),i%4==0?chips:powder,k*Range(.26f,.89f));
    }
   }
   public void Abrasion132(){
    for(int k=0;k<4;k++){
     float y=-.03f+k*.017f;
     for(float x=-.12f;x<.107f;x+=.004f)
      if(Range(0,1)>.25f)Mark(x,y+.008f*Mathf.Sin(x*21),.007f,.0047f,0,dried,.58f-1.6f*x);
    }
   }
   public void Shelf132(){
    for(int j=1;j<height-1;j++)for(int i=1;i<width-1;i++){
     float x=(i+.5f)/Rate-Width*.5f,z=(j+.5f)/Rate;
     float aged=Range(.31f,1f)*Mathf.Lerp(.48f,1,z/Height);
     // A pair of missing files and a four-finger swipe on the front lip.
     float w=Mathf.Min(.62f,Width);
     if(Mathf.Abs(x+.21f*w)<.119f*w&&z>.047f&&z<.253f)aged*=.14f;
     if(Mathf.Abs(x-.152f*w+.079f*z)<.108f*w&&z>.031f&&z<.244f)aged*=.22f;
     for(int f=0;f<4;f++)
      if(z<.081f+.014f*f&&Mathf.Abs(x-.244f*w-.02f*f-.024f*Mathf.Sin(z*11))<.0074f)aged*=.14f;
     if(aged<.28f)continue;
     int k=(int)Range(97,152);
     pixels[j*width+i]=new Color32((byte)k,(byte)(k*.91f),(byte)(k*.78f),(byte)(255*aged));
    }
   }
  }

 // Imported shelves and the clipped wall in 21 are triangulated fans,
 // not necessarily two triangles with an identical bounding rectangle.
 // Sample the union of coplanar faces at 1 cm, then inset the print.
 sealed class Support132 {
  readonly int width,height;
  readonly float left,bottom;
  readonly System.Collections.Generic.Dictionary<int,bool[,]> layers=new System.Collections.Generic.Dictionary<int,bool[,]>();
  public Support132(float x,float y,int w,int h){left=x;bottom=y;width=w;height=h;}
  public void Face(float depth,Vector2 a,Vector2 b,Vector2 c){
   float Edge(Vector2 p,Vector2 q,Vector2 v)=>(q.x-p.x)*(v.y-p.y)-(q.y-p.y)*(v.x-p.x);
   if(Mathf.Abs(Edge(a,b,c))<.000015f)return;
   Vector2 lo=Vector2.Min(a,Vector2.Min(b,c)),hi=Vector2.Max(a,Vector2.Max(b,c));
   int l=Mathf.Max(0,Mathf.FloorToInt((lo.x-left)*100)),r=Mathf.Min(width-1,Mathf.CeilToInt((hi.x-left)*100));
   int d=Mathf.Max(0,Mathf.FloorToInt((lo.y-bottom)*100)),u=Mathf.Min(height-1,Mathf.CeilToInt((hi.y-bottom)*100));
   if(r<l||u<d)return;
   int layer=Mathf.RoundToInt(depth*1000);
   if(!layers.TryGetValue(layer,out var grid))layers.Add(layer,grid=new bool[width,height]);
   for(int y=d;y<=u;y++)for(int x=l;x<=r;x++){
    var p=new Vector2(left+x*.01f,bottom+y*.01f);
    float ab=Edge(a,b,p),bc=Edge(b,c,p),ca=Edge(c,a,p);
    if((ab>=-.000001f&&bc>=-.000001f&&ca>=-.000001f)||(ab<=.000001f&&bc<=.000001f&&ca<=.000001f))grid[x,y]=true;
   }
  }
  public bool Fit(bool wall,out Bounds best){
   best=default;
   float score=float.MinValue;
   foreach(var layer in layers){
    float depth=layer.Key*.001f;
    var run=new int[width];
    for(int y=0;y<height;y++)for(int x=0;x<width;x++){
     run[x]=layer.Value[x,y]?run[x]+1:0;
     int h=run[x];
     for(int i=x;i>=0&&h>0;i--){
      h=Mathf.Min(h,run[i]);float w=(x-i)*.01f,t=(h-1)*.01f;
      if(w<(wall ? .39f : .32f)||t<(wall ? .66f : .19f))continue;
      float cx=left+(x+i)*.005f,cy=bottom+y*.01f-t*.5f;
      float quality=wall?w*t-.42f*Mathf.Abs(cy+1.48f)-depth:w*t-.33f*Mathf.Abs(depth+1.39f);
      if(quality<=score)continue;
      score=quality;
      best=wall?new Bounds(new V132(depth,cy,cx),new V132(0,t,w)):
                new Bounds(new V132(cx,depth,cy),new V132(w,0,t));
     }
    }
   }
   return score>float.MinValue;
  }
 }

  void DustFiles132(Transform host) {
   if(!loose)return;
  // The storefront shelf at the opposite wall is the alternate support
  // if the bookcase is absent or has no exposed boards in this LOD.
  bool Probe(bool alternate,out Bounds support){
  support=default;
  var rack=loose.transform.Find(alternate?"V19_b:16_0471 · shelf_store_small_01":"R130_b:16_0637 · Bookcase_01");
  if(!rack)return false;
  var supports=alternate?new Support132(29.84f,12.95f,75,75):new Support132(29.04f,17.15f,160,63);
  int scanned=0,flat=0;
   foreach(var f in rack.GetComponentsInChildren<MeshFilter>(true)){
    var mesh=f.sharedMesh;
    if(!mesh||!mesh.isReadable)continue;
   scanned++;
   var pts=mesh.vertices;
    var tri=mesh.triangles;
    var matrix=host.worldToLocalMatrix*f.transform.localToWorldMatrix;
   float determinant=matrix.determinant;
   for(int i=0;i<pts.Length;i++)pts[i]=matrix.MultiplyPoint3x4(pts[i]);
    for(int i=0;i+2<tri.Length;i+=3){
     var a=pts[tri[i]];var b=pts[tri[i+1]];var c=pts[tri[i+2]];
    if(a.y< -2.35f||a.y>-.76f||Mathf.Abs(a.y-b.y)>.001f||Mathf.Abs(a.y-c.y)>.001f)continue;
    if(V132.Cross(b-a,c-a).y*determinant<=0)continue;
    flat++;
    supports.Face((a.y+b.y+c.y)/3,new Vector2(a.x,a.z),new Vector2(b.x,b.z),new Vector2(c.x,c.z));
    }
   }
  if(supports.Fit(false,out support))return true;
  PassageClimate.Log.LogInfo("Passazh archive dust probe "+rack.name+" readable="+scanned+" horizontal="+flat);
  return false;
  }
  if(!Probe(false,out var best)&&!Probe(true,out best)){
   PassageClimate.Log.LogInfo("Passazh archive dust skipped, no matching shelf");return;
   }
   var dust=new ScuffMask(Mathf.FloorToInt(Mathf.Min(1.25f,best.size.x-.05f)*256),
                          Mathf.FloorToInt((best.size.z-.036f)*256),1616);
   dust.Shelf132();
   var mat=Mask132(dust,"Архив · снятые папки",.355f);
   var low=new V132(best.center.x,best.max.y+.0018f,best.min.z+.018f);
   PrintOn(host,mat.name,new Island(mat),dust.Width,dust.Height,V132.forward,x=>low+x*V132.right);
   PassageClimate.Log.LogInfo("Passazh archive dust "+best);
  }

  Material Mask132(ScuffMask brush,string label,float cut){
   var tex=Temp(new Texture2D(brush.width,brush.height,TextureFormat.RGBA32,true,false){
    name=label,wrapMode=TextureWrapMode.Clamp,anisoLevel=4,filterMode=FilterMode.Trilinear});
   tex.SetPixels32(brush.pixels);tex.Apply(true,true);
   var m=Temp(new Material(Lookup("Passage/Local09")){name=label,mainTexture=tex});
   m.DisableKeyword("PASSAGE_RIGID102");m.SetFloat("_Cut",cut);m.SetFloat("_Wet",.042f);
   return m;
  }

  // A second short contact is on the interior bracing board. Its dimensions
  // come from PassazhBreach.Barricade; do not project through the door.
  void BoardTrace132(Transform host){
   var right=new V132(1,.073f,0).normalized;
   var up=new V132(-right.y,right.x,0);
   var stain=new ScuffMask(69,32,220132);
   stain.Abrasion132();
   var mat=Mask132(stain,"Упор · след на верхней доске",.23f);
   var start=new V132(17.982f,-.713f,9.951f)-.462f*right-.0625f*up;
   PrintOn(host,mat.name,new Island(mat),stain.Width,stain.Height,up,x=>start+x*right);
  }

  // The door's cooked mesh, collider and all hardware remain untouched.
  // Rotate one of the loose planks from the measured floor to the front
  // of the refrigerator. The usable crate lid stays west of the brace.
  void Brace132(){
   if(!loose)return;
   var plank=loose.transform.Find("Late82_5 · Wooden_plank_broken_03");
   if(!plank)return;
   var toe=new V132(17.979f,-2.588f,8.073f);
   var top=new V132(17.991f,-.946f,9.127f);
   var along=(top-toe).normalized;
   var face=V132.Cross(along,V132.right).normalized;
   plank.localRotation=Quaternion.LookRotation(V132.Cross(along,face),face);
   plank.localPosition=(toe+top)*.5f-.013f*face;
   PassageClimate.Log.LogInfo("Passazh cellar 132 braced Late82_5");
  }

  // Surface.Quad writes four independent vertices per face. Preserve the
  // original mortar webs and their hit meshes. Split faces sample a cleaned
  // core of the surrounding brick atlas, with one flat tint per physical face.
  void Reveal132(MeshFilter f,Material wall){
   var src=f.sharedMesh;
   if(!src||!src.isReadable)return;
   var v=src.vertices;
   var normals=src.normals;
   if(v.Length%4!=0||normals.Length!=v.Length)return;
   var uv=new Vector2[v.Length];
   var colours=new Color32[v.Length];
   for(int i=0;i<v.Length;i+=4){
    var u=v[i+1]-v[i];
    var w=v[i+3]-v[i];
    var normal=V132.Cross(u,v[i+2]-v[i]).normalized;
    if(w.sqrMagnitude<.0000001f)w=v[i+2]-v[i];
    bool shortEdge=u.sqrMagnitude<w.sqrMagnitude;
    var uAxis=shortEdge?new Vector2(0,.0662f):new Vector2(.1902f,0);
    var wAxis=shortEdge?new Vector2(.1902f,0):new Vector2(0,.0662f);
    uv[i]=Vector2.zero;uv[i+1]=uAxis;uv[i+2]=uAxis+wAxis;uv[i+3]=wAxis;
    float grain=Mathf.Repeat(i*.15451f,.114f);
    bool intact=Mathf.Abs(normal.x)>.86f;
    Color32 tint=intact?new Color(.746f+grain,.739f+grain,.757f+grain,1):
                         new Color(.875f+grain,.882f+grain,.856f+grain,1);
    for(int k=0;k<4;k++)colours[i+k]=tint;
   }
   var mesh=Temp(UnityEngine.Object.Instantiate(src));
   mesh.name=src.name;mesh.uv=uv;mesh.colors32=colours;
   // Original bake = 600 jamb faces, 60 lintel faces, 200 fine-chip
   // faces, 24 whole-brick faces. Retain the large geometry as a single
   // caster. The other 116 chips still render in the unshadowed rubble.
   if(v.Length==884*4){
    var kept=new System.Collections.Generic.List<int>();
    var ix=mesh.triangles;
    for(int t=0;t+2<ix.Length;t+=3){
     if(ix[t]>=660*4&&ix[t]<860*4)continue;
     kept.Add(ix[t]);kept.Add(ix[t+1]);kept.Add(ix[t+2]);
    }
    mesh.SetTriangles(kept,0);
   }
   mesh.RecalculateTangents();
   var material=Temp(new Material(wall){name="Пролом · скол и ложок"});
   material.SetFloat("_Role28",-1);
   material.SetFloat("_Gain",1.17f);
   var renderer=f.GetComponent<MeshRenderer>();
   f.sharedMesh=mesh;
   renderer.sharedMaterial=material;
   renderer.SetPropertyBlock(null);
   PassageClimate.Log.LogInfo("Passazh cellar 132 reveal vertices="+v.Length);
  }
 }
}

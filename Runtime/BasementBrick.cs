using System;
using UnityEngine;
using BrickPoint=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // One repeating stretcher bond, 16 bricks by 48 courses. The same
  // eroded edge controls colour, relief and roughness in the flashlight.
  Material CellarClay(Material source){
   const int N=512;
   var colour=new Color32[N*N];var relief=new Color32[N*N];var rough=new Color32[N*N];
   var level=new float[N*N];
   var random=new System.Random(6241);
   var grain=new float[N*N];
   for(int i=0;i<grain.Length;i++)grain[i]=(float)random.NextDouble();
   float Field(int x,int y,int step){
    int a=x/step,b=y/step,mask=N/step-1;
    int c=(a+1)&mask,d=(b+1)&mask;
    float u=(x%step)/(float)step,v=(y%step)/(float)step;
    u*=u*(3-2*u);v*=v*(3-2*v);
    return Mathf.LerpUnclamped(Mathf.LerpUnclamped(grain[b*N+a],grain[b*N+c],u),
      Mathf.LerpUnclamped(grain[d*N+a],grain[d*N+c],u),v);
   }
   byte B(float value)=>(byte)Mathf.Clamp(value,0f,255f);
   for(int y=0;y<N;y++)for(int x=0;x<N;x++){
    int i=x+y*N;
    float grit=grain[i],fleck=Field(x,y,4),blot=Field(x,y,16);
    float v=(y+.5f)*3/32f+(fleck-.5f)*.099f+(grit-.5f)*.048f;
    int row=Mathf.FloorToInt(v);
    // The individual brick sampler in Passage/Faceted centres its
    // even rows on whole multiples of 32 px.
    float u=(x+.5f)/32f+.5f*((row+1)&1)+(blot-.5f)*.12f+(grit-.5f)*.027f;
    int col=Mathf.FloorToInt(u);
    int k=5000+((row+48)%48)*16+(col&15);
    float body=grain[k],kiln=grain[k+900];
    float edge=Mathf.Min((.5f-Mathf.Abs(v-row-.5f))*10.667f,(.5f-Mathf.Abs(u-col-.5f))*32);
    float clay=Mathf.Clamp01((edge-.34f-(1-fleck)*.68f)*1.6f);
    float salt=Mathf.Clamp01((Field(x,y,64)*.42f+.28f*blot+.18f*fleck+.12f*grit-.62f)*5);
    float value=.73f+.31f*body+.20f*(blot-.5f)+.245f*(grit-.5f)+.16f*(fleck-.5f);
    float lime=(116+36*fleck)*value;
    byte Albedo(float clayValue,float mortar,float dust)=>B(Mathf.LerpUnclamped(
      Mathf.LerpUnclamped(lime*mortar,clayValue*value,clay),dust,salt*.65f));
    colour[i]=new Color32(Albedo(152+24*kiln,1,172),Albedo(76+21*kiln,.936f,160),
      Albedo(48+15*kiln,.82f,137),255);
    level[i]=clay*(.77f+.23f*body)+.105f*grit+.18f*fleck;
    byte gloss=B(199+24*blot+22*salt-33*clay-12*body);
    rough[i]=new Color32(gloss,gloss,gloss,255);
   }
   int At(int x,int y)=>(x&(N-1))+N*(y&(N-1));
   for(int y=0;y<N;y++)for(int x=0;x<N;x++)
    relief[x+N*y]=new Color32(B(128+53*(level[At(x-1,y)]-level[At(x+1,y)])),
     B(128+53*(level[At(x,y+1)]-level[At(x,y-1)])),245,255);
   Texture2D Map(Color32[] pixels,bool linear){
    var tex=Temp(new Texture2D(N,N,TextureFormat.RGBA32,true,linear){
     wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4});
    tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
   }
   var m=Temp(new Material(source){name="Cellar • lime and fired clay"});
   m.SetTexture("_MainTex",Map(colour,false));m.SetTexture("_Relief",Map(relief,false));
   m.SetTexture("_Rough",Map(rough,true));m.mainTextureScale=Vector2.one;m.mainTextureOffset=Vector2.zero;
   m.SetFloat("_Gain",.87f);m.SetFloat("_Fragile",0);m.SetFloat("_Finish47",0);
   m.SetFloat("_Role28",3);m.SetFloat("_Wear28",.33f);m.SetFloat("_Depth28",.19f);
   return m;
  }

  void BasementBrick(Transform root){
   Material wall=null,returns=null;
   int rooms=0,niches=0;
   MeshFilter split=null;
   foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
    var src=f.sharedMesh;
    if(!src)continue;
    string key=src.name;
    if(key.StartsWith("Breach22|b:22|",StringComparison.Ordinal)){
     var fragment=f.GetComponent<MeshRenderer>();
     if(!fragment||fragment.isPartOfStaticBatch)continue;
     switch(key.Substring("Breach22|b:22|".Length)){
      case "brick":split=f;break;
      case "wood":BoardTrace132(root);break;
      case "dust":
       // Replaced by two contact masks on the actual floor.
       fragment.enabled=false;
       fragment.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
       break;
      case "rubble":
       fragment.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
       break;
     }
     continue;
    }
    bool niche=key.StartsWith("Решётки b:",StringComparison.Ordinal);
    if(!niche&&(!key.StartsWith("b:",StringComparison.Ordinal)||!key.EndsWith("|wall",StringComparison.Ordinal)))continue;
    if(!src.isReadable||!f.TryGetComponent<MeshRenderer>(out var r)||!r.sharedMaterial||r.isPartOfStaticBatch)continue;
    if(niche){
     // GrateGeometry already models the individual bricks. Use the clay
     // face sampler only on submesh zero, leaving bars and grout untouched.
     if(!wall||src.subMeshCount!=3)continue;
     if(!returns){returns=Temp(new Material(wall));returns.SetFloat("_Role28",-1);}
     var stone=Temp(UnityEngine.Object.Instantiate(src));stone.name=key;
     var tex=stone.uv;var tri=stone.GetTriangles(0);
     for(int i=0;i+5<tri.Length;i+=6){
      int j=tri[i];
      tex[j]=Vector2.zero;tex[j+1]=new Vector2(.1902f,0);
      tex[j+2]=new Vector2(.1902f,.0662f);tex[j+3]=new Vector2(0,.0662f);
     }
     stone.uv=tex;stone.RecalculateTangents();f.sharedMesh=stone;
     var mats=r.sharedMaterials;mats[0]=returns;r.sharedMaterials=mats;niches++;
     continue;
    }
    // Only the structural wall meshes. The sauna suite, WC, showers
    // and their tile or timber finishes have their own construction.
    if(key.Length!=14||!int.TryParse(key.Substring(2,2),out int id)||id<1||id>46||
       (id>=33&&id<=39)||key.Substring(0,4)!=key.Substring(5,4))continue;
    if(!wall)wall=CellarClay(r.sharedMaterial);
    var mesh=Temp(UnityEngine.Object.Instantiate(src));mesh.name=key;
    var pts=mesh.vertices;var normal=mesh.normals;
    var uv=new Vector2[pts.Length];var colours=new Color32[pts.Length];
    var matrix=f.transform.localToWorldMatrix;
    for(int i=0;i<pts.Length;i++){
     var p=matrix.MultiplyPoint3x4(pts[i]);var n=matrix.MultiplyVector(normal[i]).normalized;
     float s=p.x,t=p.z;
     if(Mathf.Abs(n.y)<.8f){
      float x=p.x+15,z=5-p.z,rad=Mathf.Sqrt(x*x+z*z);
      // The central apse and outer arc have a common centre. Use arc
      // length so the bond continues across each short straight facet.
      if((id==10||id>=29&&id<=40)&&rad>1&&Mathf.Abs(n.x*x-n.z*z)>.997f*rad)
       s=rad*Mathf.Atan2(x,z);
      else if(Mathf.Abs(n.x)>.999f)s=p.z;
      else if(Mathf.Abs(n.z)<.999f){
       var tangent=BrickPoint.Cross(BrickPoint.up,n).normalized;
       if(tangent.x<0)tangent=-tangent;
       s=BrickPoint.Dot(p,tangent);
      }
      t=p.y+2.6f;
     }
     uv[i]=new Vector2(s/(16*.259f),t/(48*.083f));
     float tone=Mathf.PerlinNoise(p.x*.267f+22,p.z*.267f+60);
     float baseShade=Mathf.Lerp(.70f,.97f,Mathf.Clamp01((p.y+2.6f)*.9f));
     colours[i]=new Color(baseShade*(.83f+.24f*tone),baseShade*(.96f+.06f*tone),baseShade,1);
    }
    mesh.uv=uv;mesh.colors32=colours;mesh.RecalculateTangents();
    f.sharedMesh=mesh;r.sharedMaterial=wall;r.SetPropertyBlock(null);rooms++;
   }
   if(split&&wall)Reveal132(split,wall);
   Brace132();
   PassageClimate.Log.LogInfo("Passazh cellar masonry walls="+rooms+" grilles="+niches);
  }
 }
}

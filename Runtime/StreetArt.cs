using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Pt=UnityEngine.Vector3;
using TarkovSDK.Editor;
using PassagePreview;

internal static partial class LocalLibrary {
 internal static Material[] NoticeStock=>linkSet?.papers;
 sealed partial class LocalSet09 {
  internal Material[] papers;
  readonly Dictionary<string,Material> wallPrints=new Dictionary<string,Material>();

  // Only keep the reference and the alpha island. The atlas belongs to the
  // installed client. A changed file table must never select an unrelated image.
  Material Pigment(GameFiles files,int level,int id,string expected,bool graffiti=false){
   if(wallPrints.TryGetValue(expected,out var found))return found;
   try{
    var source=SceneSources501.Find(level,id,expected,"tx");
    var f=files.Get("sharedassets"+source.Level+".assets");
    id=source.Id;
    if(f==null||f.Read(id,"m_Name").Str("m_Name")!=expected)throw new Exception("missing reference");
    var raw=GameModelReader.Texture(files,f,new GamePPtr{PathId=id},1024,out var error);
    if(raw==null)throw new Exception(error);
    var tex=Temp(new Texture2D(raw.Width,raw.Height,(TextureFormat)raw.Format,raw.Mips,false));
    tex.name=expected;tex.wrapMode=TextureWrapMode.Clamp;tex.anisoLevel=4;
    tex.LoadRawTextureData(raw.Data);tex.Apply(false,true);
    var mat=Temp(new Material(Lookup("Passage/Local09")){name="Pas / "+expected,mainTexture=tex});
    mat.DisableKeyword("PASSAGE_RIGID102");
    bool blood=expected.StartsWith("Blood_");
    mat.SetFloat("_Cut",blood?.18f:.34f);
    // Local09 clips alpha. Fade the colour and gloss of sprayed paint only.
    mat.SetColor("_Tint",blood?new Color(.53f,.395f,.36f):graffiti?new Color(.48f,.46f,.43f):new Color(.76f,.733f,.68f));
    mat.SetFloat("_Mix",graffiti?.42f:0f);
    mat.SetFloat("_Wet",blood?.085f:graffiti?.018f:.055f);
    return wallPrints[expected]=mat;
   }catch(Exception e){
    Debug.LogWarning("PASSAZH decal "+expected+" skipped: "+e.Message);
    return wallPrints[expected]=null;
   }
  }
  readonly struct Island {
   public readonly Material ink;
   readonly float u,v,w,h;
   public Island(Material m,int left=0,int top=0,int right=256,int bottom=256,int rows=256){
    ink=m;u=(left+.38f)/256;v=1-(bottom-.38f)/rows;
    w=(right-left-.76f)/256;h=(bottom-top-.76f)/rows;
   }
   public float Aspect=>h/w;
   public Vector2 At(float x,float y)=>new Vector2(u+x*w,v+y*h);
  }
  void PrintOn(Transform root,string label,Island island,float width,float height,Pt up,Func<float,Pt> wall){
   if(!island.ink)return;
   var points=new List<Pt>();var uv=new List<Vector2>();var ix=new List<int>();
   int n=Mathf.CeilToInt(width/.18f);
   for(int i=0;i<=n;i++){
    float s=(float)i/n;Pt a=wall((s-.5f)*width);int k=points.Count;
    points.Add(a);points.Add(a+up*height);
    uv.Add(island.At(s,0));uv.Add(island.At(s,1));
    if(i>0)ix.AddRange(new[]{k-2,k-1,k,k,k-1,k+1});
   }
   var m=Temp(new Mesh{name=label});
   m.SetVertices(points);m.SetTriangles(ix,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
   var obj=Node(label,root);
   obj.AddComponent<MeshFilter>().sharedMesh=m;
   var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=island.ink;
   r.shadowCastingMode=ShadowCastingMode.Off;
  }
  void InstallInk(Transform root,GameFiles files){
   var host=Node("Настенные отпечатки",root).transform;
   var stock=new List<Material>();
   void Letter(int level,int id,string name){
    var m=Pigment(files,level,id,name);if(m)stock.Add(m);
   }
   Letter(161,346,"paper_wall_gennadiy");Letter(161,467,"paper_wall_scheme");
   Letter(161,581,"paper_wall_rezhim");Letter(161,650,"paper_wall_rio");Letter(161,657,"paper_wall_scheme_jeco");
   papers=stock.ToArray();
   var posters=Pigment(files,5,572,"obyavlenia");
   Material City(int level,int id,string suffix)=>Pigment(files,level,id,"City_Graffiti_wall_atlas_"+suffix,graffiti:true);
   var warnings=Pigment(files,5,1160,"decals_writings_1",graffiti:true);
   var messages=Pigment(files,5,899,"decals_writings_2",graffiti:true);
   var a=City(28,841,"01");var b=City(6,167,"02");var c=City(9,83,"03");
   var d=City(43,658,"07");var e=City(9,105,"08");var f=City(195,30,"05");
   var spray=new[]{
    new Island(posters),new Island(posters,0,0,148,174),new Island(posters,136,82,256,256),
    new Island(posters,14,100,174,256),new Island(posters,92,0,256,126),new Island(posters,0,0,142,146),
    new Island(posters,96,60,256,221),new Island(posters,0,74,249,256),
    new Island(d,1,193,130,255),new Island(e,2,92,124,149),new Island(a,2,2,157,122),
    new Island(c,113,2,255,88),new Island(c,1,3,110,83),new Island(b,179,199,255,253),
    new Island(b,1,129,94,219),new Island(b,1,2,95,126),new Island(b,96,1,255,118),
    new Island(d,1,76,186,135),new Island(f,4,66,251,160),new Island(a,100,129,254,251),
    new Island(e,129,92,215,158),new Island(City(6,253,"10"),2,1,254,100),
    new Island(warnings,0,42,256,75)
   };
   void Bay(int cell,float bottom,float width,float height,Func<float,Pt> wall){
    PrintOn(host,"Paste "+cell,spray[cell],width,height,Pt.up,x=>wall(x)+Pt.up*bottom);
    // Keep the torn notices under the storefront sign uncovered.
    if(cell==0||cell>7||papers.Length==0)return;
    for(int i=0;i<1+cell%3;i++){
     float offset=width*(.32f-i*.315f),lift=bottom+height*(.13f+(cell+i*2)%4*.14f);
     var sheet=new Island(papers[(cell*3+i)%papers.Length]);
     float edge=.19f+.018f*((cell+i)%4);
     var front=Pt.Cross(Pt.up,wall(.01f)-wall(0)).normalized;
     PrintOn(host,"Leaflet "+cell+"."+i,sheet,edge,edge*1.35f,Pt.up,x=>wall(offset+x)+Pt.up*lift+front*(.003f+.002f*i));
    }
   }
   void Arc(float angle,int cell,float bottom,float w,float h){
    Bay(cell,bottom,w,h,x=>{
     float ang=angle*Mathf.Deg2Rad-x/42f;
     return new Pt(-15f+42.005f*Mathf.Cos(ang),0,5f-42.005f*Mathf.Sin(ang));
    });
   }
   void Flat(float x,float z,Pt front,int cell,float bottom,float w,float h){
    Bay(cell,bottom,w,h,t=>new Pt(x,0,z)+front*.005f+Pt.Cross(front,Pt.up)*t);
   }
   // The second stencil row reads «ВАЛИТЕ НАХЕР».
   Arc(89.25f,22,2.68f,6.84f,.88f);
   Arc(85.1f,0,1.22f,1.28f,1.05f);
   Arc(85.25f,13,.44f,1.56f,.76f);
   Arc(87.57f,10,.53f,1.96f,1.22f);
   Arc(92.64f,1,1.38f,1.03f,1.03f);
   Arc(92.09f,8,.47f,1.92f,.88f);
   Arc(108.98f,15,.64f,1.13f,1.26f);
   Arc(144.7f,3,1.31f,.83f,.77f);
   Arc(145.18f,9,.43f,1.87f,.88f);
   Arc(161.04f,14,.68f,1.04f,.93f);
   Arc(179.04f,6,1.19f,1.08f,1.02f);
   Arc(33.34f,11,.42f,2.38f,1.38f);
   Arc(35.85f,4,1.28f,.84f,.72f);
   Arc(52.36f,12,.54f,1.63f,1.25f);
   Flat(34.15f,5,Pt.back,2,1.35f,.86f,1.0f);
   Flat(38.1f,5,Pt.back,16,.51f,1.53f,1.16f);
   Flat(9.23f,18,Pt.forward,7,1.26f,1.31f,1.08f);
   Flat(9.28f,18,Pt.forward,17,.45f,2.12f,.78f);
   Flat(44.99f,18,Pt.forward,18,.53f,2.72f,1.47f);
   Flat(-23,8.48f,Pt.left,19,.44f,2.6f,1.72f);
   Flat(-23,19.65f,Pt.left,20,.48f,1.98f,1.05f);
   Flat(-23,36.03f,Pt.left,5,1.28f,.89f,.91f);
   Flat(-20.26f,37,Pt.forward,21,.47f,3.56f,1.35f);
   // Only whole stencils, with the UV edges in the clear gutters. The
   // second row of warnings is reserved for the entrance above.
   var fence=new List<Island>{
    new Island(warnings,0,0,256,41),      // НЕ ПРОЕХАТЬ!
    new Island(warnings,0,76,123,112),    // ЖОПА
    new Island(warnings,124,76,256,112),  // ОБЪЕЗД
    new Island(warnings,0,112,256,146),   // ДАЛЬШЕ НЕ ПРОЙТИ
    new Island(warnings,0,146,78,182),    // СТОП
    new Island(warnings,79,146,158,182),  // STOP
    new Island(warnings,159,146,254,182), // HELP
    new Island(warnings,0,182,146,220),   // МИНЫ!
    new Island(warnings,147,182,256,220), // EVAC
    default,                              // Retired stencil. Keep its bay empty.
    new Island(messages,0,1,256,40),      // ДИКИЕ МЕСТА
    new Island(messages,0,41,232,82),     // ЭВАКУАЦИЯ
    new Island(messages,0,82,256,124),    // WELCOME TO HELL
    default,                              // Retired stencil. Keep its bay empty.
    new Island(messages,0,161,256,195)    // НА МЕСТЕ РАЗБЕРЁМСЯ!
   };
   InnerFence(host,files,fence);
   Traces(root,files);
   Debug.Log("PASSAZH PRINT client references="+wallPrints.Count+" sheets="+papers.Length);
  }
 }
}

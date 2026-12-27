using UnityEngine;
using V2=UnityEngine.Vector2;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  Material SupperScript(int seed,string words=null){
   const int W=864;
   int H=words==null?504:224;
   var ink=Temp(new Texture2D(W,H,TextureFormat.RGBA32,true,false));
   ink.name="Знаки на кладке "+seed;
   ink.wrapMode=TextureWrapMode.Clamp;ink.anisoLevel=4;
   var paint=new Color32[W*H];
   var rng=new System.Random(unchecked(314147+seed*65537));
   float R(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
   var chalk=new Color32(231,214,177,255);
   var coal=new Color32(32,26,23,255);
   var rust=new Color32(106,45,29,255);
   // Each pen lift starts a new path. Pairs are local (x,y) coordinates.
   // Same forked lightning stroke throughout, traced from the supplied
   // chalk marks. Only the hand pressure and the spacing drift.
   const string bolt="68136320 2655";
   // Block letters follow the same rough brush paths, with a drifting baseline.
   string Letter(char c)=>c switch{
    'А'=>"004880 2363",'Б'=>"88181070826414",'В'=>"10186887746414837010",
    'Д'=>"0080 02276870 0200 8280",'Е'=>"88181080 1474",'Ж'=>"084480 4840 044408 884400",
    'И'=>"08108880",'К'=>"1810 881480",'Л'=>"00287880",'М'=>"0018447880",
    'Н'=>"0810 8870 1474",'О'=>"172768877170210217",'П'=>"10088870",
    'Р'=>"101878847414",'С'=>"88682701107081",'Т'=>"0888 4840",
    'У'=>"08438830",'Ь'=>"18101474827010",'Ы'=>"08100454625010 8880",
    'Я'=>"808818041470 4410",'Ш'=>"08108088 4840",'Ч'=>"0814648870",
    _=>""
   };
   int n=words?.Length??rng.Next(50,67);
   var centres=new V2[n];var radii=new float[n];
   var groups=new V2[3];
   float drift=R(-85,85);
   for(int i=0;i<3;i++)groups[i]=new V2(R(145,198)+i*248,R(184,319)+(i-1)*drift);
   for(int i=0;i<n;i++){
    if(words!=null&&words[i]==' ')continue;
    string mark=bolt;
    float radius=i<6?R(38,57):R(21,37);
    V2 pos=V2.zero;
    if(words==null){
     var near=groups[rng.Next(groups.Length)];
     for(int attempt=0;attempt<80;attempt++){
      float r=Mathf.Sqrt(R(0,1)),a=R(0,6.283f);
      pos=near+r*new V2(148*Mathf.Cos(a),159*Mathf.Sin(a));
      pos.x+=(pos.y-near.y)*.45f;
      float margin=radius*1.14f+13;
      if(pos.x<margin||pos.x>W-margin||pos.y<margin||pos.y>H-margin)continue;
      int k=0;
      for(;k<i;k++){
       var d=centres[k]-pos;
       d.x=(d.x-d.y*.41f)*1.58f;
       if(d.magnitude<(radii[k]+radius)*.91f)break;
      }
      if(k==i)break;
      if(attempt==46)radius*=.76f;
      if(attempt%9==8)near=groups[rng.Next(groups.Length)];
     }
     if(pos.x<radius+10||pos.x>W-radius-10||pos.y<radius+10||pos.y>H-radius-10)continue;
    }
    centres[i]=pos;radii[i]=radius;
    float angle=R(-.094f,.12f),slant=R(-.06f,.096f);
    var up=new V2(Mathf.Sin(angle),Mathf.Cos(angle));
    var side=new V2(up.y,-up.x)*R(.69f,.92f);
    var tone=rng.Next(12);
    var color=tone<(seed%3==0?7:2)?coal:tone<11?chalk:rust;
    float pressure=R(2.32f,3.54f)+radius*.017f;
    if(words!=null){
     mark=Letter(words[i]);
     float step=(W-56f)/n;
     pos=new V2(28+step*(i+.5f)+R(-3,3),H*.5f+R(-9,9)+Mathf.Sin(seed+i*.59f)*12);
     radius=R(61,77);
     angle=R(-.094f,.12f);
     up=new V2(Mathf.Sin(angle),Mathf.Cos(angle));
     side=new V2(up.y,-up.x)*(step*R(.31f,.414f)/radius);
     slant=R(-.11f,.17f);
     color=seed%3==0?new Color32(163,49,32,255):seed%3==1?chalk:new Color32(216,184,127,255);
     pressure=R(4.23f,6.24f);
    }
    void Dot(V2 p,float width){
     int x=Mathf.RoundToInt(p.x),y=Mathf.RoundToInt(p.y);
     if(x<12||x>=W-12||y<12||y>=H-12)return;
     int reach=Mathf.CeilToInt(width*1.22f);
     for(int b=-reach;b<=reach;b++)for(int a=-reach;a<=reach;a++){
      if(a*a+b*b>width*width*R(.61f,1.47f)||rng.Next(10)==0)continue;
      int idx=(y+b)*W+x+a;
      float c=R(.69f,1.09f);
      paint[idx]=new Color32((byte)(color.r*c),(byte)(color.g*c),(byte)(color.b*c),(byte)rng.Next(140,256));
     }
    }
    foreach(string path in mark.Split(' ')){
     var from=pos;
     float w=R(.75f,1.11f)*pressure;
     for(int k=0;k<path.Length;k+=2){
      float y=path[k+1]-'4';
      var to=pos+(side*(path[k]-'4'+y*slant)+up*y)*(radius*.25f)+new V2(R(-2,2),R(-2,2));
      if(k>0){
       int count=Mathf.CeilToInt((to-from).magnitude);
       float wobble=0;
       for(int a=0;a<count;a++){
        float f=(float)a/count;
        wobble=.82f*wobble+R(-.53f,.53f);
        if(rng.Next(16)!=0)Dot(V2.Lerp(from,to,f)+side*wobble,w*(1-.39f*f)*R(.75f,1.19f));
       }
      }
      from=to;
     }
    }
    if(i%11==0){
     int group=rng.Next(2,5);
     for(int k=0;k<group;k++){
      var p=pos-up*radius*1.16f+side*(k-group*.5f)*8;
      int count=rng.Next(3,14);
      for(int a=0;a<count;a++)Dot(p-up*a+side*R(-.78f,.78f),pressure*.68f);
     }
    }
   }
   ink.SetPixels32(paint);ink.Apply(true,true);
   var mat=Temp(new Material(Lookup("Passage/Local09")){name=ink.name,mainTexture=ink});
   mat.DisableKeyword("PASSAGE_RIGID102");
   mat.SetFloat("_Cut",.276f);mat.SetFloat("_Wet",.033f);
   return mat;
  }
 }
}

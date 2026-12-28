using System;
using System.Collections.Generic;
using UnityEngine;
using StainV=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // All distances below are in metres. Only the half of the wall facing
  // the floor of its own room is eligible, including the faceted galleries.
  void CellarStains(Transform root){
   var host=Node("Следы на кладке подвала",root).transform;
   var floors=new Dictionary<int,List<StainV>>();
   var faces=new SortedDictionary<int,List<(StainV a,StainV b,StainV n)>>();
   var jamb=new Support132(8.91f,-1.89f,65,84);
   foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
    var mesh=f.sharedMesh;
    if(!mesh||!mesh.isReadable)continue;
    string key=mesh.name;
    if(key.StartsWith("b:21|b:21|wall",StringComparison.Ordinal)||key.StartsWith("b:22|b:22|wall",StringComparison.Ordinal)){
     var vertices=mesh.vertices;
     var triangles=mesh.triangles;
     var local=host.worldToLocalMatrix*f.transform.localToWorldMatrix;
     for(int k=0;k<vertices.Length;k++)vertices[k]=local.MultiplyPoint3x4(vertices[k]);
     for(int k=0;k+2<triangles.Length;k+=3){
      var a=vertices[triangles[k]];var b=vertices[triangles[k+1]];var c=vertices[triangles[k+2]];
      if(a.x<14.78f||a.x>14.96f||Mathf.Abs(a.x-b.x)>.001f||Mathf.Abs(a.x-c.x)>.001f)continue;
      jamb.Face(a.x,new Vector2(a.z,a.y),new Vector2(b.z,b.y),new Vector2(c.z,c.y));
     }
    }
    if((key.Length!=14&&key.Length!=15)||!key.StartsWith("b:",StringComparison.Ordinal)||
       !int.TryParse(key.Substring(2,2),out int id)||id<1||id>46||id==10||id==11||id==26||
       key.Substring(0,4)!=key.Substring(5,4))continue;
    bool floor=key.EndsWith("|floor",StringComparison.Ordinal);
    if(!floor&&!key.EndsWith("|wall",StringComparison.Ordinal))continue;
    var points=mesh.vertices;
    var ix=mesh.triangles;
    var matrix=host.worldToLocalMatrix*f.transform.localToWorldMatrix;
    for(int k=0;k<points.Length;k++)points[k]=matrix.MultiplyPoint3x4(points[k]);
    if(floor){
     if(!floors.TryGetValue(id,out var deck))floors.Add(id,deck=new List<StainV>());
     for(int k=0;k+2<ix.Length;k+=3){
      var a=points[ix[k]];var b=points[ix[k+1]];var c=points[ix[k+2]];
      if(Mathf.Abs(a.y+2.6f)>.04f||Mathf.Abs(b.y+2.6f)>.04f||Mathf.Abs(c.y+2.6f)>.04f)continue;
      deck.Add(a);deck.Add(b);deck.Add(c);
     }
     continue;
    }
    if(!faces.TryGetValue(id,out var sides))
     faces.Add(id,sides=new List<(StainV,StainV,StainV)>());
    // A diagonal shared by complementary right triangles proves the entire
    // rectangle exists. Bounds of a renderer alone would bridge door holes.
    var mate=new Dictionary<(StainV,StainV),StainV>();
    for(int k=0;k+2<ix.Length;k+=3){
     var a=points[ix[k]];var b=points[ix[k+1]];var c=points[ix[k+2]];
     var n=StainV.Cross(b-a,c-a).normalized;
     if(Mathf.Abs(n.y)>.002f)continue;
     if(a.y>b.y)(a,b)=(b,a);
     if(b.y>c.y)(b,c)=(c,b);
     if(a.y>b.y)(a,b)=(b,a);
     if(a.y> -2.31f||c.y< -.63f)continue;
     // Keep the diagonal ordered bottom to top even on a face much
     // wider than it is tall, regardless of which corner was emitted first.
     if(Mathf.Abs(a.y-b.y)<.001f){
      if((b-c).sqrMagnitude>(a-c).sqrMagnitude)(a,b)=(b,a);
     }else if(Mathf.Abs(c.y-b.y)<.001f){
      if((a-b).sqrMagnitude>(a-c).sqrMagnitude)(b,c)=(c,b);
     }else continue;
     if(!mate.TryGetValue((a,c),out var other)){mate.Add((a,c),b);continue;}
     if((a+c-b-other).sqrMagnitude>.000004f)continue;
     var end=new StainV(c.x,a.y,c.z);
     if((end-a).sqrMagnitude<.198f||Mathf.Min((a-b).sqrMagnitude,(end-b).sqrMagnitude)>.000004f&&
        Mathf.Min((a-other).sqrMagnitude,(end-other).sqrMagnitude)>.000004f)continue;
     sides.Add((a,end,n));
    }
   }
   float Edge(StainV a,StainV b,StainV p)=>(b.x-a.x)*(p.z-a.z)-(b.z-a.z)*(p.x-a.x);
   bool Inside(List<StainV> deck,StainV p){
    for(int i=0;i<deck.Count;i+=3){
     float a=Edge(deck[i],deck[i+1],p),b=Edge(deck[i+1],deck[i+2],p),c=Edge(deck[i+2],deck[i],p);
     if((a>=0&&b>=0&&c>=0)||(a<=0&&b<=0&&c<=0))return true;
    }
    return false;
   }
   void Paint(ScuffMask brush,string label,StainV center,StainV n){
    var tex=Temp(new Texture2D(brush.width,brush.height,TextureFormat.RGBA32,true,false){
     name=label,wrapMode=TextureWrapMode.Clamp,anisoLevel=4,filterMode=FilterMode.Trilinear});
    tex.SetPixels32(brush.pixels);tex.Apply(true,true);
    var m=Temp(new Material(Lookup("Passage/Local09")){name=label,mainTexture=tex});
    m.DisableKeyword("PASSAGE_RIGID102");m.SetFloat("_Cut",.23f);m.SetFloat("_Wet",.08f);
    var along=StainV.Cross(n,StainV.up).normalized;
    var first=center+n*.0038f-StainV.up*(brush.Height*.5f);
    PrintOn(host,label,new Island(m),brush.Width,brush.Height,StainV.up,p=>first+along*p);
   }
   int total=0;
   var coverage=new List<string>();
   var placed=new List<StainV>();
   // Match the flat wall immediately beside the broken shoulder, instead
   // of putting a square projector over a hole. Both ends of the mark must
   // lie on this paired face, clear of the largest protruding brick.
   if(jamb.Fit(true,out var shoulder)){
    var center=shoulder.center;
    center.z=shoulder.min.z+.193f;
    var palm=new ScuffMask(90,160,642121);
    StainTransfer(palm,2,center.y);
    Paint(palm,"Склад · ладонь на простенке",center,StainV.left);
    PassageClimate.Log.LogInfo("Passazh cellar 132 jamb="+center);
    placed.Add(center);total++;
   }else PassageClimate.Log.LogInfo("Passazh cellar 132 jamb skipped, no solid shoulder");
   DustFiles132(host);
   // Keep each contact on one continuous, inward-facing stretch. The cut
   // through 32 can be split into several triangles by the tunnel cutter.
   bool Shoulder133(int room,float x,float z,float y,float reach,int kind,int seed,StainV avoid=default){
    if(!faces.TryGetValue(room,out var walls)||!floors.TryGetValue(room,out var floor))return false;
    var near=new StainV(x,y,z);
    // The inside arc of room 32 is faceted at about 47 cm. Leave a
    // full mortar margin at both ends instead of bridging two panels.
    float width=kind==7?1.52f:kind==8?.69f:kind==6?.235f:room==32?.311f:.453f;
    float tall=kind==7?.96f:kind==8?.47f:kind==6?.32f:.656f;
    var at=StainV.zero;var n=StainV.zero;
    foreach(var side in walls){
     var edge=side.b-side.a;
     float length=edge.magnitude,margin=width/2+.033f;
     if(length<2*margin)continue;
     var dir=edge/length;
     var p=side.a+dir*Mathf.Clamp(StainV.Dot(near-side.a,dir),margin,length-margin);
     p.y=kind==7?side.a.y+.018f+tall*.5f:y;
     float gap=StainV.Distance(p,near);
     if(gap>reach||p.y-tall*.5f<side.a.y+.006f||p.y+tall*.5f>-.641f)continue;
     if((p-avoid).sqrMagnitude<.81f||!Inside(floor,p+side.n*.245f))continue;
     reach=gap;at=p;n=side.n;
    }
    if(n==StainV.zero)return false;
    var brush=new ScuffMask(Mathf.RoundToInt(width*256),Mathf.RoundToInt(tall*256),seed);
    if(kind==7)brush.Lime133();
    else if(kind==8)brush.Scored133();
    else if(kind==6)brush.Broken133();
    else StainTransfer(brush,kind,at.y);
    Paint(brush,"Кладка "+room+" · "+seed,at,n);
    placed.Add(at);total++;
    PassageClimate.Log.LogInfo("Passazh surface "+seed+" at="+at);
    return true;
   }
   bool west133=Shoulder133(1,-13.21f,10.31f,-1.34f,.78f,2,15041);
   bool east133=Shoulder133(1,13.43f,10.31f,-1.76f,.81f,6,15042);
   Shoulder133(7,-9.41f,31.12f,-2.083f,.65f,7,803);
   bool scored133=Shoulder133(18,41.11f,15.71f,-1.43f,.64f,8,1510);
   bool hand133=Shoulder133(32,-40.46f,-4.29f,-1.43f,1.16f,0,15081);
   if(hand133)Shoulder133(32,-41.37f,-1.49f,-1.61f,1.05f,6,15082,placed[placed.Count-1]);
   foreach(var room in faces){
    int id=room.Key;
    if((id==1&&(west133||east133))||(id==18&&scored133)||(id==32&&hand133)||id==41)continue;
    if(!floors.TryGetValue(id,out var deck))continue;
    var random=new System.Random(41613+id*197);
    float Pick(float lo,float hi)=>lo+(hi-lo)*(float)random.NextDouble();
    int painted=0,limit=id==1?10:id==46?5:id>=41?2:id%4==0?2:1;
    var sides=room.Value;
    for(int i=sides.Count-1;i>0;i--){
     int j=random.Next(i+1);var temp=sides[i];sides[i]=sides[j];sides[j]=temp;
    }
    for(int pass=0;pass<3&&painted<limit;pass++)foreach(var side in sides){
     float span=StainV.Distance(side.a,side.b);
     if(painted>=limit||(pass==0&&span<1.12f)||(pass==2&&span<3))continue;
     int width=Mathf.FloorToInt(256*Mathf.Min(span-.094f,Pick(.82f,1.52f)));
     float margin=(width/512f+.036f)/span;
     var spot=StainV.Lerp(side.a,side.b,Pick(margin,1-margin));
     spot.y=Pick(-1.72f,-1.27f);
     if(placed.Exists(prev=>(prev-spot).sqrMagnitude<3.12f))continue;
     if(id==22&&spot.z>9.75f&&Mathf.Abs(spot.x-18)<1.9f)continue;
     if(id==46&&spot.z>27f&&spot.z<31.6f&&spot.x>26.7f)continue;
     if(!Inside(deck,spot+side.n*.29f))continue;
     int height=Mathf.FloorToInt(512*Mathf.Min(spot.y-side.a.y-.04f,-.67f-spot.y,Pick(.47f,.67f)));
     var brush=new ScuffMask(width,height,random.Next());
     StainTransfer(brush,(id+painted*3)%5,spot.y);
     Paint(brush,"Перенос b:"+id.ToString("00")+"-"+painted,spot,side.n);
     placed.Add(spot);total++;painted++;
    }
    coverage.Add(id+"="+painted);
   }
   PassageClimate.Log.LogInfo("PASSAZH CELLAR WALL stains="+total+" rooms "+string.Join(",",coverage));
  }

  static void StainTransfer(ScuffMask b,int style,float level){
   float R(float lo,float hi)=>b.Range(lo,hi);
   float side=R(0,1)<.5f?-1:1;
   float u=R(-.12f,.12f)*b.Width,v=R(.025f,.18f);
   var clot=new Color32(49,18,15,255);var fresh=new Color32(89,23,16,255);
   // Distinctly broken contacts on the recessed bed joints of the bricks.
   void Dot(float x,float y,float radius,Color32 ink,float load){
    float cx=x*256+b.width*.5f,cy=y*256+b.height*.5f,r=Mathf.Max(1.05f,radius*256);
    for(int j=Mathf.Max(2,(int)(cy-r));j<=Mathf.Min(b.height-3,(int)(cy+r));j++){
     float joint=Mathf.Repeat(level+2.6f+(j-b.height*.5f)/256f+.0415f,.083f)-.0415f;
     for(int i=Mathf.Max(2,(int)(cx-r));i<=Mathf.Min(b.width-3,(int)(cx+r));i++){
      float d=((cx-i)*(cx-i)+(cy-j)*(cy-j))/(r*r);
      if(d>1||R(0,1)<.11f)continue;
      float fade=load*Mathf.Min(1,3*(1-d))*R(.51f,1.32f)*(Mathf.Abs(joint)<.003f?.53f:1f);
      int at=j*b.width+i;
      if(fade<.17f)continue;
      float shade=R(.73f,1.17f);
      b.pixels[at]=new Color32((byte)(ink.r*shade),(byte)(ink.g*shade),(byte)(ink.b*shade),
       (byte)Mathf.Min(255,255*fade+b.pixels[at].a*.48f));
     }
    }
   }
   void Drip(float x,float y,float h){
    float w=R(.0027f,.0072f);h=Mathf.Min(y+b.Height*.46f,h);
    for(float t=0;t<h;t+=.0032f){
     x+=R(-.0014f,.0014f);
     Dot(x,y-t,w,clot,R(.42f,.97f));
    }
    Dot(x,y-h,w*1.6f,fresh,.94f);
   }
   b.Drops(u,v,b.Width*.29f,.19f,style==3?24:71);
   if(style==0||style==2){
    // Heel of the hand, two pads, four splayed fingers and the thumb.
    float tilt=R(-.6f,.63f),c=Mathf.Cos(tilt),s=Mathf.Sin(tilt);
    float drag=style==2?R(.09f,.27f):.016f;
    void Pad(float x,float y,float width,float depth){
     float px=u+side*x*c-y*s,py=v+y*c+side*x*s;
     Dot(px,py,width,fresh,.94f);
     for(float t=.005f;t<depth;t+=.004f)
      Dot(px+t*side*.17f,py-t,width*(1-.64f*t/depth),clot,R(.22f,.58f));
    }
    Pad(.019f,-.006f,.025f,drag);Pad(-.018f,.003f,.023f,drag*.83f);
    Pad(.007f,.028f,.030f,drag*.71f);
    for(int finger=0;finger<5;finger++){
     float x=finger==4?-.036f:(finger-1.5f)*.021f;
     float length=finger==4?.052f:.092f-.012f*Mathf.Abs(finger-1)+R(-.006f,.005f);
     for(int k=0;k<8;k++){
      if(k==3||k==6)continue;
      float t=k/7f;
      Pad(x*(1+t*(finger==4?1.27f:.56f)),(finger==4?0:.043f)+t*length,
       R(.0074f,.011f),drag*R(.25f,.76f));
     }
    }
    Drip(u+.02f,v-.02f,R(.07f,.31f));
   }else if(style==3){
    float run=R(.25f,.48f),bow=R(.011f,.085f);
    for(int k=0;k<4;k++){
     float h=run*R(.72f,1.07f);
     for(float t=0;t<h;t+=.0034f){
      float x=u+(k-1.5f)*(.018f+.028f*t)+side*(bow*Mathf.Sin(5*t)+t*.16f);
      Dot(x,v+.08f-t,R(.0033f,.0069f),k%2==0?fresh:clot,R(.43f,1));
     }
    }
   }else{
    float spread=Mathf.Min(b.Width*.28f,R(.11f,.28f));
    b.Spill(u,v,spread*.62f,.058f);
    if(style==4&&b.Width>.76f)b.Drag(u,v,R(-.41f,.39f),.42f,1.1f,9);
    int count=style==1?16:6;
    for(int k=0;k<count;k++){
     float x=u+R(-spread,spread),y=v+R(-.05f,.06f);
     Dot(x,y,R(.009f,.051f),clot,.92f);Drip(x,y,R(.048f,.55f));
    }
   }
  }
 }
}

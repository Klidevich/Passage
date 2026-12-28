using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TrackV=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // One sparse print per floor, in metres. Only the pixels under a brush
  // are visited. The paint is deterministic without consuming Unity RNG.
  sealed partial class ScuffMask {
   public readonly int width,height;
   public readonly Color32[] pixels;
   readonly System.Random rng;
   const float Rate=256f;
   public float Width=>width/Rate;
   public float Height=>height/Rate;
   public ScuffMask(int w,int h,int seed){
    rng=new System.Random(seed);width=w;height=h;pixels=new Color32[w*h];
   }
   public float Range(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
   static readonly Color32 blood=new Color32(78,28,21,255),dried=new Color32(57,27,21,255);
   static readonly Color32 mud=new Color32(76,61,44,255),clay=new Color32(104,87,63,255);

   void Mark(float x,float y,float a,float b,float angle,Color32 ink,float load,float block=0){
    float px=x*Rate+width*.5f,py=y*Rate+height*.5f;
    float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
    float rx=Mathf.Max(.87f,a*Rate),ry=Mathf.Max(.87f,b*Rate);
    float dx=Mathf.Abs(c)*rx+Mathf.Abs(s)*ry,dy=Mathf.Abs(s)*rx+Mathf.Abs(c)*ry;
    int x0=Mathf.Max(1,(int)(px-dx)),x1=Mathf.Min(width-2,(int)(px+dx+1));
    int y0=Mathf.Max(1,(int)(py-dy)),y1=Mathf.Min(height-2,(int)(py+dy+1));
    for(int j=y0;j<=y1;j++)for(int i=x0;i<=x1;i++){
     float u=Mathf.Abs(((i-px)*c+(j-py)*s)/rx),v=Mathf.Abs(((j-py)*c-(i-px)*s)/ry);
     float t=1-Mathf.Lerp(u*u+v*v,Mathf.Max(u,v),block);
     if(t<=0)continue;
     int k=j*width+i;
     float f=Range(.68f,1.18f);
     float strength=load*Mathf.Min(1,t*3.1f)*Range(.2f,1.4f);
     if(strength<.17f)continue;
     byte alpha=(byte)Mathf.Min(255,255*strength+pixels[k].a*.44f);
     pixels[k]=new Color32((byte)(ink.r*f),(byte)(ink.g*f),(byte)(ink.b*f),alpha);
    }
   }
   // The edge lugs, paired chevrons, heel and gap at the arch follow a
   // 29–31 cm boot. Each step transfers a different portion of the tread.
   public void Boot(float x,float y,float yaw,int foot,float load,bool stain){
    float c=Mathf.Cos(yaw),s=Mathf.Sin(yaw),size=Range(.953f,1.041f);
    Color32 earth=stain?dried:Range(0,1)<.53f?mud:clay;
    void Lug(float u,float v,float a,float b,float theta){
     if(Range(0,1)>.89f)return;
     u*=size;v*=size;
     Mark(x+c*u-s*v,y+s*u+c*v,a,b,yaw+theta,earth,load*Range(.66f,1.12f),.82f);
    }
    for(int side=-1;side<=1;side+=2){
     for(int i=0;i<5;i++){
      float z=.004f+i*.028f;
      Lug(side*.019f,z,.021f,.0078f,-side*.54f);
      Lug(side*(i==4?.045f:.051f),z-.009f,.0095f,.011f,side*.37f);
     }
     Lug(side*.023f,.131f,.019f,.009f,-side*.4f);
     for(int j=0;j<3;j++)
      Lug(side*.023f,-.084f-j*.024f,.022f,.008f,side*(j==2?.25f:-.27f));
    }
    Lug(.037f*foot,-.046f,.008f,.019f,.12f*foot);
    for(int i=0;i<23;i++){
     float u=Range(-.056f,.056f),v=Range(-.156f,.147f);
     Mark(x+c*u-s*v,y+s*u+c*v,.003f,.006f,yaw,earth,load*.53f);
    }
    if(load>.67f)Mark(x+.075f*s,y-.075f*c,.027f,.073f,yaw,earth,.233f);
   }
   // Broken arcs of different widths. The brushes split and skip, leaving
   // exposed floor between strands instead of a solid red disc.
   public void Drag(float x,float y,float yaw,float radius,float length,int strokes){
    float c=Mathf.Cos(yaw),s=Mathf.Sin(yaw);
    for(int j=0;j<strokes;j++){
     float r=radius+Range(-.165f,.168f),phase=Range(-.16f,.16f);
     float start=Range(-.54f,-.23f),stop=Range(.14f,.58f);
     float width=Range(.0038f,.018f);
     Color32 tint=j%4==0?blood:dried;
     for(float t=start;t<stop;t+=.009f){
      if(Range(0,1)<.19f)continue;
      float a=t*length+phase;
      float u=r*Mathf.Sin(a),v=radius-r*Mathf.Cos(a)+Range(-.0029f,.0029f);
      float falloff=Mathf.Min(1f,Mathf.Min(t-start,stop-t)*7);
      Mark(x+u*c-v*s,y+u*s+v*c,.015f,width,yaw+a,tint,falloff*Range(.23f,.69f));
     }
    }
   }
   public void Drops(float x,float y,float a,float b,int n){
    for(int j=0;j<n;j++){
     float t=Range(-Mathf.PI,Mathf.PI),r=Range(.02f,1);
     float size=.003f+.032f*Mathf.Pow(Range(0,1),6)*(1-r);
     Mark(x+r*a*Mathf.Cos(t),y+r*b*Mathf.Sin(t),size,size*Range(.37f,.85f),t,
       j%3==0?dried:blood,Range(.47f,.92f));
    }
   }
   public void Spill(float x,float y,float w,float h){
    for(int i=0;i<105;i++){
     float a=Range(-Mathf.PI,Mathf.PI),r=Range(.01f,1);
     Mark(x+w*r*Mathf.Cos(a),y+h*r*Mathf.Sin(a),Range(.014f,.111f),Range(.008f,.061f),
       a+.71f,i%3==0?dried:blood,Range(.37f,.91f));
    }
   }
   // A soaked centre, a partially wiped edge and thinner threads leading
   // away from it. Positive Y in the mask is the local direction of travel.
   public void Transfer(float scale,int kind,int id){
    var fresh=new Color32(96,23,16,255);
    var old=new Color32(54,19,15,255);
    float x=Range(-.093f,.093f),y=-Height*Range(.14f,.22f);
    float w=Range(.18f,.31f)*scale;
    float h=Range(.21f,.32f)*scale;
    if(kind!=2){
     for(int i=0;i<42;i++){
      float r=Mathf.Sqrt(Range(0,1)),a=Range(0,6.283f);
      float u=x+r*Mathf.Cos(a)*w,v=y+r*Mathf.Sin(a)*h;
      Mark(u,v,w*Range(.14f,.46f),h*Range(.11f,.41f),a+.74f,
        i%4==0?fresh:i%3==0?old:blood,Range(.7f,1.42f));
     }
     Spill(x,y,w*1.14f,h);
    }
    Drops(x,y,Width*.39f,Height*.23f,kind==2?54:231);
    float len=Height*.54f,sign=Range(0,1)>.5f?1:-1;
    // The trolley leaves two narrow tracks. A body shifts sideways, a rag
    // fans out from a corner and a hanging load drips straight down.
    bool drip=id==12||id==19||id==45||id==27;
    bool tracks=id==2||id==18||id==41;
    if(drip){
     for(int i=0;i<5;i++){
      float u=x+Range(-.3f,.3f),v=y+Range(-.12f,.29f);
      Mark(u,v,Range(.036f,.091f),Range(.046f,.123f),Range(-1,1),i==1?fresh:old,1.34f);
      Drops(u,v,Range(.14f,.293f),Range(.18f,.378f),77);
     }
    }else if(tracks){
     float tilt=Range(-.099f,.147f);
     for(int j=-1;j<=1;j+=2){
      float a=Range(.18f,.23f);
      for(float f=0;f<1;f+=.006f){
       if(Range(0,1)<.19f+f*.23f)continue;
       float u=x+a*j+tilt*f;
       Mark(u,y+f*len,.024f,.013f,-tilt+.5f,blood,Range(.49f,.95f)*(1-.65f*f),.87f);
       if(Range(0,1)<.13f)Drops(u,y+f*len,.091f,.1f,5);
      }
     }
    }else if(kind==1||kind==3){
     float swing=Range(-.19f,.19f),phase=Range(-1.28f,1.63f),freq=Range(2.6f,7.3f);
     float fan=Range(-.57f,.396f),turn=Range(-.17f,.19f);
     len*=Range(.58f,1.18f);
     int n=kind==1?42:19;
     for(int i=0;i<n;i++){
      float offset=Range(-w,w),end=Range(.25f,1),start=Range(-.06f,.24f);
      float thickness=Range(.004f,.024f);
      for(float f=start;f<end;f+=.007f){
       if(Range(0,1)<f*.58f)continue;
       float u=x+offset*(1+fan*f)+turn*f+swing*(Mathf.Sin(f*freq+phase)-Mathf.Sin(phase))*.53f+Range(-.0029f,.0029f);
       Mark(u,y+f*len,thickness*(1-f*.52f),.018f,0,
        i%5==1?fresh:i%2==0?dried:old,Range(.41f,.91f)*(1-.65f*f));
      }
     }
    }
    if(kind==2||kind==3||kind==4||id==12){
     int k=0;
     for(float j=y+.029f;j<Height*.5f-.174f;j+=Range(.346f,.53f)){
      int foot=(k++&1)==0?1:-1;
      Boot(x+.122f*foot+Range(-.056f,.062f),j,Range(-.3f,.23f),foot,1f-.1f*k,true);
     }
    }
    if(kind==0||kind==4){
     if(id%3==0)Drag(x,y+.13f,Range(-1.11f,1.16f),Range(.34f,.78f),Range(.74f,1.57f),kind==4?23:9);
     else{
      float theta=Range(-1.2f,1.2f);
      for(int i=0;i<21;i++){
       float phi=theta+Range(-.57f,.51f),l=Range(.09f,.395f);
       Mark(x+l*Mathf.Cos(phi),y+l*Mathf.Sin(phi),l,.012f,phi,
        i%3==1?dried:old,Range(.47f,.83f));
      }
     }
    }
    for(int i=0;i<9;i++){
     float j=Range(.08f,.95f);
     Drops(x+sign*j*.233f+Range(-.16f,.14f),y+j*len,.13f,.106f,Range(0,1)>.64f?46:17);
    }
   }
   public void Runs(){
    Drops(.06f,.024f,.46f,.19f,94);
    for(int i=0;i<17;i++){
     float x=Range(-.265f,.278f),top=Range(-.05f,.117f),h=Range(.078f,.342f);
     for(float y=0;y<h;y+=.009f){
      x+=Range(-.0019f,.0019f);
      Mark(x,top-y,.0037f+(.004f*(1-y/h)),.009f,0,dried,Range(.32f,.78f));
     }
     Mark(x,top-h,.006f,.009f,0,blood,.78f);
    }
   }
  }

  void ServiceTracks(Transform root){
   var host=Node("Следы на бетонном полу",root).transform;
   void Paint(ScuffMask brush,string label,TrackV center,TrackV horizontal,TrackV vertical,float cut=.145f){
    var tex=Temp(new Texture2D(brush.width,brush.height,TextureFormat.RGBA32,true,false));
    tex.name=label;tex.wrapMode=TextureWrapMode.Clamp;tex.anisoLevel=4;
    tex.SetPixels32(brush.pixels);tex.Apply(true,true);
    var m=Temp(new Material(Lookup("Passage/Local09")){name=label,mainTexture=tex});
    m.DisableKeyword("PASSAGE_RIGID102");m.SetFloat("_Cut",cut);m.SetFloat("_Wet",.07f);
    TrackV first=center-vertical*(brush.Height*.5f);
    PrintOn(host,label,new Island(m),brush.Width,brush.Height,vertical,p=>first+horizontal*p);
   }
   EntryWear132((mask,label,at,u,v)=>Paint(mask,label,at,u,v));
   Patina133(host);
   // An interrupted sweep under the rail, heel prints on the service run
   // and a short drag from the trolley each have a separate painting.
   void Trail(int seed,float x,float z,float heading,float width,float depth,int streaks,int steps){
    var brush=new ScuffMask(Mathf.RoundToInt(width*256),Mathf.RoundToInt(depth*256),seed);
    brush.Drag(-.09f,.04f,1.52f,1.12f,depth*.72f,streaks);
    brush.Drops(-.071f,.026f,.62f,.44f,124);
    brush.Drops(.117f,.334f,.39f,.66f,68);
    brush.Spill(-.13f,.19f,.258f,.327f);
    for(int i=0;i<steps;i++){
     int side=i%2==0?1:-1;
     brush.Boot(.09f*side+brush.Range(-.07f,.07f),.5f*depth-.23f-i*.465f,brush.Range(2.85f,3.54f),side,brush.Range(.56f,.92f),i==1);
    }
    var rot=Quaternion.Euler(0,heading,0);
    Paint(brush,"Сбитые следы "+seed,new TrackV(x,-2.5927f,z),rot*TrackV.right,rot*TrackV.forward);
   }
   Trail(811,-20.4f,5.74f,-8,1.96f,3.28f,11,6);
   Trail(932,21.64f,11.86f,-88,1.57f,3.14f,8,2);
   Trail(112,8.42f,11.178f,83,1.62f,4.4f,19,8);
   Trail(693,-14.51f,30.68f,178,1.57f,3.29f,9,5);
   Trail(129,-13.553f,-24.459f,-86,1.51f,2.78f,5,5);
   Trail(325,40.93f,11.36f,-84,1.78f,3.39f,13,6);
   Trail(444,18.41f,2.04f,6,1.41f,2.88f,7,5);
   Trail(117,-41.56f,56.15f,-89,1.68f,3.12f,6,3);
   void Trace(int id,float x,float z,float yaw,int kind,float size=1,float length=2.14f){
    var brush=new ScuffMask(Mathf.RoundToInt((.98f+.61f*size)*256),Mathf.RoundToInt(length*256),64247+id*197);
    brush.Transfer(size,kind,id);
    var q=Quaternion.Euler(0,yaw,0);
    Paint(brush,"Перенос "+id,new TrackV(x,-2.5941f,z),q*TrackV.right,q*TrackV.forward);
   }
   // Numbered for the room where the trail starts. Keep adjacent wards
   // visually distinct, including the direction in which the prints leave.
   Trace(1,-12.59f,11.06f,44,3,1.04f);
   Trace(101,1.49f,11.95f,207,4,.83f);
   Trace(201,40.86f,11.97f,226,0,1.23f);
   Trace(301,27.46f,11.53f,95,2,.81f,3.83f);
   Trace(2,-15.58f,31.31f,134,1,.92f);
   Trace(102,-14.92f,19.37f,2,2,.62f,3.23f);
   Trace(3,-17.71f,15.29f,-64,4,.76f);
   Trace(4,-8.51f,14.62f,-112,2,.8f,2.77f);
   Trace(5,-19.35f,35.63f,148,3,.89f,2.61f);
   Trace(6,-18.48f,29.69f,-136,0,.68f);
   Trace(7,-10.65f,35.32f,-171,1,1.43f,3.47f);
   Trace(8,-11.95f,26.67f,24,4,.83f);
   // The smaller contact patch at W81_09_024 is handled by Patina133.
   // Keep the doorway, walk between groups and bedding clear. The apron
   // under the operating table is Trail 811, ordered before this pass.
   Trace(10,-11.38f,3.32f,-75,1,1.18f,2.12f);
   Trace(710,-19.23f,3.63f,127,3,1.02f,2.24f);
   Trace(12,.936f,15.96f,-116,3,1.39f,3.11f);
   Trace(13,11.83f,16.37f,-141,1,.59f);
   Trace(14,17.41f,15.74f,151,2,.88f);
   Trace(15,24.83f,16.26f,-146,0,.74f);
   Trace(16,34.06f,15.44f,-117,4,.87f);
   Trace(17,38.93f,15.72f,-141,3,.88f,2.86f);
   Trace(18,42.57f,14.87f,111,1,1.25f);
   Trace(19,-5.24f,6.94f,61,3,1.24f,2.98f);
   Trace(20,7.44f,6.63f,-54,0,.9f);
   Trace(21,13.07f,6.78f,-29,4,1.18f);
   // Leave the worn centre of the passage clear of the old full-width smear.
   Trace(22,19.23f,7.12f,-121,3,1.22f);
   Trace(23,22.94f,6.49f,18,0,1.07f);
   Trace(24,30.77f,6.92f,17,2,.87f,2.84f);
   Trace(25,40.11f,6.38f,55,1,.89f);
   Trace(27,-38.99f,56.17f,51,3,1.22f);
   Trace(127,-24.78f,56.69f,91,2,.57f,3.84f);
   Trace(28,-15.44f,39.88f,47,0,1.05f);
   Trace(128,-14.62f,43.73f,-119,1,.72f);
   Trace(29,-43.25f,.99f,-53,4,.61f,1.69f);
   Trace(30,-31.12f,-19.37f,112,3,.74f);
   Trace(31,-.58f,-19.41f,92,2,.7f,1.9f);
   Trace(32,-46.11f,-3.04f,109,3,1.27f,2.81f);
   Trace(33,-27.21f,-22.67f,84,2,.79f);
   Trace(34,-24.52f,-27.53f,-66,0,.96f);
   // One broken, washed contact at the threshold. No confirmed drain.
   Trace(36,-20.67f,-29.22f,-26,1,1.04f);
   Trace(37,-5.68f,-21.92f,-98,2,.68f,2.55f);
   Trace(38,-3.18f,-25.58f,58,4,.87f);
   Trace(39,-6.11f,-27.42f,-113,1,.91f);
   Trace(40,5.14f,-19.74f,28,3,1.34f,2.67f);
   Trace(42,-19.98f,-11.99f,33,4,.81f);
   Trace(43,-7.76f,-2.85f,138,3,1.03f,2.87f);
   Trace(45,10.06f,-13.21f,56,1,1.32f,3.34f);
   Trace(46,17.86f,32.74f,72,3,1.16f,2.87f);
   Trace(146,9.12f,33.47f,-116,0,1.17f);
   Trace(246,28.06f,21.64f,181,2,.76f,3.73f);
   void Stains(int seed,float x,float y,float z,TrackV along){
    var brush=new ScuffMask(336,352,seed);
    brush.Runs();brush.Drops(.19f,.104f,.308f,.438f,96);
    Paint(brush,"Засохшие потёки "+seed,new TrackV(x,y,z),along,TrackV.up);
   }
   Stains(943,21.703f,-1.476f,12.664f,TrackV.right);
   Stains(120,-13.635f,-1.28f,30.184f,TrackV.forward);
   Stains(751,7.72f,-1.782f,10.334f,TrackV.left);
   Stains(623,17.1f,-1.47f,31.799f,TrackV.left);
   var print=new ScuffMask(640,384,27081);
   print.Skid132();
   // A narrow drag turns twice around the cleared bed corner. Overlap
   // only the faint tips and keep the three surfaces at distinct heights.
   void Skid(ScuffMask brush,float x,float z,float y,float angle){
    var rot=Quaternion.Euler(0,angle,0);
    Paint(brush,"Узел · след тяжёлого ящика",new TrackV(x,y,z),rot*TrackV.right,rot*TrackV.forward,.21f);
   }
   Skid(print,-13.93f,2.51f,-2.596f,16);
   var bend=new ScuffMask(600,288,27082);
   bend.Skid132();
   Skid(bend,-16.18f,2.711f,-2.594f,-7);
   var end=new ScuffMask(658,292,27083);
   end.Skid132();
   Skid(end,-18.396f,3.201f,-2.591f,27);
   var dust=new ScuffMask(600,192,13222);
   dust.BrickDust132();
   Paint(dust,"Пролом · осыпь",new TrackV(15,-2.595f,8.429f),TrackV.right,TrackV.forward,.245f);
   var dust2=new ScuffMask(576,198,13221);
   dust2.BrickDust132();
   Paint(dust2,"Пролом · раствор",new TrackV(15,-2.595f,6.955f),TrackV.left,TrackV.back,.238f);
   var lane=new ScuffMask(576,1280,30891);
   lane.Spill(.581f,.032f,.337f,.318f);
   lane.Drag(.447f,-.243f,-1.817f,.84f,1.07f,10);
   lane.Drops(.59f,-.086f,.411f,.529f,99);
   // The archive is south, in the direction of decreasing Z. The
   // missing drop between clusters keeps the movement directional.
   for(int i=0;i<9;i++){
    if(i==3||i==6)continue;
    float z=-.49f-.19f*i;
    lane.Drops(.425f-.035f*i+lane.Range(-.06f,.06f),z,.081f,.094f,10-i);
   }
   for(int j=0;j<9;j++){
    int sign=j%2==0?-1:1;
    float x=-.39f+.17f*Mathf.Sin(.71f*j)+sign*.107f;
    lane.Boot(x,2.19f-.546f*j,lane.Range(2.94f,3.54f),sign,lane.Range(.54f,.95f),j==3||j==5);
   }
   lane.Boot(-.61f,-.63f,-.494f,1,.77f,false);
   lane.Boot(-.73f,-1.27f,.086f,-1,.72f,false);
   Paint(lane,"Боковой ход · следы",new TrackV(28.075f,-2.5991f,29.8f),TrackV.right,TrackV.forward);
   var wall=new ScuffMask(256,256,6246);
   wall.Runs();
   Paint(wall,"Потёки на кирпиче",new TrackV(29.281f,-2.097f,30.50f),TrackV.back,TrackV.up);

   // A narrow brass palette selects the rim, primer, oxidised body and
   // unlit interior of each hollow neck. Both scatters share this material.
   var palette=Temp(new Texture2D(8,1,TextureFormat.RGBA32,false,false));
   palette.wrapMode=TextureWrapMode.Clamp;palette.filterMode=FilterMode.Point;
   palette.SetPixels32(new[]{
    new Color32(42,32,21,255),new Color32(99,69,37,255),new Color32(151,115,65,255),
    new Color32(186,143,84,255),new Color32(211,178,112,255),new Color32(161,138,88,255),
    new Color32(178,168,139,255),new Color32(124,112,87,255)});
   palette.Apply(false,true);
   var brass=Temp(new Material(Lookup("Passage/Local09")){name="Стреляные гильзы",mainTexture=palette});
   brass.DisableKeyword("PASSAGE_RIGID102");brass.SetFloat("_Wet",.445f);

   int Scatter(TrackV origin,bool camp,int target,ScuffMask brush){
    var p=new List<TrackV>();var tri=new List<int>();var uv=new List<Vector2>();
    var taken=new List<TrackV>();
    // Tests use oriented prop footprints including the low bedding, tins
    // and papers at the bivouac. Rejection sampling runs once on load.
    var props=new List<Func<TrackV,bool>>();
    if(camp)foreach(var row in anchors63){
     if(row.Length<14||row[13]!="b:10"||Num(row[6])>-2.50f)continue;
     var c=new TrackV(Num(row[5]),origin.y,Num(row[7]));
     if((c-origin).sqrMagnitude>16)continue;
     var q=Quaternion.Euler(0,-Num(row[8]),0);
     float w=Num(row[9])*.5f+.026f,d=Num(row[10])*.5f+.026f;
     props.Add(at=>{TrackV v=q*(at-c);return Mathf.Abs(v.x)<w&&Mathf.Abs(v.z)<d;});
    }
    void Case(TrackV c,float len,float rad,float angle){
     TrackV axis=new TrackV(Mathf.Cos(angle),-.021f,Mathf.Sin(angle));
     axis.Normalize();
     TrackV cross=TrackV.Cross(axis,TrackV.up).normalized;
     TrackV normal=TrackV.Cross(axis,cross);
     TrackV start=c+TrackV.up*(rad-.00013f)-new TrackV(axis.x,0,axis.z)*(len*.5f);
     int tone=brush.Range(0,1)<.23f?5:3;
     // Eight-sided turned shell with extractor groove, shoulder and lip.
     void Band(float x0,float r0,float x1,float r1,int ink){
      int first=p.Count;
      for(int j=0;j<=8;j++){
       float phi=Mathf.PI*.25f*j;
       TrackV delta=cross*Mathf.Cos(phi)+normal*Mathf.Sin(phi);
       p.Add(start+axis*(x0*len)+delta*(r0*rad));
       p.Add(start+axis*(x1*len)+delta*(r1*rad));
       uv.Add(new Vector2((ink+.26f)/8f,j/8f));uv.Add(new Vector2((ink+.74f)/8f,j/8f));
       if(j==0)continue;
       int t=first+(j-1)*2;
       if(r0>0){tri.Add(t);tri.Add(t+2);tri.Add(t+1);}
       if(r1>0){tri.Add(t+1);tri.Add(t+2);tri.Add(t+3);}
      }
     }
     Band(0,0,0,.37f,6);Band(0,.37f,0,1,4);
     Band(0,1,.038f,1,4);Band(.038f,1,.063f,.83f,1);
     Band(.063f,.83f,.093f,.988f,2);Band(.093f,.988f,.766f,.92f,tone);
     Band(.766f,.92f,.838f,.68f,4);Band(.838f,.68f,1,.68f,tone);
     Band(1,.68f,1,.52f,4);Band(1,.52f,.827f,.51f,0);
     Band(.827f,.51f,.827f,0,0);
    }
    for(int attempt=0;attempt<target*12&&taken.Count<target;attempt++){
     float u=brush.Range(-1,1),v=brush.Range(-1,1);
     bool group=attempt%3!=0;
     TrackV at=origin+(camp?
      new TrackV(group?.79f+u*.88f:u*1.95f,0,group?.17f+v*.74f:v*1.78f):
      new TrackV(group?-.32f+u*.53f:u*.984f,0,group?.615f+v*.91f:v*2.35f));
     // Leave the equipment and the body strip at the eastern wall clear.
     if(!camp&&at.x>28.30f&&at.z>28.60f&&at.z<30.89f)continue;
     if(props.Exists(test=>test(at))||taken.Exists(q=>(q-at).sqrMagnitude<.0036f))continue;
     taken.Add(at);
     Case(at,camp?.039f:.051f,camp?.005f:.006f,brush.Range(0,Mathf.PI*2));
    }
    if(taken.Count==0)return 0;
    var mesh=Temp(new Mesh{name=camp?"Гильзы у постели":"Гильзы в обходном коридоре"});
    mesh.SetVertices(p);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
    mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
    var obj=Node(mesh.name,host);
    obj.AddComponent<MeshFilter>().sharedMesh=mesh;
    var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=brass;
    mr.shadowCastingMode=ShadowCastingMode.Off;
    return taken.Count;
   }
   int byCamp=Scatter(new TrackV(-17.93f,-2.5999f,2.05f),true,23,print);
   int atTurn=Scatter(new TrackV(28.075f,-2.6019f,29.8f),false,31,lane);
   PassageClimate.Log.LogInfo("PASSAZH SERVICE TRACKS casings="+byCamp+"/"+atTurn+" prints=3");
  }
 }
}

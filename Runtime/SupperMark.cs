using UnityEngine;
using Dot2=UnityEngine.Vector2;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // Ink only; the openings between the strokes show the actual wall.
  // Island.At(s,0) samples the bottom of PrintOn, so use a rising Y axis.
  Material SupperMark(){
   const int N=768;
   var pixels=new Color32[N*N];
   var random=new System.Random(41713);
   float Dice()=> (float)random.NextDouble();
   var coal=new Color32(32,27,25,255);

   // Fixed imperfections in the rough brick survive successive strokes.
   var grit=new byte[N*N];
   random.NextBytes(grit);
   void Paint(int x,int y,Color32 ink,float load){
    if(x<3||x>N-4||y<3||y>N-4)return;
    int k=y*N+x;
    if(grit[k]<9||grit[k]+grit[k+1]+grit[k-N]<98)return;
    float f=.75f+grit[k]*.00108f+Dice()*.073f;
    byte alpha=(byte)Mathf.Min(255f,load*(105+grit[k]*.69f));
    if(alpha<54||alpha<pixels[k].a*.49f)return;
    pixels[k]=new Color32((byte)(ink.r*f),(byte)(ink.g*f),(byte)(ink.b*f),alpha);
   }
   void Dab(Dot2 p,float radius,Color32 ink,float load){
    int cx=Mathf.RoundToInt(p.x),cy=Mathf.RoundToInt(p.y);
    int h=Mathf.CeilToInt(radius*1.14f);
    for(int y=-h;y<=h;y++)for(int x=-h;x<=h;x++){
     float d=x*x+y*y;
     if(d>radius*radius*(.81f+.38f*Dice()))continue;
     Paint(cx+x,cy+y,ink,load);
    }
   }
   // The centre drifts along the pencil guide. Widths are half widths in
   // texture pixels; individual bristles stop before the ends of the guide.
   void Stroke(Color32 ink,float weight,params Vector3[] knots){
    for(int i=1;i<knots.Length;i++){
     var a=knots[i-1];var b=knots[i];
     var axis=new Dot2(b.x-a.x,b.y-a.y);
     var side=new Dot2(-axis.y,axis.x).normalized;
      int steps=Mathf.Max(1,Mathf.CeilToInt(axis.magnitude/Mathf.Max(1,.27f*weight*Mathf.Min(a.z,b.z))));
     float wander=0;
     for(int j=0;j<=steps;j++){
      float t=(float)j/steps;
      wander=.86f*wander+(Dice()-.5f)*1.24f;
      float radius=(a.z+(b.z-a.z)*t)*weight;
      Dot2 q=new Dot2(a.x,a.y)+t*axis+side*wander;
      Dab(q,radius*(.88f+.22f*Dice()),ink,1.22f);
      if(Dice()>.36f)Dab(q+side*(radius*(Dice()<.5f?-1.16f:1.16f)),1.64f,ink,.68f);
     }
    }
   }

   Vector3 K(float x,float y,float w)=>new Vector3(x,y,w);
   var reed=new Color32(138,131,69,255);
   var ochre=new Color32(199,157,73,255);
   var chalk=new Color32(229,219,179,255);
   var rust=new Color32(119,39,23,255);

   // Two coats with the second slightly off the charcoal edge.
   void Edge(Color32 colour,params Vector3[] knots){
    Stroke(coal,1.58f,knots);
    Stroke(colour,.89f,knots);
   }
   void Drip(float x,float y,float h,float w,Color32 ink){
    float drift=0;
    for(int i=0;i<h;i++){
     drift+=.56f*(Dice()-.5f);
     Dab(new Dot2(x+drift,y-i),w*(1-.64f*i/h),ink,1.13f);
    }
    Dab(new Dot2(x+drift,y-h),w*.88f,ink,1.24f);
   }
   // The paint is confined to the bands and eyespots. An open wing cell
   // remains a view of the wall, including the grain and mortar joints.
   for(int sign=-1;sign<=1;sign+=2){
    Vector3 W(float x,float y,float w){
     float bias=x/340f;
     return K(384+sign*x+(sign>0?4:-2)*bias,
      y+(sign>0?-7:8)*bias+2.25f*Mathf.Sin(.021f*x+sign),w);
    }
    void Ring(float x,float y,float rx,float ry,float slant){
     var center=W(x,y,0);
     float c=Mathf.Cos(slant),s=Mathf.Sin(slant);
     for(int j=-(int)ry-6;j<=ry+6;j++)for(int i=-(int)rx-6;i<=rx+6;i++){
      float u=(i*c+j*s)/rx,v=(j*c-i*s)/ry;
      float r=Mathf.Sqrt(u*u+v*v)+.065f*(Dice()-.5f);
      if(r>1)continue;
      float core=Mathf.Sqrt((u+.13f)*(u+.13f)+(v-.04f)*(v-.04f));
      var col=r>.86f?coal:r>.69f?ochre:core>.47f?reed:coal;
      if(r<.84f&&core>.41f&&v>.08f&&u<.41f)col=chalk;
      if((u+.25f)*(u+.25f)+(v-.19f)*(v-.19f)<.024f)col=chalk;
      Paint((int)center.x+i*sign,(int)center.y+j,col,1.34f);
     }
    }
    // Rounded hindwing with a long frayed tail. Vary the scallops and
    // comb the powder out from the dark inner margin.
    Edge(reed,W(18,363,9),W(58,288,16),W(80,232,13),W(93,169,10),
      W(121,132,9),W(137,101,5),W(136,82,1));
    Edge(ochre,W(27,343,7),W(50,273,10),W(67,216,10),W(86,160,8),
      W(102,131,6),W(131,105,4),W(135,91,1));
    Edge(reed,W(84,205,5),W(115,193,12),W(137,202,9),W(168,185,10),
      W(192,190,10),W(208,219,9),W(234,219,8),W(256,246,11),
      W(251,271,8),W(280,295,9),W(274,337,10),W(257,394,5));
    Edge(chalk,W(89,229,1),W(119,215,5),W(140,224,4),W(170,207,6),
      W(187,218,3),W(205,240,6),W(227,243,3),W(230,260,5),W(253,297,4),W(265,338,1));
    Stroke(ochre,1,W(28,341,3),W(81,292,9),W(115,220,1));
    Stroke(reed,1,W(49,356,6),W(122,326,8),W(202,301,6),W(251,261,1));
    Stroke(chalk,1,W(78,348,2),W(198,319,4),W(252,293,1));
    Stroke(reed,1,W(53,326,6),W(100,302,5),W(148,247,4),W(166,217,1));
    for(int j=0;j<21;j++){
     float u=j/20f;
     Stroke(j%4==0?chalk:ochre,.79f,W(89+u*151,260+u*41+Dice()*15,1),
      W(101+u*137,223+u*u*37,2+Dice()));
    }
    Ring(153,277,40,33,-.74f);
    Ring(217,276,14,12,.32f);

    // High forewing, heavy leading edge and broken secondary fascia.
    Edge(ochre,W(11,483,7),W(61,520,15),W(155,577,17),W(234,612,13),
      W(299,630,12),W(348,625,7),W(343,601,6));
    Edge(reed,W(346,621,4),W(348,581,12),W(334,536,13),W(319,514,7),
      W(311,477,14),W(287,446,10),W(282,421,10),W(250,385,12),
      W(208,366,11),W(150,354,12),W(102,369,3));
    Stroke(chalk,1,W(26,505,1),W(94,549,6),W(163,585,3),W(238,616,4),W(303,632,2),W(331,628,1));
    Edge(reed,W(42,458,8),W(116,484,12),W(169,507,9),W(227,550,6),W(338,612,3));
    Stroke(ochre,1,W(102,497,1),W(126,545,7),W(195,585,3));
    Stroke(reed,1,W(153,502,3),W(192,547,9),W(251,597,2));
    Edge(ochre,W(114,445,8),W(184,466,6),W(207,503,7),W(230,541,3));
    Stroke(ochre,1,W(132,418,6),W(192,426,7),W(244,411,4),W(265,416,1));
    Stroke(chalk,1,W(289,596,2),W(293,556,5),W(281,523,6),W(288,489,4),
      W(269,457,5),W(262,429,3),W(227,395,6),W(184,391,3),W(144,399,1));
    for(int j=0;j<18;j++){
     float t=j/17f;
     float x=313-77*t*t,y=596-190*t;
     Stroke(j%3==0?chalk:ochre,1,W(x+13,y+Dice()*7,4.4f-Dice()),W(x-8,y-7,1));
    }
    Ring(236,486,46,53,-.42f);
    Ring(192,545,13,16,-.48f);
    Ring(168,455,10,9,0);
    // Feathered feelers and nape.
    Edge(ochre,W(12,546,5),W(23,597,4),W(49,646,5),W(82,679,4),W(123,696,1));
    for(int j=0;j<16;j++){
     float t=j/15f,x=27+77*t,y=601+92*t*(1.60f-.63f*t);
     float span=23*Mathf.Sin(.21f+2.93f*t);
     Stroke(j%4==0?chalk:reed,1,W(x,y,2.4f),W(x-span*.63f,y+span+4,1));
     Stroke(ochre,1,W(x,y,2.1f),W(x+span,y+span*.07f,1));
    }
    for(int k=0;k<8;k++)
     Stroke(k%3==0?chalk:ochre,1,W(4+3*k,482,5),W(7+5*k,537-k*5+Dice()*22,1));
    // Droplets follow gravity, even on the more steeply inclined wing.
    var tip=W(308,483,0);
    Drip(tip.x,tip.y,sign>0?62:95,2.9f,reed);
    var tail=W(173,190,0);
    Drip(tail.x,tail.y,sign>0?99:41,3.8f,ochre);
    if(sign>0)Drip(tail.x+10,tail.y,49,1.5f,coal);
   }
   // Segmented body and soft thorax.
   Stroke(coal,1,K(385,167,2),K(386,210,17),K(382,301,28),K(386,464,29),K(384,535,24),K(384,556,7));
   Stroke(reed,1,K(385,169,1),K(385,210,9),K(383,302,20),K(384,346,10));
   for(int k=0;k<7;k++){
    float y=207+18*k,w=13+2*k;
    Stroke(k%3==1?chalk:ochre,1,K(384-w,y,3),K(386,y-9,5),K(383+w,y+2,1.4f));
   }
   Edge(ochre,K(363,521,4),K(367,548,11),K(383,557,9),K(400,546,10),K(404,519,3));
   Dab(new Dot2(369,535),5,chalk,1.24f);Dab(new Dot2(400,532),4,chalk,1.22f);
   // A single wide open eye cuts across the roots of all four wings.
   // Keep the blue on the central eye. The wing markings use ochre.
   var limbus=new Color32(10,31,86,255);
   var cobalt=new Color32(15,76,216,255);
   var fibre=new Color32(39,125,232,255);
   var pupil=new Color32(9,10,14,255);
   for(int i=-160;i<=160;i++){
    float u=i/161f,arch=Mathf.Cos(1.571f*u);
    float y0=414+4*u,hi=y0+arch*83,lo=y0-arch*66;
    for(int j=(int)lo-10;j<=hi+15;j++){
     float x=i+2f,y=j-417;
     float a=Mathf.Atan2(y,x);
     float r=Mathf.Sqrt(x*x+y*y)+2.5f*(Dice()-.5f);
     var colour=chalk;
     if(r<69){
      float groove=Mathf.Sin(41*a+.061f*r)+.44f*Mathf.Sin(17*a-.17f*r);
      colour=r>62?coal:r>56?limbus:cobalt;
      if(r<55&&r>29&&groove>.35f)colour=fibre;
      if(r<27+1.5f*Mathf.Sin(3*a))colour=pupil;
     }
     if(j<lo+2||j>hi-3)colour=coal;
     Paint(384+i,j,colour,1.49f);
    }
   }
   Stroke(ochre,1,K(211,413,1),K(277,481,6),K(336,512,7),K(388,519,8),K(455,506,6),K(534,447,2));
   Stroke(chalk,1,K(229,402,1),K(283,363,4),K(329,343,5),K(376,332,3),K(447,343,5),K(531,397,1));
   Dab(new Dot2(366,438),9,chalk,1.6f);
   Dab(new Dot2(379,445),3.7f,chalk,1.6f);
   // Blood collects along the lower lid before spilling. The two outer
   // streams stay visible either side of the seated figure at the table.
   var wine=new Color32(63,11,13,255);
   var carmine=new Color32(146,20,18,255);
   var glint=new Color32(161,74,51,255);
   float Lid(float x){
    float u=(x-384f)/161f;
    return 414f+4f*u-66f*Mathf.Cos(1.571f*u);
   }
   void Bead(float x,float y,float radius){
    Dab(new Dot2(x,y),radius*1.28f,wine,1.55f);
    Dab(new Dot2(x-.12f*radius,y+.15f*radius),radius,carmine,1.53f);
    Dab(new Dot2(x-.45f*radius,y+.49f*radius),.34f*radius,glint,1.57f);
   }
   void Tear(float x,float y,float fall,float width,float drift){
    float flowX=x;
    for(int k=0;k<fall;k++){
     float t=k/fall;
     // Most lateral travel occurs as the stream leaves the sloping lid.
     flowX+=drift*4f*Mathf.Pow(1-t,3f)/fall+.69f*(Dice()-.5f);
     float w=width*(.36f+.61f*Mathf.Exp(-3.9f*t)+.079f*Mathf.Cos(.16f*k+x));
     float v=y-k;
     Dab(new Dot2(flowX,v),w*1.27f,wine,1.63f);
     Dab(new Dot2(flowX-w*.12f,v),w*.89f,carmine,1.59f);
     if(Dice()>.54f)Dab(new Dot2(flowX-.54f*w,v),Mathf.Max(1f,.19f*w),glint,1.41f);
     if(Dice()>.975f)Dab(new Dot2(flowX+(Dice()-.5f)*w*5,v),w*.32f,rust,1.34f);
    }
    Bead(flowX,y-fall,width*.62f);
    if(y-fall>30)Bead(flowX+.9f,y-fall-13-8*Dice(),width*.29f);
   }
   for(int x=232;x<=532;x++){
    float y=Lid(x);
    float w=5.1f+3.6f*Mathf.Sin(.043f*x)*Mathf.Sin(.043f*x)+Dice();
    Dab(new Dot2(x,y-2),w+3,wine,1.65f);
    Dab(new Dot2(x,y+1),w,carmine,1.64f);
    if(Mathf.Sin(.119f*x)>.02f)Dab(new Dot2(x,y+w*.65f),2.3f,glint,1.53f);
   }
   // Keep the glints and the streams on the lower lid, clear of the pupil.
   Stroke(glint,1,K(279,385,1),K(306,371,2.4f),K(322,366,1));
   Stroke(glint,1,K(411,359,1),K(436,366,2.8f),K(451,371,1));
   Tear(243,Lid(243),308,11,-39);
   Tear(258,Lid(258),111,4.8f,-8);
   Tear(304,Lid(304),92,7.3f,3);
   Tear(339,Lid(339),35,4.4f,-5);
   Tear(386,350,79,12,17);
   Tear(432,Lid(432),155,6.6f,-6);
   Tear(475,Lid(475),327,13,10);
   Tear(492,Lid(492),219,5.6f,11);
   Tear(523,Lid(523),65,5,4);
   var tex=Temp(new Texture2D(N,N,TextureFormat.RGBA32,true,false));
   tex.name="Ночной ужин · Мотылёк";tex.wrapMode=TextureWrapMode.Clamp;tex.anisoLevel=4;
   tex.SetPixels32(pixels);tex.Apply(true,true);
   var inkMaterial=Temp(new Material(Lookup("Passage/Local09")){name=tex.name,mainTexture=tex});
   inkMaterial.DisableKeyword("PASSAGE_RIGID102");
   inkMaterial.SetFloat("_Cut",.287f);inkMaterial.SetFloat("_Wet",.029f);
   // Warm candlelight removes almost all blue. Reuse Local09's emission
   // slot for a faint colour floor on the exposed cobalt grain alone.
   // The final paint, including the lid and chipped spots, masks the dye.
   for(int k=0;k<pixels.Length;k++){
    var c=pixels[k];
    if(c.b<128||c.b<=c.g+48||c.b<=c.r+80)pixels[k]=default;
   }
   var dye=Temp(new Texture2D(N,N,TextureFormat.RGBA32,true,false));
   dye.name="Мотылёк · Радужка";dye.wrapMode=TextureWrapMode.Clamp;dye.anisoLevel=4;
   dye.SetPixels32(pixels);dye.Apply(true,true);
   inkMaterial.SetTexture("_VExEmission",dye);
   inkMaterial.SetFloat("_VExPower",.068f);
   return inkMaterial;
  }
 }
}

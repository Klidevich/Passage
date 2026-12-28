using System;
using UnityEngine;
using Pt133=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  sealed partial class ScuffMask {
   // Salt follows a wavering evaporation front. The bottom of the
   // masonry darkens first, with clean fired clay left above the crest.
   public void Lime133(){
    Color32 salt=new Color32(158,147,125,255),damp=new Color32(63,57,51,255);
    for(int i=0;i<width;i++){
     float x=(i+.5f)/Rate-Width*.5f;
     float f=1-Mathf.Pow(Mathf.Abs(x)*2/Width,1.8f);
     float tide=.09f+f*(.36f+.13f*Mathf.Sin(7*x)+.035f*Mathf.Cos(51*x));
     for(int j=1;j<height-1;j++){
      float z=j/Rate,edge=z-tide+.012f*Mathf.Cos(123*x+27*z);
      float strength=edge<-.072f?.76f-.56f*z:Mathf.Clamp01(1-Mathf.Abs(edge)*10f);
      strength*=f*Range(.14f,1.12f);
      if(strength<.17f)continue;
      var c=edge<-.072f?damp:salt;
      c.a=(byte)(255*Mathf.Clamp01(strength));pixels[j*width+i]=c;
     }
    }
   }
   public void Broken133(){
    for(int j=0;j<5;j++){
     float u=-.069f+j*.029f;
     for(float y=-.046f;y<.051f;y+=.003f){
      if(Range(0,1)<.47f)continue;
      Mark(u+.35f*y,y,.012f,.004f,.2f,dried,.52f);
     }
    }
   }
   public void Scored133(){
    var edge=new Color32(154,125,91,255);
    for(int j=0;j<13;j++){
     float z=Range(-.116f,.105f),slope=Range(-.2f,.17f);
     float extent=Range(.105f,.292f);
     for(float x=-extent;x<extent;x+=.003f){
      float y=z+slope*x+.008f*Mathf.Sin(13*x);
      if(Mathf.Abs(x+y*.37f)<.052f||Range(0,1)<.27f)continue;
      Mark(x,y,.012f,.004f,slope,dried,.64f);
      if(x<-.115f||j%4==0)Mark(x,y+.005f,.006f,.002f,slope,edge,.49f);
     }
    }
   }
   public void Residue133(bool washed,bool driedBlood){
    Color32 baseTone=driedBlood?dried:new Color32(77,51,37,255);
    for(int i=0;i<650;i++){
     float x=Range(-.46f,.46f)*Width,z=Range(-.42f,.42f)*Height;
     float shape=1-3.98f*x*x/(Width*Width)-4.21f*z*z/(Height*Height);
     if(shape<.1f||washed&&Mathf.Abs(z-.01f*Mathf.Sin(28*x))<.021f)continue;
     float k=washed?.38f:.65f;
     Mark(x,z,Range(.009f,.051f)*Width,Range(.004f,.038f)*Height,.22f,baseTone,k*shape);
    }
   }
   public void ShowerEdge134(){
    // At 44 the floor is level. Leave a broken evaporation edge on the
    // same print, with no trickle suggesting an unverified drain.
    var salts=new Color32(143,123,100,255);
    for(int i=0;i<width;i++){
     float u=(i+.5f)/width-.5f;
     if(Mathf.Abs(u)>.373f||Mathf.Abs(u+.075f)<.048f||Range(0,1)<.27f)continue;
     float edge=Height*(.345f-1.42f*u*u)+.007f*Mathf.Sin(53*u)+.003f*Mathf.Cos(81*u);
     Mark(u*Width,-edge,Range(.003f,.009f),.0032f,.47f*u,salts,.43f);
    }
   }
   public void Rim133(int type){
    var powder=type==1?new Color32(108,105,95,255):type==2?new Color32(153,144,122,255):new Color32(120,107,91,255);
    for(int j=0;j<height;j++)for(int i=0;i<width;i++){
     float x=(i+.5f)/width-.5f,v=(j+.5f)/height;
     float fade=Mathf.Min(1,7*(.5f-Mathf.Abs(x)))*Mathf.Pow(1-v,1.68f);
     fade*=.76f+.17f*Mathf.Sin(x*32)+.064f*Mathf.Cos(v*8+x*79);
     if(type==1&&Mathf.Abs(x-.137f)<.175f*Mathf.Sqrt(v))continue;
     if(type==2&&Mathf.Abs(x+.14f)<.102f+.073f*v)continue;
     if(type==3)fade*=.65f*(1-v);
     if(type==4)fade*=.57f+.17f*Mathf.Cos(x*9+v*.49f);
     float load=fade*Range(.01f,1.12f);
     if(load<.19f)continue;
     var c=powder;c.a=(byte)(255*Mathf.Clamp01(load));pixels[j*width+i]=c;
    }
   }
   public void Abraded133(){
    var steel=new Color32(126,120,112,255);
    for(int i=0;i<112;i++){
     float u=Range(-.46f,.46f)*Width,v=Range(-.027f,.045f);
     if(Mathf.Abs(u)>.19f&&Range(0,1)<.78f)continue;
     Mark(u,v,Range(.002f,.011f),Range(.006f,.05f),Range(-.2f,.17f),steel,.71f);
    }
   }
  }
 }
}

using UnityEngine;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // Marks occupy one cutout. Broken chalk, wipe marks and droplets share a
  // depth plane so overlapping strokes do not flicker at shallow angles.
  Material RitualFloor(){
   const int N=896;
   var pixels=new Color32[N*N];
   var random=new System.Random(93411);
   float Dice(float lo,float hi)=>lo+(hi-lo)*(float)random.NextDouble();
   const float pi2=Mathf.PI*2;
   void Dab(float x,float y,float a,float b,float theta,int kind,float opacity){
    int bound=Mathf.CeilToInt(Mathf.Max(a,b)*1.25f);
    int l=Mathf.Max(0,(int)x-bound),r=Mathf.Min(N-1,(int)x+bound);
    int bottom=Mathf.Max(0,(int)y-bound),top=Mathf.Min(N-1,(int)y+bound);
    float c=Mathf.Cos(theta),s=Mathf.Sin(theta);
    for(int j=bottom;j<=top;j++)for(int i=l;i<=r;i++){
     float u=((i-x)*c+(j-y)*s)/a, v=((j-y)*c-(i-x)*s)/b;
     float d=u*u+v*v;
     if(d>1.47f)continue;
     int k=j*N+i;
     uint seed=unchecked((uint)(i*1274126177+j*163472261));
     seed=unchecked((seed^(seed>>13))*2246822519u);
     float grain=(seed&1023)/1023f;
     if(d>.84f+.42f*grain+.17f*Mathf.Sin(i*.21f+j*.14f))continue;
     if(grain>opacity)continue;
     var old=pixels[k];
     float grit=.75f+grain*.32f+.105f*Mathf.Sin(i*.081f+j*.059f);
     float lum=grit*(1-.15f*d);
     float red=kind==1?61:kind==2?87:kind==3?71:207;
     float green=kind==1?19:kind==2?22:kind==3?15:192;
     float blue=kind==1?15:kind==2?15:kind==3?11:153;
     if(kind!=0&&old.a!=0&&old.g>96)lum*=1.17f;
     pixels[k]=new Color32((byte)Mathf.Min(red*lum,255),(byte)(green*lum),(byte)(blue*lum),255);
    }
   }
   // The long axis follows the doorway. A chair has cut two grooves
   // through the spill. Only the pressure points left solid pigment.
   float Track(float t)=>462-107*t+39*Mathf.Sin(6*t);
   for(int i=0;i<165;i++){
    float a=Dice(0,pi2),rad=Dice(0,103);
    Dab(374+rad*Mathf.Cos(a),619+rad*.78f*Mathf.Sin(a),
        Dice(8,63),Dice(2,27),a+.41f,i%4==0?2:1,Dice(.51f,.98f));
   }
   for(int i=0;i<36;i++){
    float side=Dice(-72,85),len=Dice(.12f,.64f);
    float start=Dice(.59f,.83f);
    for(int k=0;k<76;k++){
     float t=start-len*k/75,drift=side*(.83f+.29f*t);
     Dab(Track(t)+drift+Dice(-3.1f,3.1f),t*N,
         Dice(.85f,6.1f),Dice(4,17),.16f+.28f*Mathf.Sin(t*7),i%4==0?2:3,
         (.94f-k*.009f)*Dice(.44f,1));
    }
   }
   for(int s=-1;s<=1;s+=2){
    for(int j=0;j<320;j++){
     float t=.112f+.0021f*j;
     if(Dice(0,1)<.27f)continue;
     Dab(Track(t)+s*57+Dice(-1.6f,1.6f),N*t,1.74f,4.7f,.06f,1,.69f);
    }
   }
   for(int i=0;i<28;i++){
    float t=Dice(.07f,.84f),a=Dice(0,pi2),dist=Dice(20,227);
    for(int j=0;j<36;j++){
     float r=dist*Dice(.5f,1.36f),angle=a+Dice(-.19f,.19f),sz=Dice(.9f,4.3f);
     Dab(Track(t)+r*Mathf.Cos(angle),N*t+r*.87f*Mathf.Sin(angle),sz*1.72f,sz,angle,j%3==0?3:2,.91f);
    }
   }
   // Flour and chalk left around the missing place setting. The three
   // prongs turn toward the corresponding burned mark on the brickwork.
   for(int s=-1;s<=1;s++){
    for(int j=0;j<164;j++){
     float u=j/163f;
     Dab(349+s*(21+u*58)+Dice(-3,3),482+u*134+Dice(-4,4),
      Dice(1,4.3f),Dice(1.7f,6),-.38f*s,0,Dice(.14f,.62f));
    }
   }
   var tex=Temp(new Texture2D(N,N,TextureFormat.RGBA32,true,false));
   tex.name="Сбитый мел и кровь";tex.wrapMode=TextureWrapMode.Clamp;tex.anisoLevel=6;
   tex.SetPixels32(pixels);tex.Apply(true,true);
   var m=Temp(new Material(Lookup("Passage/Local09")){name="Соль, мел, запёкшаяся кровь",mainTexture=tex});
   m.DisableKeyword("PASSAGE_RIGID102");m.SetFloat("_Cut",.42f);m.SetFloat("_Wet",.11f);
   return m;
  }
 }
}

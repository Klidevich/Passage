using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

internal static partial class DoorFit160 {
 static readonly Bay receiving=new Bay(74,0,-2.5f,18,1.9f,1.816f);
 static bool Near(float a,float b)=>Mathf.Abs(a-b)<.00025f;

 // PassazhOpenings.LorryBay batches plate + pin + two bolts in the same
 // mesh as the casing. Select complete groups only. A raised shutter has
 // no swing hardware, and both stock gate leaves have two hinges, not three.
 static int Hinge(V[] v,bool[] removed,int i,Bay b){
  if(i+144>v.Length)return 0;
  V p=v[i]-b.center;
  float sign=Mathf.Sign(p.x);
  float x=Mathf.Abs(p.x)-b.half;
  if(!Near(Mathf.Abs(x-.077f),.0885f))return 0;
  float y=Near(Mathf.Abs(p.y-.324f),.088f)?.324f:
          Near(Mathf.Abs(p.y-1.45f),.088f)?1.45f:
          Near(Mathf.Abs(p.y-2.872f),.088f)?2.872f:0;
  if(y==0)return 0;
  for(int j=0;j<24;j++){
   var q=v[i+j]-b.center;
   if(!Near(Mathf.Abs(q.x*sign-b.half-.077f),.0885f)||!Near(Mathf.Abs(q.y-y),.088f)||
      !Near(Mathf.Abs(q.z*b.facing-.203f),.0315f))return 0;
  }
  if(b.id==74||y==1.45f){
   for(int j=0;j<144;j++)removed[i+j]=true;
   return b.id==74?3:2;
  }
  // Body plates measured at source Z [-1.740,-1.595] and [-.145,0].
  // The left leaf is parked open; its knuckle follows the open stop.
  float target=y<1?.514f:2.613f;
  bool parked=sign<0;
  float pin=parked?-.040f:-.076f;
  float face=parked?.117f:.144f;
  for(int j=0;j<144;j++){
   ref var q=ref v[i+j];
   q.y+=target-y;
   if(j<24){
    if((q.x-b.center.x)*sign<b.half)q.x+=sign*(pin-.006f);
    q.z-=b.facing*.056f;
   }else if(j<72){
    q.x+=sign*(pin-.019f);
    q.z+=b.facing*(face-.235f);
   }else q.z-=b.facing*.056f;
  }
  return 1;
 }

 // The precast concrete heads were batched into iron, which samples a
 // fittings atlas. Split only the 184 mm high exterior lintel profiles.
 static bool Lintel(V[] v,int i){
  if(i+24>v.Length||!Near(Mathf.Abs(v[i+3].y-v[i].y),.184f)||
     (v[i+1]-v[i]).sqrMagnitude<1||!Near((v[i+4]-v[i+3]).magnitude,.182f))return false;
  float y=.5f*(v[i+3].y+v[i].y);
  for(int j=0;j<24;j++)if(!Near(Mathf.Abs(v[i+j].y-y),.092f))return false;
  return true;
 }

 // Fixed leaves had independent kickplates batched with the building.
 // Their old skin plane lies outside the new plate. Remove the entire two
 // plates + hinge set only after every replacement leaf was installed.
 static bool OldPanel(V[] v,int i){
  if(i+432>v.Length||!Near(Mathf.Abs(v[i+3].y-v[i].y),.24f))return false;
  float u=(v[i+1]-v[i]).magnitude;
  return (Near(u,.93f)||Near(u,1.060f))&&Near(Mathf.Abs(v[i+123].y-v[i+120].y),.24f)&&
      Near(Mathf.Abs(v[i+242].y-v[i+240].y),.158f)&&Near(Mathf.Abs(v[i+290].y-v[i+288].y),.028f);
 }

 static void Finish(Models126 owner,Material cement,bool east,bool fixedReady,List<MeshFilter> cells,ref string report){
  int paired=0,spare=0,roller=0,heads=0,shifted=0,plates=0;
  foreach(var f in cells){
   var src=f.sharedMesh;
   if(!src.isReadable||src.subMeshCount!=1)continue;
   var bounds=src.bounds;
   // Ground floor and basement only.
   if(bounds.min.y>3.5f||(bounds.max.y<2&&!fixedReady))continue;
   V[] v=src.vertices;
   var removed=new bool[v.Length];var stone=new bool[v.Length];
   bool edit=false,split=false;
   if(east&&bounds.max.y>3.1f)for(int i=0;i<v.Length;i++){
    var p=v[i]-street57;
    if(p.y>3.1f&&p.y<3.45f&&Mathf.Abs(p.x+p.z)<2.27f&&Mathf.Abs(p.x-p.z)<.60f){
     v[i].y-=1;edit=true;shifted++;
    }
   }
   for(int i=0;i<v.Length;i++){
    if(fixedReady&&OldPanel(v,i)){
     for(int j=0;j<432;j++)removed[i+j]=true;
     edit=true;plates++;i+=431;
     continue;
    }
    if(cement&&Lintel(v,i)){
     for(int j=0;j<24;j++)stone[i+j]=true;
     edit=split=true;heads++;i+=23;
     continue;
    }
    var y=v[i].y;
    if(!Near(Mathf.Abs(y-.324f),.088f)&&!Near(Mathf.Abs(y-1.45f),.088f)&&
       !Near(Mathf.Abs(y-2.872f),.088f))continue;
    int effect=Hinge(v,removed,i,receiving);
    if(effect==0)foreach(var b in bays){
     if(!b.gate)break;
     effect=Hinge(v,removed,i,b);if(effect>0)break;
    }
    if(effect==0)continue;
    if(effect==1)paired++;else if(effect==2)spare++;else roller++;
    i+=143;edit=true;
   }
   if(!edit)continue;
   int[] t=src.triangles;
   var keep=new List<int>(t.Length);
   var concrete=new List<int>();
   for(int i=0;i<t.Length;i+=3){
    int a=t[i],b=t[i+1],c=t[i+2];
    if(removed[a]&&removed[b]&&removed[c])continue;
    var list=stone[a]&&stone[b]&&stone[c]?concrete:keep;
    list.Add(a);list.Add(b);list.Add(c);
   }
   var m=Copy(owner,f,v);
   m.SetTriangles(keep,0,false);
   if(split){
    m.subMeshCount=2;m.SetTriangles(concrete,1,false);
    var rr=f.GetComponent<MeshRenderer>();
    rr.sharedMaterials=new[]{rr.sharedMaterial,cement};
   }
  }
  report+=$" knuckles={paired}/20 extra={spare}/10 shutter={roller}/6 lintels={heads} lower={shifted}/360 fittings={plates}/53";
 }
}

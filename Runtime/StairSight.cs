using System;
using UnityEngine;

// A line of sight between storeys must cross one of the seven stair gates.
// For each uncovered patch check whether the target could project through it
// from ANY position in the worker's validity ball. This only filters colour.
// The separately swept sun shadow and local light tests still apply.
internal sealed partial class Visibility97 {
 readonly int[] clearGate=new int[252];
 static class Sight {
  // For t >= 1, interval t * [a-r,a+r] must overlap [b-s,b+s].
  // Keep the entire possible t range, including rays parallel to this slab.
  static bool AxisRange(float a,float r,float b,float s,ref float first,ref float end){
   float left=a-r,right=a+r;
   if(left>0f)end=Math.Min(end,(b+s)/left);
   else if(left<0f)first=Math.Max(first,(b+s)/left);
   else if(b+s<0f)return false;
   if(right>0f)first=Math.Max(first,(b-s)/right);
   else if(right<0f)end=Math.Min(end,(b-s)/right);
   else if(b-s>0f)return false;
   return first<=end;
  }
  internal static bool Through(Vector3 cam,float pad,Vector3 door,Vector3 radius,Vector3 c,Vector3 h){
   float first=1f,end=float.PositiveInfinity;
   return AxisRange(door.y-cam.y,radius.y+pad,c.y-cam.y,h.y+pad,ref first,ref end)
    &&AxisRange(door.x-cam.x,radius.x+pad,c.x-cam.x,h.x+pad,ref first,ref end)
    &&AxisRange(door.z-cam.z,radius.z+pad,c.z-cam.z,h.z+pad,ref first,ref end);
  }
 }
 void BetweenFloors(Vector3 eye,float near,float margin){
  if(gates.Count!=clearGate.Length||near>.45f)return;
  bool upstairs=eye.y-margin>=.74f;
  bool inside=eye.y+margin<=-.50f&&eye.y-margin>=-2.85f;
  // A roof eye above a basement stair footprint is still outside its
  // volume. Below ground, keep the full movement ball below the header.
  if((!upstairs&&!inside)||(eye.y-margin<4.2f&&ShadowCells131.Shaft(eye,margin+1.65f,margin+1.65f)))return;
  int count=0;
  foreach(int i in gates)if(!result[i])clearGate[count++]=i;
  for(int j=0;j<items.Length;j++){
   ref readonly var target=ref items[j];
   // Roots of exterior trees begin below the paving. They belong to the
   // courtyard, but their FULL bounds must pass the aperture test.
   bool tree=target.crown&&target.c.y>=0&&target.c.y-target.h.y>=-1.25f;
   if(result[j]||!(upstairs?target.downstairs:target.surface.surface||tree))continue;
   int k=0;
   for(;k<count;k++){
    ref readonly var door=ref items[clearGate[k]];
    if(Sight.Through(eye,margin+.06f,door.c,door.h,target.c,target.h))break;
   }
   if(k==count)result[j]=true;
  }
 }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

internal sealed partial class Visibility97 {
 // The seven connections are the only paths from the vaulted cellar to
 // daylight. Only valid for this exact acoustic and structural layout.
 // Test complete overlapping boxes across each opening, never just a
 // line to its centre. No game objects are created for these test nodes.
 readonly List<int> gates=new();
 readonly Il2CppStructArray<Plane> cellarPlanes=new(6);
 readonly Plane[] viewPlanes=new Plane[6];
 Light daylight,muted;
 float previousIntensity;
 LightShadows previousShadows;
 Camera.CameraCallback afterCull;
 Camera sortedView;
 OpaqueSortMode priorSort;
 // With the fixed opaque shell already in the depth buffer, group opaque
 // draws by material rather than front-to-back distance. Alpha blending
 // and overlay cameras keep their native ordering.
 internal bool PrimeEnabled;
 void GroupOpaque(Camera cam){
  if(!PrimeEnabled||cam.stereoEnabled||cam.actualRenderingPath!=RenderingPath.DeferredShading)return;
  var current=cam.opaqueSortMode;
  if(current!=OpaqueSortMode.Default)return;
  sortedView=cam;priorSort=current;
  cam.opaqueSortMode=OpaqueSortMode.NoDistanceSort;
 }
 static void Gates(List<Item> entries){
  void Aperture(float x,float z,float yaw,float width){
   const int count=6;
   var along=new Vector3(Mathf.Cos(yaw*Mathf.Deg2Rad),0,-Mathf.Sin(yaw*Mathf.Deg2Rad));
   float span=(width+.16f)/count;
   var h=new Vector3(Math.Abs(along.x)*span*.5f+.025f,.21f,Math.Abs(along.z)*span*.5f+.025f);
   for(int i=0;i<count;i++)for(int j=0;j<count;j++){
    var c=new Vector3(x,-2.46f+.37f*j,z)+along*((i-2.5f)*span);
    entries.Add(new Item{c=c,h=h,gate=true,cellId=-1});
   }
  }
  Aperture(-16.5f,21.4f,270,1.35f);
  Aperture(5f,12.8f,180,1.25f);
  Aperture(36f,10.2f,180,1.25f);
  Aperture(-47f,56.5f,270,1.5f);
  Aperture(-45.769f,1.222f,83,1.6f);
  Aperture(-30.966f,-21.572f,31,1.6f);
  Aperture(.966f,-21.572f,329,1.6f);
 }
 // A visible stair or any potentially sunlit receiver keeps normal
 // shadow rendering. Include the full shaft-to-floor extrusion when
 // the permanent geometry did not prove that the patch is shaded.
 bool Enclosed(Camera cam){
  if(gates.Count!=252||!valid||!active145||!daylight||!below.Active)return false;
  GeometryUtility.CalculateFrustumPlanes(cam,cellarPlanes);
  for(int j=0;j<6;j++)viewPlanes[j]=cellarPlanes[j];
  foreach(int i in gates){
   ref var it=ref items[i];
   if(hidden[i]&&(it.roof145||swept145[i]))continue;
   var travel=it.roof145?Vector3.zero:cast145*(it.c.y+it.h.y+3.1f);
   bool outside=false;
   foreach(var p in viewPlanes){
    var n=p.normal;var h=it.h;
    var extent=Math.Abs(n.x)*h.x+Math.Abs(n.y)*h.y+Math.Abs(n.z)*h.z;
    if(p.GetDistanceToPoint(it.c)+extent+Math.Max(0f,Vector3.Dot(n,travel))<-.035f){outside=true;break;}
   }
   if(!outside)return false;
  }
  return true;
 }
 void IndoorSun(Camera cam){
  if(!Enclosed(cam))return;
  muted=daylight;
  previousIntensity=muted.intensity;
  previousShadows=muted.shadows;
  // Retain the directional contribution present in complete shade.
  // Local lights, the sky and indirect terms are independent.
  muted.intensity=previousIntensity*(1f-muted.shadowStrength);
  muted.shadows=LightShadows.None;
 }
 void RestoreSun(Camera unused){
  if(sortedView){
   if(sortedView.opaqueSortMode==OpaqueSortMode.NoDistanceSort)sortedView.opaqueSortMode=priorSort;
   sortedView=null;
  }
  if(!muted)return;
  muted.intensity=previousIntensity;
  muted.shadows=previousShadows;
  muted=null;
 }
}

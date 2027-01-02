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
  void Aperture(float x,float z,float yaw,float width,byte shadedMouth=0){
   const int count=6;
   var along=new Vector3(Mathf.Cos(yaw*Mathf.Deg2Rad),0,-Mathf.Sin(yaw*Mathf.Deg2Rad));
   float span=(width+.16f)/count;
   var h=new Vector3(Math.Abs(along.x)*span*.5f+.025f,.21f,Math.Abs(along.z)*span*.5f+.025f);
   for(int i=0;i<count;i++)for(int j=0;j<count;j++){
    var c=new Vector3(x,-2.46f+.37f*j,z)+along*((i-2.5f)*span);
    entries.Add(new Item{c=c,h=h,gate=true,cellId=-1,shadedMouth155=shadedMouth});
   }
  }
  Aperture(-16.5f,21.4f,270,1.35f,3);
  Aperture(5f,12.8f,180,1.25f,4);
  Aperture(36f,10.2f,180,1.25f,5);
  Aperture(-47f,56.5f,270,1.5f,6);
  Aperture(-45.769f,1.222f,83,1.6f,7);
  Aperture(-30.966f,-21.572f,31,1.6f,1);
  Aperture(.966f,-21.572f,329,1.6f,2);
 }
 // A visible stair or any potentially sunlit receiver keeps normal
 // shadow rendering. Include the full shaft-to-floor extrusion when
 // the permanent geometry did not prove that the patch is shaded.
 bool sheltered155;
 // At y=-.18, permanent casters cover mouths 1, 2, 4, 5, 6 plus .46 m.
 // On mouths 0 and 3 only rays reaching a basement door matter. At
 // this sun angle the uncovered regions are farther west than any such
 // ray. Keep the whole mouth for testing what the player can see.
 // A ray to the upper landing must pass BOTH this door patch and the
 // enlarged horizontal opening. Retest against the actual eye each frame.
 bool ShadedLanding155(Vector3 eye,ref Item gate){
  if(!sheltered155||eye.y>-.74f)return false;
  int index=gate.shadedMouth155;
  if(index==0)return false;
  if(index==7)index=0;
  var m=ShadowCells131.Mouth(index);
  if(index==0||index==3){
   // The west limit includes the bottom of the padded door and .46 m
   // of extra clearance. Retain the normal sun if the projection changes.
   var sun=FixedSky100.Direction;
   if(!(sun.y>0f&&sun.x<0f))return false;
   float low=gate.c.y-gate.h.y;
   float edge=gate.c.x-gate.h.x+Math.Max(0f,-.18f-low)*sun.x/sun.y;
   if(edge-.46f<(index==3?-19.72f:-49.2f))return false;
  }
  // The concrete slab at y=-.16 covers both ends of these shafts.
  // These bounds enclose the complete complement of the slab triangles.
  // Use the physical slab elevation for the sight line (independent of
  // the solar receiver plane). Keep .45 m on each side for near misses.
  float plane=-.18f;
  if(index==4){m=new Vector4(2.16f,14.14f,6.70f,16.66f);plane=-.16f;}
  if(index==5){m=new Vector4(33.16f,6.34f,37.70f,8.86f);plane=-.16f;}
  if(index==6){m=new Vector4(-51.30f,51.61f,-48.70f,56.39f);plane=-.16f;}
  var c=new Vector3{x=(m.x+m.z)*.5f,y=plane,z=(m.y+m.w)*.5f};
  var h=new Vector3{x=(m.z-m.x)*.5f+.45f,y=.025f,z=(m.w-m.y)*.5f+.45f};
  return !Sight.Through(eye,.024f,gate.c,gate.h,c,h);
 }
 bool Enclosed(Camera cam){
  if(gates.Count!=252||!active145||!daylight||!valid)return false;
  Vector3 eye=cam.transform.position;
  if(!below.Active&&(!sheltered155||cam.nearClipPlane>.45f||ShadowCells131.Shaft(eye,.85f,.85f)))return false;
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
   if(!outside&& !ShadedLanding155(eye,ref it))return false;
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
 float priorDistance153,activeDistance153;
 bool stable164;
 // The roof gallery has a 64.4 m sightline. Changing the projection on
 // every step through a doorway made the cascade texels swim and the
 // far fade intersected the opposite sheds. Keep the receiver range
 // fixed across floors, with room for Unity's fade beyond the gallery.
 void Corridor153(Camera cam,Vector3 p){
  if(cam.stereoEnabled)return;
  if(QualitySettings.shadowProjection==ShadowProjection.CloseFit){
   QualitySettings.shadowProjection=ShadowProjection.StableFit;stable164=true;
  }
  const float wanted=82f;
  float current=QualitySettings.shadowDistance;
  if(current<=0f||current>=wanted)return;
  priorDistance153=current;
  activeDistance153=wanted;
  QualitySettings.shadowDistance=activeDistance153;
 }
 void RestoreSun(Camera unused){
  if(stable164){
   if(QualitySettings.shadowProjection==ShadowProjection.StableFit)
    QualitySettings.shadowProjection=ShadowProjection.CloseFit;
   stable164=false;
  }
  if(activeDistance153>0f){
   if(Mathf.Approximately(QualitySettings.shadowDistance,activeDistance153))
    QualitySettings.shadowDistance=priorDistance153;
   activeDistance153=0f;
  }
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

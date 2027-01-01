using UnityEngine;

// Retain the authored lens and its colour. District93 extends and masks
// the indirect term at close range. Distances are in scene metres.
internal static class Practical120 {
 // The authored window apertures already carry inward normals (Stage47).
 // Reuse the transforms, never the baked intensity or an ambient material term.
 internal static string Windows(GameObject root){
  int count=0;
  // The Factory Day export removes the baked Rectangle component. Its
  // named transform still carries the exact aperture position and normal.
  foreach(var portal in root.GetComponentsInChildren<Transform>(true)){
   var id=portal.name;
   if(!id.StartsWith("ОК",System.StringComparison.Ordinal)
      ||!id.EndsWith("|glass",System.StringComparison.Ordinal))continue;
   // The arcade is in the lee of the opposite wing. Leave the sun and
   // skylight in control instead of painting a blue spot at every sill.
   if(id.Contains("|1:26|")||id.StartsWith("ОК083|",System.StringComparison.Ordinal))continue;
   var key="Window120 "+id;
   if(portal.Find(key))continue;
   var source=new GameObject(key);
   source.transform.SetParent(portal,false);
   var sky=source.AddComponent<Light>();
   bool gallery=id.Contains(":Г");
   sky.type=LightType.Spot;
   sky.color=new Color(.805f,.884f,1f);
   sky.range=gallery?4.1f:6.25f;
   sky.intensity=gallery?.28f:1.04f;
   sky.spotAngle=124f;sky.innerSpotAngle=64f;
   sky.cullingMask&=~(1<<19);
   sky.shadows=LightShadows.Soft;sky.shadowStrength=1f;
   sky.shadowNearPlane=.085f;sky.shadowBias=.009f;sky.shadowNormalBias=.2f;
   count++;
  }
  return "P120 window apertures="+count;
 }
 // The eight wall fixtures sit 15 cm from the inside face of their wall.
 // At corners use the inward bisector, sampled against Layout.p8mesh.
 static Vector3 Inward(string id){
  switch(id){
   case "1:Л2-03":return new Vector3(.208f,0,-.978f);
   case "1:Л5-03":return new Vector3(-.309f,0,.951f);
   case "2:Л4-03":case "b:06-05":return Vector3.left;
   case "a:Л7-03":return Vector3.back;
   case "b:30-04":return new Vector3(-.966f,0,-.259f);
   case "b:Л1-03":return new Vector3(-.208f,0,.978f);
   case "b:Л6-03":return Vector3.forward;
   default:return Vector3.zero;
  }
 }

 internal static string Install(GameObject root){
  int lamps=0,fills=0,limited=0;
  int mask=LayerMask.GetMask("Terrain","HighPolyCollider","LowPolyCollider");
  Physics.SyncTransforms();
  foreach(var l in root.GetComponentsInChildren<Light>(true)){
   if(!l.enabled||l.type!=LightType.Spot)continue;
   var t=l.transform;
   var lens=t.Find("Светильник");
   if(!lens||!lens.TryGetComponent<MeshRenderer>(out var r)||!r.enabled)continue;
   var id=l.name;
   if(t.Find("Fill120 "+id+" Base"))continue;
   var p=t.position;
   bool basement=id.StartsWith("b:"), upper=id.StartsWith("2:");
   float floor=basement?-2.6f:upper?4.2f:0f;
   float ceiling=basement?-.16f:upper?8.74f:4.04f;
   var inward=Inward(id);
   bool wall=inward.sqrMagnitude>.5f;
   // Limiting span to first wall in the narrow corridor and small rooms
   // avoids applying the same cone to the corridor and the trading hall.
   float span=wall?1.8f:id=="b:01-08"?1.2f:
     id=="a:15-07"||id=="1:26-10"||id=="2:26-07"||id=="b:29-06"?1.85f:
     id=="b:10-10"||id=="2:33-19"||id=="2:38-20"?3.85f:2.55f;
   float drop=p.y-floor;
   float reach=Mathf.Sqrt(drop*drop+span*span);
   float scale=l.intensity<.60f?.32f:1f; // two damaged lamps
   if(wall){
    var pos=lens.position;var rot=lens.rotation;
    // Catch the first tread of the return flight at the club. The axis
    // remains below eye level on the landing and stops short of the glass.
    var beam=id=="1:Л2-03"?new Vector3(-.14f,-1f,-1.62f):Vector3.down+inward*1.2f;
    t.rotation=Quaternion.LookRotation(beam,Vector3.up);
    lens.SetPositionAndRotation(pos,rot);
   }
   l.range=Mathf.Clamp(reach*1.52f,3.8f,6.65f);
   l.intensity=scale*Mathf.Clamp(reach*reach*.339f,2.25f,4.65f);
   if(id=="2:33-19"){
    var at=lens.position;var rot=lens.rotation;
    // Cover the area below the luminous square, retaining a slight tilt
    // towards the microphone. Keep its original power and damage controls.
    t.rotation=Quaternion.LookRotation(new Vector3(.09f,-1f,.08f),Vector3.forward);
    l.intensity=3.35f;
    l.range=6.1f;
    l.color=Color.Lerp(l.color,new Color(.72f,.81f,1f),.52f);
    lens.SetPositionAndRotation(at,rot);
   }
   if(id=="b:33-10")l.color=new Color(1f,.895f,.77f);
   l.spotAngle=wall?WallCone(inward):Mathf.Clamp(2f*Mathf.Rad2Deg*Mathf.Atan2(span,drop)+20f,88f,114f);
   // Aim the beam, never the fixture or its mounting. In the dispensary
   // the cabinet stands west of the pendant. Keep the adjacent exchange
   // narrower, with light on the counter instead of the corridor floor.
   if(id=="1:Л2-03")l.spotAngle=52f;
   if(id=="2:33-19")l.spotAngle=96f;
   if(id=="1:24-06" || id=="1:23-06"){
    bool pharmacy=id=="1:24-06";
    var target=pharmacy?new Vector3(27.88f,1.26f,7.925f):new Vector3(26.06f,.81f,7.43f);
    var at=lens.position;var rot=lens.rotation;
    t.rotation=Quaternion.LookRotation(target-p,Vector3.forward);
    lens.SetPositionAndRotation(at,rot);
    l.spotAngle=pharmacy?78f:64f;
    // The white enamel and the countertop face the tilted beam directly.
    l.intensity*=pharmacy?.42f:.83f;
   }
   l.innerSpotAngle=l.spotAngle*.46f;
   l.shadows=LightShadows.Soft;l.shadowStrength=1f;
   l.shadowBias=.01f;l.shadowNormalBias=.23f;l.shadowNearPlane=.085f;
   l.cullingMask&=~(1<<19);
   lamps++;

   void Fill(string key,Vector3 centre,float radius,float gain,Color tint){
    // Clip the path first so the centre cannot jump beyond a solid face.
    // Then keep the whole sphere in free space, including on stair runs.
    if(Physics.Linecast(p,centre,out var hit,mask,QueryTriggerInteraction.Ignore))
     centre=Vector3.Lerp(p,hit.point,.52f);
    radius=Mathf.Min(radius,Mathf.Min(centre.y-floor,ceiling-centre.y)-.035f);
    if(wall)radius=Mathf.Min(radius,.10f+.70f*Vector3.Dot(centre-p,inward));
    if(radius<=.02f)return;
    if(Physics.CheckSphere(centre,radius,mask,QueryTriggerInteraction.Ignore)){
     limited++;
     float lo=0f,hi=radius;
     for(int j=0;j<7;j++){
      float mid=(lo+hi)*.5f;
      if(Physics.CheckSphere(centre,mid,mask,QueryTriggerInteraction.Ignore))hi=mid;
      else lo=mid;
     }
     if(lo<.04f)return;
     radius=lo;
    }
    var source=new GameObject("Fill120 "+id+" "+key);
    source.transform.SetParent(t,false);
    source.transform.position=centre;
    var point=source.AddComponent<Light>();
    point.type=LightType.Point;point.shadows=LightShadows.None;
    point.color=Color.Lerp(l.color,tint,.54f);
    point.intensity=gain*scale;point.range=radius+(key=="GI"?Mathf.Min(.115f,radius*.14f):.028f);point.cullingMask=l.cullingMask;
    fills++;
   }
   Fill("Base",p+inward*.44f-Vector3.up*.235f,.68f,.24f,new Color(1f,.85f,.67f));
   var reflected=p+inward*1.08f;
   if(id=="2:33-19" || id=="1:24-06" || id=="1:23-06"){
    var ray=t.forward;
    reflected+=Vector3.ProjectOnPlane(ray,Vector3.up)*1.6f;
   }
   reflected.y=floor+Mathf.Min(1.09f,drop*.45f);
   Fill("GI",reflected,1.04f,.34f,new Color(.91f,.81f,.71f));
  }
  return "P120 practical lamps="+lamps+" fills="+fills+" limited="+limited;
 }
 // Keep the entire cone in front of the backing wall, including when
 // distance culling disables shadow maps. Allow for both faces at corners.
 internal static float WallCone(Vector3 n){
  float shortSide=Mathf.Min(Mathf.Abs(n.x),Mathf.Abs(n.z));
  return shortSide>.56f?49f:shortSide>.38f?58f:74f;
 }
}

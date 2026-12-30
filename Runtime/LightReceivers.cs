using UnityEngine;

// A soft budget for the map's own fixed spots. A visible pool of light
// always wins, even if it puts this camera above the requested budget.
internal sealed class LightReceivers {
 const int Solid=(1<<11)|(1<<18)|(1<<9);
 readonly Vector3[] samples=new Vector3[6];
 readonly float power;
 Vector3 lastEye;
 float refreshAt,protectedUntil;
 bool visible;
 internal bool Hidden{get;private set;}
 internal float Rank{get;private set;}

 internal LightReceivers(Light source,Vector3 position,Vector3 forward,float radius,float halfAngle){
  power=source.intensity*radius*radius;
  var t=source.transform;
  float slope=Mathf.Tan(halfAngle*.68f);
  var right=t.right*slope;
  var up=t.up*slope;
  samples[0]=position;
  samples[1]=Contact(position,forward,radius);
  samples[2]=Contact(position,(forward+right).normalized,radius);
  samples[3]=Contact(position,(forward-right).normalized,radius);
  samples[4]=Contact(position,(forward+up).normalized,radius);
  samples[5]=Contact(position,(forward-up).normalized,radius);
 }
 static Vector3 Contact(Vector3 from,Vector3 ray,float radius){
  float length=radius*.82f;
  if(Physics.Raycast(from,ray,out var hit,length,Solid,QueryTriggerInteraction.Ignore))
   length=Mathf.Max(.08f,hit.distance-.12f);
  return from+ray*length;
 }
 internal void Check(Vector3 eye,float now){
  // Test in world space. Turning the camera cannot hide a pool that's
  // still reachable through a door. A new sightline takes effect at once.
  float moved=(lastEye-eye).sqrMagnitude;
  if(now<refreshAt && moved<.09f)return;
  if(refreshAt==0 || moved>4f || now>refreshAt+.25f)protectedUntil=now+.25f;
  lastEye=eye;
  refreshAt=now+.10f;
  visible=false;
  float distance=float.MaxValue;
  foreach(var point in samples){
   var delta=point-eye;
   float d2=delta.sqrMagnitude;
   distance=Mathf.Min(distance,d2);
   if(d2<4f || !Physics.Raycast(eye,delta.normalized,Mathf.Sqrt(d2)-.24f,Solid,QueryTriggerInteraction.Ignore)){
    visible=true;
    break;
   }
  }
  if(visible)protectedUntil=now+.25f;
  Hidden=!visible && now>=protectedUntil;
  Rank=power/(1f+distance);
 }
}

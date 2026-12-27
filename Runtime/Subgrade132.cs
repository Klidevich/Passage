using UnityEngine;

// A viewer below the slab can see the surface only through a stair entrance.
// A positive test keeps the object. All seven doors are treated as fully open,
// regardless of door state, gaze, FOV or the state of Unity's baked visibility.
internal sealed class Subgrade132 {
 // Centres from acousticLinks D031, D032, D033, D002, D014, D027 and D029.
 // Each opening is contained by a 1.15 m radius (widest clear width 1.60 m).
 // The extra vertical margin above the frames keeps the header visible.
 static readonly Vector2[] doors={
  new Vector2(-45.769f,1.222f),new Vector2(-30.966f,-21.572f),
  new Vector2(.966f,-21.572f),new Vector2(-16.5f,21.4f),
  new Vector2(5,12.8f),new Vector2(36,10.2f),new Vector2(-47,56.5f)
 };
 const float Aperture=1.15f,Header=-.30f,Travel=1.15f,Drop=.32f;
 const float MinY=-.10f;
 const int Visual=1,Depth=2;

 internal struct Target {
  public bool surface,keepShadow,hidden,cut;
  public Vector2 sc,sh;
 }
 internal static Target Bind(Vector3 c,Vector3 h){
  if(c.y-h.y<MinY)return default;
  // Include the whole volume swept from the object down to the slab
  // along the fixed sun. Don't discard a caster merely because it is
  // behind the viewer. Keep nearby local-light casters around shafts.
  var sun=FixedSky100.Direction;
  var offset=new Vector2(sun.x,sun.z)*(-.5f*(c.y+h.y+.40f)/sun.y);
  var sc=new Vector2(c.x,c.z)+offset;
  var sh=new Vector2(h.x+Mathf.Abs(offset.x),h.z+Mathf.Abs(offset.y))+Vector2.one*.65f;
  bool keep=ShadowCells131.Shaft(c,h.x+3.5f,h.z+3.5f)||
      ShadowCells131.Shaft(new Vector3(sc.x,0,sc.y),sh.x,sh.y);
  return new Target{surface=true,sc=sc,sh=sh,keepShadow=keep};
 }

 readonly struct Plane {
  readonly float x,z,ax,az,d;
  public Plane(Vector2 normal,float offset){
   x=normal.x;z=normal.y;ax=Mathf.Abs(x);az=Mathf.Abs(z);d=offset;
  }
  public float Max(float px,float pz,float hx,float hz)=>x*px+z*pz+ax*hx+az*hz-d;
 }
 readonly struct View {
  readonly Plane left,right,forward;
  readonly float slope;
  public View(Vector2 eye,Vector2 door,float low){
   var delta=door-eye;
   float dist=delta.magnitude;
   var dir=delta/dist;
   float sin=(Travel+Aperture)/dist;
   var side=new Vector2(-dir.y,dir.x)*Mathf.Sqrt(1-sin*sin);
   // Any ray from the padded eye disk through the aperture falls between
   // these tangents. The offsets also include the moving ray origin.
   var a=dir*sin+side;var b=dir*sin-side;
   left=new Plane(a,Vector2.Dot(a,eye)-Travel);
   right=new Plane(b,Vector2.Dot(b,eye)-Travel);
   forward=new Plane(dir,Vector2.Dot(dir,door)-Aperture);
   // Minimum horizontal travel after the door to reach a given height.
   // Use the lowest eye and the highest possible point of the aperture.
   slope=(dist-Aperture-Travel)/(Header-low);
  }
  public bool CanSee(float x,float z,float hx,float hz,float y)=>
    forward.Max(x,z,hx,hz)>=slope*(y-Header)&&
    left.Max(x,z,hx,hz)>=0&&right.Max(x,z,hx,hz)>=0;
 }
 readonly View[] views=new View[doors.Length];
 Vector3 origin;
 int mode,count;
 public bool Active=>mode!=0;
 public bool Moved(Vector3 p){
  float x=p.x-origin.x,z=p.z-origin.z;
  return Active&&(x*x+z*z>1f||p.y<origin.y-.25f);
 }
 public void Reset(){mode=count=0;}
 public bool Select(Vector3 eye,bool visual,bool depth){
  int next=(visual?Visual:0)|(depth?Depth:0);
  if(next==mode&&!Moved(eye))return false;
  Reset();
  if(next==0)return true;
  origin=eye;
  var from=new Vector2(eye.x,eye.z);
  for(int j=0;j<doors.Length;j++){
   var door=doors[j];
   if((from-door).sqrMagnitude<=(Travel+Aperture+.05f)*(Travel+Aperture+.05f)){
    Reset();return true;
   }
   var view=new View(from,door,eye.y-Drop);
   // The ray must still be inside this shaft as it reaches the ground.
   var box=ShadowCells131.Mouth(j);
   if(view.CanSee((box.x+box.z)*.5f,(box.y+box.w)*.5f,
      (box.z-box.x)*.5f+.45f,(box.w-box.y)*.5f+.45f,MinY))views[count++]=view;
  }
  mode=next;
  return true;
 }
 public void Test(ref Target t,Vector3 c,Vector3 h){
  t.hidden=(mode&Visual)!=0;
  t.cut=(mode&Depth)!=0&&!t.keepShadow;
  for(int i=0;i<count&&(t.hidden||t.cut);i++){
   ref readonly var view=ref views[i];
   if(t.hidden&&view.CanSee(c.x,c.z,h.x,h.z,c.y-h.y))t.hidden=false;
   if(t.cut&&view.CanSee(t.sc.x,t.sc.y,t.sh.x,t.sh.y,MinY))t.cut=false;
  }
 }
}

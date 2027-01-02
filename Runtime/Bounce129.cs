using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Diffuse transport for the fixed, dry afternoon. Static structure is sampled
// once after furnishing. Direct shadows and movable lights remain with Unity.
internal sealed class Bounce129 : IDisposable {
 const int W=200, H=25, Plane=W*W, Count=Plane*H;
 const float Step=.8f, Rise=.6f, Bottom=-3.2f;
 static readonly int Field=Shader.PropertyToID("_PassazhBounce");
 static readonly int Gain=Shader.PropertyToID("_PassazhBounceGain");
 static readonly int Sun=Shader.PropertyToID("_PassazhBounceSun");
 static readonly int DayScatter=Shader.PropertyToID("_PassazhDayScatter");
 // Sky and warm return on horizontal and vertical receivers respectively.
 // The stronger return belongs to sunlit masonry, not to the pavement.
 static readonly Vector4 Scatter=new Vector4(2.4f,23f,.65f,27f);
 static readonly int Grid=Shader.PropertyToID("_PassazhBounceGrid");
 Texture3D field;
 internal static bool Bypass;
 // Calibration is in linear diffuse irradiance. The low exposure of
 // cellar materials needs more return per lux than the upper floors.
 const float Strength=2.7f;
 // Texture coordinates are X, Z, Y so a floor is contiguous.
 static Vector3 GridPoint(Vector3 p)=>new Vector3((p.x+80)/Step-.5f,(p.z+80)/Step-.5f,(p.y-Bottom)/Rise-.5f);
 static readonly int[] stride={1,W,Plane};
 static readonly int[] limit={W,W,H};

 // A face between adjacent samples blocks transport in both directions.
 // Rasterize actual triangles rather than closing every opening in a wall's bounds.
 static void Barrier(byte[] walls,Vector3 a,Vector3 b,Vector3 c,int k,byte[] reflect=null,float incidence=0){
  int i=(k+1)%3,j=(k+2)%3;
  float u=b[i]-a[i],v=b[j]-a[j],r=c[i]-a[i],s=c[j]-a[j];
  float det=u*s-v*r;
  if(Mathf.Abs(det)<.015f)return;
  int i0=Math.Max(0,Mathf.CeilToInt(Math.Min(a[i],Math.Min(b[i],c[i]))));
  int j0=Math.Max(0,Mathf.CeilToInt(Math.Min(a[j],Math.Min(b[j],c[j]))));
  int i1=Math.Min(limit[i]-1,Mathf.FloorToInt(Math.Max(a[i],Math.Max(b[i],c[i]))));
  int j1=Math.Min(limit[j]-1,Mathf.FloorToInt(Math.Max(a[j],Math.Max(b[j],c[j]))));
  float m=1/det;
  for(int y=j0;y<=j1;y++)for(int x=i0;x<=i1;x++){
   float dx=x-a[i],dy=y-a[j];
   float f=(dx*s-dy*r)*m,g=(u*dy-v*dx)*m;
   if(f<-.0001f || g<-.0001f || f+g>1.0001f)continue;
   int z=Mathf.FloorToInt(a[k]+f*(b[k]-a[k])+g*(c[k]-a[k]));
   if(z<0||z>=limit[k]-1)continue;
   int n=x*stride[i]+y*stride[j]+z*stride[k];
   walls[n]|=(byte)(1<<(2*k));
   walls[n+stride[k]]|=(byte)(2<<(2*k));
   if(reflect!=null){
    // incidence is signed along this grid axis. Only the side facing
    // the sun can return energy. Coplanar triangles share a receiver.
    int front=incidence>0?n+stride[k]:n;
    reflect[front]=Math.Max(reflect[front],Pack(Mathf.Abs(incidence)));
   }
  }
 }
 static int Structure(GameObject root,byte[] walls,byte[] reflect){
  var verts=new List<Vector3>();var indices=new List<int>();
  var sun=FixedSky100.Direction;
  var toSun=new Vector3(sun.x/Step,sun.z/Step,sun.y/Rise);
  int faces=0;
  foreach(var f in root.GetComponentsInChildren<MeshFilter>()){
   var mesh=f.sharedMesh;
   if(!mesh||!mesh.isReadable||mesh.subMeshCount!=1||
      !f.TryGetComponent<MeshRenderer>(out var renderer)||!renderer.enabled||renderer.forceRenderingOff||
      renderer.shadowCastingMode==ShadowCastingMode.Off||!renderer.sharedMaterial||
      renderer.sharedMaterial.shader.name!="Passage/Faceted"||renderer.sharedMaterial.renderQueue>2450||
      renderer.bounds.size.sqrMagnitude<2.25f||f.GetComponentInParent<EFT.Interactive.Door>())continue;
   // Relative diffuse reflectance of the authored surface classes. The
   // shader has no uniform albedo. Avoid reading compressed textures back.
   var m=renderer.sharedMaterial;
   float reflectance=(1f-Mathf.Clamp01(m.GetFloat("_Metal")))*
    (m.GetFloat("_YardPaving")>0?.46f:m.GetFloat("_Slab126")>0?.63f:m.GetFloat("_Fragile")>0?.95f:.77f);
   Depth103.Read(mesh,verts,indices);
   var world=f.transform.localToWorldMatrix;
   for(int i=0;i<verts.Count;i++)verts[i]=GridPoint(world.MultiplyPoint3x4(verts[i]));
   for(int t=0;t<indices.Count;t+=3){
    var a=verts[indices[t]];var b=verts[indices[t+1]];var c=verts[indices[t+2]];
    var norm=Vector3.Cross(b-a,c-a);
    if(norm.sqrMagnitude<.075f)continue;
    // Convert the grid normal back to world units (height has a different stride).
    float incidence=reflectance*Vector3.Dot(norm,toSun)/
     Mathf.Sqrt((norm.x*norm.x+norm.y*norm.y)/(Step*Step)+norm.z*norm.z/(Rise*Rise));
    for(int k=0;k<3;k++)if(Mathf.Abs(norm[k])>.015f)
     Barrier(walls,a,b,c,k,reflect,norm[k]>0?incidence:-incidence);
    faces++;
   }
  }
  // D024 is a permanently blocked doorway. Its movable-door mesh is
  // excluded above. Seal just the missing portion of the grid. The opening
  // between rooms 21 and 22 is a separate cut at x=15 (z=6.7..8.7).
  var a0=GridPoint(new Vector3(17.375f,-2.60f,10.2f));
  var a1=GridPoint(new Vector3(18.625f,-2.60f,10.2f));
  var a2=GridPoint(new Vector3(18.625f,-.5f,10.2f));
  var a3=GridPoint(new Vector3(17.375f,-.5f,10.2f));
  Barrier(walls,a0,a1,a2,1);Barrier(walls,a0,a2,a3,1);
  return faces;
 }

 // Inject different energy at the lamp and at the first receiving surface.
 // A small seed cannot extend the range of the direct cone.
 static void Seed(Transport field,Vector3 world,float energy){
  var q=GridPoint(world);
  int x=Mathf.RoundToInt(q.x),z=Mathf.RoundToInt(q.y),y=Mathf.RoundToInt(q.z);
  if(x<0||x>=W||z<0||z>=W||y<0||y>=H)return;
  field.Add(x,z,y,energy);
 }
 // Short-range diffuse return from a real receiver. Only seed cells on
 // its front side, with a clear path from the surface to the sample.
 // Insert after the long-range diffusion to keep adjacent rooms dark.
 static void ReturnPatch(Transport field,RaycastHit hit,float energy,float radius,int mask){
  Vector3 origin=hit.point+hit.normal*.055f;
  var q=GridPoint(origin);
  int x0=Mathf.Max(0,Mathf.CeilToInt(q.x-radius/Step)),x1=Mathf.Min(W-1,Mathf.FloorToInt(q.x+radius/Step));
  int z0=Mathf.Max(0,Mathf.CeilToInt(q.y-radius/Step)),z1=Mathf.Min(W-1,Mathf.FloorToInt(q.y+radius/Step));
  int y0=Mathf.Max(0,Mathf.CeilToInt(q.z-radius/Rise)),y1=Mathf.Min(H-1,Mathf.FloorToInt(q.z+radius/Rise));
  for(int y=y0;y<=y1;y++)for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
   var delta=new Vector3((x-q.x)*Step,(y-q.z)*Rise,(z-q.y)*Step);
   float side=Vector3.Dot(hit.normal,delta);
   if(side<0||delta.sqrMagnitude>=radius*radius)continue;
   float d=delta.magnitude;
   if(d>.01f&&Physics.Raycast(origin,delta/d,d,mask,QueryTriggerInteraction.Ignore))continue;
   float fall=1f-d/radius;
   float gain=fall*fall*(.60f+.40f*side/Mathf.Max(.01f,d));
   field.Add(x,z,y,energy*gain);
  }
 }
 static void TubeReturn(Transport field,Light light,int mask){
  Vector3 at=light.transform.position;
  var c=light.color;
  bool blue=c.b>c.g&&c.b>c.r;
  float energy=light.intensity*(blue?.045f:.020f);
  float radius=light.range*.91f;
  if(Physics.Raycast(at,Vector3.down,out var floor,.45f,mask,QueryTriggerInteraction.Ignore))
   ReturnPatch(field,floor,energy,radius,mask);
  // A low tube also lights nearby plinths, columns and walls. A missing
  // receiver leaves that part of the energy unspent.
  for(int i=0;i<8;i++){
   float a=i*Mathf.PI*.25f;
   var ray=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
   if(!Physics.Raycast(at,ray,out var wall,radius,mask,QueryTriggerInteraction.Ignore))continue;
   float gain=Mathf.Max(0,-Vector3.Dot(ray,wall.normal))*(1f-wall.distance/radius);
   ReturnPatch(field,wall,energy*(gain*.68f),radius*.78f,mask);
  }
 }
 static void Illuminate(Transport source,Light light,int mask,bool fixture){
  var t=light.transform;
  var at=t.position;
  bool window=light.name.StartsWith("Window120 ",StringComparison.Ordinal);
  var dir=t.forward;
  float energy=window?.92f:Mathf.Min(1.25f,light.intensity*.265f);
  float path=Mathf.Min(light.range,window?4.6f:4.1f);
  if(Physics.Raycast(at,dir,out var hit,path,mask,QueryTriggerInteraction.Ignore))path=hit.distance;
  Seed(source,at+dir*Mathf.Min(.68f,path*.52f),energy*1.35f);
  if(path>1.2f){
   Seed(source,at+dir*(path-.33f),energy*(fixture?.91f:1.65f));
   Seed(source,at+dir*(path*.62f),energy*.85f);
  }
  if(!fixture)return;
  // Redistribute part of the centre seed over the lit surface instead
  // of concentrating all return in the column directly under the lens.
  float lateral=Mathf.Tan(light.spotAngle*Mathf.Deg2Rad*.285f);
  Vector3 right=t.right*lateral,up=t.up*lateral;
  for(int i=0;i<6;i++){
   float a=i*Mathf.PI/3f;
   var ray=(dir+right*Mathf.Cos(a)+up*Mathf.Sin(a)).normalized;
   if(!Physics.Raycast(at,ray,out var edge,light.range,mask,QueryTriggerInteraction.Ignore))continue;
   if(edge.distance<.42f)continue;
   float cosine=Mathf.Max(0,-Vector3.Dot(edge.normal,ray));
   float weight=cosine*Mathf.Clamp01(1f-edge.distance/light.range);
   Seed(source,edge.point-ray*.25f,energy*(.23f*weight));
  }
 }

 // Propagation is linear up to tone mapping. Integrate a scalar per source
 // in its own expanding box, then keep only the cells it can reach. The two
 // work buffers are reused and released after map load.
 sealed class Transport {
  internal float[] src=new float[Count];
  float[] dst=new float[Count];
  int x0=W,z0=W,y0=H,x1=-1,z1=-1,y1=-1;
  internal void Clear(){
   Array.Clear(src,0,Count);Array.Clear(dst,0,Count);
   x0=z0=W;y0=H;x1=z1=y1=-1;
  }
  internal void Add(int x,int z,int y,float energy){
   src[x+z*W+y*Plane]+=energy;
   x0=Math.Min(x0,x);z0=Math.Min(z0,z);y0=Math.Min(y0,y);
   x1=Math.Max(x1,x);z1=Math.Max(z1,z);y1=Math.Max(y1,y);
  }
  internal void Spread(byte[] walls,bool sky=false){
   if(sky){x0=z0=y0=0;x1=z1=W-1;y1=H-1;}
   if(x1<0)return;
   for(int pass=0;pass<16;pass++){
    x0=Math.Max(0,x0-1);z0=Math.Max(0,z0-1);y0=Math.Max(0,y0-1);
    x1=Math.Min(W-1,x1+1);z1=Math.Min(W-1,z1+1);y1=Math.Min(H-1,y1+1);
    int left=Math.Max(1,x0),right=Math.Min(W-2,x1);
    for(int y=Math.Max(1,y0);y<=y1&&y<H-1;y++)for(int z=Math.Max(1,z0);z<=z1&&z<W-1;z++){
     int row=y*Plane+z*W;
     for(int n=row+left;n<=row+right;n++){
      int bits=walls[n];
      int a=(bits&1)==0?n+1:n,b=(bits&2)==0?n-1:n;
      int c=(bits&4)==0?n+W:n,d=(bits&8)==0?n-W:n;
      int e=(bits&16)==0?n+Plane:n,f=(bits&32)==0?n-Plane:n;
      dst[n]=src[n]*(bits==0?.178f:.141f)+.137f*(src[a]+src[b]+src[c]+src[d]+src[e]+src[f]);
     }
    }
    var tmp=dst;dst=src;src=tmp;
   }
  }
  internal Sample[] Take(int[] remap,List<Cell> cells,bool[] closed,float gain){
   var samples=new List<Sample>();
   for(int y=y0;y<=y1;y++)for(int z=z0;z<=z1;z++){
    int row=y*Plane+z*W;
    for(int n=row+x0;n<=row+x1;n++){
    float weight=src[n]*Units*gain;
     src[n]=dst[n]=0f;
     if(weight<.5f)continue;
     int id=remap[n];
     if(id==0){
      cells.Add(new Cell(n,closed[n]));
      remap[n]=id=cells.Count;
     }
     samples.Add(new Sample(id-1,weight));
    }
   }
   x0=z0=W;y0=H;x1=z1=y1=-1;
   return samples.ToArray();
  }
 }

 // Integer sums make switching reversible even when many lights overlap.
 // Subtract before compressing RGB. Never subtract from the displayed byte.
 const float Units=16777216f;
 readonly struct Sample {
  internal readonly int id;
  internal readonly float weight;
  internal Sample(int index,float value){id=index;weight=value;}
 }
 struct Cell {
  readonly int n;
  readonly float exposure;
  int r,g,b;
  internal Cell(int index,bool closed){
   n=index;exposure=(index<5*Plane?68f:40f)*(closed?.27f:1f);
   r=g=b=0;
  }
  internal void Change(Bounce129 volume,float w,Color prev,Color next){
   r+=(int)(next.r*w+.5f)-(int)(prev.r*w+.5f);
   g+=(int)(next.g*w+.5f)-(int)(prev.g*w+.5f);
   b+=(int)(next.b*w+.5f)-(int)(prev.b*w+.5f);
   Paint(volume);
  }
  internal void Paint(Bounce129 volume){
   float scale=exposure/(Units+43f*Math.Max(r,Math.Max(g,b)));
   volume.Paint(n,Pack(r*scale),Pack(g*scale),Pack(b*scale));
  }
 }
 sealed class Source {
  readonly Light light;
  readonly Sample[] samples;
  Color applied=Color.clear;
  readonly float nominalPower,nominalRange;
  internal Source(Light l,Sample[] data){
   light=l;samples=data;nominalPower=l.intensity;nominalRange=l.range;
  }
  internal bool Sync(Bounce129 volume){
   // Only real power changes update the volume. A render mask is camera
   // specific and must never extinguish reflected light on visible surfaces.
   float gain=District93.RelativePower(light,nominalPower,nominalRange);
   Color value=gain>0f?light.color*gain:Color.clear;
   if(value.r==applied.r&&value.g==applied.g&&value.b==applied.b)return false;
   foreach(var s in samples)volume.active[s.id].Change(volume,s.weight,applied,value);
   applied=value;
   return true;
  }
 }
 readonly List<Source> sources=new List<Source>();
 Cell[] active;
 Color32[] pixels;
 Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32> upload;
 void Upload(){
  if(upload==null || upload.Length!=pixels.Length)upload=new(pixels.Length);
  pixels.AsSpan().CopyTo(upload.AsSpan());
  field.SetPixelData<Color32>(upload,0);
 }
 // Keep the lamp sums reversible. Only the displayed RGB mixes those
 // with the reflected sun. The alpha channel remains available to doors.
 byte[] solar;
 static Bounce129 current;
 internal static float Beam=>current?.requestedSun??1f;
 float sunScale=1f,requestedSun=1f;
 void Paint(int n,byte r=0,byte g=0,byte b=0){
  float v=solar[n]*sunScale;
  pixels[n]=new Color32((byte)Math.Min(255,r+(int)(v+.5f)),
   (byte)Math.Min(255,g+(int)(v*.81f+.5f)),(byte)Math.Min(255,b+(int)(v*.61f+.5f)),pixels[n].a);
 }
 internal void Sync(){
  if(!field)return;
  bool dirty=SyncEntry();
  if(requestedSun!=sunScale){
   sunScale=requestedSun;
   for(int i=0;i<Count;i++)if(solar[i]!=0)Paint(i);
   foreach(var cell in active)cell.Paint(this);
   dirty=true;
  }
  foreach(var source in sources)dirty|=source.Sync(this);
  if(!dirty)return;
  Upload();
  field.Apply(false,false);
 }

 // Outside D057 admits light into 1:11. Both D057 and D056 must
 // transmit light for the second bounce to reach the hall.
 readonly List<EFT.Interactive.Door> streetLeaves=new List<EFT.Interactive.Door>(2);
 readonly List<EFT.Interactive.Door> hallLeaves=new List<EFT.Interactive.Door>(2);
 readonly List<(int n,byte sky,byte gain,bool hall)> entry=new List<(int,byte,byte,bool)>();
 int entryState=-1,entryAttempts;
 // Same opening as the diffusion field, including the half-open pair.
 internal float StreetOpening=>entryState<0?0f:(entryState/3)*.5f;
 float nextEntryAttempt;
 static int OpenLeaves(List<EFT.Interactive.Door> leaves){
  int count=0;
  foreach(var d in leaves)if(d&&d.DoorState==EFT.Interactive.EDoorState.Open)count++;
  return count;
 }
 bool SyncEntry(){
  // Interactive objects can be attached outside the art root. Bind only
  // after the world is running. Never search the scene in steady state.
  if(entry.Count==0){
   if(entryAttempts>=3||Time.unscaledTime<nextEntryAttempt)return false;
   nextEntryAttempt=Time.unscaledTime+3f;
   entryAttempts++;
   BindEntry();
   if(entry.Count==0)return false;
   Debug.Log("Passazh entry 0603 linked=4 samples="+entry.Count);
  }
  int outside=OpenLeaves(streetLeaves),inside=OpenLeaves(hallLeaves);
  int state=outside*3+inside;
  if(entryState==state)return false;
  entryState=state;
  foreach(var s in entry){
   int open=outside*(s.hall?inside:2);
   pixels[s.n].a=(byte)Math.Min(255,s.sky+(s.gain*open+2)/4);
  }
  return true;
 }
 void BindEntry(){
  streetLeaves.Clear();hallLeaves.Clear();
  foreach(var d in UnityEngine.Object.FindObjectsOfType<EFT.Interactive.Door>()){
   if(d.Id=="passazh_public_057_0"||d.Id=="passazh_public_057_1")streetLeaves.Add(d);
   if(d.Id=="passazh_public_056_0"||d.Id=="passazh_public_056_1")hallLeaves.Add(d);
  }
  if(streetLeaves.Count!=2||hallLeaves.Count!=2)return;
  // Clip against both diagonal faces and the corridor walls.
  // Keep the original sky term for exact restoration on every cycle.
  for(int y=0;y<H;y++){
   float height=(y+.5f)*Rise+Bottom;
   if(height<0||height>3.1f)continue;
   for(int z=109;z<=118;z++)for(int x=154;x<=165;x++){
    float a=(x+.5f)*Step-80f,b=(z+.5f)*Step-80f;
    bool hall=a<47f;
    if(hall&&(b<10.35f||b>12.65f||height>2.1f))continue;
    if(!hall&&(a-b>=41.85f||a+b>=64.85f))continue;
    float dx=a-(hall?47f:50.25f),dz=b-(hall?11.5f:8.25f);
    float fade=1f-Mathf.Sqrt(dx*dx+dz*dz)/(hall?3.2f:5.8f);
    if(fade<=0)continue;
    int n=y*Plane+z*W+x;
    entry.Add((n,pixels[n].a,Pack((hall?.063f:.24f)*fade*fade),hall));
   }
  }
 }
 // March one layer upward, checking every intervening face. For the
 // afternoon sun dz is 1.24 cells/layer, so a single test can skip a wall.
 static bool Reaches(byte[] walls,int n,int sx,int sz,bool[] lit){
  if((walls[n]&16)!=0)return false;
  while(sz!=0){
   if((walls[n]&(sz>0?4:8))!=0)return false;
   int step=sz>0?1:-1;n+=step*W;sz-=step;
  }
  while(sx!=0){
   if((walls[n]&(sx>0?1:2))!=0)return false;
   int step=sx>0?1:-1;n+=step;sx-=step;
  }
  return (walls[n]&16)==0 && lit[n+Plane];
 }
 static void Sweep(float[] src,byte[] walls,bool[] lit,float dx,float dz,float energy,byte[] receiver=null){
  for(int y=H-1;y>=5;y--){
   int sx=Mathf.RoundToInt((y+1)*dx)-Mathf.RoundToInt(y*dx);
   int sz=Mathf.RoundToInt((y+1)*dz)-Mathf.RoundToInt(y*dz);
   for(int z=0;z<W;z++)for(int x=0;x<W;x++){
    int n=y*Plane+z*W+x;
    bool clear=y==H-1||(uint)(x+sx)>=W||(uint)(z+sz)>=W||Reaches(walls,n,sx,sz,lit);
    lit[n]=clear;
    if(clear)src[n]+=receiver==null?energy:energy*(receiver[n]/255f);
   }
  }
 }
 static void Sky(float[] src,byte[] walls,bool[] lit){
  // A five-direction sky visibility estimate for the static dry afternoon.
  // An overhang may still see a strip of sky. A deep recess sees very little.
  Sweep(src,walls,lit,0,0,.087f);
  Sweep(src,walls,lit,1,0,.037f);
  Sweep(src,walls,lit,-1,0,.037f);
  Sweep(src,walls,lit,0,1,.037f);
  Sweep(src,walls,lit,0,-1,.037f);
 }

  // The direct sweep leaves a visibility bit for each cell. Reuse its
  // receiver buffer to protect the edge of the trilinear footprint, then
  // vary the return with the sky already visible from the shaded side.
  void OutdoorShade(bool[] sunlit,bool[] closed,byte[] footprint){
   const int ground=5*Plane; // First cell centre above grade (+0.10 m).
   Array.Clear(footprint,0,Count);
   for(int n=ground+W+1;n<Count-Plane-W-1;n++){
    if(sunlit[n]||closed[n]||pixels[n].a<6)continue;
    if(sunlit[n-1]||sunlit[n+1]||sunlit[n-W]||sunlit[n+W]||
       sunlit[n-Plane]||sunlit[n+Plane])continue;
    int x=n%W,z=n/W%W;
    if(x<1||z<1||x>=W-1||z>=W-1)continue;
    var centre=new Vector3((x+.5f)*Step-80f,(n/Plane+.5f)*Rise+Bottom,(z+.5f)*Step-80f);
    if(!Roof92.Dry(centre))footprint[n]=1;
   }
   for(int n=ground+W+1;n<Count-Plane-W-1;n++){
    if(footprint[n]==0)continue;
    int neighbours=footprint[n-1]+footprint[n+1]+footprint[n-W]+footprint[n+W]+
                   footprint[n+Plane]+(n<ground+Plane?1:footprint[n-Plane]);
    float sky=pixels[n].a/255f;
    float gain=1.75f*Mathf.SmoothStep(0f,1f,neighbours/5f)*Mathf.InverseLerp(.02f,.075f,sky);
    pixels[n].a=Pack(sky*(1f+gain));
   }
  }

  static void FixtureReturn(Transport src,Light l,int mask){
   var t=l.transform;
   float power=Mathf.Min(1f,l.intensity*.5f);
   // Frosted shades spill onto the surface behind the fitting. Require a
   // ceiling or backing wall, and keep the return on the illuminated side.
   Vector3 back=t.forward.y<-.65f?Vector3.up:-t.forward;
   if(Physics.Raycast(t.position,back,out var cap,.95f,mask,QueryTriggerInteraction.Ignore)){
    float halo=.020f*power*Mathf.Clamp01(1f-cap.distance);
    ReturnPatch(src,cap,halo,1.48f,mask);
   }
   if(!Physics.Raycast(t.position,t.forward,out var surface,l.range,mask,QueryTriggerInteraction.Ignore))return;
   if(surface.distance<.55f)return;
   float gain=power*Mathf.Clamp01(1f-surface.distance/l.range);
   float scatter=t.position.y<0?.013f:.005f;
   ReturnPatch(src,surface,scatter*gain,Mathf.Min(1.85f,l.range*.32f),mask);
 }
 internal string Build(GameObject root,List<Light> direct,int mask){
  float start=Time.realtimeSinceStartup;
  if(!SystemInfo.supports3DTextures)return "bounce unavailable on this device";
  var walls=new byte[Count];
  var receiver=new byte[Count];
  int faces=Structure(root,walls,receiver);
  if(faces==0)throw new InvalidOperationException("No static structure for indirect lighting");
  // Static daylight is kept in alpha. No artificial source is mixed into
  // this baseline, even if it happens to be powered when the raid starts.
  var daylight=new Transport();
  var lit=new bool[Count];
  Sky(daylight.src,walls,lit);
  foreach(var l in direct)if(l.name.StartsWith("Window120 ",StringComparison.Ordinal))
   Illuminate(daylight,l,mask,false);
  daylight.Spread(walls,true);
  pixels=new Color32[Count];
  var closed=new bool[Count];
  int day=0;
  // The blind returns at the service hall and the north dead end are narrower
  // than one light cell. Keep a daylight texel behind the wall from bleeding
  // into the return. Deliberately leave switchable lamp energy untouched.
  var reveals=new List<int>();
  for(int n=0;n<Count;n++){
   float sky=daylight.src[n];
   if(sky>.03f)day++;
   var p=new Vector3((n%W+.5f)*Step-80f,(n/Plane+.5f)*Rise+Bottom,(n/W%W+.5f)*Step-80f);
   closed[n]=Interior108.Closed(p);
   if(p.y>4.1f&&p.y<8.05f&&
       ((p.z>35.95f&&p.z<37.65f&&Mathf.Abs(p.x+15)<2.06f)||
        (p.z>4f&&p.z<5.55f&&p.x>-43.95f&&p.x<-41.55f))){
    reveals.Add(n);
    sky*=.08f;
   }
   pixels[n].a=Pack(sky*(closed[n]?.055f:1f)*.56f);
  }
  // Reuse both diffusion buffers. Sunlight can enter via open windows
  // and skylights, but only a lit, diffuse face can seed the warm return.
  var local=new Transport();
  var sun=FixedSky100.Direction;
  Sweep(local.src,walls,lit,sun.x*Rise/(Step*sun.y),sun.z*Rise/(Step*sun.y),1f,receiver);
   OutdoorShade(lit,closed,receiver);
  local.Spread(walls,true);
  solar=new byte[Count];
  foreach(var n in reveals)local.src[n]*=.08f;
  int reflected=0;
  for(int n=0;n<Count;n++){
   solar[n]=Pack(local.src[n]*(closed[n]?.027f:.49f));
   if(solar[n]!=0){Paint(n);reflected++;}
  }
  local.Clear();
  var remap=new int[Count];
  var cells=new List<Cell>();
  int tubes=0,fixtures=0,entries=0;
  foreach(var l in direct){
   if(l.name.StartsWith("Window120 ",StringComparison.Ordinal))continue;
   if(l.type==LightType.Point){
    TubeReturn(local,l,mask);tubes++;
   }else{
    bool fixture=District93.IsPractical(l);
    Illuminate(local,l,mask,fixture);
    local.Spread(walls);
    if(fixture){FixtureReturn(local,l,mask);fixtures++;}
   }
   // Restore the return from ceiling lamps only. Emergency lamps and tubes
   // have their own calibrated response. Scale before the reversible sum
   // so power, colour and removal all use the same path for actors and walls.
   bool overhead=l.type==LightType.Spot && l.transform.position.y<0 &&
      District93.IsPractical(l) && !l.name.StartsWith("Passage120 Emergency ",StringComparison.Ordinal);
   var samples=local.Take(remap,cells,closed,overhead?3.8f:1f);
   if(samples.Length==0)continue;
   sources.Add(new Source(l,samples));
   entries+=samples.Length;
  }
  active=cells.ToArray();
  field=new Texture3D(W,W,H,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,UnityEngine.Experimental.Rendering.TextureCreationFlags.None){
   name="Passazh diffuse transport",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  Upload();field.Apply(false,false);
  Shader.SetGlobalTexture(Field,field);
  Shader.SetGlobalVector(Grid,new Vector4(1f/(W*Step),1f/(H*Rise),-Bottom,Bottom+H*Rise));
  Shader.SetGlobalFloat(Sun,1);
  Shader.SetGlobalVector(DayScatter,Scatter);
  current=this;
  Shader.SetGlobalFloat(Gain,Strength);
  return $"bounce cells={Count} structure={faces} lamps={direct.Count} switched={sources.Count} cellsRGB={active.Length} samples={entries} sky={day} build={(Time.realtimeSinceStartup-start)*1000:F0}ms fixtures={fixtures} tubes={tubes} solar={reflected}";
 }
 static byte Pack(float v)=>(byte)(255*Mathf.Clamp01(v)+.5f);
 // Stock character shaders cannot sample the map shader's 3D texture.
 // Read it at the same world coordinates, including switched lamps and
 // both entry doors. Reject points outside the volume instead of clamping
 // to a bright roof texel. Unity performs trilinear interpolation on the CPU.
 internal static Color Irradiance(Vector3 p){
  if(current==null||!current.field||Bypass)return Color.clear;
  float u=(p.x+80f)/(Step*W),v=(p.z+80f)/(Step*W),w=(p.y-Bottom)/(Rise*H);
  if(u<0||u>1||v<0||v>1||w<0||w>1)return Color.clear;
  return current.field.GetPixelBilinear(u,v,w);
 }
 internal static void Daylight(float sun){
  if(current==null)return;
  // Fixed afternoon sky still illuminates shadow when the beam is masked.
  current.requestedSun=Mathf.Clamp01(sun/1.2f);
  Shader.SetGlobalFloat(Gain,Bypass?0:Strength);
 }
 public void Dispose(){
  Shader.SetGlobalFloat(Gain,0);
  Shader.SetGlobalVector(DayScatter,Vector4.zero);
  Shader.SetGlobalTexture(Field,null);
  if(field)UnityEngine.Object.Destroy(field);
  field=null;active=null;pixels=null;upload=null;solar=null;sources.Clear();
  if(current==this)current=null;
  streetLeaves.Clear();hallLeaves.Clear();entry.Clear();entryState=-1;entryAttempts=0;nextEntryAttempt=0;
  Bypass=false;
 }
}

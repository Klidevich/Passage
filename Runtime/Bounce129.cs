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
 static readonly int Grid=Shader.PropertyToID("_PassazhBounceGrid");
 Texture3D field;
 internal static bool Bypass;
 static bool available;
 // Calibration is in linear diffuse irradiance. The low exposure of
 // cellar materials needs more return per lux than the upper floors.
 const float Strength=2.7f;
 // Texture coordinates are X, Z, Y so a floor is contiguous.
 static Vector3 GridPoint(Vector3 p)=>new Vector3((p.x+80)/Step-.5f,(p.z+80)/Step-.5f,(p.y-Bottom)/Rise-.5f);
 static readonly int[] stride={1,W,Plane};
 static readonly int[] limit={W,W,H};

 // A face between adjacent samples blocks transport in both directions.
 // Rasterize actual triangles rather than closing every opening in a wall's bounds.
 static void Barrier(byte[] walls,Vector3 a,Vector3 b,Vector3 c,int k){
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
  }
 }
 static int Structure(GameObject root,byte[] walls){
  var verts=new List<Vector3>();var indices=new List<int>();
  int faces=0;
  foreach(var f in root.GetComponentsInChildren<MeshFilter>()){
   var mesh=f.sharedMesh;
   if(!mesh||!mesh.isReadable||mesh.subMeshCount!=1||
      !f.TryGetComponent<MeshRenderer>(out var renderer)||!renderer.enabled||renderer.forceRenderingOff||
      renderer.shadowCastingMode==ShadowCastingMode.Off||!renderer.sharedMaterial||
      renderer.sharedMaterial.shader.name!="Passage/Faceted"||renderer.sharedMaterial.renderQueue>2450||
      renderer.bounds.size.sqrMagnitude<2.25f||f.GetComponentInParent<EFT.Interactive.Door>())continue;
   mesh.GetVertices(verts);mesh.GetTriangles(indices,0);
   var world=f.transform.localToWorldMatrix;
   for(int i=0;i<verts.Count;i++)verts[i]=GridPoint(world.MultiplyPoint3x4(verts[i]));
   for(int t=0;t<indices.Count;t+=3){
    var a=verts[indices[t]];var b=verts[indices[t+1]];var c=verts[indices[t+2]];
    var norm=Vector3.Cross(b-a,c-a);
    if(norm.sqrMagnitude<.075f)continue;
    for(int k=0;k<3;k++)if(Mathf.Abs(norm[k])>.015f)Barrier(walls,a,b,c,k);
    faces++;
   }
  }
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
  internal Sample[] Take(int[] remap,List<Cell> cells,bool[] closed){
   var samples=new List<Sample>();
   for(int y=y0;y<=y1;y++)for(int z=z0;z<=z1;z++){
    int row=y*Plane+z*W;
    for(int n=row+x0;n<=row+x1;n++){
     float weight=src[n]*Units;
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
  internal void Change(Color32[] pixels,float w,Color prev,Color next){
   r+=(int)(next.r*w+.5f)-(int)(prev.r*w+.5f);
   g+=(int)(next.g*w+.5f)-(int)(prev.g*w+.5f);
   b+=(int)(next.b*w+.5f)-(int)(prev.b*w+.5f);
   float scale=exposure/(Units+43f*Math.Max(r,Math.Max(g,b)));
   pixels[n]=new Color32(Pack(r*scale),Pack(g*scale),Pack(b*scale),pixels[n].a);
  }
 }
 sealed class Source {
  readonly Light light;
  readonly Sample[] samples;
  Color applied=Color.clear;
  internal Source(Light l,Sample[] data){light=l;samples=data;}
  internal bool Sync(Cell[] cells,Color32[] pixels){
   Color value=light&&light.isActiveAndEnabled&&light.intensity>0f?light.color:Color.clear;
   if(value.r==applied.r&&value.g==applied.g&&value.b==applied.b)return false;
   foreach(var s in samples)cells[s.id].Change(pixels,s.weight,applied,value);
   applied=value;
   return true;
  }
 }
 readonly List<Source> sources=new List<Source>();
 Cell[] active;
 Color32[] pixels;
 internal void Sync(){
  if(!field)return;
  bool dirty=false;
  foreach(var source in sources)dirty|=source.Sync(active,pixels);
  if(!dirty)return;
  field.SetPixelData(pixels,0);
  field.Apply(false,false);
 }

 static void Sky(float[] src,byte[] walls){
  Vector3 sun=FixedSky100.Direction;
  var sky=new bool[Plane];var lit=new bool[Count];
  float dx=sun.x*Rise/(Step*sun.y),dz=sun.z*Rise/(Step*sun.y);
  for(int y=H-1;y>=1;y--){
   int sx=Mathf.RoundToInt((y+1)*dx)-Mathf.RoundToInt(y*dx);
   int sz=Mathf.RoundToInt((y+1)*dz)-Mathf.RoundToInt(y*dz);
   for(int z=2;z<W-2;z++)for(int x=2;x<W-2;x++){
    int p=z*W+x,n=y*Plane+p;
    // The below-ground storey only gets daylight via openings in the slab.
    if(y==H-1)sky[p]=true;
    if((walls[n]&16)!=0||y==4)sky[p]=false;
    int side=n+sx;
    bool direct=y==H-1||(y>4 && (walls[n]&(sx<0?2:sx>0?1:0))==0 &&
      (walls[side]&(sz<0?8:sz>0?4:0))==0 && (walls[side+sz*W]&16)==0 &&
      lit[side+sz*W+Plane]);
    lit[n]=direct;
    src[n]=(sky[p]?.235f:0f)+(direct&&walls[n]!=0?.63f:0f);
   }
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
  int faces=Structure(root,walls);
  if(faces==0)throw new InvalidOperationException("No static structure for indirect lighting");
  // Static daylight is kept in alpha. No artificial source is mixed into
  // this baseline, even if it happens to be powered when the raid starts.
  var daylight=new Transport();
  Sky(daylight.src,walls);
  foreach(var l in direct)if(l.name.StartsWith("Window120 ",StringComparison.Ordinal))
   Illuminate(daylight,l,mask,false);
  daylight.Spread(walls,true);
  pixels=new Color32[Count];
  var closed=new bool[Count];
  int day=0;
  for(int n=0;n<Count;n++){
   float sky=daylight.src[n];
   if(sky>.03f)day++;
   var p=new Vector3((n%W+.5f)*Step-80f,(n/Plane+.5f)*Rise+Bottom,(n/W%W+.5f)*Step-80f);
   closed[n]=Interior108.Closed(p);
   pixels[n].a=Pack(sky*(closed[n]?.055f:1f)*.56f);
  }
  var local=new Transport();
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
   var samples=local.Take(remap,cells,closed);
   if(samples.Length==0)continue;
   sources.Add(new Source(l,samples));
   entries+=samples.Length;
  }
  active=cells.ToArray();
  field=new Texture3D(W,W,H,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,UnityEngine.Experimental.Rendering.TextureCreationFlags.None){
   name="Passazh diffuse transport",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  field.SetPixelData(pixels,0);field.Apply(false,false);
  Shader.SetGlobalTexture(Field,field);
  Shader.SetGlobalVector(Grid,new Vector4(1f/(W*Step),1f/(H*Rise),-Bottom,Bottom+H*Rise));
  Shader.SetGlobalFloat(Sun,1);
  available=true;
  Shader.SetGlobalFloat(Gain,Strength);
  return $"bounce cells={Count} structure={faces} lamps={direct.Count} switched={sources.Count} cellsRGB={active.Length} samples={entries} sky={day} build={(Time.realtimeSinceStartup-start)*1000:F0}ms fixtures={fixtures} tubes={tubes}";
 }
 static byte Pack(float v)=>(byte)(255*Mathf.Clamp01(v)+.5f);
 internal static void Daylight(float sun){
  if(!available)return;
  Shader.SetGlobalFloat(Sun,Mathf.Clamp01(sun/1.2f));
  Shader.SetGlobalFloat(Gain,Bypass?0:Strength);
 }
 public void Dispose(){
  Shader.SetGlobalFloat(Gain,0);
  Shader.SetGlobalTexture(Field,null);
  if(field)UnityEngine.Object.Destroy(field);
  field=null;active=null;pixels=null;sources.Clear();
  Bypass=false;available=false;
 }
}

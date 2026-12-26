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
 static void Seed(Vector4[] field,Vector3 world,Vector4 energy){
  var q=GridPoint(world);
  int x=Mathf.RoundToInt(q.x),z=Mathf.RoundToInt(q.y),y=Mathf.RoundToInt(q.z);
  if(x<0||x>=W||z<0||z>=W||y<0||y>=H)return;
  int n=x+z*W+y*Plane;
  field[n]+=energy;
 }
 static void Illuminate(Vector4[] source,Light light,int mask){
  var t=light.transform;
  var at=t.position;
  bool window=light.name.StartsWith("Window120 ",StringComparison.Ordinal);
  var dir=t.forward;
  var colour=light.color;
  Vector4 energy=window?new Vector4(0,0,0,.92f):
    new Vector4(colour.r,colour.g,colour.b,0)*Mathf.Min(1.25f,light.intensity*.265f);
  float path=Mathf.Min(light.range,window?4.6f:4.1f);
  if(Physics.Raycast(at,dir,out var hit,path,mask,QueryTriggerInteraction.Ignore))path=hit.distance;
  Seed(source,at+dir*Mathf.Min(.68f,path*.52f),energy*1.35f);
  if(path>1.2f){
   Seed(source,at+dir*(path-.33f),energy*1.65f);
   Seed(source,at+dir*(path*.62f),energy*.85f);
  }
 }

 // Four simultaneous channels. RGB is reflected artificial light, A is
 // filtered daylight. A blocked face absorbs part of the incoming energy.
 static void Propagate(Vector4[] src,Vector4[] dst,byte[] walls){
  for(int y=1;y<H-1;y++)for(int z=1;z<W-1;z++){
   int end=y*Plane+z*W+W-1;
   for(int n=end-W+2;n<end;n++){
    int bits=walls[n];
    int a=(bits&1)==0?n+1:n,b=(bits&2)==0?n-1:n;
    int c=(bits&4)==0?n+W:n,d=(bits&8)==0?n-W:n;
    int e=(bits&16)==0?n+Plane:n,f=(bits&32)==0?n-Plane:n;
    const float k=.137f;
    float self=bits==0?.178f:.141f;
    dst[n].x=src[n].x*self+k*(src[a].x+src[b].x+src[c].x+src[d].x+src[e].x+src[f].x);
    dst[n].y=src[n].y*self+k*(src[a].y+src[b].y+src[c].y+src[d].y+src[e].y+src[f].y);
    dst[n].z=src[n].z*self+k*(src[a].z+src[b].z+src[c].z+src[d].z+src[e].z+src[f].z);
    dst[n].w=src[n].w*self+k*(src[a].w+src[b].w+src[c].w+src[d].w+src[e].w+src[f].w);
   }
  }
 }

 // Sweep down from the sky, tracking open air vertically and the oblique
 // afternoon sun independently. Only light scattered back from nearby
 // surfaces enters the diffuse field. The directional light owns hard edges.
 static void Sky(Vector4[] src,byte[] walls){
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
    src[n].w=(sky[p]?.235f:0f)+(direct&&walls[n]!=0?.63f:0f);
   }
  }
 }

 internal string Build(GameObject root,List<Light> direct,int mask){
  float start=Time.realtimeSinceStartup;
  if(!SystemInfo.supports3DTextures)return "bounce unavailable on this device";
  var walls=new byte[Count];
  int faces=Structure(root,walls);
  if(faces==0)throw new InvalidOperationException("No static structure for indirect lighting");
  var src=new Vector4[Count];var dst=new Vector4[Count];
  Sky(src,walls);
  foreach(var l in direct)Illuminate(src,l,mask);
  // Approximate several metres of diffuse exchange, independent of camera culling.
  for(int i=0;i<16;i++){
   Propagate(src,dst,walls);
   var m=dst;dst=src;src=m;
  }
  var colours=new Color32[Count];
  int warm=0,day=0;
  for(int n=0;n<Count;n++){
   Vector4 c=src[n];
   if(c.y>.01f)warm++;
   if(c.w>.03f)day++;
   // Soft shoulder leaves overlap between neighbouring fixtures visible.
   float peak=Math.Max(c.x,Math.Max(c.y,c.z));
   // Let dim spill travel further without bleaching bright workshop floors.
   float scale=(n<5*Plane?68f:40f)/(1+43f*peak);
   // An open doorway can pass diffuse spill, a solid ceiling cannot
   // turn a blind room into a daylight source.
   var p=new Vector3((n%W+.5f)*Step-80f,(n/Plane+.5f)*Rise+Bottom,(n/ W%W+.5f)*Step-80f);
   if(Interior108.Closed(p)){scale*=.27f;c.w*=.055f;}
   colours[n]=new Color32(Pack(c.x*scale),Pack(c.y*scale),Pack(c.z*scale),Pack(c.w*.56f));
  }
  field=new Texture3D(W,W,H,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,UnityEngine.Experimental.Rendering.TextureCreationFlags.None){
   name="Passazh diffuse transport",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  field.SetPixelData(colours,0);field.Apply(false,true);
  Shader.SetGlobalTexture(Field,field);
  Shader.SetGlobalVector(Grid,new Vector4(1f/(W*Step),1f/(H*Rise),-Bottom,Bottom+H*Rise));
  Shader.SetGlobalFloat(Sun,1);
  available=true;
  Shader.SetGlobalFloat(Gain,Strength);
  return $"bounce cells={Count} structure={faces} lamps={direct.Count} lit={warm} sky={day} build={(Time.realtimeSinceStartup-start)*1000:F0}ms";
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
  Bypass=false;available=false;
 }
}

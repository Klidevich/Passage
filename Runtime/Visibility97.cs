using System;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using EFT.Interactive;

// Visibility for runtime additions and additive levels where the client may
// ignore the scene PVS. No camera readback or distance cut-off.
internal sealed partial class Visibility97 : IDisposable {
 // A moving result must outlive the next calculation. Bound every test
 // over the same larger eye neighbourhood, not just its acceptance test.
 const float Travel=.46f,StillTravel=.075f,Padding=.02f;
 const int MovingLimit=64,SettledLimit=3400;
 internal static bool Bypass;
 internal static bool UseCells=true,UseShadowCut=true;
 internal static int Cell=-1,VisibleSetHidden,AddedHidden,CutCasters;
 internal static int Clipped148,Tested148;
 readonly ShadowClip148 clip148=new ShadowClip148();
 internal static bool SurfaceVisual=true,SurfaceDepth=true;
 internal static int SurfaceHidden,SurfaceCut;
 readonly Subgrade132 below=new Subgrade132();
 readonly Cells131 cells,street;
 // A second, finer table covers standing and crouched views at street level.
 int streetCell=-1;
 byte shadowMask;
 bool l7Rebased;
 byte l7Eye;
 internal static int Hidden,Blocked,Updates;
 internal string Summary{get;private set;}
 internal static double LastMs,WorkerMs;
 struct Item {
  public MeshRenderer renderer;
  public ShadowCastingMode shadows;
  public Vector3 c,h;
  public bool hidden,covered,detail,cut,rear;
  public bool fixed145,roof145,gate,crown,downstairs;
  public byte shadedMouth155;
  public District93.Spill spill;
  public DepthGroup145 group145;
  public int cellId,streetId;
  public byte band,l7Side;
  public Subgrade132.Target surface;
 }
 struct Node {
  public Vector3 c,h;
  public int end,leaf;
 }
 sealed class Axis : IComparer<Item>{
  public int i;
  public int Compare(Item a,Item b)=>a.c[i].CompareTo(b.c[i]);
 }
 // The interop Vector3 methods call back into Unity. Keep the entire
 // worker on copied value fields, including constructors and operators.
 static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
 static Vector3 Scaled(Vector3 a,float t)=>new Vector3{x=a.x*t,y=a.y*t,z=a.z*t};
 static Vector3 AddScaled(Vector3 a,Vector3 b,float t)=>
  new Vector3{x=a.x+b.x*t,y=a.y+b.y*t,z=a.z+b.z*t};
 static float Distance(Vector3 n,Vector3 a,Vector3 b)=>
  n.x*(a.x-b.x)+n.y*(a.y-b.y)+n.z*(a.z-b.z);
 struct Boundary {
  Vector3 n,an;
  float offset;
  public Boundary(Vector3 inward,Vector3 edge){
   n=inward;an=new Vector3{x=Math.Abs(n.x),y=Math.Abs(n.y),z=Math.Abs(n.z)};
   offset=Dot(n,edge)+.012f;
  }
  // 0 outside, 1 crossing (descend), 2 contained.
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
  public int Side(ref Node node){
   float d=n.x*node.c.x+n.y*node.c.y+n.z*node.c.z-offset;
   float radius=an.x*node.h.x+an.y*node.h.y+an.z*node.h.z;
   return d < -radius?0:d>radius?2:1;
  }
  // Both ends inside a plane imply the entire swept AABB is inside.
  public bool Swept(Vector3 centre,Vector3 half,Vector3 travel){
   float clearance=Dot(n,centre)-offset-Dot(an,half);
   return clearance+Math.Min(0f,Dot(n,travel))>.012f;
  }
  // For each octant use the least favourable corner, never a point
  // sample. This allows different walls to hide different parts of a
  // box without hiding a prop that is partially visible through glass.
  public int Octants(ref Node node){
   var c=node.c;var h=node.h;
   float d=n.x*c.x+n.y*c.y+n.z*c.z-offset;
   float x=an.x*h.x,y=an.y*h.y,z=an.z*h.z;
   if(d<=0f)return 0;
   if(d>x+y+z)return 255;
   float lo=d-(n.x>0?x:0),hi=d-(n.x<0?x:0);
   float a=lo-(n.y>0?y:0),b=hi-(n.y>0?y:0);
   float e=lo-(n.y<0?y:0),f=hi-(n.y<0?y:0);
   float p=n.z>0?z:0,q=n.z<0?z:0;
   return (a>p?1:0)|(b>p?2:0)|(e>p?4:0)|(f>p?8:0)|
          (a>q?16:0)|(b>q?32:0)|(e>q?64:0)|(f>q?128:0);
  }
 }
 struct Edge {
  public Vector3 v,p;
  public Edge(Vector3 start,Vector3 end,Vector3 centre,Vector3 normal){
   p=start;v=Vector3.Cross(normal,end-start).normalized;
   if(Vector3.Dot(v,centre-p)<0)v=-v;
  }
  public Boundary Plane(Vector3 eye,Vector3 away,float depth,float margin){
   // The edge is at depth 0, the eye at -depth. Beyond the edge the
   // inside half-space is v + slope*z > 0. Take the smallest slope over
   // the entire eye neighbourhood, not just the current eye.
   float numerator=Distance(v,eye,p)-margin;
   return new Boundary(AddScaled(v,away,numerator/(depth+(numerator>0?margin:-margin))),p);
  }
  public Boundary Parallel(Vector3 sun,Vector3 away,float depth){
   return new Boundary(AddScaled(v,away,Dot(v,sun)/depth),p);
  }
 }
 struct Face {
  public Vector3 n,c;
  public float area;
  public Edge a,b,d,e;
  public bool quad;
 }
 struct Candidate : IComparable<Candidate>{
  public float score;
  public int index;
  public int CompareTo(Candidate b)=>b.score.CompareTo(score);
 }
 readonly Face[] faces;
 readonly Candidate[] ranking;
 readonly Item[] items;
 internal bool Hidden152(int index)=>items[index].hidden;
 readonly Node[] tree;
 readonly int[] parent;
 readonly bool[] complete;
 readonly byte[] octants;
 readonly ulong[] tiles;
 readonly bool[] hidden,result;
 readonly bool[] swept145,next145,lit145;
 readonly Vector3 cast145=-FixedSky100.Direction/FixedSky100.Direction.y;
 bool active145,reported145;
#if PASSAGE_BAKE145
 static readonly BepInEx.Logging.ManualLogSource stats146=BepInEx.Logging.Logger.CreateLogSource("Passage bake");
 int nextSample146;
#endif
 readonly List<ShadowSource146> current145=new List<ShadowSource146>();
 readonly List<ShadowSource146> previous145=new List<ShadowSource146>();
 readonly object request155=new();
 Thread worker155;
 Exception fault155;
 bool pending,wake155,stop155;
 volatile bool published155;
 Vector3 pendingEye;
 float pendingNear;
 float pendingTravel,lastTravel;
 Vector3 motionAnchor;
 Vector3 advect154,requested154;
 volatile bool interrupt154;
 int broad154;
 double movedAt;
 double backgroundMs;
 readonly Axis compare=new Axis();
 int cursor;
 bool valid,failed;
 Vector3 last;
 Camera eyeCamera;
 int Build(int start,int count,int ancestor=-1){
  int ix=cursor++;
  parent[ix]=ancestor;
  Vector3 min=items[start].c-items[start].h,max=items[start].c+items[start].h;
  for(int j=start+1;j<start+count;j++){
   min=Vector3.Min(min,items[j].c-items[j].h);
   max=Vector3.Max(max,items[j].c+items[j].h);
  }
  if(count>1){
   var dim=max-min;compare.i=dim.x>dim.y?(dim.x>dim.z?0:2):(dim.y>dim.z?1:2);
   Array.Sort(items,start,count,compare);
   Build(start,count/2,ix);Build(start+count/2,count-count/2,ix);
  }
  tree[ix]=new Node{c=(min+max)*.5f,h=(max-min)*.5f,end=cursor,leaf=start};
  return ix;
 }
 void Extract(MeshRenderer r,Mesh mesh,List<Face> broad,List<Face> trim,Matrix4x4? prior=null){
  if(!mesh.isReadable||mesh.subMeshCount!=1||r.isPartOfStaticBatch)return;
  var verts=mesh.vertices;var inds=mesh.triangles;
  var world=prior??r.localToWorldMatrix;
  for(int j=0;j<verts.Length;j++)verts[j]=world.MultiplyPoint3x4(verts[j]);
  var main=new Dictionary<(Vector3 centre,Vector3 start), (int index,Vector3 end,Vector3 other)>();
  var narrow=new Dictionary<(Vector3 centre,Vector3 start), (int index,Vector3 end,Vector3 other)>();
  for(int j=0;j+2<inds.Length;j+=3){
   var a=verts[inds[j]];var b=verts[inds[j+1]];var d=verts[inds[j+2]];
   var n=Vector3.Cross(b-a,d-a);float size=n.magnitude;
   if(!prior.HasValue&&size>.0001f&&a.y==b.y&&a.y==d.y)
    foreach(var level in decks155)if(a.y==level.Level)level.Add(Num151(a),Num151(b),Num151(d));
   if(!prior.HasValue&&size>.0001f&&((a.x==b.x&&a.z==b.z)||(a.x==d.x&&a.z==d.z)||(b.x==d.x&&b.z==d.z)))
    raw151.Add(new Portals151.Tri(Num151(a),Num151(b),Num151(d)));
#if PASSAGE_SURVEY
   if(!prior.HasValue&&size>0.0001f){opaque150.Add(a);opaque150.Add(b);opaque150.Add(d);}
#endif
   float span=Mathf.Max((b-a).magnitude,Mathf.Max((d-a).magnitude,(d-b).magnitude));
   if(size<.14f||size<.09f*span)continue;
   bool small=size<1.6f||size<.69f*span;
   var faces=small?trim:broad;
   var pending=small?narrow:main;
   n/=size;var c=(a+b+d)/3;
   // Pair exact, complementary wall triangles across their common diagonal.
   // A conservative inset in Boundary.Plane exceeds the coplanarity tolerance.
   // Never extrapolate a rectangle from bounds or span a window aperture.
   var ab=(a-b).sqrMagnitude;var ad=(a-d).sqrMagnitude;var bd=(b-d).sqrMagnitude;
   if(ad>ab&&ad>=bd){var v=d;d=b;b=v;}
   else if(bd>ab&&bd>ad){var v=d;d=a;a=v;}
   if(a.x>b.x || (a.x==b.x && (a.y>b.y || (a.y==b.y && a.z>b.z)))){var v=b;b=a;a=v;}
   var centre=(a+b)*.5f;
   var key=(centre,a);
   if(pending.TryGetValue(key,out var old) && old.end.Equals(b) &&
      ((old.other+d)-(a+b)).sqrMagnitude<1e-9f){
    var t=old.other;
    faces[old.index]=new Face{n=n,c=centre,area=size,quad=true,
      a=new Edge(a,d,centre,n),b=new Edge(d,b,centre,n),
      d=new Edge(b,t,centre,n),e=new Edge(t,a,centre,n)};
    pending.Remove(key);
    continue;
   }
   pending[key]=(faces.Count,b,d);
   // An exact opaque triangle, never the bounds of a wall with holes.
   faces.Add(new Face{n=n,c=c,area=size*.5f,a=new Edge(a,b,c,n),b=new Edge(b,d,c,n),d=new Edge(d,a,c,n)});
  }
 }
#if PASSAGE_CAPTURE
 // Optional offline bake input. Never enabled in the distributed plugin.
 void Survey(){
  using(var w=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath,"PassageStatic.bin")))){
   void Vec(Vector3 p){w.Write(p.x);w.Write(p.y);w.Write(p.z);}
   void Put(Edge e){Vec(e.p);Vec(e.v);}
   w.Write(faces.Length);w.Write(items.Length);
   foreach(var f in faces){
    Vec(f.n);Vec(f.c);w.Write(f.area);w.Write(f.quad);
    Put(f.a);Put(f.b);Put(f.d);Put(f.e);
   }
   foreach(var a in items){Vec(a.c);Vec(a.h);w.Write((int)a.shadows);}
  }
 }
#endif
 static ulong LayoutHash(ReadOnlySpan<Face> surface){
  ulong total=0;
  foreach(var f in surface){
   ulong h=14695981039346656037UL;
   void Add(float x){h=unchecked((h^(uint)(int)Math.Round(x*1024))*1099511628211UL);}
   void Point(Vector3 p){Add(p.x);Add(p.y);Add(p.z);}
   Point(f.a.p);Point(f.b.p);Point(f.d.p);if(f.quad)Point(f.e.p);
   total=unchecked(total+h);
  }
  return total;
 }
 // Only two L7 renderers changed the aperture in the slab. Validate the
 // original THREE fingerprints including strip joins across room borders.
 // The reference triangles never enter a live visibility or depth test.
 const ulong BaseCells161=0x8e374143bd8c86f1UL,BaseStreet161=0xe624f0fff348b8b8UL,
             BaseSun161=0xd6174aa5d84f1414UL;
 sealed class L7Source {
  internal readonly Mesh before,after;
  internal readonly Matrix4x4 previous;
  internal readonly MeshFilter filter;
  internal L7Source(MeshFilter f,Mesh replacement){
   filter=f;before=f.sharedMesh;after=replacement;previous=f.transform.localToWorldMatrix;
  }
 }
 static L7Source[] l7Sources;
 internal static void NoteL7(MeshFilter floor,Mesh slab,MeshFilter underside,Mesh ceiling){
  l7Sources=null;
  if(floor.sharedMesh.name!="a:Л7|a:Л7|floor"||underside.sharedMesh.name!="a:Л7|a:Л7|soffit"||
     floor.sharedMesh.vertexCount!=40||underside.sharedMesh.vertexCount!=12||
     slab.vertexCount!=128||ceiling.vertexCount!=84)return;
  l7Sources=new[]{new L7Source(floor,slab),new L7Source(underside,ceiling)};
 }
 sealed class L7Charts {
  internal readonly List<Face> wide=new(),small=new(),solar=new(),narrowSun=new();
  internal void AddTo(List<Face> all,List<Face> trim,List<Face> sun,List<Face> sunTrim){
   all.AddRange(wide);trim.AddRange(small);
   sun.AddRange(solar);sunTrim.AddRange(narrowSun);
  }
 }
 static ulong JoinedHash161(List<Face> common,List<Face> trim,List<Face> extra,List<Face> narrow){
  var wide=new List<Face>(common);wide.AddRange(extra);
  var small=new List<Face>(trim);small.AddRange(narrow);
  MoreFaces(wide,small);
  return unchecked(LayoutHash(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(wide))+
                   LayoutHash(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(small)));
 }
 // Sharing one strict half-space guarantees that even the convex hull of
 // eye and target misses the entire L7 slab. Use the same rule for full
 // swept shadow bounds. Never rely on a centre-only line of sight.
 internal static byte L7Side(Vector3 c,Vector3 h){
  int m=c.x+h.x< -53.04f?1:c.x-h.x> -46.96f?2:0;
  m|=c.y+h.y<-.20f?4:c.y-h.y>.04f?8:0;
  m|=c.z+h.z<49.96f?16:c.z-h.z>58.04f?32:0;
  return (byte)m;
 }
 internal bool CanUse161(byte side)=>!l7Rebased||(side&l7Eye)!=0;
 readonly StaticShadows101 depth145;
 bool filtered145;
 static bool Within156(Vector3 delta,float radius)=>
  delta.sqrMagnitude<=radius*radius&&Math.Abs(delta.y)<=Portals151.WalkHeight;
 internal bool Covers(Camera cam,Vector3 position)=>!failed&&!Bypass&&valid&&cam==eyeCamera&&
  cam.nearClipPlane<=lastNear&&Within156(position-last,lastTravel);
 public Visibility97(GameObject root,HashSet<MeshRenderer> fixedCasters,StaticShadows101 depth145=null,District93 district=null) {
  this.depth145=depth145;
  SurfaceHidden=SurfaceCut=0;SurfaceVisual=SurfaceDepth=true;
  Cell=-1;VisibleSetHidden=AddedHidden=CutCasters=0;UseCells=UseShadowCut=true;
  Bypass=false;Hidden=Blocked=Updates=0;LastMs=0;
  var entries=new List<Item>();var solids=new List<Face>();var sunFaces=new List<Face>();
  var trim=new List<Face>();
  var trimSun=new List<Face>();
  int crowns=0,spans=0,wood=0,wet=0,notices156=0;
  var wetMaterials154=new HashSet<Material>();
  var detailed=root.GetComponent<Props122>()?.Details();
  var interiors=Interiors165.TakeVisuals();
  int interiorCount=interiors?.Count??0;
  var infills=root.GetComponent<Models126>()?.originalOpening160;
  var l7=l7Sources;l7Sources=null;
  var revised=new L7Charts();var original=new L7Charts();
  int matched161=0;
  var skip=new Bounds(new Vector3(14.68f,1.52f,-10.77f),new Vector3(.5f,.95f,1.96f));
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
   if(!r.enabled||r.forceRenderingOff||r.gameObject.layer==22||
      !r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh||!r.sharedMaterial||
      r.GetComponentInParent<Door>()||r.GetComponentInParent<Animator>()||r.GetComponentInParent<LODGroup>())continue;
   var mat=r.sharedMaterial;
   if(interiors!=null&&interiors.Remove(r)){
    // The room layout is loaded from scene-links after the cell bake. Use the
    // live wall tests with current, padded world bounds. Never use these
    // movable placements as occluders or let them inherit a stale baked box.
    var bounds=r.bounds;
    entries.Add(new Item{renderer=r,c=bounds.center,h=bounds.extents+Vector3.one*.06f,
                         shadows=r.shadowCastingMode,cellId=-1,detail=true});
    continue;
   }
#if !PASSAGE_CAPTURE
   // The map's floor stains use Unity Standard transparency, so they
   // weren't in the shader-filtered bake. Every stain is fixed to a floor.
   if(mat.shader&&mat.shader.name=="Standard"&&mat.name=="wet"&&
      (r.name=="stain"||r.name=="trace")&&r.shadowCastingMode==ShadowCastingMode.Off&&
      !r.GetComponentInParent<Rigidbody>()&&!r.GetComponentInParent<WorldInteractiveObject>()){
    // These Standard Fade decals are authored only for this map. Let the
    // surface underneath carry the light, just like the larger flood meshes.
    if(wetMaterials154.Add(mat)&&mat.GetFloat("_Mode")==2f){
     mat.SetColor("_Color",new Color(0f,0f,0f,.135f));
     mat.SetFloat("_Glossiness",0f);
     mat.SetFloat("_Metallic",0f);
     mat.SetFloat("_SpecularHighlights",0f);
     mat.SetFloat("_GlossyReflections",0f);
     mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
     mat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
    }
    var patch=r.bounds;
    entries.Add(new Item{renderer=r,c=patch.center,h=patch.extents+Vector3.one*.045f,cellId=-1});
    wet++;
    continue;
   }
#endif
   if(!mat.shader||!mat.shader.name.StartsWith("Passage/",StringComparison.Ordinal))continue;
   var b=r.bounds;
   bool leaf=mat.HasProperty("_Foliage")&&mat.GetFloat("_Foliage")>.01f;
   // Two-sided woody sections have Tree set but not Foliage. The old
   // PVS builder excluded these, just like their wind-driven crowns.
   bool stem=!leaf&&r.shadowCastingMode==ShadowCastingMode.TwoSided&&
     mat.shader.name=="Passage/Local09"&&mat.GetFloat("_Tree")>.5f;
   if(leaf||stem){
#if !PASSAGE_CAPTURE
    // Leaf motion is bounded in world space in breeze99. Use inflated
    // bounds for visibility only. These meshes cannot occlude or enter
    // the baked table or the opaque shadow merges.
    if(mat.shader.name=="Passage/Local09"&&mat.GetFloat("_Tree")>.5f&&mat.GetFloat("_ParkSurface")==0f&&
       r.gameObject.layer==0&&r.shadowCastingMode!=ShadowCastingMode.ShadowsOnly&&
       !r.GetComponentInParent<Rigidbody>()&&!r.GetComponentInParent<WorldInteractiveObject>()){
     entries.Add(new Item{renderer=r,c=b.center,h=b.extents+Vector3.one*.12f,shadows=r.shadowCastingMode,cellId=-1,crown=true});
     if(leaf)crowns++;else wood++;
    }
#endif
    continue;
   }
   if(mat.shader.name=="Passage/Faceted"&&mat.renderQueue<=2450&&!b.Intersects(skip)&&
     (r.name=="wall"||r.name=="skin"||r.name=="roof"||r.name=="floor"||r.name=="soffit")){
    Mesh surface=f.sharedMesh;
    if(infills!=null&&infills.TryGetValue(surface,out var largerOpening))surface=largerOpening;
    bool casts=fixedCasters!=null&&fixedCasters.Contains(r)&&((-36176105 & (1<<r.gameObject.layer))!=0);
    int part=l7==null?-1:f==l7[0].filter?0:f==l7[1].filter?1:-1;
    bool moved=part>=0&&surface==l7[part].after&&surface.isReadable&&!r.isPartOfStaticBatch&&
               (r.transform.position-Stair161.Origin).sqrMagnitude<1e-8f&&
               r.transform.rotation==Quaternion.identity&&r.transform.lossyScale==Vector3.one;
    void Register(Mesh mesh,L7Charts chart,Matrix4x4? prior){
     var wide=chart?.wide??solids;var small=chart?.small??trim;
     int start=wide.Count,firstSmall=small.Count;
     Extract(r,mesh,wide,small,prior);
     if(!casts)return;
     for(int j=start;j<wide.Count;j++)(chart?.solar??sunFaces).Add(wide[j]);
     for(int j=firstSmall;j<small.Count;j++)(chart?.narrowSun??trimSun).Add(small[j]);
    }
    Register(surface,moved?revised:null,null);
    if(moved){
     Register(l7[part].before,original,l7[part].previous);
     matched161|=1<<part;
    }
    // The source walls can also be behind a closer opaque wall. Keep
    // the depth pass independent of whether the camera sees the surface.
   }
   if(r.shadowCastingMode==ShadowCastingMode.ShadowsOnly)continue;
   if(b.size.sqrMagnitude>900){
#if !PASSAGE_CAPTURE
    // Oversized rigid batches were never in the authored PVS. Test their
    // full AABB in the live worker only, preserving the original cell ids.
    if((mat.shader.name=="Passage/Faceted"&&mat.renderQueue<=2450||mat.shader.name=="Passage/Residue27")&&
       r.shadowCastingMode==ShadowCastingMode.Off&&!r.GetComponentInParent<Rigidbody>()&&
       !r.GetComponentInParent<WorldInteractiveObject>()&&!r.HasPropertyBlock()){
     entries.Add(new Item{renderer=r,c=b.center,h=b.extents+Vector3.one*.08f,cellId=-1});
     spans++;
    }
#endif
    continue;
   }
   if(r.shadowCastingMode==ShadowCastingMode.TwoSided){
    // Local09 explicitly specifies Cull Off, also for the shadow pass.
    // Switching to ShadowsOnly therefore keeps the original silhouette.
    // All parts must be rigid, including secondary material slots.
    if(mat.shader.name!="Passage/Local09"&&mat.shader.name!="Passage/Faceted")continue;
    bool rigid=true;
    foreach(var m in r.sharedMaterials)if(!m || m.shader!=mat.shader || (mat.shader.name=="Passage/Local09" && (m.GetFloat("_Tree")>.5f ||
       m.GetFloat("_Foliage")>.01f))){rigid=false;break;}
#if !PASSAGE_CAPTURE
    // Models126 appends Local09 paper to a Faceted backing. Both shadow
    // passes use Cull Off. Include the whole original room mesh, not just
    // the small board portion, and leave the baked slot order untouched.
    if(!rigid&&r.gameObject.layer==0&&mat.shader.name=="Passage/Faceted"&&
       (r.name=="27/board"||r.name=="37/wood"||r.name=="part")&&
       !r.HasPropertyBlock()&&!r.GetComponentInParent<Rigidbody>()&&
       !r.GetComponentInParent<WorldInteractiveObject>()&&!r.GetComponentInParent<Light>()){
     bool printed=false,stable=true;
     foreach(var m in r.sharedMaterials){
      if(!m||!m.shader||m.renderQueue>2450){stable=false;break;}
      if(m.shader==mat.shader)continue;
      if(m.shader.name!="Passage/Local09"||m.GetFloat("_ParkSurface")!=0||m.GetFloat("_Tree")!=0||
         m.GetFloat("_Foliage")!=0||m.GetFloat("_Fleet78")!=0){stable=false;break;}
      printed|=m.name=="127 notices"||m.name.StartsWith("Pas / ",StringComparison.Ordinal);
     }
     if(stable&&printed){
      entries.Add(new Item{renderer=r,c=b.center,h=b.extents+Vector3.one*.08f,
                           shadows=r.shadowCastingMode,cellId=-1,fixed145=true});
      notices156++;
     }
    }
#endif
    if(!rigid || r.GetComponentInParent<Rigidbody>())continue;
   }
   bool fixed145=r.gameObject.layer==0&&r.shadowCastingMode!=ShadowCastingMode.Off&&
     !r.GetComponentInParent<Rigidbody>()&&!r.GetComponentInParent<WorldInteractiveObject>();
   entries.Add(new Item{renderer=r,c=b.center,h=b.extents+Vector3.one*.045f,shadows=r.shadowCastingMode,fixed145=fixed145,detail=detailed!=null&&detailed.Contains(r)});
  }
  bool verifiedSun161=false;
  if(matched161==3){
   ulong priorCells=unchecked(LayoutHash(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(solids))+
                              LayoutHash(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(original.wide)));
   l7Rebased=priorCells==BaseCells161&&
      JoinedHash161(solids,trim,original.wide,original.small)==BaseStreet161;
   verifiedSun161=l7Rebased&&JoinedHash161(sunFaces,trimSun,original.solar,original.narrowSun)==BaseSun161;
  }
  revised.AddTo(solids,trim,sunFaces,trimSun);
  faces=solids.ToArray();
  ulong actualCells161=LayoutHash(faces);
  int lamps=0;
#if !PASSAGE_CAPTURE
  if(district!=null)foreach(var spill in district.Spills()){
   entries.Add(new Item{c=spill.c,h=spill.h,spill=spill,cellId=-1});lamps++;
  }
  if(l7Rebased||actualCells161==BaseCells161)Gates(entries);
#endif
  items=entries.ToArray();
  tree=new Node[items.Length*2];hidden=new bool[items.Length];result=new bool[items.Length];
  swept145=new bool[items.Length];next145=new bool[items.Length];lit145=new bool[items.Length];
  parent=new int[tree.Length];complete=new bool[tree.Length];
  octants=new byte[items.Length];
  tiles=new ulong[items.Length];
  if(items.Length>0)Build(0,items.Length);
  // Only permanent casters are allowed to prove solar occlusion.
  MoreFaces(sunFaces,trimSun);
  sunFaces.AddRange(trimSun);
  // The internal stair test depends on permanent shadow casters as well as walls.
  // Recheck the projected coverage before accepting a new caster fingerprint.
  ulong permanent155=LayoutHash(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(sunFaces));
  Parallel102(sunFaces,root);
#if PASSAGE_CAPTURE
  Survey();
#endif
  cells=Cells131.Load(l7Rebased?BaseCells161:actualCells161);
  int mapped=0;
  if(cells!=null){
   for(int i=0;i<items.Length;i++){
    ref var it=ref items[i];
    if(l7Rebased){
     it.l7Side=L7Side(it.c,it.h);
     // Never use the former shaft rectangle to suppress the sun at D029.
     // The actual gate, current caster sweep and frustum remain in force.
     if(it.gate&&it.shadedMouth155==6)it.shadedMouth155=0;
    }
    if(it.gate){gates.Add(i);continue;}
    if(it.spill!=null)continue;
    if(it.cellId>=0){
     it.cellId=cells.Bind(it.c,it.h);
     if(it.cellId<0)continue;
     mapped++;
     if(it.renderer.GetComponentInParent<Rigidbody>())continue;
    }
    it.surface=Subgrade132.Bind(it.c,it.h);
    it.downstairs=it.c.y+it.h.y<=-.135f&&it.c.y-it.h.y>=-4.25f&&
     !ShadowCells131.Shaft(it.c,it.h.x+.65f,it.h.z+.65f);
    if(it.cellId>=0&&it.shadows!=ShadowCastingMode.Off)
     it.band=ShadowCells131.Classify(it.c,it.h);
   }
  }
  Summary+=" pvs="+mapped+"/"+(items.Length-crowns-wood-gates.Count-spans-lamps-wet-notices156)+" layout="+LayoutHash(faces).ToString("x16")+" crowns="+crowns+" gates="+gates.Count+" spans="+spans+" lamps="+lamps+" stems="+wood+" wet="+wet;
  Debug.Log("P97_VISIBLE eligible="+items.Length+" faces="+faces.Length+" quads="+Array.FindAll(faces,f=>f.quad).Length);
  MoreFaces(solids,trim);
  broad154=solids.Count;
  solids.AddRange(trim);
  faces=solids.ToArray();ranking=new Candidate[faces.Length];
  Summary+=" narrow="+trim.Count+" notices156="+notices156+" interiors="+(interiorCount-(interiors?.Count??0))+"/"+interiorCount;
  // The dense table uses the narrow wall strips as well. Bind only after
  // computing their fingerprint and leave missing or duplicate boxes visible.
  ulong layout155=LayoutHash(faces);
  street=Cells131.Load(l7Rebased?BaseStreet161:layout155,true);
  sheltered155=street!=null&&(verifiedSun161||layout155==BaseStreet161&&permanent155==BaseSun161);
  Summary+=$" L7match={matched161} L7pvs={l7Rebased} L7sun={verifiedSun161} streetLayout={layout155:x16} sunLayout={permanent155:x16}";
  int bindings=0;
  foreach(ref var item in items.AsSpan()){
   item.streetId=item.gate?-1:street?.Bind(item.c,item.h)??-1;
   if(item.streetId>=0)bindings++;
  }
  Summary+=" street="+bindings+" roof155="+(street?.HasRoof==true)+" internalStairs155="+sheltered155;
  try{Join145(root);}catch(Exception e){Release145();Debug.LogWarning("P145 keeping prop shadows "+e);}
  CollectColour();
  depth145?.Register148(clip148);
  foreach(var group in groups145)clip148.Add(group.renderer,true);
  int dedicated=clip148.Count;
  for(int k=0;k<items.Length;k++){
   ref readonly var item=ref items[k];
   if(item.group145==null&&!item.detail&&(item.fixed145||item.crown)&&item.shadows!=ShadowCastingMode.Off)
    clip148.AddSource(item.renderer,item.c,item.h,k);
  }
  Clipped148=0;Tested148=clip148.Count;
  Summary+=" streetDepth="+clip148.BindStreet(street);
  if(street!=null)Setup151(sunFaces);
  raw151.Clear();raw151.TrimExcess();
#if PASSAGE_SURVEY
  Survey150();
#endif
  Summary+=" depthGroups148="+dedicated+" soloCasters="+(Tested148-dedicated);
  Camera.onPreCull+=(beforeCull??=(Camera.CameraCallback)Before);
  Camera.onPostRender+=(afterCull??=(Camera.CameraCallback)RestoreSun);
 }
 // Omit an invisible object's depth draw only if its inflated box lies
 // entirely downstream of a fixed two-sided caster. Keep local light volumes.
 void Parallel102(List<Face> casters,GameObject root){
  var sun=FixedSky100.Direction;
  foreach(var f in casters){
   float dot=Vector3.Dot(f.n,sun),d=Mathf.Abs(dot);
   if(d<.12f)continue;
   var away=dot<0?f.n:-f.n;
   Mark102(new Boundary(away,f.c),f.a.Parallel(sun,away,d),f.b.Parallel(sun,away,d),
    f.d.Parallel(sun,away,d),f.quad,f.quad?f.e.Parallel(sun,away,d):default(Boundary),true);
  }
  int count=0;
  var local=Array.FindAll((Light[])root.GetComponentsInChildren<Light>(true),
    l=>l.type!=LightType.Directional&&l.shadows!=LightShadows.None);
  for(int j=0;j<items.Length;j++){
   ref var it=ref items[j];
   if(it.gate){it.roof145=result[j];continue;}
   if(!result[j]||it.shadows==ShadowCastingMode.Off)continue;
   it.roof145=it.fixed145;
   bool keep=false;var box=new Bounds(it.c,it.h*2);
   foreach(var l in local)if(box.SqrDistance(l.transform.position)<l.range*l.range){keep=true;break;}
   if(!keep&&!it.fixed145){it.covered=true;count++;}
  }
  Summary="eligible="+items.Length+" faces="+casters.Count+" covered="+count+" local="+local.Length;
  Summary+=" fixed145="+Array.FindAll(items,x=>x.fixed145).Length+" roof145="+Array.FindAll(items,x=>x.roof145).Length;
 }
#pragma warning disable CS0618
 // Build the list after the district lamp controller. Include lights from
 // equipment and other mods. A light with unknown angular coverage uses a sphere.
 void Lights145(LightType type,int layer=0){
  foreach(var light in Light.GetLights(type,layer)){
   if(!light||!light.isActiveAndEnabled||light.shadows==LightShadows.None)continue;
   if(layer!=0&&(light.cullingMask&1)!=0)continue;
   current145.Add(new ShadowSource146(light));
  }
 }
 readonly ShadowHits146 propHits146=new ShadowHits146();
 bool Update145(){
  bool found=false;
  daylight=null;
  foreach(var light in Light.GetLights(LightType.Directional,0)){
   if(!light||!light.isActiveAndEnabled||light.shadows==LightShadows.None)continue;
   if((light.cullingMask&(1<<11))==0||light.shadowNormalBias!=0||(light.transform.forward+FixedSky100.Direction).sqrMagnitude>1e-10f){
    found=false;break;
   }
   daylight=found?null:light;
   found=true;
  }
  if(found)foreach(var light in Light.GetLights(LightType.Directional,11)){
   if(light&&light.isActiveAndEnabled&&light.shadows!=LightShadows.None&&(light.cullingMask&1)==0){
    found=false;break;
   }
  }
  if(!found){bool old=active145;active145=false;return old;}
  current145.Clear();Lights145(LightType.Point);Lights145(LightType.Spot);
  Lights145(LightType.Point,11);Lights145(LightType.Spot,11);
  bool changed=!active145||current145.Count!=previous145.Count;
  for(int k=0;!changed&&k<current145.Count;k++)
   changed=!current145[k].Same(previous145[k]);
  if(!changed)return false;
  active145=true;
  previous145.Clear();previous145.AddRange(current145);
  Array.Clear(lit145,0,lit145.Length);
  foreach(var l in current145){
   if(!propHits146.Find(l,out var hits)){
    for(int i=0;i<cursor;){
     ref var node=ref tree[i];
     if(!l.Reaches(node.c,node.h)){i=node.end;continue;}
     if(node.end==i+1)hits.Add(node.leaf);
     i++;
    }
   }
   foreach(int i in hits)lit145[i]=true;
  }
  return true;
 }
#pragma warning restore CS0618
 void Compute(Vector3 eye,float near,float margin){
  // Worker operates strictly on the copied geometry. No engine objects.
  var started=System.Diagnostics.Stopwatch.GetTimestamp();
  Array.Clear(result,0,result.Length);
  Array.Clear(next145,0,next145.Length);
  Array.Clear(octants,0,octants.Length);
  Array.Clear(tiles,0,tiles.Length);
  Array.Clear(complete,0,cursor);
  int count=0;
  // The six-sided depth pass handles full panels in motion. Keep the
  // expensive narrow-triangle ranking for the stationary refinement.
  int maxFaces=margin<Travel?faces.Length:broad154;
  for(int j=0;j<maxFaces;j++){
   ref var f=ref faces[j];
   float x=f.c.x-eye.x,y=f.c.y-eye.y,z=f.c.z-eye.z;
   float d=Math.Abs(f.n.x*x+f.n.y*y+f.n.z*z);
   if(d<near+margin+.12f)continue;
   float dist=x*x+y*y+z*z;
   // Many very large ground slabs lie below the viewer and can only
   // occlude the basement. Keep wall openings represented in the budget.
   float score=f.area*d/(dist*(float)Math.Sqrt(dist));
   if(Math.Abs(f.n.y)>.9f)score*=.59f;
   if(score>.00016f)ranking[count++]=new Candidate{score=score,index=j};
  }
  Array.Sort(ranking,0,count);
  bool refine=margin<Travel;
  int limit=refine?SettledLimit:MovingLimit;
  for(int k=0;k<Math.Min(count,limit);k++){
   if((k&31)==0&&interrupt154)return;
   ref var f=ref faces[ranking[k].index];
   float dist=Distance(f.n,f.c,eye);
   var away=dist>0?f.n:Scaled(f.n,-1);
   var depth=new Boundary(away,f.c);dist=Math.Abs(dist);
   var p=f.a.Plane(eye,away,dist,margin);var q=f.b.Plane(eye,away,dist,margin);var s=f.d.Plane(eye,away,dist,margin);
   var extra=f.quad?f.e.Plane(eye,away,dist,margin):default(Boundary);
   Mark102(depth,p,q,s,f.quad,extra,refine||k<limit/2,refine&&k<1280);
  }
  Refine151(eye,near,margin);
  // Test stair openings only for targets the depth pass could not reject.
  BetweenFloors(eye,near,margin);
  backgroundMs=(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency;
 }
 // Refine only intersecting, unresolved leaves. Accumulate exact coverage of
 // 4 x 4 x 4 pieces, never sample the centre as a proxy for a whole piece.
 void Refine(ref Node box,Boundary depth,Boundary p,Boundary q,Boundary s,bool quad,Boundary extra){
  int index=box.leaf;
  if(result[index])return;
  var h=Scaled(box.h,.5f);
  ulong bits=tiles[index];
  for(int j=0;j<8;j++){
   int shift=8*j;
   if((byte)(bits>>shift)==255)continue;
   if((octants[index]&(1<<j))!=0){bits|=255UL<<shift;continue;}
   var c=box.c;
   c.x+=(j&1)!=0?h.x:-h.x;c.y+=(j&2)!=0?h.y:-h.y;c.z+=(j&4)!=0?h.z:-h.z;
   var tile=new Node{c=c,h=h};
   int mask=depth.Octants(ref tile);
   if(mask==0||(mask&=p.Octants(ref tile))==0||(mask&=q.Octants(ref tile))==0||(mask&=s.Octants(ref tile))==0)continue;
   if(quad)mask&=extra.Octants(ref tile);
   bits|=(ulong)(byte)mask<<shift;
  }
  tiles[index]=bits;
  if(bits==ulong.MaxValue)result[index]=true;
 }
 void Mark102(Boundary depth,Boundary p,Boundary q,Boundary s,bool quad,Boundary extra,bool split=false,bool refine=false){
   for(int i=0;i<cursor;){
    ref var node=ref tree[i];
    // Occluders form a union for ONE eye position. Once the entire
    // subtree is marked, no later face can change any of its leaves.
    if(complete[i]){i=node.end;continue;}
    int v=depth.Side(ref node);
    if(v==0||(v*=p.Side(ref node))==0||(v*=q.Side(ref node))==0||(v*=s.Side(ref node))==0){i=node.end;continue;}
    if(quad && (v*=extra.Side(ref node))==0){i=node.end;continue;}
    if(v==(quad?32:16)){
     int stop=node.leaf+(node.end-i+1)/2;
     for(int j=node.leaf;j<stop;j++){
      result[j]=true;
      ref readonly var obj=ref items[j];
      if((!obj.fixed145&&!obj.gate)||obj.roof145||next145[j])continue;
      // Include the deepest playable receiver plus clearance under the slab.
      var c=obj.c;var h=obj.h;
      var travel=Scaled(cast145,Math.Max(0,c.y+h.y+5f));
      next145[j]=depth.Swept(c,h,travel)&&p.Swept(c,h,travel)&&q.Swept(c,h,travel)
       &&s.Swept(c,h,travel)&&(!quad||extra.Swept(c,h,travel));
     }
     complete[i]=true;
     for(int up=parent[i];up>=0;up=parent[up]){
      int left=up+1,right=tree[left].end;
      if(!complete[left]||!complete[right])break;
      complete[up]=true;
     }
     i=node.end;
    }else{
     if(split&&node.end==i+1){
      int mask=depth.Octants(ref node)&p.Octants(ref node)&q.Octants(ref node)&s.Octants(ref node);
      if(mask!=0){
       if(quad)mask&=extra.Octants(ref node);
       octants[node.leaf]|=(byte)mask;
       if(octants[node.leaf]==255)result[node.leaf]=true;
      }
      if(refine&&octants[node.leaf]!=0)Refine(ref node,depth,p,q,s,quad,extra);
     }
     i++;
    }
   }
 }
 void Apply(bool refreshSurface=false){
  int saved145=0;
  foreach(var group in groups145)group.wanted=false;
  SurfaceHidden=SurfaceCut=0;
  Hidden=Blocked=VisibleSetHidden=AddedHidden=CutCasters=0;
  for(int i=0;i<items.Length;i++){
   ref var item=ref items[i];
   if(item.gate)continue;
   bool trusted=CanUse161(item.l7Side);
   bool obscured=trusted&&streetCell>=0&&street.Hidden(streetCell,item.streetId);
   if(item.spill!=null){item.spill.hidden=valid&&(hidden[i]||obscured);continue;}
   bool baked=trusted&&Cell>=0&&cells.Hidden(Cell,item.cellId);
   if(baked){VisibleSetHidden++;if(!hidden[i])AddedHidden++;}
   if(refreshSurface&&item.surface.surface)below.Test(ref item.surface,item.c,item.h);
   bool hide=hidden[i]||baked||obscured||item.surface.hidden;
   if(item.surface.hidden&&!hidden[i]&&!baked)SurfaceHidden++;
   bool cut=(item.band&shadowMask)!=0&&(shadowMask!=ShadowCells131.Third||hide);
   if(!cut&&active145&&item.fixed145&&!lit145[i]&&(item.roof145||(hidden[i]&&swept145[i]))){
    cut=true;saved145++;
   }
   if(!cut&&item.surface.cut&&item.shadows!=ShadowCastingMode.Off){
    cut=true;
    if(!(hide&&item.covered))SurfaceCut++;
   }
   if(item.group145!=null&&!cut&&!(hide&&item.covered))item.group145.wanted=true;
   bool block=item.rear||hide&&(item.group145!=null||item.shadows==ShadowCastingMode.Off||item.covered||cut);
   if(hide)Hidden++;
   if(block)Blocked++;
   if(cut&&!(hide&&item.covered))CutCasters++;
   // Props122 checks all pieces at raid readiness. Audit newly exposed
   // pieces without polling every visible renderer on every mask update.
   bool wasBlocked=item.rear||item.hidden&&(item.group145!=null||item.shadows==ShadowCastingMode.Off||item.covered||item.cut);
   if(!wasBlocked&&item.detail&&!hide&&(item.hidden||!checked153)&&item.renderer&&!item.renderer.enabled){
    item.renderer.enabled=true;
    if(!item.hidden&&reconciled.Add(item.renderer))
      item.renderer.GetComponentInParent<Props122>()?.Report?.Invoke("P122 reactivated "+item.renderer.transform.parent.name);
   }
   if((hide==item.hidden&&cut==item.cut)||!item.renderer)continue;
   // Only restore an enabled flag that this controller owned.
   if(block&&!wasBlocked)item.renderer.enabled=false;
   if(item.group145==null&&item.shadows!=ShadowCastingMode.Off){
    var mode=block?item.shadows:hide?ShadowCastingMode.ShadowsOnly:cut?ShadowCastingMode.Off:item.shadows;
    var old=wasBlocked?item.shadows:item.hidden?ShadowCastingMode.ShadowsOnly:item.cut?ShadowCastingMode.Off:item.shadows;
    if(mode!=old)item.renderer.shadowCastingMode=mode;
   }
   if(!block&&wasBlocked)item.renderer.enabled=true;
   item.hidden=hide;item.cut=cut;
  }
  checked153=true;
  foreach(var group in groups145)if(group.enabled!=group.wanted&&group.renderer){
   group.enabled=group.wanted;
   group.renderer.enabled=group.wanted;
  }
  if(active145&&valid&&!reported145){reported145=true;Debug.Log($"P145 active lights={current145.Count} saved={saved145}");}
 }
 bool checked153;
 readonly HashSet<MeshRenderer> reconciled=new HashSet<MeshRenderer>();
 void Clear(){
  RearOff();
  clip148.Reset();Publish151(false);movingView151=null;motion155.Reset();Clipped148=0;
  if(!valid&&Cell<0&&streetCell<0&&shadowMask==0&&Hidden==0&&CutCasters==0&&!below.Active&&!active145)return;
  active145=false;
  bool restore=below.Active;
  if(filtered145){depth145?.Solar145(false,null);filtered145=false;}
  below.Reset();
  Cell=-1;streetCell=-1;shadowMask=0;
  Array.Clear(hidden,0,hidden.Length);Apply(restore);valid=false;
 }
 float lastNear;
 // The worker is single-flight. Never change its proof distance in flight.
 // A single map-local worker owns the depth scratch. Pool congestion in a
 // busy raid must not queue a fresh job behind unrelated server work.
 // The main thread never waits for a solve. Publish only a whole result.
 void Work(){
  while(true){
   lock(request155){
    while(!wake155&&!stop155)Monitor.Wait(request155);
    if(stop155)return;
    wake155=false;
   }
   try{Compute(pendingEye,pendingNear,pendingTravel+Padding);}
   catch(Exception e){fault155=e;published155=true;return;}
   published155=true;
  }
 }
 void Schedule155(){
  worker155??=new Thread(Work){IsBackground=true,Name="Passage visibility"};
  published155=false;
  pending=true;
  if(!worker155.IsAlive)worker155.Start();
  lock(request155){
   wake155=true;
   Monitor.Pulse(request155);
  }
 }
 Camera.CameraCallback beforeCull;
 // Both raid views use the same direction-independent occlusion proof. A scope
 // renders from its lens, not from Camera.main. Test the actual eye on each
 // draw and solve for the neighbourhood of BOTH eyes while ADS is active.
 int opticFrame164=-10;
 Vector3 opticOffset164;
 float opticNear164;
 internal static bool Optic164(Camera cam){
  return cam && cam.cameraType==CameraType.Game && !cam.orthographic && !cam.stereoEnabled
   && cam.targetTexture && (cam.cullingMask&((1<<11)|1))!=0
   && cam.name.StartsWith("GameplayCameraOptic",StringComparison.Ordinal)
   && Camera.main && !Camera.main.stereoEnabled
   && (cam.transform.position-Camera.main.transform.position).sqrMagnitude<.64f
   && Vector3.Dot(cam.transform.forward,Camera.main.transform.forward)>.94f;
 }
 void Before(Camera cam){
  RestoreSun(null);
  if(failed||!cam)return;
  try{
   if(Bypass||!PassageClimate.Ready93){Clear();return;}
   var pos=cam.transform.position;
   bool haveMask=Cell>=0||streetCell>=0||shadowMask!=0;
   var main164=Camera.main;
   bool optic164=cam!=main164&&Optic164(cam);
   if(cam.cameraType!=CameraType.Game||cam.orthographic||(cam!=main164&&!optic164)){
    if((cam.cullingMask&((1<<11)|1))!=0)RearOff();
   if((valid||haveMask||active145)&&(cam.cullingMask&((1<<11)|1))!=0&&(active145||cam.orthographic||streetCell>=0||
       (valid&&(cam.nearClipPlane>lastNear||!Within156(pos-last,lastTravel)))||
       (haveMask&&((l7Rebased&&L7Side(pos,Vector3.one*.045f)!=l7Eye)||cells.Find(pos,cam.nearClipPlane)!=Cell||ShadowCells131.Mask(pos)!=shadowMask||below.Moved(pos)))))Clear();
    return;
   }
   GroupOpaque(cam);
   Corridor153(cam,pos);
   if(optic164){
    opticFrame164=Time.frameCount;
    opticOffset164=pos-main164.transform.position;
    opticNear164=cam.nearClipPlane;
   }
   bool pair164=Time.frameCount-opticFrame164<=1;
   var center164=pair164?main164.transform.position+opticOffset164*.5f:pos;
   float near=pair164?Mathf.Max(main164.nearClipPlane,opticNear164):cam.nearClipPlane;
   int grid=cells!=null&&(UseCells||UseShadowCut)?cells.Find(pos,near):-1;
   int next=UseCells?grid:-1;
   byte shade=UseShadowCut&&grid>=0?ShadowCells131.Mask(pos):(byte)0;
   bool deep=UseShadowCut&&grid>=0&&!cam.stereoEnabled&&Subgrade132.Sheltered(pos);
   bool surfaceChanged=below.Select(pos,deep&&SurfaceVisual,deep&&SurfaceDepth);
   int fine=grid>=0&&UseCells&&!cam.stereoEnabled&&street!=null?street.Find(pos,near):-1;
   byte side=l7Rebased?L7Side(pos,Vector3.one*.045f):(byte)0;
   bool dirty=next!=Cell||shadowMask!=shade||streetCell!=fine||side!=l7Eye;
   bool changed161=side!=l7Eye;l7Eye=side;
   bool lampsChanged=Update145();
   bool solar145=active145&&!deep;
   if(filtered145!=solar145||solar145&&lampsChanged){
    filtered145=solar145;depth145?.Solar145(solar145,previous145);
   }
#if PASSAGE_BAKE145
   if(Time.frameCount>=nextSample146){
    nextSample146=Time.frameCount+105;
    stats146.LogInfo($"Budget146 f={Time.frameCount} eye={pos} active={active145} local={current145.Count} removed={depth145?.Count146()}");
   }
#endif
   if(dirty){
    if(next>=0)cells.Select(next);
    if(fine>=0)street.Select(fine);
    streetCell=fine;
    Cell=next;shadowMask=shade;
   }
   // Refine after settling, not while crossing a cell. On departure ask for
   // a normal moving view immediately, even before the next refresh.
   double now=Time.realtimeSinceStartupAsDouble;
   // Predict the centre, never visibility. The same neighbourhood check
   // below rejects the result after a sudden reverse, teleport or near-clip change.
   var delta154=center164-motionAnchor;
   if(delta154.sqrMagnitude>.0016f){
     // Predict only horizontal travel. The sprint bob reverses every step.
    var elapsed=now-movedAt;
    advect154=elapsed>0&&elapsed<.10&&delta154.sqrMagnitude<.25f
      ?Vector3.ClampMagnitude(new Vector3(delta154.x,0f,delta154.z)*(float)(.052/elapsed),.26f):Vector3.zero;
    if(pending&&pendingTravel==StillTravel&&(pos-pendingEye).sqrMagnitude>=StillTravel*StillTravel)interrupt154=true;
    motionAnchor=center164;movedAt=now;
   }
   bool refine=!pair164&&now-movedAt>.30;
   if(pending&&published155){
    pending=false;
    if(fault155!=null)throw fault155;
    if(!interrupt154&&(pendingTravel==Travel||refine)&&near<=pendingNear&&
       Within156(pendingEye-pos,pendingTravel)){
     Array.Copy(result,hidden,hidden.Length);
     Array.Copy(next145,swept145,next145.Length);
     Publish151(ready151);SaveMotion151(main164);
     lastTravel=pendingTravel;
     last=pendingEye;lastNear=pendingNear;eyeCamera=main164;valid=true;
     WorkerMs=backgroundMs;dirty=true;
    }
   }
   // Retire only the precise overlay on movement. The whole-cell mask is
   // already valid at the new viewpoint, even before the worker completes.
   if(valid&&(main164!=eyeCamera||near>lastNear||!Within156(pos-last,lastTravel))){
    Publish151(false);
    valid=Resume151(main164,pos,near);
    if(!valid)Array.Clear(hidden,0,hidden.Length);
    dirty=true;
   }
   if(dirty||surfaceChanged||lampsChanged){
    double start=Time.realtimeSinceStartupAsDouble;
    Apply(surfaceChanged);LastMs=(Time.realtimeSinceStartupAsDouble-start)*1000;Updates++;
   }
   if(active145&&UseShadowCut&&!cam.stereoEnabled)
    clip148.Update(cam,pos,lampsChanged||changed161,previous145,streetCell,this,dirty||surfaceChanged);
   else {RearOff();clip148.Reset();}
   Clipped148=clip148.Clipped;
   // Geometry hiding near a stair needs the wider motion allowance.
   // The sunlight test uses the current camera and its own shaft guard.
   if(deep||(sheltered155&&grid>=0&&UseShadowCut&&!cam.stereoEnabled&&
       pos.y<=-.74f&&pos.y>=-2.85f&&!ShadowCells131.Shaft(pos,.85f,.85f)))IndoorSun(cam);
   float travel=refine?StillTravel:Travel;
   // Measure travel since the request, not the predicted centre. Waiting
   // to pass that centre can leave too little time to finish a new mask.
   // Steady travel has room for fewer jobs. On an unexpected reversal
   // start earlier as the eye approaches the edge of the current proof.
   bool refresh=refine?(pos-last).sqrMagnitude>.0324f:
    (center164-requested154).sqrMagnitude>.0576f||(center164-last).sqrMagnitude>.0961f||Math.Abs(center164.y-last.y)>.118f;
   if(!pending&&(!valid||lastTravel!=travel||refresh)){
    requested154=center164;
    pendingTravel=travel;
    interrupt154=false;
    pendingEye=center164+(!refine&&!pair164&&now-movedAt<.07?advect154:Vector3.zero);
    pendingNear=near;Schedule155();
   }
  }catch(Exception ex){RestoreSun(null);failed=true;Clear();Debug.LogWarning("P97 culling disabled "+ex);}
 }
 public void Dispose(){
  interrupt154=true;
  lock(request155){
   stop155=true;
   Monitor.Pulse(request155);
  }
  if(beforeCull!=null)Camera.onPreCull-=beforeCull;
  if(afterCull!=null)Camera.onPostRender-=afterCull;
  RestoreSun(null);Clear();Release145();cells?.Dispose();street?.Dispose();eyeCamera=null;
 }
}

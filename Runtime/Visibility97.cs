using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using EFT.Interactive;

// Visibility for runtime additions and additive levels where the client may
// ignore the scene PVS. No sampling rays, distance cut-off or camera readback.
internal sealed partial class Visibility97 : IDisposable {
 const float Travel=.42f,StillTravel=.075f,Padding=.02f;
 const int MovingLimit=1560,SettledLimit=3400;
 internal static bool Bypass;
 internal static bool UseCells=true,UseShadowCut=true;
 internal static int Cell=-1,VisibleSetHidden,AddedHidden,CutCasters;
 internal static int Clipped148,Tested148;
 readonly ShadowClip148 clip148=new ShadowClip148();
 internal static bool SurfaceVisual=true,SurfaceDepth=true;
 internal static int SurfaceHidden,SurfaceCut;
 readonly Subgrade132 below=new Subgrade132();
 readonly Cells131 cells;
 byte shadowMask;
 internal static int Hidden,Blocked,Updates;
 internal string Summary{get;private set;}
 internal static double LastMs,WorkerMs;
 struct Item {
  public MeshRenderer renderer;
  public ShadowCastingMode shadows;
  public Vector3 c,h;
  public bool hidden,covered,detail,cut;
  public bool fixed145,roof145,gate,crown,downstairs;
  public District93.Spill spill;
  public DepthGroup145 group145;
  public int cellId;
  public byte band;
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
 Task pending;
 Vector3 pendingEye;
 float pendingNear;
 float pendingTravel,lastTravel;
 Vector3 motionAnchor;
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
 static void Extract(MeshRenderer r,Mesh mesh,List<Face> broad,List<Face> trim){
  if(!mesh.isReadable||mesh.subMeshCount!=1||r.isPartOfStaticBatch)return;
  var verts=mesh.vertices;var inds=mesh.triangles;
  var world=r.localToWorldMatrix;
  for(int j=0;j<verts.Length;j++)verts[j]=world.MultiplyPoint3x4(verts[j]);
  var main=new Dictionary<(Vector3 centre,Vector3 start), (int index,Vector3 end,Vector3 other)>();
  var narrow=new Dictionary<(Vector3 centre,Vector3 start), (int index,Vector3 end,Vector3 other)>();
  for(int j=0;j+2<inds.Length;j+=3){
   var a=verts[inds[j]];var b=verts[inds[j+1]];var d=verts[inds[j+2]];
   var n=Vector3.Cross(b-a,d-a);float size=n.magnitude;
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
 static ulong LayoutHash(Face[] surface){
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
 readonly StaticShadows101 depth145;
 bool filtered145;
 internal bool Covers(Camera cam,Vector3 position)=>!failed&&!Bypass&&valid&&cam==eyeCamera&&
  cam.nearClipPlane<=lastNear&&(position-last).sqrMagnitude<=lastTravel*lastTravel;
 public Visibility97(GameObject root,HashSet<MeshRenderer> fixedCasters,StaticShadows101 depth145=null,District93 district=null) {
  this.depth145=depth145;
  SurfaceHidden=SurfaceCut=0;SurfaceVisual=SurfaceDepth=true;
  Cell=-1;VisibleSetHidden=AddedHidden=CutCasters=0;UseCells=UseShadowCut=true;
  Bypass=false;Hidden=Blocked=Updates=0;LastMs=0;
  var entries=new List<Item>();var solids=new List<Face>();var sunFaces=new List<Face>();
  var trim=new List<Face>();
  var trimSun=new List<Face>();
  int crowns=0,spans=0,wood=0,wet=0;
  var detailed=root.GetComponent<Props122>()?.Details();
  var skip=new Bounds(new Vector3(14.68f,1.52f,-10.77f),new Vector3(.5f,.95f,1.96f));
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
   if(!r.enabled||r.forceRenderingOff||r.gameObject.layer==22||
      !r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh||!r.sharedMaterial||
      r.GetComponentInParent<Door>()||r.GetComponentInParent<Animator>()||r.GetComponentInParent<LODGroup>())continue;
   var mat=r.sharedMaterial;
#if !PASSAGE_CAPTURE
   // The map's floor stains use Unity Standard transparency, so they
   // weren't in the shader-filtered bake. Every stain is fixed to a floor.
   if(mat.shader&&mat.shader.name=="Standard"&&mat.name=="wet"&&
      (r.name=="stain"||r.name=="trace")&&r.shadowCastingMode==ShadowCastingMode.Off&&
      !r.GetComponentInParent<Rigidbody>()&&!r.GetComponentInParent<WorldInteractiveObject>()){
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
    int start=solids.Count,firstSmall=trim.Count;
    Extract(r,f.sharedMesh,solids,trim);
    if(fixedCasters!=null&&fixedCasters.Contains(r)&&((-36176105 & (1<<r.gameObject.layer))!=0)){
     for(int j=start;j<solids.Count;j++)sunFaces.Add(solids[j]);
     for(int j=firstSmall;j<trim.Count;j++)trimSun.Add(trim[j]);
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
    if(!rigid || r.GetComponentInParent<Rigidbody>())continue;
   }
   bool fixed145=r.gameObject.layer==0&&r.shadowCastingMode!=ShadowCastingMode.Off&&
     !r.GetComponentInParent<Rigidbody>()&&!r.GetComponentInParent<WorldInteractiveObject>();
   entries.Add(new Item{renderer=r,c=b.center,h=b.extents+Vector3.one*.045f,shadows=r.shadowCastingMode,fixed145=fixed145,detail=detailed!=null&&detailed.Contains(r)});
  }
  faces=solids.ToArray();
  int lamps=0;
#if !PASSAGE_CAPTURE
  if(district!=null)foreach(var spill in district.Spills()){
   entries.Add(new Item{c=spill.c,h=spill.h,spill=spill,cellId=-1});lamps++;
  }
  if(LayoutHash(faces)==0x8e374143bd8c86f1UL)Gates(entries);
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
  Parallel102(sunFaces,root);
#if PASSAGE_CAPTURE
  Survey();
#endif
  cells=Cells131.Load(LayoutHash(faces));
  int mapped=0;
  if(cells!=null){
   for(int i=0;i<items.Length;i++){
    ref var it=ref items[i];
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
  Summary+=" pvs="+mapped+"/"+(items.Length-crowns-wood-gates.Count-spans-lamps-wet)+" layout="+LayoutHash(faces).ToString("x16")+" crowns="+crowns+" gates="+gates.Count+" spans="+spans+" lamps="+lamps+" stems="+wood+" wet="+wet;
  Debug.Log("P97_VISIBLE eligible="+items.Length+" faces="+faces.Length+" quads="+Array.FindAll(faces,f=>f.quad).Length);
  MoreFaces(solids,trim);
  solids.AddRange(trim);
  faces=solids.ToArray();ranking=new Candidate[faces.Length];
  Summary+=" narrow="+trim.Count;
  try{Join145(root);}catch(Exception e){Release145();Debug.LogWarning("P145 keeping prop shadows "+e);}
  depth145?.Register148(clip148);
  foreach(var group in groups145)clip148.Add(group.renderer,true);
  int dedicated=clip148.Count;
  foreach(ref readonly var item in items.AsSpan()){
   if(item.group145==null&&!item.detail&&(item.fixed145||item.crown)&&item.shadows!=ShadowCastingMode.Off)
    clip148.AddSource(item.renderer,item.c,item.h);
  }
  Clipped148=0;Tested148=clip148.Count;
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
  for(int j=0;j<faces.Length;j++){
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
   ref var f=ref faces[ranking[k].index];
   float dist=Distance(f.n,f.c,eye);
   var away=dist>0?f.n:Scaled(f.n,-1);
   var depth=new Boundary(away,f.c);dist=Math.Abs(dist);
   var p=f.a.Plane(eye,away,dist,margin);var q=f.b.Plane(eye,away,dist,margin);var s=f.d.Plane(eye,away,dist,margin);
   var extra=f.quad?f.e.Plane(eye,away,dist,margin):default(Boundary);
   Mark102(depth,p,q,s,f.quad,extra,refine||k<limit/2,refine&&k<1280);
  }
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
   if(item.spill!=null){item.spill.hidden=valid&&hidden[i];continue;}
   bool baked=Cell>=0&&cells.Hidden(Cell,item.cellId);
   if(baked){VisibleSetHidden++;if(!hidden[i])AddedHidden++;}
   if(refreshSurface&&item.surface.surface)below.Test(ref item.surface,item.c,item.h);
   bool hide=hidden[i]||baked||item.surface.hidden;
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
   bool block=hide&&(item.group145!=null||item.shadows==ShadowCastingMode.Off||item.covered||cut);
   if(hide)Hidden++;
   if(block)Blocked++;
   if(cut&&!(hide&&item.covered))CutCasters++;
   if(item.detail&&!hide&&item.renderer&&!item.renderer.enabled){
    item.renderer.enabled=true;
    if(!item.hidden&&reconciled.Add(item.renderer))
      item.renderer.GetComponentInParent<Props122>()?.Report?.Invoke("P122 reactivated "+item.renderer.transform.parent.name);
   }
   if((hide==item.hidden&&cut==item.cut)||!item.renderer)continue;
   // Only restore an enabled flag that this controller owned.
   bool wasBlocked=item.hidden&&(item.group145!=null||item.shadows==ShadowCastingMode.Off||item.covered||item.cut);
   if(block&&!wasBlocked)item.renderer.enabled=false;
   if(item.group145==null&&item.shadows!=ShadowCastingMode.Off){
    var mode=block?item.shadows:hide?ShadowCastingMode.ShadowsOnly:cut?ShadowCastingMode.Off:item.shadows;
    var old=wasBlocked?item.shadows:item.hidden?ShadowCastingMode.ShadowsOnly:item.cut?ShadowCastingMode.Off:item.shadows;
    if(mode!=old)item.renderer.shadowCastingMode=mode;
   }
   if(!block&&wasBlocked)item.renderer.enabled=true;
   item.hidden=hide;item.cut=cut;
  }
  foreach(var group in groups145)if(group.enabled!=group.wanted&&group.renderer){
   group.enabled=group.wanted;
   group.renderer.enabled=group.wanted;
  }
  if(active145&&valid&&!reported145){reported145=true;Debug.Log($"P145 active lights={current145.Count} saved={saved145}");}
 }
 readonly HashSet<MeshRenderer> reconciled=new HashSet<MeshRenderer>();
 void Clear(){
  clip148.Reset();Clipped148=0;
  if(!valid&&Cell<0&&shadowMask==0&&Hidden==0&&CutCasters==0&&!below.Active&&!active145)return;
  active145=false;
  bool restore=below.Active;
  if(filtered145){depth145?.Solar145(false,null);filtered145=false;}
  below.Reset();
  Cell=-1;shadowMask=0;
  Array.Clear(hidden,0,hidden.Length);Apply(restore);valid=false;
 }
 float lastNear;
 // The worker is single-flight. Never change its proof distance in flight.
 void Work(){Compute(pendingEye,pendingNear,pendingTravel+Padding);}
 Camera.CameraCallback beforeCull;
 void Before(Camera cam){
  RestoreSun(null);
  if(failed||!cam)return;
  try{
   if(Bypass||!PassageClimate.Ready93){Clear();return;}
   var pos=cam.transform.position;
   bool haveMask=Cell>=0||shadowMask!=0;
   if(cam.cameraType!=CameraType.Game||cam.orthographic||cam!=Camera.main){
   if((valid||haveMask||active145)&&(cam.cullingMask&((1<<11)|1))!=0&&(active145||cam.orthographic||
       (valid&&(cam.nearClipPlane>lastNear||(pos-last).sqrMagnitude>lastTravel*lastTravel))||
       (haveMask&&(cells.Find(pos,cam.nearClipPlane)!=Cell||ShadowCells131.Mask(pos)!=shadowMask||below.Moved(pos)))))Clear();
    return;
   }
   GroupOpaque(cam);
   float near=cam.nearClipPlane;
   int grid=cells!=null&&(UseCells||UseShadowCut)?cells.Find(pos,near):-1;
   int next=UseCells?grid:-1;
   byte shade=UseShadowCut&&grid>=0?ShadowCells131.Mask(pos):(byte)0;
   bool deep=UseShadowCut&&grid>=0&&!cam.stereoEnabled&&Subgrade132.Sheltered(pos);
   bool surfaceChanged=below.Select(pos,deep&&SurfaceVisual,deep&&SurfaceDepth);
   bool dirty=next!=Cell||shadowMask!=shade;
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
    Cell=next;shadowMask=shade;
   }
   // Refine after settling, not while crossing a cell. On departure ask for
   // a normal moving view immediately, even before the usual 18 cm refresh.
   double now=Time.realtimeSinceStartupAsDouble;
   if((pos-motionAnchor).sqrMagnitude>.0016f){motionAnchor=pos;movedAt=now;}
   bool refine=now-movedAt>.30;
   if(pending!=null&&pending.IsCompleted){
    pending.GetAwaiter().GetResult();
    pending=null;
    if((pendingTravel==Travel||refine)&&near<=pendingNear&&
       (pendingEye-pos).sqrMagnitude<pendingTravel*pendingTravel){
     Array.Copy(result,hidden,hidden.Length);
     Array.Copy(next145,swept145,next145.Length);
     lastTravel=pendingTravel;
     last=pendingEye;lastNear=pendingNear;eyeCamera=cam;valid=true;
     WorkerMs=backgroundMs;dirty=true;
    }
   }
   // Retire only the precise overlay on movement. The whole-cell mask is
   // already valid at the new viewpoint, even before the worker completes.
   if(valid&&(cam!=eyeCamera||near>lastNear||(pos-last).sqrMagnitude>lastTravel*lastTravel)){
    Array.Clear(hidden,0,hidden.Length);valid=false;dirty=true;
   }
   if(dirty||surfaceChanged||lampsChanged){
    double start=Time.realtimeSinceStartupAsDouble;
    Apply(surfaceChanged);LastMs=(Time.realtimeSinceStartupAsDouble-start)*1000;Updates++;
   }
   if(active145&&UseShadowCut&&!cam.stereoEnabled)
    clip148.Update(cam,pos,lampsChanged,previous145);
   else clip148.Reset();
   Clipped148=clip148.Clipped;
   if(deep)IndoorSun(cam);
   float travel=refine?StillTravel:Travel;
   if(pending==null&&(!valid||lastTravel!=travel||(pos-last).sqrMagnitude>.0324f)){
    pendingTravel=travel;
    pendingEye=pos;pendingNear=near;pending=Task.Run(Work);
   }
  }catch(Exception ex){RestoreSun(null);failed=true;Clear();Debug.LogWarning("P97 culling disabled "+ex);}
 }
 public void Dispose(){
  if(beforeCull!=null)Camera.onPreCull-=beforeCull;
  if(afterCull!=null)Camera.onPostRender-=afterCull;
  RestoreSun(null);Clear();Release145();cells?.Dispose();eyeCamera=null;
 }
}

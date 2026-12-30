using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Only static, opaque layer-11 structure is allowed to be a blocker. A
// triangle can be omitted from the fixed-sun pass only when its three vertices
// lie strictly inside the same prism. Local lights use the complete mesh.
internal sealed partial class Sun108 {
 internal sealed class SolarDepth145 {
  // This is a geometry version stamp for cell membership, not a file name.
  const int Format=0x53443145;
  ulong layout=14695981039346656037UL;
  readonly Dictionary<(ulong key,int length),byte[]> masks=new Dictionary<(ulong,int),byte[]>();
  static ulong Mix(ulong h,int i)=>unchecked((h^(uint)i)*1099511628211UL);
  static ulong Hash(ulong h,Vector3 a){
   h=Mix(h,BitConverter.SingleToInt32Bits(a.x));
   h=Mix(h,BitConverter.SingleToInt32Bits(a.y));
   return Mix(h,BitConverter.SingleToInt32Bits(a.z));
  }
  static ulong Geometry(List<Vector3> coords,List<int> indices){
   ulong key=Mix(14695981039346656037UL,coords.Count);
   foreach(var p in coords)key=Hash(key,p);
   foreach(int i in indices)key=Mix(key,i);
   return key;
  }
  public void Seal(){
   layout=Hash(layout,Sun);
#if !PASSAGE_BAKE145
   try{
    using var raw=typeof(Sun108).Assembly.GetManifestResourceStream("Passage.Solar145");
    if(raw==null)return;
    using var z=new DeflateStream(raw,CompressionMode.Decompress);
    using var data=new BinaryReader(z);
    if(data.ReadInt32()!=Format||data.ReadUInt64()!=layout)return;
    int total=data.ReadInt32();
    if(total<1||total>8192)return;
    for(int i=0;i<total;i++){
     var key=data.ReadUInt64();int length=data.ReadInt32();
     if(length<1||length>2000000)throw new InvalidDataException();
     int size=(length+7)/8;
     var bits=data.ReadBytes(size);
     if(bits.Length!=size)throw new EndOfStreamException();
     masks.Add((key,length),bits);
    }
   }catch(Exception e){masks.Clear();Debug.LogWarning("P145 keeping full geometry: "+e.Message);}
#endif
  }
#if PASSAGE_BAKE145
  public void Export(){
   string folder=Path.Combine(BepInEx.Paths.PluginPath,"PassageReview");
   if(!Directory.Exists(folder))return;
   using var stream=new FileStream(Path.Combine(folder,"solar145.bin"),FileMode.CreateNew);
   using var z=new DeflateStream(stream,System.IO.Compression.CompressionLevel.Optimal);
   using var data=new BinaryWriter(z);
   data.Write(Format);data.Write(layout);data.Write(masks.Count);
   foreach(var row in masks){data.Write(row.Key.key);data.Write(row.Key.length);data.Write(row.Value);}
  }
  readonly Dictionary<(int x,int y),List<Face>> coverage=new Dictionary<(int,int),List<Face>>();
#endif
  public void Add(MeshRenderer r,List<Vector3> coords,List<int> indices){
   if(r.gameObject.layer!=11||r.sharedMaterial.renderQueue>2450||r.bounds.Intersects(Cut))return;
   var name=r.name;
   if(name!="wall"&&name!="floor"&&name!="roof"&&name!="skin"&&name!="soffit")return;
   for(int i=0;i<indices.Count;i+=3){
    var a=coords[indices[i]];var b=coords[indices[i+1]];var c=coords[indices[i+2]];
    var normal=Vector3.Cross(b-a,c-a);
    float projected=Vector3.Dot(Sun,normal);
    if(Math.Abs(projected)<1.4f||projected*projected<.0225f*normal.sqrMagnitude)continue;
    if(projected<0){var swap=b;b=c;c=swap;normal=-normal;}
    layout=Hash(Hash(Hash(layout,a),b),c);
#if PASSAGE_BAKE145
    var face=new Face(a,b,c,normal);
    int ax=Bin(a,U),bx=Bin(b,U),cx=Bin(c,U);
    int ay=Bin(a,V),by=Bin(b,V),cy=Bin(c,V);
    int x0=Math.Min(ax,Math.Min(bx,cx)),x1=Math.Max(ax,Math.Max(bx,cx));
    int y0=Math.Min(ay,Math.Min(by,cy)),y1=Math.Max(ay,Math.Max(by,cy));
    if(x1-x0>48||y1-y0>48)continue;
    for(int x=x0;x<=x1;x++)for(int y=y0;y<=y1;y++){
     if(!coverage.TryGetValue((x,y),out var bin))coverage[(x,y)]=bin=new List<Face>();
     bin.Add(face);
    }
#endif
   }
  }
  readonly List<int> remaining=new List<int>();
  public void Prepare(Sun108 owner,MeshFilter target,List<Vector3> vertices,List<int> triangles,List<Mesh> owned){
   if(triangles.Count<1200)return;
   remaining.Clear();
   int length=triangles.Count/3;
#if PASSAGE_BAKE145
   var bits=new byte[(length+7)/8];
   var last=default(Face);
   for(int i=0;i<triangles.Count;i+=3){
    int ia=triangles[i],ib=triangles[i+1],ic=triangles[i+2];
    var a=vertices[ia];var b=vertices[ib];var c=vertices[ic];
    int j=i/3;
    if(last.Inside(a)&&last.Inside(b)&&last.Inside(c)){bits[j>>3]|=(byte)(1<<(j&7));continue;}
    bool covered=false;
    if(coverage.TryGetValue((Bin(a,U),Bin(a,V)),out var bin)){
     foreach(var face in bin){
      if(face.Inside(a)&&face.Inside(b)&&face.Inside(c)){
       covered=true;last=face;break;
      }
     }
    }
    if(covered)bits[j>>3]|=(byte)(1<<(j&7));
    else {remaining.Add(ia);remaining.Add(ib);remaining.Add(ic);}
   }
#else
   if(masks.Count==0||!masks.TryGetValue((Geometry(vertices,triangles),length),out var bits))return;
   for(int j=0;j<length;j++){
    if((bits[j>>3]&(1<<(j&7)))!=0)continue;
    int i=j*3;remaining.Add(triangles[i]);remaining.Add(triangles[i+1]);remaining.Add(triangles[i+2]);
   }
#endif
   int count=(triangles.Count-remaining.Count)/3;
   if(count<180||count*12<triangles.Count)return;
#if PASSAGE_BAKE145
   masks[(Geometry(vertices,triangles),length)]=bits;
#endif
   var full=target.sharedMesh;
   var compact=new Mesh{name="Passage illuminated depth"};
   owned.Add(compact);
   if(remaining.Count>0){
    var map=new int[vertices.Count];var points=new List<Vector3>(vertices.Count);
    for(int i=0;i<remaining.Count;i++){
     int source=remaining[i];
     if(map[source]==0){points.Add(vertices[source]);map[source]=points.Count;}
     remaining[i]=map[source]-1;
    }
    if(points.Count>=65535)compact.indexFormat=IndexFormat.UInt32;
    compact.SetVertices(points.ToArray());compact.SetTriangles(remaining.ToArray(),0,false);
    compact.RecalculateBounds();compact.UploadMeshData(true);
   }else{
    // Empty submeshes have no effect on a camera but some renderers warn
    // when a filter has zero submeshes. Leave the full mesh bound on fallback.
    compact.subMeshCount=1;compact.bounds=full.bounds;
   }
   // Only the triangles missing from the compact mesh can affect a
   // local shadow. Their original vertices, including all overhangs,
   // give a tighter conservative test than the bounds of the whole cell.
   var removed=new Bounds();bool first=true;
   for(int j=0;j<length;j++){
    if((bits[j>>3]&(1<<(j&7)))==0)continue;
    int k=j*3;var a=vertices[triangles[k]];
    if(first){removed=new Bounds(a,Vector3.zero);first=false;}else removed.Encapsulate(a);
    removed.Encapsulate(vertices[triangles[k+1]]);removed.Encapsulate(vertices[triangles[k+2]]);
   }
   owner.solarCells145.Add(new Cell{filter=target,full=full,trimmed=compact,box=removed,saved=count});
   owner.solarCount145+=count;
  }
 }
 readonly List<Cell> solarCells145=new List<Cell>();
 int solarCount145;
#if PASSAGE_BAKE145
 internal int Count146(){
  int total=0;
  foreach(var c in solarCells145)if(c.reduced)total+=c.saved;
  return total;
 }
#endif
 readonly ShadowHits146 cellHits146=new ShadowHits146();
 bool[] lit146;
 public void Solar145(bool fixedSun,List<ShadowSource146> sources){
  if(lit146==null)lit146=new bool[solarCells145.Count];
  if(fixedSun){
   Array.Clear(lit146,0,lit146.Length);
   foreach(var light in sources){
    if(!cellHits146.Find(light,out var hits)){
     for(int i=0;i<solarCells145.Count;i++){
      var box=solarCells145[i].box;
      if(light.Reaches(box.center,box.extents))hits.Add(i);
     }
    }
    foreach(int i in hits)lit146[i]=true;
   }
  }
  for(int i=0;i<solarCells145.Count;i++){
   var cell=solarCells145[i];
   bool keep=!fixedSun||lit146[i];
   if(cell.reduced==!keep||!cell.filter)continue;
   cell.filter.sharedMesh=keep?cell.full:cell.trimmed;
   cell.reduced=!keep;
  }
 }
}

using V=System.Numerics.Vector3;
using Tri=Portals151.Tri;
using System.IO.Compression;
using System.Diagnostics;
using System.Security.Cryptography;

if(args.Length!=3)throw new ArgumentException("Expected StreetSurvey.bin Data/street.bin output.bin");
using var r=new BinaryReader(File.OpenRead(args[0]));
using var catalog=new BinaryReader(File.OpenRead(args[1]));
V Get()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
void Require(bool ok){if(!ok)throw new InvalidDataException("Mismatched layout or target ordering");}
int nf=r.ReadInt32(),n=r.ReadInt32();
ulong layout=r.ReadUInt64();
Require(catalog.ReadInt32()==0x53545232&&catalog.ReadUInt64()==layout&&catalog.ReadInt32()==144);
int count=catalog.ReadInt32();
Require(catalog.ReadInt32()==n);
var tris=new Tri[nf];
var decks=new[]{new Deck155(8.9f),new Deck155(4.2f),new Deck155(0)};
const int density=3, width=128*density;
const float height=10.4f,half=.21f,margin=.34f;
Require(Math.Sqrt(.5/(density*density)+half*half)+.02<margin);
var bake=new bool[width*width];
int Grid(float s)=>Math.Clamp((int)Math.Floor(s*density+.5f)+width/2,0,width-1);
for(int j=0;j<nf;j++){
 var t=tris[j]=new(Get(),Get(),Get());
 foreach(var d in decks)d.Add(t.A,t.B,t.C);
 if(t.A.Y!=8.9f||t.B.Y!=8.9f||t.C.Y!=8.9f)continue;
 // Expand coverage, not occlusion. Empty sectors always fall back to live tests.
 var lo=V.Min(t.A,V.Min(t.B,t.C))-new V(.45f);
 var hi=V.Max(t.A,V.Max(t.B,t.C))+new V(.45f);
 for(int z=Grid(lo.Z);z<=Grid(hi.Z);z++)for(int x=Grid(lo.X);x<=Grid(hi.X);x++)
  bake[z*width+x]=true;
}
foreach(var d in decks)d.Seal();
var targets=new (V c,V h,V delta)[count];
V Bound(){
 V v=Get();
 Require(v==new V(catalog.ReadSingle(),catalog.ReadSingle(),catalog.ReadSingle()));
 return v;
}
for(int i=0;i<n;i++){targets[i]=(Bound(),Bound(),default);r.ReadInt32();}
for(int j=0;j<n;j++){int size=r.ReadInt32();r.BaseStream.Position+=24L*size;}
var sun=Get();Require(r.ReadInt32()==count-n&&sun.Y<0);
for(int i=n;i<count;i++){
 var c=Bound();var h=Bound();r.ReadInt32();
 targets[i]=(c,h,sun*(Math.Max(0,c.Y+h.Y+6)/-sun.Y));
}
Require(r.BaseStream.Position==r.BaseStream.Length);
var panels=new List<Tri>();
var seam=new Dictionary<(V,V),int>();
foreach(var t in tris){
 V a=t.A,b=t.B,d=t.C;
 var ab=V.DistanceSquared(a,b);var ad=V.DistanceSquared(a,d);var bd=V.DistanceSquared(b,d);
 if(ad>ab&&ad>=bd)(d,b)=(b,d);
 else if(bd>ab&&bd>ad)(d,a)=(a,d);
 float area=V.Cross(b-a,d-a).Length();
 if(area<.14f||area<.09f*V.Distance(a,b))continue;
 if(a.X>b.X||a.X==b.X&&(a.Y>b.Y||a.Y==b.Y&&a.Z>b.Z))(a,b)=(b,a);
 if(seam.TryGetValue((a,b),out var ix)){
  var u=panels[ix].C;
  if(V.DistanceSquared(u+d,a+b)<1e-9f){
   panels[ix]=new(a,d,b,u,true);
   seam.Remove((a,b));continue;
  }
 }
 seam[(a,b)]=panels.Count;panels.Add(new(a,b,d));
}
var occ=Facades151.Extend(Seams151.Continuous(panels.ToArray()),tris);
int stride=(count+7)/8,done=0,total=bake.Count(x=>x);
Console.WriteLine($"starting {total} sectors, {occ.Length} blockers, {n} objects, {count-n} shadow bounds");
var pages=new byte[width*width/8][];
var timer=Stopwatch.StartNew();
using var scratch=new ThreadLocal<Portals151>(()=>new Portals151(occ){Decks=decks});
Parallel.For(0,pages.Length,new ParallelOptions{MaxDegreeOfParallelism=8},page=>{
 if(!bake.AsSpan(page*8,8).Contains(true))return;
 var screen=scratch.Value;
 byte[] data=new byte[8*stride];
 for(int j=0;j<8;j++){
  int cell=page*8+j;
  if(!bake[cell])continue;
  V eye=new((cell%width-width/2)/(float)density,height,(cell/width-width/2)/(float)density);
  screen.Build(eye,margin);
  for(int k=0;k<count;k++){
   ref readonly var t=ref targets[k];
   if(k<n?screen.Enclosed(t.c,t.h):screen.Shadow(t.c,t.h,t.delta,false))
    data[j*stride+(k>>3)]|=(byte)(1<<(k&7));
  }
  if(Interlocked.Increment(ref done)%3000==0)Console.WriteLine($"{done}/{total} in {timer.Elapsed.TotalSeconds:F1}s");
 }
 for(int j=data.Length-1;j>=stride;j--)data[j]^=data[j-stride];
 using var ms=new MemoryStream();
 using(var stream=new DeflateStream(ms,CompressionLevel.Fastest,true))stream.Write(data);
 pages[page]=ms.ToArray();
});
Require(done==total);
using var file=new BinaryWriter(File.Create(args[2]));
file.Write(0x52463135);file.Write(layout);
catalog.BaseStream.Position=0;
file.Write(SHA256.HashData(catalog.ReadBytes(24+24*count)));
file.Write(count);file.Write(density);file.Write(width);file.Write(height);file.Write(half);
file.Write(sun.X);file.Write(sun.Y);file.Write(sun.Z);
foreach(var p in pages){
 file.Write(p?.Length??0);
 if(p!=null)file.Write(p);
}
Console.WriteLine($"done {done} in {timer.Elapsed.TotalSeconds:F1}s, {file.BaseStream.Position} bytes");

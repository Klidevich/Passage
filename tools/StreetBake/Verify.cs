using V=System.Numerics.Vector3;
using System.IO.Compression;
sealed class Verify {
 struct Node {public V Min,Max; public int begin,count,next;}
 readonly List<Node> nodes=new();
 readonly Tri[] tris=Field.faces.ToArray();
 internal int Build(int start,int count){
  V lo=new(float.MaxValue),hi=new(float.MinValue);
  for(int i=start;i<start+count;i++){
   var f=tris[i];lo=V.Min(lo,V.Min(f.A,V.Min(f.B,f.C)));hi=V.Max(hi,V.Max(f.A,V.Max(f.B,f.C)));
  }
  int id=nodes.Count;
  nodes.Add(default);
  if(count>8){
   var d=hi-lo;int axis=d.X>d.Y&&d.X>d.Z?0:d.Y>d.Z?1:2;
   Array.Sort(tris,start,count,Comparer<Tri>.Create((a,b)=>(a.A+a.B+a.C)[axis].CompareTo((b.A+b.B+b.C)[axis])));
   Build(start,count/2);Build(start+count/2,count-count/2);
  }
  nodes[id]=new Node{Min=lo-new V(.0001f),Max=hi+new V(.0001f),begin=start,count=count>8?0:count,next=nodes.Count};return id;
 }
 internal float SpanToWall(V p,V q,bool first=false){
  V d=q-p,r=V.One/d;
  float stop=1;
  for(int k=0;k<nodes.Count;){
   var a=nodes[k];
   V l=(a.Min-p)*r,h=(a.Max-p)*r,m=V.Min(l,h),n=V.Max(l,h);
   if(Math.Max(0,Math.Max(m.X,Math.Max(m.Y,m.Z)))>Math.Min(1,Math.Min(n.X,Math.Min(n.Y,n.Z)))){k=a.next;continue;}
   k++;
   for(int i=a.begin;i<a.begin+a.count;i++){
    var f=tris[i];var b=f.B-f.A;var c=f.C-f.A;var norm=V.Cross(d,c);
    float det=V.Dot(b,norm);if(Math.Abs(det)<1e-10f)continue;
    var o=p-f.A;float u=V.Dot(o,norm)/det;
    if(u<-.00001f||u>1.00001f)continue;
    var h0=V.Cross(o,b);var v=V.Dot(d,h0)/det;
    if(v<-.00001f||u+v>1.00001f)continue;
    float t=V.Dot(c,h0)/det;
    if(t>0&&t<stop){
     if(!first)return t;
     stop=t;
    }
   }
  }
  return stop;
 }
 public void Chart(string directory){
  Build(0,tris.Length);
  using var f=new StreamWriter(Path.Combine(directory,"barriers.csv"));
  f.WriteLine("X;Z;Y;Z+;X+ Z+;X+;X+ Z-;Z-;X- Z-;X-;X- Z+");
  for(int z=-72;z<72;z++)for(int x=-72;x<72;x++){
   foreach(float y in new float[]{1.1f,1.65f}){
    var p=new V(x,y,z);
    f.Write($"{x};{z};{y}");
    for(int k=0;k<8;k++){
     var a=k*Math.PI*.25+1e-7;
     V d=V.Normalize(new V((float)Math.Sin(a),1e-8f,(float)Math.Cos(a)));
     float t=SpanToWall(p,p+d*180,true);
     f.Write(t<1?";"+(180*t).ToString("F2"):";");
    }
    f.WriteLine();
   }
  }
 }
 internal static void CheckLayout(BinaryReader reader){
  if(reader.ReadInt32()!=0x53545232||reader.ReadUInt64()!=Field.layout||
     reader.ReadInt32()!=144||reader.ReadInt32()!=Field.objects.Length||reader.ReadInt32()!=Field.primary)
    throw new InvalidDataException("Wrong street layout or table version.");
  V Vec()=>new V(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
  foreach(var item in Field.objects)
   if(item.C!=Vec()||item.H!=Vec())throw new InvalidDataException("Target order differs. Re-bake from this survey.");
 }
 public int Run(string file,int count){
  Build(0,tris.Length);
  using var reader=new BinaryReader(File.OpenRead(file));
  CheckLayout(reader);
  int w=144,n=Field.objects.Length,stride=(n+7)/8;
  var bits=new byte[stride*w*w];
  for(int s=0;s<bits.Length;s+=stride*8){
   using var z=new DeflateStream(new MemoryStream(reader.ReadBytes(reader.ReadInt32())),CompressionMode.Decompress);
   z.ReadExactly(bits.AsSpan(s,stride*8));
   for(int j=stride;j<stride*8;j++)bits[s+j]^=bits[s+j-stride];
  }
  var a=new Random(548+count);
  int misses=0;
  using var o=new StreamWriter(file+".misses");
  for(int k=0;k<count;k++){
   int c=a.Next(w*w),i=a.Next(n);if((bits[c*stride+i/8]&(1<<(i%8)))==0){k--;continue;}
   var t=Field.pieces[i] is {} slots?slots[a.Next(slots.Length)]:Field.objects[i];
   V p=new V(c%w-w/2+a.NextSingle()-.5f,.9f+1.24f*a.NextSingle(),c/w-w/2+a.NextSingle()-.5f);
   float Side()=>a.Next(2)==0?-1:1;
   var q=t.C+t.H*(k%2==0?new V(Side(),Side(),Side()):new V(a.NextSingle()*2-1,a.NextSingle()*2-1,a.NextSingle()*2-1));
   if(SpanToWall(p,q)>=1){
    misses++;
    o.WriteLine($"{c} {i} {p} -> {q}");
   }
  }
  Console.WriteLine($"independent rays {count} clear {misses}");
  return misses;
 }
}

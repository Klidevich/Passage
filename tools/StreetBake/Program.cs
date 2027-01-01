using V=System.Numerics.Vector3;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
record struct Target(V C,V H,int Kind);
record struct Tri(V A,V B,V C);
class Field {
 public static Tri[] faces;
 public static Target[] objects;
 public static Target[][] pieces;
 public static int primary;
 public static ulong layout;
 public static void Read(string source){
  using var f=new BinaryReader(File.OpenRead(source));
  V Vec()=>new V(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
  int n=f.ReadInt32(),m=f.ReadInt32();layout=f.ReadUInt64();
  faces=new Tri[n];objects=new Target[m];
  for(int i=0;i<n;i++)faces[i]=new Tri(Vec(),Vec(),Vec());
  for(int i=0;i<m;i++)objects[i]=new Target(Vec(),Vec(),f.ReadInt32());
  primary=m;
  pieces=new Target[m][];
  if(f.BaseStream.Position==f.BaseStream.Length)return;
  for(int i=0;i<m;i++){
   int count=f.ReadInt32();if(count==0)continue;
   pieces[i]=new Target[count];
   for(int k=0;k<count;k++)pieces[i][k]=new Target(Vec(),Vec(),0);
  }
  V sun=Vec();
  int groups=f.ReadInt32();
  Array.Resize(ref objects,m+groups);
  Array.Resize(ref pieces,m+groups);
  int parts=0;
  for(int i=m;i<m+groups;i++){
   V c=Vec(),h=Vec();
   objects[i]=new Target(c,h,4+f.ReadInt32());
   V path=sun*(Math.Max(0,c.Y+h.Y+6)/-sun.Y);
   int count=Math.Max(1,(int)Math.Ceiling(path.Length()/2));
   var delta=path/count;
   pieces[i]=new Target[count];
   for(int k=0;k<count;k++){
    pieces[i][k]=new Target(c+delta*(k+.5f),h+V.Abs(delta)*.5f+new V(.22f),0);
   }
   parts+=count;
  }
  if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException();
  Console.WriteLine($"Objects {primary}, detail {pieces.Take(m).Count(p=>p!=null)}, groups {groups}, segments {parts} sun {sun}");
 }
 readonly int w,h;readonly float scale;
 readonly float[] depth;
 public Field(int scale){this.scale=scale;w=scale*3;h=scale*2;depth=new float[w*h];}
 static V Local(V d,int axis)=>axis switch{0=>d,1=>new V(-d.Z,d.Y,d.X),2=>new V(-d.X,d.Y,-d.Z),_=>new V(d.Z,d.Y,-d.X)};
 V Project(V a){float inv=1/a.Z;return new V(w*.5f+scale*a.X*inv,h*.5f+scale*a.Y*inv,inv);}
 void Draw(V a,V b,V c){
  float top=Math.Min(a.Y,Math.Min(b.Y,c.Y)),bottom=Math.Max(a.Y,Math.Max(b.Y,c.Y));
  if(top>=h||bottom<0)return;
  int i0=Math.Max(0,(int)MathF.Ceiling(top-.5f)),i1=Math.Min(h-1,(int)MathF.Floor(bottom-.5f));
  if(i0>i1)return;
  V n=V.Cross(b-a,c-a);
  if(Math.Abs(n.Z)<1e-8)return;
  float sx=-n.X/n.Z,sy=-n.Y/n.Z;
  if(a.Y>b.Y)(a,b)=(b,a);
  if(b.Y>c.Y)(b,c)=(c,b);
  if(a.Y>b.Y)(a,b)=(b,a);
  float ca=(c.X-a.X)/(c.Y-a.Y),ba=b.Y>a.Y?(b.X-a.X)/(b.Y-a.Y):0,cb=c.Y>b.Y?(c.X-b.X)/(c.Y-b.Y):0;
  for(int y=i0;y<=i1;y++){
   float yy=y+.5f,l=a.X+(yy-a.Y)*ca,r=yy<b.Y?a.X+(yy-a.Y)*ba:b.X+(yy-b.Y)*cb;
   if(l>r)(l,r)=(r,l);
   int begin=Math.Max(0,(int)MathF.Ceiling(l-.5f)),end=Math.Min(w-1,(int)MathF.Floor(r-.5f));
   float first=a.Z+(begin+.5f-a.X)*sx+(yy-a.Y)*sy;
   for(int x=begin;x<=end;x++){
    int j=y*w+x;float value=first+(x-begin)*sx;
    if(value>depth[j])depth[j]=value;
   }
  }
 }
 const float Near=.65f;
 static V Clip(V a,V b)=>a+(b-a)*((Near-a.Z)/(b.Z-a.Z));
 public void Fill(V eye,int axis){
  Array.Clear(depth);
  for(int i=0;i<faces.Length;i++){
   ref var f=ref faces[i];var a=Local(f.A-eye,axis);var b=Local(f.B-eye,axis);var c=Local(f.C-eye,axis);
   if(a.Z<Near&&b.Z<Near&&c.Z<Near)continue;
   if(a.X>1.5f*a.Z&&b.X>1.5f*b.Z&&c.X>1.5f*c.Z||a.X< -1.5f*a.Z&&b.X< -1.5f*b.Z&&c.X< -1.5f*c.Z||
      a.Y>a.Z&&b.Y>b.Z&&c.Y>c.Z||a.Y< -a.Z&&b.Y< -b.Z&&c.Y< -c.Z)continue;
   if(a.Z>=Near&&b.Z>=Near&&c.Z>=Near){Draw(Project(a),Project(b),Project(c));continue;}
   if(a.Z<Near&&b.Z>=Near)(a,b)=(b,a);
   if(a.Z<Near)(a,c)=(c,a);
   if(b.Z<Near&&c.Z>=Near)(b,c)=(c,b);
   if(b.Z<Near)Draw(Project(a),Project(Clip(a,b)),Project(Clip(a,c)));
   else{
    V s=Project(Clip(a,c)),d=Project(Clip(b,c));Draw(Project(a),Project(b),d);Draw(Project(a),d,s);
   }
  }
 }
 public bool Hidden(V c,V d,int pad=1){
  float near=c.Z-d.Z,far=c.Z+d.Z;
  if(near<=Near)return false;
  float a=scale/near,b=scale/far;
  int x0=(int)MathF.Floor(w*.5f+Math.Min((c.X-d.X)*a,(c.X-d.X)*b))-pad;
  int x1=(int)MathF.Floor(w*.5f+Math.Max((c.X+d.X)*a,(c.X+d.X)*b))+pad;
  int y0=(int)MathF.Floor(h*.5f+Math.Min((c.Y-d.Y)*a,(c.Y-d.Y)*b))-pad;
  int y1=(int)MathF.Floor(h*.5f+Math.Max((c.Y+d.Y)*a,(c.Y+d.Y)*b))+pad;
  if(x0<0||y0<0||x1>=w||y1>=h)return false;
  float test=1/(near-.035f);
  for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)if(depth[y*w+x]<test)return false;
  return true;
 }
 bool Covered(V c,V h,int pad,int split){
  if(Hidden(c,h,pad))return true;
  if(split==0||c.Z-h.Z<Near||c.Z<2||Math.Abs(c.X)>1.5f*c.Z+h.X||Math.Abs(c.Y)>c.Z+h.Y)return false;
  V step=h.X>h.Y&&h.X>h.Z?new V(h.X,0,0):h.Y>h.Z?new V(0,h.Y,0):new V(0,0,h.Z);
  if(step.LengthSquared()<.20f)return false;
  step*=.5f;
  return Covered(c-step,h-step,pad,split-1)&&Covered(c+step,h-step,pad,split-1);
 }
 public bool[] Mask(V eye,int pad){
  bool[] flags=new bool[objects.Length];
  for(int side=0;side<4;side++){
   Fill(eye,side);
   for(int i=0;i<objects.Length;i++){
    ref var it=ref objects[i];var d=Local(it.C-eye,side);
    if(d.Z<=0||Math.Abs(d.X)>d.Z)continue;
    if(it.Kind==3)continue;
    if(it.Kind<4&&Covered(d,V.Abs(Local(it.H,side)),pad,it.Kind==2?4:1)){flags[i]=true;continue;}
    if(pieces[i]==null)continue;
    bool clear=true;
    foreach(ref readonly var p in pieces[i].AsSpan()){
     if(!Covered(Local(p.C-eye,side),V.Abs(Local(p.H,side)),pad,it.Kind>=4?1:0)){clear=false;break;}
    }
    flags[i]=clear;
   }
  }
  return flags;
 }
 static int Main(string[] args){
  CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
  if(args.Length!=3||args[0] is not ("bake" or "guard" or "verify" or "chart")){
   Console.Error.WriteLine("Usage: Screen <bake|guard|verify|chart> <StreetSurvey.bin> <work-directory>");
   return 2;
  }
  Read(args[1]);
  if(primary<=0||objects.Length<=primary)throw new InvalidDataException("A street survey with shadow groups is required.");
  string dir=Directory.CreateDirectory(args[2]).FullName;
  string output=Path.Combine(dir,"street.bin");
  switch(args[0]){
   case "bake":Generate(96,dir,72);break;
   case "guard":Guard.Bake(Path.Combine(dir,"dense.bin"),output,1,6800);break;
   case "verify":return new Verify().Run(output,2500000)==0?0:1;
   case "chart":new Verify().Chart(dir);break;
  }
  return 0;
 }
 static void Generate(int scale,string dir,int radius){
  var timer=Stopwatch.StartNew();
  int width=radius*2,pitch=width+1,stride=(objects.Length+7)>>3;
  var masks=new byte[pitch*pitch][];
  var chunk=new byte[width*width][];
  int done=0;
  var fields=new ThreadLocal<Field>(()=>new Field(scale));
  var po=new ParallelOptions{MaxDegreeOfParallelism=Math.Clamp(Environment.ProcessorCount-1,1,9)};
  var selected=faces.Where(f=>V.Cross(f.B-f.A,f.C-f.A).LengthSquared()>.000225f).ToArray();
  faces=selected;
  var output=Path.Combine(dir,"dense.bin");
  Console.WriteLine($"Baking {width} x {width}, {faces.Length} blockers, {objects.Length} slots");
  void Add(byte[] b,V eye){
   var flags=fields.Value.Mask(eye,1);
   for(int i=0;i<flags.Length;i++)if(!flags[i])b[i>>3]&=(byte)~(1<<(i&7));
  }
  Parallel.For(0,pitch*pitch,po,i=>{
   float x=i%pitch-radius-.5f,z=i/pitch-radius-.5f;
   byte[] b=new byte[stride];Array.Fill(b,(byte)255);
   Add(b,new V(x,.88f,z));Add(b,new V(x,2.18f,z));Add(b,new V(x,1.56f,z));
   masks[i]=b;
   if(Interlocked.Increment(ref done)%1500==0)Console.WriteLine($"{done} nodes t={timer.Elapsed.TotalSeconds:F1}");
  });
  Parallel.For(0,width*width,po,i=>{
   int x=i%width,z=i/width,a=z*pitch+x;
   byte[] b=new byte[stride];
   for(int j=0;j<stride;j++)b[j]=(byte)(masks[a][j]&masks[a+1][j]&masks[a+pitch][j]&masks[a+pitch+1][j]);
   Add(b,new V(x-radius,1.22f,z-radius));Add(b,new V(x-radius,1.88f,z-radius));
   chunk[i]=b;
   if(Interlocked.Increment(ref done)%1500==0)Console.WriteLine($"{done} nodes t={timer.Elapsed.TotalSeconds:F1}");
  });
  using var w=new BinaryWriter(File.Create(output));
  w.Write(0x53545232);w.Write(layout);w.Write(width);w.Write(objects.Length);w.Write(primary);
  void Put(V v){w.Write(v.X);w.Write(v.Y);w.Write(v.Z);}
  foreach(var it in objects){Put(it.C);Put(it.H);}
  for(int p=0;p<chunk.Length;p+=8){
   using var buffer=new MemoryStream();
   using(var zip=new DeflateStream(buffer,CompressionLevel.Fastest,true)){
    var row=new byte[stride];
    for(int k=0;k<8;k++){
     var a=chunk[p+k];for(int j=0;j<stride;j++)row[j]=(byte)(k==0?a[j]:a[j]^chunk[p+k-1][j]);
     zip.Write(row);
    }
   }
   w.Write((int)buffer.Length);w.Write(buffer.ToArray());
  }
  Console.WriteLine($"Ready {timer.Elapsed.TotalSeconds:F1}s size={w.BaseStream.Position}");
 }
}

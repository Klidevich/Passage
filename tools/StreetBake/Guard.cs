using V=System.Numerics.Vector3;
using System.IO.Compression;

// Preserve narrow through-views along long walls and across courtyards.
// A disagreement in the surrounding cells keeps the object in view.
sealed class Guard {
 public static void Bake(string source,string output,int radius,int samples){
  using var reader=new BinaryReader(File.OpenRead(source));
  Verify.CheckLayout(reader);
  int w=144,n=Field.objects.Length,stride=(n+7)/8;
  reader.BaseStream.Position=0;var header=reader.ReadBytes(24+24*n);
  var bits=new byte[stride*w*w];
  for(int s=0;s<bits.Length;s+=stride*8){
   using var z=new DeflateStream(new MemoryStream(reader.ReadBytes(reader.ReadInt32())),CompressionMode.Decompress);
   z.ReadExactly(bits.AsSpan(s,stride*8));
   for(int j=stride;j<stride*8;j++)bits[s+j]^=bits[s+j-stride];
  }
  var o=new ParallelOptions{MaxDegreeOfParallelism=8};
  var guard=(byte[])bits.Clone();
  for(int step=0;step<radius;step++){
   var tmp=new byte[bits.Length];
   Parallel.For(0,w*w,o,k=>{
    int x=k%w,z=k/w;if(x==0||x==w-1||z==0||z==w-1)return;
    for(int i=0;i<stride;i++){
     int p=k*stride+i;
     int b=guard[p]&guard[p-stride]&guard[p+stride];
     b&=guard[p-w*stride]&guard[p+w*stride];
     if(step>0)b&=guard[p-(w+1)*stride]&guard[p+(w+1)*stride]&guard[p-(w-1)*stride]&guard[p+(w-1)*stride];
     tmp[p]=(byte)b;
    }
   });
   guard=tmp;
  }
  var result=(byte[])guard.Clone();
  if(samples>0){
   var tree=new Verify();tree.Build(0,Field.faces.Length);
   var open=new List<(V a,V b)>[w*w];
   int detected=0;
   Parallel.For(0,w*w,o,k=>{
    var rng=new Random(478173+k);
    int x=k%w-w/2,z=k/w-w/2;
    float Sign()=>rng.Next(2)==0?-1:1;
    var paths=open[k]=new List<(V,V)>();
    for(int pass=0;pass<samples;pass++){
     int i=rng.Next(n);
     if((guard[k*stride+i/8]&(1<<(i%8)))==0)continue;
     var parts=Field.pieces[i];
     var t=parts==null?Field.objects[i]:parts[rng.Next(parts.Length)];
     var a=new V(x+rng.NextSingle()-.5f,.88f+1.30f*rng.NextSingle(),z+rng.NextSingle()-.5f);
     var b=t.C+t.H*new V(Sign(),Sign(),Sign());
     if(tree.SpanToWall(a,b)>=1){paths.Add((a,b));Interlocked.Increment(ref detected);}
    }
   });
   Console.WriteLine($"Narrow sightlines {detected}");
   // Protect an entire corridor, not just the sampled endpoint. Each open
   // segment also protects observers between its endpoints on either side.
   var volumes=new List<(V d,float min,float max)>[w*w];
   for(int k=0;k<volumes.Length;k++)volumes[k]=new();
   foreach(var list in open)foreach(var pair in list){
    void Spread(V start,V end){
     float length=V.Distance(start,end);
     if(length<.1f)return;
     var dir=(end-start)/length;
     int last=-1;
     for(float j=-1.5f;j<length;j+=1.75f){
      var p=start+j*dir;if(p.Y<-.5f||p.Y>3.9f)continue;
      int x=(int)Math.Round(p.X)+w/2,z=(int)Math.Round(p.Z)+w/2;
      if(x+z*w==last)continue;last=x+z*w;
      for(int r=Math.Max(z-2,0);r<=Math.Min(z+2,w-1);r++)for(int s=Math.Max(0,x-2);s<=Math.Min(w-1,x+2);s++){
       var v=volumes[r*w+s];
       if(!v.Exists(a=>V.Dot(a.d,dir)>.998f&&a.max>=length-j-2))v.Add((dir,0,length-j+7));
      }
     }
    }
    Spread(pair.a,pair.b);Spread(pair.b,pair.a);
   }
   Parallel.For(0,w*w,o,k=>{
    var paths=volumes[k];
    var eye=new V(k%w-w/2,1.52f,k/w-w/2);
    for(int i=0;i<n;i++){
     int p=k*stride+i/8,bit=1<<(i%8);if((result[p]&bit)==0)continue;
     ref var it=ref Field.objects[i];
     var delta=it.C-eye;
     float dist=delta.Length();
     if(dist>100&&it.Kind<4){result[p]&=(byte)~bit;continue;}
     float radius=it.H.Length()+1.6f+dist*.03f;
     if(it.Kind>=4)radius+=3;
     foreach(var v in paths){
      float along=V.Dot(delta,v.d);
      if(along>=0&&along<v.max+radius&&dist*dist-along*along<radius*radius){result[p]&=(byte)~bit;break;}
     }
    }
   });
  }
  using var writer=new BinaryWriter(File.Create(output));writer.Write(header);
  for(int s=0;s<bits.Length;s+=stride*8){
   using var buffer=new MemoryStream();
   for(int j=s+stride*8-1;j>=s+stride;j--)result[j]^=result[j-stride];
   using(var zip=new DeflateStream(buffer,CompressionLevel.Optimal,true))zip.Write(result.AsSpan(s,stride*8));
   writer.Write((int)buffer.Length);writer.Write(buffer.ToArray());
  }
 }
}

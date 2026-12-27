using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;

// A compressed potential visibility set for the static scene. The fallback is
// the exact per-view occlusion test in Visibility97. No effect on GameObjects,
// audio, simulation, interactables or the lifetime of scene resources.
internal sealed class Cells131 : IDisposable {
 readonly Stream stream;
 readonly int width,step,stride;
 readonly float[] levels;
 readonly long[] offsets;
 readonly byte[] page;
 readonly Dictionary<(Vector3 c,Vector3 h),int> index;
 int active=-1;
 public int Count=>index.Count;
 public static Cells131 Load(ulong fingerprint){
  var src=typeof(Cells131).Assembly.GetManifestResourceStream("Passage.Cells131");
  if(src==null)return null;
  try{return new Cells131(src,fingerprint);}
  catch(Exception e){src.Dispose(); Debug.LogWarning("P131 disabled: "+e.Message);return null;}
 }
 Cells131(Stream src,ulong fingerprint){
  stream=src;
  using var reader=new BinaryReader(src,System.Text.Encoding.UTF8,true);
  if(reader.ReadInt32()!=0x50565331||reader.ReadUInt64()!=fingerprint)
   throw new InvalidDataException("Stale visibility data. Re-bake for this layout.");
  int n=reader.ReadInt32();width=reader.ReadInt32();step=reader.ReadInt32();int rows=reader.ReadInt32();
  if(n<1||n>250000||width<8||width>256||width%8!=0||step<1||rows<2||rows>64)throw new InvalidDataException();
  levels=new float[rows];
  for(int j=0;j<rows;j++)levels[j]=reader.ReadSingle();
  Vector3 ReadVec()=>new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
  index=new Dictionary<(Vector3,Vector3),int>(n);
  for(int j=0;j<n;j++)index[(ReadVec(),ReadVec())]=j;
  stride=(n+7)/8;page=new byte[8*stride];
  offsets=new long[width*width*(rows-1)/8+1];
  for(int j=0;j<offsets.Length-1;j++){
   int length=reader.ReadInt32();
   if(length<=0||src.Position+length>src.Length)throw new InvalidDataException();
   offsets[j]=src.Position;
   src.Position+=length;
  }
  if(src.Position!=src.Length)throw new InvalidDataException();
  offsets[offsets.Length-1]=src.Length+4;
 }
 public int Bind(Vector3 c,Vector3 h)=>index.TryGetValue((c,h),out int id)?id:-1;
 public int Find(Vector3 p,float near){
  if(near>.45f||p.y<levels[0]||p.y>=levels[levels.Length-1])return -1;
  int x=Mathf.FloorToInt(p.x/step)+width/2,z=Mathf.FloorToInt(p.z/step)+width/2;
  if((uint)x>=(uint)width||(uint)z>=(uint)width)return -1;
  int y=0;
  while(p.y>=levels[y+1])y++;
  return (y*width+z)*width+x;
 }
 public void Select(int cell){
  if(cell<0||cell/8==active)return;
  int p=cell/8;
  active=-1;
  stream.Position=offsets[p];
  using var d=new DeflateStream(stream,CompressionMode.Decompress,true);
  for(int n=0;n<page.Length;){
   int read=d.Read(page,n,page.Length-n);
   if(read<=0)throw new InvalidDataException("Short visibility page");
   n+=read;
  }
  for(int n=stride;n<page.Length;n++)page[n]^=page[n-stride];
  active=p;
 }
 public bool Hidden(int cell,int id)=>id>=0&&cell>=0&&active==cell/8&&
    (page[(cell%8)*stride+(id>>3)]&(1<<(id&7)))!=0;
 public void Dispose()=>stream.Dispose();
}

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
 readonly int colour;
 readonly Cells131 roof155;
 readonly int density=1;
 public bool HasRoof=>roof155!=null;
 const int RoofBase=1<<23;
 readonly Dictionary<(Vector3 c,Vector3 h),int> swept=new();
 public int ShadowSlot(Vector3 c,Vector3 h)=>swept.TryGetValue((c,h),out int id)?id:-1;
 int active=-1;
 public int Count=>index.Count;
 public static Cells131 Load(ulong fingerprint,bool street=false){
  var src=typeof(Cells131).Assembly.GetManifestResourceStream(street?"Passage.Street":"Passage.Cells131");
  if(src==null)return null;
  try{return new Cells131(src,fingerprint,street);}
  catch(Exception e){src.Dispose(); Debug.LogWarning("P131 disabled: "+e.Message);return null;}
 }
 Cells131(Stream src,ulong fingerprint,bool street){
  stream=src;
  using var reader=new BinaryReader(src,System.Text.Encoding.UTF8,true);
  if(reader.ReadInt32()!=(street?0x53545232:0x50565331)||reader.ReadUInt64()!=fingerprint)
   throw new InvalidDataException("Stale visibility data. Re-bake for this layout.");
  int n,rows;
  if(street){
   width=reader.ReadInt32();n=reader.ReadInt32();colour=reader.ReadInt32();step=1;rows=2;
   if(colour<1||colour>n)throw new InvalidDataException("Bad street layers");
  }else{
   n=reader.ReadInt32();width=reader.ReadInt32();step=reader.ReadInt32();rows=reader.ReadInt32();
  }
  if(n<1||n>250000||width<8||width>256||width%8!=0||step<1||rows<2||rows>64)throw new InvalidDataException();
  levels=street?new float[]{.90f,2.14f}:new float[rows];
  if(!street)for(int j=0;j<rows;j++)levels[j]=reader.ReadSingle();
  Vector3 ReadVec()=>new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
  index=new Dictionary<(Vector3,Vector3),int>(n);
  for(int j=0;j<n;j++){
   var table=street&&j>=colour?swept:index;
   var key=(ReadVec(),ReadVec());
   if(street&&table.ContainsKey(key))table[key]=-1;
   else table[key]=j;
  }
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
  if(street){
   var upper=typeof(Cells131).Assembly.GetManifestResourceStream("Passage.Roof155");
   if(upper==null)return;
   try{
    src.Position=0;
    var keys=System.Security.Cryptography.SHA256.HashData(reader.ReadBytes(24+24*n));
    roof155=new Cells131(upper,fingerprint,keys,n);
   }catch(Exception e){upper.Dispose();Debug.LogWarning("P155 roof table disabled: "+e.Message);}
  }
 }
 // The two dense tables use the same object and swept-shadow keys.
 // Read a single compressed page, even on a large displacement.
 Cells131(Stream src,ulong fingerprint,byte[] keys,int n){
  stream=src;
  using var reader=new BinaryReader(src,System.Text.Encoding.UTF8,true);
  if(reader.ReadInt32()!=0x52463135||reader.ReadUInt64()!=fingerprint||
     !reader.ReadBytes(32).AsSpan().SequenceEqual(keys)||reader.ReadInt32()!=n)
    throw new InvalidDataException("Stale roof layout or slot order");
  density=reader.ReadInt32();width=reader.ReadInt32();
  float height=reader.ReadSingle(),pad=reader.ReadSingle();
  Vector3 sun=new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
  if(density!=3||width!=384||height!=10.4f||pad!=.21f||
     !((sun+FixedSky100.Direction).sqrMagnitude<1e-10f))
    throw new InvalidDataException("Unknown roof envelope");
  levels=new[]{height-pad,height+pad};
  step=1;stride=(n+7)/8;page=new byte[8*stride];
  offsets=new long[width*width/8];
  for(int j=0;j<offsets.Length;j++){
   int length=reader.ReadInt32();
   if(length<0||src.Position+length>src.Length)throw new InvalidDataException();
   offsets[j]=length>0?src.Position:0;
   src.Position+=length;
  }
  if(src.Position!=src.Length)throw new InvalidDataException();
 }
 public int Bind(Vector3 c,Vector3 h)=>index.TryGetValue((c,h),out int id)?id:-1;
 public int Find(Vector3 p,float near){
  if(near>.45f)return -1;
  if(p.y<levels[0]||p.y>=levels[levels.Length-1]){
   int roof=roof155?.Find(p,near)??-1;
   return roof<0?-1:RoofBase+roof;
  }
  float shift=step==1?.5f:0;
  int x=Mathf.FloorToInt(p.x*density/step+shift)+width/2,z=Mathf.FloorToInt(p.z*density/step+shift)+width/2;
  if((uint)x>=(uint)width||(uint)z>=(uint)width)return -1;
  int y=0;
  while(p.y>=levels[y+1])y++;
  int cell=(y*width+z)*width+x;
  return offsets[cell/8]>0?cell:-1;
 }
 public void Select(int cell){
  if(cell>=RoofBase){roof155.Select(cell-RoofBase);return;}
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
 public bool Hidden(int cell,int id)=>cell>=RoofBase?roof155.Bit(cell-RoofBase,id):Bit(cell,id);
 bool Bit(int cell,int id)=>id>=0&&cell>=0&&active==cell/8&&
    (page[(cell%8)*stride+(id>>3)]&(1<<(id&7)))!=0;
 public void Dispose(){roof155?.Dispose();stream.Dispose();}
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

// A partition key only. Room membership never authorizes removing a shadow.
// Keep the original world vertices, even for a triangle crossing a boundary.
internal static class RoomShadows146 {
 const int Density=8,Width=40*Density,Height=32*Density;
 const float West=-56f,South=-44f;
 static readonly byte[] rooms=Raster();
 static int Index(int floor,int z,int x)=>(floor*Height+z)*Width+x;
 static byte[] Raster(){
  var data=new byte[3*Height*Width];
  var spans=new List<float>(16);
  using var src=typeof(RoomShadows146).Assembly.GetManifestResourceStream("Passage.Rooms130");
  if(src==null)return data;
  using var reader=new StreamReader(src);
  int room=0;
  while(reader.ReadLine() is string line){
   var s=line.Split('\t');
   if(s.Length<7||s.Length%2==0)continue;
   int floor=s[0][0]=='b'?0:s[0][0]=='1'?1:s[0][0]=='2'?2:-1;
   if(floor<0||s[0]=="1:26"||s[0]=="2:26")continue; // concourse crosses the district boundary
   if(++room>byte.MaxValue)break;
   var xy=new Vector2[(s.Length-1)/2];
   float lo=Height,hi=0;
   for(int j=0;j<xy.Length;j++){
    float x=(float.Parse(s[j*2+1],CultureInfo.InvariantCulture)-West)*Density;
    float z=(float.Parse(s[j*2+2],CultureInfo.InvariantCulture)-South)*Density;
    xy[j]=new Vector2(x,z);lo=Math.Min(lo,z);hi=Math.Max(hi,z);
   }
   for(int z=Math.Max(0,(int)lo);z<Height&&z+.5f<hi;z++){
    spans.Clear();
    for(int j=0;j<xy.Length;j++){
     Vector2 a=xy[j],b=xy[(j+1)%xy.Length];
     if((a.y>z+.5f)!=(b.y>z+.5f))spans.Add(a.x+(b.x-a.x)*(z+.5f-a.y)/(b.y-a.y));
    }
    spans.Sort();
    for(int j=1;j<spans.Count;j+=2){
     int x=Math.Max(0,Mathf.CeilToInt(spans[j-1]-.5f));
     for(;x<Width&&x+.5f<spans[j];x++)data[Index(floor,z,x)]=(byte)room;
    }
   }
  }
  return data;
 }
 internal static int Key(Vector3 p){
  if(p.x<West||p.x>=West+40||p.z<South||p.z>=South+32||p.y< -4.25f||p.y>=8.74f)return 0;
  int level=p.y<-.135f?0:p.y<4.17f?1:2;
  int x=(int)((p.x-West)*Density),z=(int)((p.z-South)*Density);
  return x<Width&&z<Height?rooms[Index(level,z,x)]:0;
 }
}

// The sphere is conservative for point lights. For spots, test both the
// rear plane and a supporting plane tangent to the light cone. The entire
// padded box must miss the cone. This is independent of the viewing camera.
internal readonly struct ShadowSource146 {
 public readonly int Id;
 readonly Vector3 pos,dir;
 readonly float range,cos,sin;
 public ShadowSource146(Light lamp){
  Id=lamp.GetInstanceID();
  pos=lamp.transform.position;
  range=lamp.range+.35f;
  float angle=lamp.spotAngle;
  if(lamp.type==LightType.Spot&&angle>0&&angle<170&&!lamp.useShadowMatrixOverride){
   dir=lamp.transform.forward.normalized;
   float rad=Mathf.Deg2Rad*(angle*.5f+.5f);
   cos=Mathf.Cos(rad);sin=Mathf.Sin(rad);
  }else{dir=default;cos=sin=0;}
 }
 public bool Same(ShadowSource146 b)=>pos.Equals(b.pos)&&range==b.range&&dir.Equals(b.dir)&&cos==b.cos&&sin==b.sin;
 public bool Reaches(Vector3 centre,Vector3 half){
  var d=centre-pos;
  float x=Mathf.Max(0,Mathf.Abs(d.x)-half.x);
  float y=Mathf.Max(0,Mathf.Abs(d.y)-half.y);
  float z=Mathf.Max(0,Mathf.Abs(d.z)-half.z);
  if(x*x+y*y+z*z>range*range)return false;
  if(cos==0)return true;
  float depth=Vector3.Dot(dir,d);
  if(depth+Mathf.Abs(dir.x)*half.x+Mathf.Abs(dir.y)*half.y+Mathf.Abs(dir.z)*half.z<-.35f)return false;
  Vector3 radial=d-depth*dir;
  float sq=radial.sqrMagnitude;
  if(sq<=.0001f)return true;
  Vector3 normal=radial*(cos/Mathf.Sqrt(sq))-dir*sin;
  float spread=Mathf.Abs(normal.x)*half.x+Mathf.Abs(normal.y)*half.y+Mathf.Abs(normal.z)*half.z;
  return Vector3.Dot(d,normal)<=spread+.35f;
 }
}

// Each owner has immutable bounds for its entire lifetime. Cache their
// indices only. A light moving or changing shape invalidates its own row,
// even if Unity has reused an instance ID. Never retain a Unity object.
internal sealed class ShadowHits146 {
 sealed class Row {
  public ShadowSource146 source;
  public readonly List<int> hits=new List<int>(32);
 }
 readonly Dictionary<int,Row> rows=new Dictionary<int,Row>();
 readonly List<int> scratch=new List<int>();
 public bool Find(ShadowSource146 lamp,out List<int> hits){
  if(rows.TryGetValue(lamp.Id,out var row)){
   hits=row.hits;
   if(lamp.Same(row.source))return true;
   hits.Clear();
  }else if(rows.Count>=768){
   hits=scratch;hits.Clear();
   return false;
  }else{
   row=new Row();rows.Add(lamp.Id,row);hits=row.hits;
  }
  row.source=lamp;
  return false;
 }
}

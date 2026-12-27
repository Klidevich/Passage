using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Windows126 {
 internal static bool ReplacesStops(string key){
  if(key.Length<5||!int.TryParse(key.Substring(2,3),out int id))return false;
  foreach(var b in bays)if(b.id==id)return true;
  foreach(var b in bridge)if(b.id==id)return true;
  return false;
 }
 // The last 250 mm of the north opening in the oblique wall was exported
 // as an independent 30 mm pane. Extend BOTH leaves of the original wall,
 // reusing its edge vertices (and therefore its UVs, normals and tint).
 Mesh CloseReturn(MeshFilter f,bool outer){
  if(!Ready(f))throw new InvalidOperationException("missing gallery return");
  var source=f.sharedMesh;
  var v=source.vertices;
  var m=f.transform.localToWorldMatrix;
  var triangles=source.triangles;
  int[] seam={-1,-1,-1,-1,-1,-1};
  for(int i=0;i<v.Length;i++)v[i]=m.MultiplyPoint3x4(v[i]);
  for(int i=0;i<triangles.Length;i+=3){
   V a=v[triangles[i]],b=v[triangles[i+1]],c=v[triangles[i+2]];
   float normal=V.Cross(b-a,c-a).normalized.z;
   if(outer?normal<.97f:normal>-.97f)continue;
   for(int j=i;j<i+3;j++){
    V p=v[triangles[j]];
    int col=p.x<-31.095f?0:1;
    if(Mathf.Abs(p.x-(-31.22f+.25f*col))>.003f ||
       Mathf.Abs(p.z-((outer?4.8824f:4.7786f)+.0307f*col))>.003f)continue;
    int row=Mathf.Abs(p.y-5.04f)<.003f?0:Mathf.Abs(p.y-6.4f)<.003f?1:Mathf.Abs(p.y-7.15f)<.003f?2:-1;
    if(row>=0)seam[2*row+col]=triangles[j];
   }
  }
  if(Array.IndexOf(seam,-1)>=0)throw new InvalidOperationException("unexpected gallery edge");
  var all=new List<int>(triangles);
  for(int i=0;i<=2;i+=2){
   int a=seam[i],b=seam[i+1],c=seam[i+2],d=seam[i+3];
   all.AddRange(outer?new[]{a,b,d,a,d,c}:new[]{a,d,b,a,c,d});
  }
  var result=Instantiate(source);owned.Add(result);
  result.name=source.name;
  result.SetTriangles(all,0);
  return result;
 }
 static void PlaceReturn(MeshFilter f,Mesh mesh){
  f.sharedMesh=mesh;
  if(f.TryGetComponent<MeshCollider>(out var c))c.sharedMesh=mesh;
 }

 // Frames include bevels and broken corners. The longest edge is often
 // diagonal across a sill. Select the narrowest horizontal projection
 // supported by a long edge, so curved facades follow their own chords.
 static Bay FramePlane(MeshFilter f,int id,out float h){
  var source=f.sharedMesh;
  var v=source.vertices;
  var indices=source.triangles;
  var m=f.transform.localToWorldMatrix;
  for(int i=0;i<v.Length;i++)v[i]=m.MultiplyPoint3x4(v[i]);
  float longest=0;
  var edges=new List<V>();
  for(int i=0;i<indices.Length;i+=3){
   for(int j=0;j<3;j++){
    V e=v[indices[i+(j+1)%3]]-v[indices[i+j]];
    if(Mathf.Abs(e.y)>.001f || e.sqrMagnitude<.25f)continue;
    e.y=0;
    longest=Mathf.Max(longest,e.sqrMagnitude);
    edges.Add(e);
   }
  }
  V best=V.zero;
  float thickness=.42f;
  foreach(V e in edges){
   if(e.sqrMagnitude<longest*.3025f)continue;
   V n=new V(-e.z,0,e.x).normalized;
   if(Mathf.Abs(V.Dot(n,best))>.999999f)continue;
   float lo=float.MaxValue,hi=float.MinValue;
   foreach(V point in v){
    float z=V.Dot(n,point);
    lo=Mathf.Min(lo,z);hi=Mathf.Max(hi,z);
    if(hi-lo>=thickness)break;
   }
   if(hi-lo<thickness){best=n;thickness=hi-lo;}
  }
  if(best==V.zero)throw new InvalidOperationException("invalid frame depth");
  V side=V.Cross(V.up,best);
  Bounds bounds=new Bounds();
  for(int i=0;i<v.Length;i++){
   V q=new V(V.Dot(side,v[i]),v[i].y,V.Dot(best,v[i]));
   if(i==0)bounds.center=q;else bounds.Encapsulate(q);
  }
  V p=side*bounds.center.x+V.up*bounds.center.y+best*bounds.center.z;
  h=bounds.extents.y;
  return new Bay(id,p.x,p.y,p.z,best.x,best.z,bounds.size.x,State.Fixed);
 }

 // Keep fractured panes, chip silhouettes, ballistic surfaces and the
 // original frame collider. Only merge the narrow surface hardware into
 // the renderer. No additional colliders or per-window draw calls.
 void FinishFrame(MeshFilter f,int id){
  if(!Ready(f))throw new InvalidOperationException("unavailable frame");
  var b=FramePlane(f,id,out var h);
  float span=b.width*.5f;
  bool curtain=id>=94&&id<=101;
  float jamb=span-(curtain?.13f:.112f);
  int lights=id==140?4:span>1.20f?3:2;
  var s=new Sections(b,f.transform,false);
  float transom=h*.467f,top=h*.95f;
  for(int i=1;i<lights;i++){
   float x=Mathf.Lerp(-jamb,jamb,(float)i/lights);
   foreach(int sign in new[]{-1,1})
    s.Bar(x-.012f,x+.012f,-h+.09f,top,sign*.074f-.015f,sign*.074f+.015f,135);
  }
  // An inset ventilator within the upper register. Leave any missing
  // panes missing. Sashes at adjacent bays need not all be handed alike.
  int vent=(id*7+id/3)%lights;
  float left=Mathf.Lerp(-jamb,jamb,(float)vent/lights)+.028f;
  float right=Mathf.Lerp(-jamb,jamb,(float)(vent+1)/lights)-.028f;
  float center=(left+right)*.5f;
  s.Bar(left,right,transom,transom+.046f,-.076f,.076f,135);
  s.Bar(left,right,top-.026f,top,-.075f,.075f,132);
  foreach(int sign in new[]{-1,1}){
   float x=sign<0?left:right-.022f;
   s.Bar(x,x+.022f,transom+.046f,top-.026f,-.056f,.056f,122);
   float z=sign*.148f;
   s.Bar(-span+.012f,span-.012f,-h-.028f,-h+.034f,z-.013f,z+.013f,119);
   s.Bar(-jamb,jamb,transom-.009f,transom+.008f,sign*.068f-.011f,sign*.068f+.011f,147);
  }
  s.Bar(center-.027f,center+.027f,transom-.013f,transom+.059f,.07f,.093f,85);
  s.Bar(center-.008f,center+.095f,transom+.021f,transom+.037f,.09f,.116f,163);
  MergeDetail(f,s);
 }
 void MergeDetail(MeshFilter f,Sections s){
  var src=f.sharedMesh;
  var detail=s.Build("Sash fittings");
  var result=new Mesh{name=src.name};
  owned.Add(result);
  result.CombineMeshes(new[]{new CombineInstance{mesh=src},new CombineInstance{mesh=detail}},true,false);
  Destroy(detail);
  f.sharedMesh=result;
 }

 // Follow the lower glass edge on each chord. Missing panes at the
 // staircase entrances leave the full opening, including its threshold.
 int StairSills(MeshFilter frame,MeshFilter glass,int num){
  if(!Ready(frame)||!Ready(glass))return 0;
  V inside=(new V(endpoints[num*2].x,0,endpoints[num*2].z)+
            new V(endpoints[num*2+1].x,0,endpoints[num*2+1].z))*.5f;
  var s=new Sections(new Bay(num,0,0,0,0,1,1,State.Fixed),frame.transform,false);
  var v=glass.sharedMesh.vertices;
  var indices=glass.sharedMesh.triangles;
  float sill=glass.GetComponent<MeshRenderer>().bounds.min.y;
  var world=glass.transform.localToWorldMatrix;
  for(int i=0;i<v.Length;i++)v[i]=world.MultiplyPoint3x4(v[i]);
  var centers=new List<V>();
  for(int i=0;i<indices.Length;i+=3){
   for(int j=0;j<3;j++){
    V a=v[indices[i+j]],b=v[indices[i+(j+1)%3]];
    if(a.y>sill+.002f||b.y>sill+.002f||(a-b).sqrMagnitude<.04f||(a-b).sqrMagnitude>.55f)continue;
    V mid=(a+b)*.5f;
    if(centers.Exists(x=>(x-mid).sqrMagnitude<.01f))continue;
    centers.Add(mid);
    s.Drip(a,b,inside);
   }
  }
  if(centers.Count>0)MergeDetail(frame,s);
  return centers.Count;
 }

 string FinishWindows(GameObject root,Dictionary<string,MeshFilter> frames,Dictionary<string,MeshFilter> panes,List<string> misses){
  int detailed=0,returns=0,removed=0,drips=0;
  foreach(var pair in frames){
   if(pair.Key=="ОК083"||ReplacesStops(pair.Key))continue;
   try{FinishFrame(pair.Value,int.Parse(pair.Key.Substring(2)));detailed++;}
   catch(Exception e){misses.Add(pair.Key+":"+e.Message);}
  }
  MeshFilter skin=null,wall=null;
  var stairFrames=new MeshFilter[6];
  var stairGlass=new MeshFilter[6];
  foreach(var f in root.GetComponentsInChildren<MeshFilter>(false)){
   if(!f.sharedMesh)continue;
   string key=f.sharedMesh.name;
   if(key.Length>10&&key[1]==':'&&key[2]=='Л'&&key[0]>='1'&&key[0]<='2'&&key[3]>='1'&&key[3]<='3'){
    int index=3*(key[0]-'1')+key[3]-'1';
    if(key.EndsWith("|mullion",StringComparison.Ordinal))stairFrames[index]=f;
    if(key.EndsWith("|stairglass",StringComparison.Ordinal))stairGlass[index]=f;
   }
   switch(key){
    case "2:Г1|2:Г1|skin":skin=f;break;
    case "2:Г1|2:Г1|wall":wall=f;break;
    // Legacy suspended ducts at 2.18 m under 4.04 m slabs, with no
    // supporting wall or hanger. The courtyard one crosses OK013 itself.
    // The bent cladding under G3 is actually attached and stays.
    case "s:20-11|s:20|top":case "s:21-07|s:21|top":case "s:22-08|s:22|top":
    case "s:27-18|s:27|top":case "s:29-14|s:29|top":
     if(!f.GetComponent<Collider>() && f.TryGetComponent<MeshRenderer>(out var r)){
      r.enabled=false;removed++;
     }
     break;
   }
  }
  for(int i=0;i<6;i++)try{drips+=StairSills(stairFrames[i],stairGlass[i],i%3);}
   catch(Exception e){misses.Add("Stair glass "+i+":"+e.Message);}
  try{
   var frame=frames["ОК083"];
   var glass=panes["ОК083"];
   var outside=CloseReturn(skin,true);
   var inside=CloseReturn(wall,false);
   PlaceReturn(skin,outside);PlaceReturn(wall,inside);
   frame.gameObject.SetActive(false);glass.gameObject.SetActive(false);
   returns++;
  }catch(Exception e){misses.Add("ОК083:"+e.Message);}
  return $"hardware={detailed} return={returns} orphaned={removed} curvedDrips={drips}";
 }
}

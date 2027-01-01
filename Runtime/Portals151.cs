using System;
using V=System.Numerics.Vector3;
using System.Runtime.Intrinsics;

// Single-flight depth scratch; the worker reads only copied world data.
// Test against the solid polygons themselves. Neither openings nor the
// empty part of a wall's bounding box can contribute depth.
internal sealed class Portals151 {
 internal readonly record struct Tri(V A,V B,V C,V D=default,bool Quad=false,float Slab=0);
 internal readonly record struct Lamp(V Point,V Axis,float Range,float Cos,float Sin);
 readonly struct SolidFace {
  internal readonly Tri t;
  internal readonly V n,a,b,c,d,centre,half;
  internal SolidFace(Tri t){
   this.t=t;
   var normal=V.Normalize(V.Cross(t.B-t.A,t.C-t.A));
   n=normal;
   V mid=t.Quad?(t.C+t.A)*.5f:(t.A+t.B+t.C)/3;
   V Edge(V p,V q){
    V e=V.Normalize(V.Cross(normal,q-p));
    return V.Dot(e,mid-p)<0?-e:e;
   }
   a=Edge(t.A,t.B);b=Edge(t.B,t.C);c=Edge(t.C,t.Quad?t.D:t.A);d=t.Quad?Edge(t.D,t.A):default;
   V min=V.Min(t.A,V.Min(t.B,t.C)),max=V.Max(t.A,V.Max(t.B,t.C));
   if(t.Quad){min=V.Min(t.D,min);max=V.Max(t.D,max);}
   centre=(min+max)*.5f;half=(max-min)*.5f;
  }
 }
 readonly SolidFace[] faces,wide154;
 // Only omit blockers when the moving eye's safety inset would consume
 // narrow panels. A skipped panel cannot produce a false occlusion.
 static bool Broad154(SolidFace f){
  if(!f.t.Quad)return Math.Abs(V.Dot(f.a,f.t.C-f.t.A))>.38f&&
      Math.Abs(V.Dot(f.b,f.t.A-f.t.B))>.38f&&Math.Abs(V.Dot(f.c,f.t.B-f.t.C))>.38f;
  return Math.Abs(V.Dot(f.a,f.t.C-f.t.A))>.74f&&Math.Abs(V.Dot(f.b,f.t.A-f.t.B))>.74f;
 }
 const int scale=144,w=scale*3,h=scale*2,block=8,pitch=w/block;
 const int Directions=6;
 readonly float[][] facesZ=new float[Directions][],lo=new float[Directions][];
 V eye;
 internal Deck155[] Decks;
 float deckMargin,deckHeight;
 // Accepted moving eyes are inside both the travel ball and a shorter
 // vertical interval. Outside that intersection the result is never used.
 internal const float WalkHeight=.196f;
 static float Support156(V axis,float radius,float height){
  if(height>=radius)return radius;
  float horizontal=MathF.Sqrt(axis.X*axis.X+axis.Z*axis.Z);
  return Math.Min(radius,radius*horizontal+height*Math.Abs(axis.Y));
 }
 int activeFaces;
 internal Portals151(Tri[] triangles){
  faces=new SolidFace[triangles.Length];
  for(int i=0;i<faces.Length;i++)faces[i]=new SolidFace(triangles[i]);
  wide154=Array.FindAll(faces,Broad154);
  for(int i=0;i<Directions;i++){
   facesZ[i]=new float[w*h];
   lo[i]=new float[w*h/(block*block)];
  }
 }
 // Signed permutations preserve the ray/plane dot product. The last two
 // faces cover shafts and floors without assuming a slab is watertight.
 static V Local(V d,int axis)=>axis switch{
  0=>d,1=>new V(-d.Z,d.Y,d.X),2=>new V(-d.X,d.Y,-d.Z),3=>new V(d.Z,d.Y,-d.X),
  4=>new V(d.X,-d.Z,d.Y),_=>new V(d.X,d.Z,-d.Y)};
 // For every ray in a pixel, use the least favourable corner of that
 // pixel. A single polygon must contain the entire pixel. Never bridge
 // cracks by combining unrelated samples on opposite sides of a gap.
 static bool Edge(V e,ref int y0,ref int y1,out float slope,out float value,out bool lower){
  float k=scale*e.Z-(w*.5f-.5f)*e.X-(h*.5f-.5f)*e.Y-.501f*(Math.Abs(e.X)+Math.Abs(e.Y))-.001f;
  lower=e.X>0;
  slope=0;value=lower?0:w-1;
  float best=k+Math.Max(0,(w-1)*e.X);
  if(e.Y>0)y0=Math.Max(y0,(int)MathF.Ceiling(Math.Clamp(-best/e.Y,-h,h)));
  else if(e.Y<0)y1=Math.Min(y1,(int)MathF.Floor(Math.Clamp(-best/e.Y,-h,h)));
  else if(best<0)return false;
  if(y1<y0)return false;
  if(Math.Abs(e.X)<1e-6f){
   // A nearly horizontal line must cover all x, even at grazing angles.
   float worst=k+Math.Min(0,(w-1)*e.X);
   if(e.Y>0)y0=Math.Max(y0,(int)MathF.Ceiling(Math.Clamp(-worst/e.Y,-h,h)));
   else if(e.Y<0)y1=Math.Min(y1,(int)MathF.Floor(Math.Clamp(-worst/e.Y,-h,h)));
   else if(worst<0)return false;
   return y1>=y0;
  }
  slope=-e.Y/e.X;value=-k/e.X;
  return true;
 }
 void Draw(int side,V inv,V a,V b,V c,V d,bool quad){
  int y0=0,y1=h-1;
  float ds=0,dk=0;bool dl=true;
  if(!Edge(Local(a,side),ref y0,ref y1,out var sa,out var ka,out var al)||
     !Edge(Local(b,side),ref y0,ref y1,out var sb,out var kb,out var bl)||
     !Edge(Local(c,side),ref y0,ref y1,out var sc,out var kc,out var cl)||
     (quad&&!Edge(Local(d,side),ref y0,ref y1,out ds,out dk,out dl)))return;
  inv=Local(inv,side);
  float sx=inv.X/scale,sy=inv.Y/scale;
  float z=inv.Z-(w*.5f-.5f)*sx-(h*.5f-.5f)*sy-.501f*(Math.Abs(sx)+Math.Abs(sy))-.00001f;
  var depth=facesZ[side];
  for(int y=y0;y<=y1;y++){
   float min=0,max=w-1;
   static void Bound(bool lower,float x,ref float first,ref float last){
    if(lower)first=Math.Max(first,x);else last=Math.Min(last,x);
   }
   Bound(al,ka+sa*y,ref min,ref max);Bound(bl,kb+sb*y,ref min,ref max);
   Bound(cl,kc+sc*y,ref min,ref max);if(quad)Bound(dl,dk+ds*y,ref min,ref max);
   if(min>max)continue;
   int end=(int)max,start=(int)MathF.Ceiling(min);
   float row=z+y*sy;
   // Same depth at each sample as the scalar loop. Only update lanes
   // inside the triangle. Leave the last partial group to scalar code.
   if(Vector256.IsHardwareAccelerated&&start+7<=end){
    var lane=Vector256.Create(0f,1f,2f,3f,4f,5f,6f,7f);
    var slope=Vector256.Create(sx);
    for(;start+7<=end;start+=8){
     ref float dst=ref depth[y*w+start];
     var u=Vector256.Create((float)start)+lane;
     var zv=Vector256.Create(row)+u*slope;
     var old=Vector256.LoadUnsafe(ref dst);
     Vector256.ConditionalSelect(Vector256.GreaterThan(zv,old),zv,old).StoreUnsafe(ref dst);
    }
   }
   for(int x=start;x<=end;x++){
    int j=y*w+x;float value=row+x*sx;
    if(value>depth[j])depth[j]=value;
   }
  }
 }
 internal void Build(V position,float margin,float vertical=float.PositiveInfinity){
  eye=position;
  deckMargin=margin;
  float height=deckHeight=Math.Min(margin,vertical);
  // Include views up and down in motion. Parapets, skylights and the
  // stairs still need full coverage in every tile of the depth pyramid.
  activeFaces=Directions;
  for(int side=0;side<activeFaces;side++)Array.Clear(facesZ[side]);
  var draw=margin>=.26f?wide154:faces;
  for(int i=0;i<draw.Length;i++){
   ref readonly var f=ref draw[i];var r=f.centre-eye;
   if(V.Max(V.Abs(r)-f.half,V.Zero).LengthSquared()>65*65)continue;
   float gap=V.Dot(f.n,f.t.A-eye),dist=Math.Abs(gap);
   float slab=f.t.Slab;
   float clearance=activeFaces==Directions&&Math.Abs(f.n.Y)>.999f?.65f:1.3f;
   float dz=Support156(f.n,margin,height);
   if(!(dist>clearance+dz+slab))continue;
   var inv=f.n/gap;
   // At the nominal intersection Q, s is its distance to an edge in
   // the face plane and u the eye's. Motion by m can shift s by at
   // most m*(1+|s-u|/dist). Inset each edge independently to cover
   // that shift even if the nearer jamb moves more than the far one.
   V Inset(V v,V p){
    float u=V.Dot(v,position-p);
    // At a bend the ray has to cross BOTH faces of the bounding
    // slab, within the common height and between the two ends of
    // the connected panels. Charge the worst extra lateral drift
    // and publish the farther depth, never the chord's depth.
    // Bound displacements along the edge normal and the face normal
    // separately. Both supports enclose the entire accepted eye volume.
    float ds=Support156(v,margin,height);
    float bend=slab*(Math.Abs(u)+ds)/(dist-dz-slab);
    float guard=.002f+(ds*dist+dz*Math.Abs(u)+dist*bend)/(dist-dz);
    return v+inv*(u-guard);
   }
   var a=Inset(f.a,f.t.A);var b=Inset(f.b,f.t.B);var c=Inset(f.c,f.t.C);
   var d=f.t.Quad?Inset(f.d,f.t.D):default;
   for(int side=0;side<activeFaces;side++){
    var k=Local(r,side);var e=V.Abs(Local(f.half,side));float far=k.Z+e.Z;
    if(far<=0||Math.Abs(k.X)-e.X>1.5f*far||Math.Abs(k.Y)-e.Y>far)continue;
    Draw(side,inv*(dist/(dist+slab)),a,b,c,d,f.t.Quad);
   }
  }
  for(int side=0;side<activeFaces;side++){
   var depth=facesZ[side];
   for(int y=0;y<h;y+=block)for(int x=0;x<w;x+=block){
    int index=y/block*pitch+x/block;
    // Both dimensions are multiples of eight. Each row load stays
    // inside this tile. The first empty sample proves its minimum is 0.
    int first=y*w+x;
    if(depth[first]==0){lo[side][index]=0;continue;}
    if(Vector256.IsHardwareAccelerated){
     var m=Vector256.LoadUnsafe(ref depth[first]);
     for(int j=1;j<block;j++)m=Vector256.Min(m,Vector256.LoadUnsafe(ref depth[first+w*j]));
     var pair=Vector128.Min(m.GetLower(),m.GetUpper());
     lo[side][index]=Math.Min(Math.Min(pair[0],pair[1]),Math.Min(pair[2],pair[3]));
    }else{
     float min=float.MaxValue;
     for(int j=0;j<block&&min>0;j++){
      int start=first+j*w;
      for(int k=start;k<start+block;k++)min=Math.Min(depth[k],min);
     }
     lo[side][index]=min;
    }
   }
  }
 }
 // The closest target depth must sit behind every sample in the rectangle.
 bool Solid(int side,int left,int top,int right,int bottom,float inv){
  if(left<0||top<0||right>=w||bottom>=h)return false;
  var z=facesZ[side];var coarse=lo[side];
  for(int j=top/block;j<=bottom/block;j++)for(int i=left/block;i<=right/block;i++){
   int k=j*pitch+i;
   if(coarse[k]>inv)continue;
   int y0=Math.Max(top,j*block),y1=Math.Min(bottom,j*block+block-1);
   int x0=Math.Max(left,i*block),x1=Math.Min(right,i*block+block-1);
   if(y1-y0==block-1&&x1-x0==block-1)return false;
   for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
    float q=z[y*w+x];if(q<=inv)return false;
   }
  }
  return true;
 }
 internal bool Covered(V centre,V half){
  if(Decks!=null){
   if(eye.Y>8.9f&&Decks[0].Blocks(eye,deckMargin,centre,half,deckHeight))return true;
   if(Decks[1].Blocks(eye,deckMargin,centre,half,deckHeight)||Decks[2].Blocks(eye,deckMargin,centre,half,deckHeight))return true;
   if(eye.Y<=8.9f&&Decks[0].Blocks(eye,deckMargin,centre,half,deckHeight))return true;
  }
  var delta=centre-eye;
  // Only blockers have a distance budget. A more distant target can
  // still be covered by the same wall. Require the complete rectangle.
  int side=Math.Abs(delta.X)>Math.Abs(delta.Z)?(delta.X>0?1:3):(delta.Z>=0?0:2);
  if(activeFaces==Directions&&Math.Abs(delta.Y)>Math.Max(Math.Abs(delta.X),Math.Abs(delta.Z)))side=delta.Y>0?4:5;
  var c=Local(delta,side);var e=V.Abs(Local(half,side));
  float front=c.Z-e.Z,back=c.Z+e.Z;
  if(front<=1.05f)return false;
  float x1=c.X-e.X,x2=c.X+e.X,y1=c.Y-e.Y,y2=c.Y+e.Y;
  float minx=x1/(x1<0?front:back),maxx=x2/(x2<0?back:front);
  float miny=y1/(y1<0?front:back),maxy=y2/(y2<0?back:front);
  if(minx<=-1.49f||maxx>=1.49f||miny<=-.99f||maxy>=.99f)return false;
  int x=(int)(w*.5f+minx*scale),right=(int)(w*.5f+maxx*scale);
  int y=(int)(h*.5f+miny*scale),bottom=(int)(h*.5f+maxy*scale);
  float inv=1/(front-.07f);
  return Solid(side,x,y,right,bottom,inv);
 }
 // Clip the receiving volume, rather than a segment to the fixture. The
 // tangent support test can reject a box only if it misses the whole cone.
 static bool Touches(in Lamp lamp,V c,V e){
  V d=c-lamp.Point;
  var nearest=V.Max(V.Zero,V.Abs(d)-e);
  if(nearest.LengthSquared()>lamp.Range*lamp.Range)return false;
  if(lamp.Cos<=0)return true;
  float along=V.Dot(d,lamp.Axis);
  if(along+V.Dot(V.Abs(lamp.Axis),e)<-.12f)return false;
  V radial=d-along*lamp.Axis;
  float r=radial.Length();
  if(r<.001f)return true;
  V normal=(lamp.Cos/r)*radial-lamp.Sin*lamp.Axis;
  return V.Dot(d,normal)<=.15f+V.Dot(V.Abs(normal),e);
 }
 internal bool Dark(in Lamp lamp,V c,V half,int steps){
  if(!Touches(lamp,c,half)||Covered(c,half))return true;
  if(steps<=0)return false;
  // Traverse the nearest octant first. Visible patches stop recursion.
  var h=half*.5f;
  var d=eye-c;
  int first=(d.X>0?1:0)|(d.Y>0?2:0)|(d.Z>0?4:0);
  for(int j=0;j<8;j++){
   int k=first^j;
   var b=c+new V((k&1)==0?-h.X:h.X,(k&2)==0?-h.Y:h.Y,(k&4)==0?-h.Z:h.Z);
   if(!Dark(lamp,b,h,steps-1))return false;
  }
  return true;
 }
 // Same octant order as Visibility97.Refine. A set bit always represents
 // an entire remaining receiver volume, not a sampled light ray.
 internal static V Offset(int k)=>new V((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1);
 internal static V Tile(int k)=>2*Offset(k>>3)+Offset(k);
 internal ulong Open(in Lamp lamp,V c,V h,byte octants,ulong tiles,bool depth,int steps=1){
  V quarter=h*.25f;
  ulong result=0;
  for(int j=0;j<8;j++){
   if((octants&(1<<j))!=0)continue;
   var mid=c+Offset(j)*(h*.5f);
   if(!Touches(lamp,mid,h*.5f)||(depth&&Covered(mid,h*.5f)))continue;
   for(int k=j*8;k<j*8+8;k++){
    ulong mask=1UL<<k;
    if((mask&tiles)!=0)continue;
    V at=c+Tile(k)*quarter;
    if(depth?Dark(lamp,at,quarter,steps):!Touches(lamp,at,quarter))continue;
    result|=mask;
   }
  }
  return result;
 }
 // Split large bounds along their long dimension. Each piece still
 // needs a full proof, making it safe to use different depth planes.
 internal bool Enclosed(V c,V h,int splits=3){
  if(Covered(c,h))return true;
  if(splits<=0||Math.Max(h.X,Math.Max(h.Y,h.Z))<.32f)return false;
  int axis=h.X>h.Z?(h.X>h.Y?0:1):(h.Z>h.Y?2:1);
  V offset=default;
  offset[axis]=h[axis]*.5f;
  h[axis]=offset[axis]+.0001f;
  if(eye[axis]<c[axis])offset=-offset;
  return Enclosed(c+offset,h,splits-1)&&Enclosed(c-offset,h,splits-1);
 }
 // A visible shadow may lie far from its caster. Include the whole sweep,
 // with extra width for penumbrae, even for an off-camera object.
 internal bool Shadow(V c,V h,V delta,bool depthOnly){
  if(!depthOnly&&!Enclosed(c,h,2))return false;
  if(delta.LengthSquared()<=.000001f)return depthOnly;
  int steps=Math.Max(1,(int)MathF.Ceiling(delta.Length()/2));
  V each=delta/steps;
  var envelope=h+V.Abs(each)*.5f+new V(.22f);
  for(int i=0;i<steps;i++)if(!Enclosed(c+(i+.5f)*each,envelope,2))return false;
  return true;
 }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

// The two L7 doors are in opposite walls, offset 2.5 m along Z. Coordinates
// below use the top door axis and the room centre as datum. The editor uses
// the very same slab cut, handrails, supports and smooth ramps for navigation.
internal static class Stair161 {
 internal static readonly V Origin=new V(-50,0,54);
 const float Half=.68f,Run=1.70f,End=Half+Run,Rise=1.30f,Offset=2.50f;
 const float Head=2.16f,Deck=.16f,Lo=Offset-Half,Hi=Offset+Half;
 const int Steps=8;
 // Same landing for walking, navigation and basement boss steering.
 internal static Vector2 BasementFoot=>new Vector2(Origin.x+End,Origin.z+Offset);
 static V P(float x,float y,float z)=>new V(x,y,z);
 static Color32 Tint(byte r,byte g,byte b)=>new Color32(r,g,b,255);
 static readonly Color32 White=Tint(255,255,255),Stone=Tint(158,153,145),
  Face=Tint(147,140,124),Edge=Tint(178,171,154),Iron=Tint(105,118,121),Grip=Tint(130,141,139);

 sealed class Surface {
  readonly List<V> points=new List<V>();
  readonly List<Vector2> uv=new List<Vector2>();
  readonly List<Color32> colours=new List<Color32>();
  readonly List<int> indices=new List<int>();
  readonly float tile;
  internal Surface(float repeat=4.6f){tile=repeat;}
  void Point(V p,Color32 tint,int axis){
   points.Add(p);colours.Add(tint);
   // The existing slab chart maps world X+75 and Z-70 to one tile per 4.6 m.
   uv.Add(new Vector2((axis==0?p.z-16:p.x+25)/tile,(axis==1?p.z-16:p.y)/tile));
  }
  internal void Face4(V a,V b,V c,V d,Color32 tint){
   var n=V.Cross(b-a,c-a);
   float nx=Mathf.Abs(n.x),ny=Mathf.Abs(n.y),nz=Mathf.Abs(n.z);
   int k=ny>=nx&&ny>=nz?1:nx>=nz?0:2, start=points.Count;
   Point(a,tint,k);Point(b,tint,k);Point(c,tint,k);Point(d,tint,k);
   indices.Add(start);indices.Add(start+1);indices.Add(start+2);
   indices.Add(start);indices.Add(start+2);indices.Add(start+3);
  }
  internal void Flat(float x0,float x1,float z0,float z1,float y,bool up,Color32 tint){
   float a=up?z0:z1,b=up?z1:z0;
   Face4(P(x0,y,a),P(x0,y,b),P(x1,y,b),P(x1,y,a),tint);
  }
  // Octagonal steel section with end caps. Ends penetrate the posts slightly.
  internal void Tube(V a,V b,float radius,Color32 tint){
   V axis=(b-a).normalized;
   V side=V.Cross(axis,Mathf.Abs(axis.y)>.999f?V.right:V.up).normalized*radius;
   V other=V.Cross(axis,side);
   V Rim(int i)=>side*Mathf.Cos(i*Mathf.PI/4)+other*Mathf.Sin(i*Mathf.PI/4);
   for(int i=0;i<8;i++){
    V u=Rim(i),v=Rim(i+1);
    Face4(a+u,a+v,b+v,b+u,tint);
   }
   for(int i=1;i<7;i+=2){
    Face4(a+Rim(0),a+Rim(i+2),a+Rim(i+1),a+Rim(i),tint);
    Face4(b+Rim(0),b+Rim(i),b+Rim(i+1),b+Rim(i+2),tint);
   }
  }
  internal Mesh Finish(string name){
   var mesh=new Mesh{name=name};
   mesh.SetVertices(points);mesh.SetColors(colours);mesh.SetUVs(0,uv);
   mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
   mesh.RecalculateTangents();mesh.RecalculateBounds();
   return mesh;
  }
 }

 // A stepped opening follows the route. An uninterrupted rectangle would
 // leave two holes beside the transfer landing. Keep the 4.05 m ceiling.
 internal static Mesh Slab(string name,bool top,bool underside){
  var s=new Surface();
  float[] x={-3,-End,-Half,Half,Head,3},z={-4,-Half,Half,Lo,Hi,4};
  bool Hole(int i,int j)=>j==1&&(i==1||i==2)||j==2&&i==2||j==3&&(i==2||i==3);
  for(int j=0;j<5;j++)for(int i=0;i<5;i++){
   if(Hole(i,j))continue;
   float a=x[i],b=x[i+1],c=z[j],d=z[j+1];
   if(underside)s.Flat(a,b,c,d,-Deck,false,White);
   if(!top)continue;
   s.Flat(a,b,c,d,0,true,White);
   void Rim(float ax,float az,float bx,float bz){
    s.Face4(P(ax,0,az),P(bx,0,bz),P(bx,-Deck,bz),P(ax,-Deck,az),White);
   }
   if(Hole(i+1,j))Rim(b,c,b,d);
   if(Hole(i-1,j))Rim(a,d,a,c);
   if(Hole(i,j+1))Rim(b,d,a,d);
   if(Hole(i,j-1))Rim(a,c,b,c);
  }
  if(!top)s.Flat(-3,3,-4,4,4.05f,false,White);
  return s.Finish(name);
 }

 // Closed stair profile with eight 162.5 mm risers per run. Nosing and
 // risers straddle the physics ramp, keeping the height error below 82 mm.
 internal static Mesh Flights(string name){
  var s=new Surface();
  void RunAt(float x,float y,float z){
   float w=Run/Steps,h=Rise/Steps;
   V Left(float a,float b)=>P(x+a,y+b,z-Half);
   V Right(float a,float b)=>P(x+a,y+b,z+Half);
   float Base(float u)=>-Deck-u*Rise/Run;
   void Section(float u,float v,float l,float r,Color32 colour){
    s.Face4(Left(u,l),Right(u,l),Right(v,r),Left(v,r),colour);
    s.Face4(Left(u,l),Left(v,r),Left(v,Base(v)),Left(u,Base(u)),Face);
    s.Face4(Right(v,r),Right(u,l),Right(u,Base(u)),Right(v,Base(v)),Face);
    s.Face4(Left(v,Base(v)),Right(v,Base(v)),Right(u,Base(u)),Left(u,Base(u)),Face);
   }
   for(int i=0;i<Steps;i++){
    float edge=(i+.5f)*w,level=-h*i,from=i==0?0:edge-w;
    Section(from,edge-.032f,level,level,Stone);
    Section(edge-.032f,edge-.006f,level,level,Edge);
    Section(edge-.006f,edge,level,level-.006f,Edge);
    s.Face4(Left(edge,level-.006f),Right(edge,level-.006f),
            Right(edge,level-h),Left(edge,level-h),Face);
   }
   Section(Run-.5f*w,Run,-Rise,-Rise,Stone);
  }
  RunAt(-End,0,0);
  RunAt(Half,-Rise,Offset);
  return s.Finish(name);
 }

 // Four load-bearing piers with flared heads carry the cross landing.
 // Their complete profiles participate in both collision and the bake.
 internal static Mesh Landing(string name){
  var s=new Surface();
  s.Flat(-Half,Half,-Half,Hi,-Rise,true,Stone);
  s.Flat(-Half,Half,-Half,Hi,-Rise-Deck,false,Face);
  var corners=new[]{P(-Half,0,-Half),P(-Half,0,Hi),P(Half,0,Hi),P(Half,0,-Half)};
  for(int i=0;i<4;i++){
   V a=corners[i],b=corners[(i+1)%4];
   s.Face4(b-V.up*Rise,a-V.up*Rise,a-V.up*(Rise+Deck),b-V.up*(Rise+Deck),Face);
   V center=a+P(-Mathf.Sign(a.x)*.18f,0,a.z<0?.18f:-.18f);
   float[] heights={-2*Rise,-2*Rise+.08f,-2*Rise+.13f,-Rise-Deck-.18f,-Rise-Deck-.04f,-Rise-Deck};
   float[] radii={.15f,.15f,.103f,.103f,.17f,.17f};
   V Section(int k,int j){
    float q=radii[k],t=q-.015f;
    var u=new[]{-q,-q,-t,t,q,q,t,-t};
    var v=new[]{-t,t,q,q,t,-t,-q,-q};
    return center+P(u[j&7],heights[k],v[j&7]);
   }
   for(int k=0;k<5;k++)for(int j=0;j<8;j++)
    s.Face4(Section(k+1,j+1),Section(k+1,j),Section(k,j),Section(k,j+1),Face);
  }
  return s.Finish(name);
 }

 // Sloping rails sit on the stair strings. The guards around the floor cut
 // are independently anchored on the slab, with both door axes kept clear.
 internal static Mesh Rails(string name,bool upper){
  var s=new Surface();
  void Guard(params V[] nodes){
   for(int k=1;k<nodes.Length;k++){
    V a=nodes[k-1],b=nodes[k],d=b-a;
    float length=new Vector2(d.x,d.z).magnitude;
    bool slope=Mathf.Abs(d.y)>.1f;
    int posts=Mathf.CeilToInt(length/1.05f),gaps=Mathf.CeilToInt(length/(posts*.158f));
    s.Tube(a+V.up*.958f,b+V.up*.958f,.026f,Grip);
    s.Tube(a+V.up*.139f,b+V.up*.139f,.014f,Iron);
    s.Tube(a+V.up*.785f,b+V.up*.785f,.013f,Iron);
    for(int j=k==1?0:1;j<=posts*gaps;j++){
     V foot=a+d*((float)j/(posts*gaps));
     if(j%gaps==0){
      // Plant the shoe on a tread instead of suspending it on the incline.
      if(slope)foot.y=-Mathf.Round(-foot.y*(Steps/Rise))*(Rise/Steps);
      s.Tube(foot-V.up*.012f,foot+V.up*.02f,.042f,Iron);
      s.Tube(foot,foot+V.up*.958f,.020f,Iron);
     }else s.Tube(foot+V.up*.139f,foot+V.up*.785f,.009f,Iron);
    }
   }
  }
  if(upper){
   const float h=Half+.052f;
   Guard(P(-End,0,-h),P(h,0,-h),P(h,0,Offset-h),P(Head+.052f,0,Offset-h),
         P(Head+.052f,0,Offset+h),P(-h,0,Offset+h),P(-h,0,h),P(-End,0,h));
  }else{
   const float h=Half-.048f;
   Guard(P(-End,0,-h),P(-Half,-Rise,-h),P(h,-Rise,-h),P(h,-Rise,Offset-h),
         P(End,-2*Rise,Offset-h));
   Guard(P(-End,0,h),P(-h,-Rise,h),P(-h,-Rise,Offset+h),
         P(Half,-Rise,Offset+h),P(End,-2*Rise,Offset+h));
  }
  return s.Finish(name);
 }

 internal static void Ramp(int index,out V centre,out Quaternion rot,out V size){
  if(index==2){
   centre=P(0,-Rise-Deck*.5f,Offset*.5f);
   rot=Quaternion.identity;size=P(2*Half,Deck,Offset+2*Half);
  }else{
   V axis=P(Run,-Rise,0);
   rot=Quaternion.LookRotation(axis,V.up);
   centre=P(index==0?-End:Half,-index*Rise,index*Offset)+axis*.5f-rot*V.up*.0675f;
   size=P(2*Half,.135f,axis.magnitude);
  }
 }
}

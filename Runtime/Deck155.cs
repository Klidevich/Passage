using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using P=System.Numerics.Vector2;

// Only coplanar opaque faces participate. A screen-space silhouette of a
// roof cannot fill a stairwell or connect two wings across the courtyard.
internal sealed class Deck155 {
 const int Scale=8,Side=128*Scale,Stride=Side+1;
 internal readonly float Level;
 readonly int[] holes=new int[Stride*Stride];
 readonly Dictionary<(P,P),int> edges=new();
 internal int Area{get;private set;}
 internal Deck155(float level){Level=level;}
 internal void Add(V x,V y,V z){
  if(x.Y!=Level||y.Y!=Level||z.Y!=Level)return;
  P a=new(x.X,x.Z),b=new(y.X,y.Z),c=new(z.X,z.Z);
  double cross=(b.X-(double)a.X)*(c.Y-(double)a.Y)-(b.Y-(double)a.Y)*(c.X-(double)a.X);
  if(!double.IsFinite(cross)||Math.Abs(cross)<.00001)return;
  if(cross<0)(b,c)=(c,b);
  Edge(a,b);Edge(b,c);Edge(c,a);
 }
 void Edge(P a,P b){
  int sign=1;
  if(a.Y>b.Y||a.Y==b.Y&&a.X>b.X){(a,b)=(b,a);sign=-1;}
  var key=(a,b);
  edges.TryGetValue(key,out int n);
  edges[key]=n+sign;
 }
 // Count oriented crossings for each scan line. A shared diagonal
 // cancels only with an exact copy having solid on the opposite side.
 // Any cell touched by a remaining boundary is deliberately left open.
 internal void Seal(){
  var edge=new bool[Side*Side];
  var crossings=new int[Side*Side];
  foreach(var pair in edges){
   if(pair.Value==0)continue;
   var (a,b)=pair.Key;
   double x=a.X*(double)Scale+Side/2,z=a.Y*(double)Scale+Side/2;
   double u=b.X*(double)Scale+Side/2,v=b.Y*(double)Scale+Side/2;
   double slope=v==z?0:(u-x)/(v-z);
   int begin=Math.Max(0,(int)Math.Floor(z-.001)),end=Math.Min(Side-1,(int)Math.Floor(v+.001));
   for(int row=begin;row<=end;row++){
    double p=x+Math.Max(0,row-z)*slope,q=v==z?u:x+Math.Min(v-z,row+1-z)*slope;
    int left=Math.Max(0,(int)Math.Floor(Math.Min(p,q)-.001));
    int right=Math.Min(Side-1,(int)Math.Floor(Math.Max(p,q)+.001));
    if(left<=right)Array.Fill(edge,true,row*Side+left,right-left+1);
    double mid=row+.5;
    if(z<=mid&&mid<v){
     int k=Math.Max(0,(int)Math.Floor(x+(mid-z)*slope+.5));
     if(k<Side)crossings[row*Side+k]-=pair.Value;
    }
   }
  }
  edges.Clear();edges.TrimExcess();
  for(int z=0;z<Side;z++){
   int winding=0,gaps=0;
   for(int x=0;x<Side;x++){
    int i=z*Side+x;
    winding+=crossings[i];
    if(winding<=0||edge[i])gaps++;
    int j=(z+1)*Stride+x+1;
    holes[j]=holes[j-Stride]+gaps;
   }
  }
  Area=(Side*Side-holes[holes.Length-1])/(Scale*Scale);
 }
 static int Start(float cam,float margin,float low,float t0,float t1){
  float origin=cam-margin,d=low-origin;
  return (int)MathF.Floor((origin+d*(d>=0?t0:t1)-.004f)*Scale)+Side/2;
 }
 static int End(float cam,float margin,float high,float t0,float t1){
  float origin=cam+margin,d=high-origin;
  return (int)MathF.Floor((origin+d*(d>=0?t1:t0)+.004f)*Scale)+Side/2+1;
 }
 // Intersect ALL rays from the moving eye box to the *whole* target
 // with this plane. The fraction t increases as the eye moves away
 // and decreases as the target moves away. The XZ interval encloses
 // the projection for all intermediate heights, pitches and yaws.
 internal bool Blocks(V eye,float margin,V c,V h,float vertical=float.PositiveInfinity){
  float dy=eye.Y-Level,other=dy>0?Level-c.Y:c.Y-Level;
  float y=Math.Min(margin,vertical);
  float high=Math.Abs(dy)+y,low=Math.Abs(dy)-y;
  if(low<.67f||other<=h.Y+.045f)return false;
  float t0=low/(low+other+h.Y),t1=high/(high+other-h.Y);
  int x=Start(eye.X,margin,c.X-h.X,t0,t1),a=End(eye.X,margin,c.X+h.X,t0,t1);
  int z=Start(eye.Z,margin,c.Z-h.Z,t0,t1),b=End(eye.Z,margin,c.Z+h.Z,t0,t1);
  if(x<0||z<0||a>Side||b>Side||x>=a||z>=b)return false;
  return holes[b*Stride+a]-holes[b*Stride+x]==holes[z*Stride+a]-holes[z*Stride+x];
 }
}

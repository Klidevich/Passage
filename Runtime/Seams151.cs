using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;

using Tri=Portals151.Tri;
internal static class Seams151 {
 readonly record struct Rect(float x,float y,float right,float top);
 // Build additional blockers only from exact coplanar rectangles. In
 // particular do not complete a partially covered grid cell or group by
 // rounded coordinates. These records have no rendering or physics role.
 internal static Tri[] Continuous(Tri[] faces){
  var raster=new Dictionary<(int dim,float k),List<Rect>>();
  foreach(ref readonly var f in faces.AsSpan()){
   if(!f.Quad)continue;
   var a=f.A;var b=f.B;var c=f.C;var d=f.D;
   for(int dim=0;dim<3;dim++){
    if(a[dim]!=b[dim]||a[dim]!=c[dim]||a[dim]!=d[dim])continue;
    int u=(dim+1)%3,v=(dim+2)%3;
    if(a[u]==c[u]||a[v]==c[v])continue;
    if(!((a[u]==b[u]&&c[u]==d[u]&&a[v]==d[v]&&b[v]==c[v])||
         (a[u]==d[u]&&c[u]==b[u]&&a[v]==b[v]&&d[v]==c[v])))continue;
    var key=(dim,a[dim]);
    if(!raster.TryGetValue(key,out var list))raster.Add(key,list=new());
    list.Add(new Rect(Math.Min(a[u],c[u]),Math.Min(a[v],c[v]),Math.Max(a[u],c[u]),Math.Max(a[v],c[v])));
    break;
   }
  }
  var result=new List<Tri>(faces);
  foreach(var entry in raster){
   var group=entry.Value;
   if(group.Count<2)continue;
   int axis=entry.Key.dim,u=(axis+1)%3,v=(axis+2)%3;
   var xs=new SortedSet<float>();var ys=new SortedSet<float>();
   foreach(var f in group){xs.Add(f.x);xs.Add(f.right);ys.Add(f.y);ys.Add(f.top);}
   int nx=xs.Count-1,ny=ys.Count-1;
   if((long)nx*ny>1600000)continue;
   var x=new float[nx+1];var y=new float[ny+1];xs.CopyTo(x);ys.CopyTo(y);
   var filled=new bool[nx*(ny+1)];
   foreach(var f in group){
    int i=Array.BinarySearch(x,f.x),end=Array.BinarySearch(x,f.right);
    int last=Array.BinarySearch(y,f.top);
    for(int row=Array.BinarySearch(y,f.y);row<last;row++)Array.Fill(filled,true,row*nx+i,end-i);
   }
   V Point(float a,float b){
    V p=default;p[axis]=entry.Key.k;p[u]=a;p[v]=b;return p;
   }
   var seen=new HashSet<Rect>(group);
   var start=new int[nx];var holes=new int[nx+1];
   var stack=new (int left,int top)[nx+1];
   // Histogram of consecutive filled intervals per column. A maximal
   // rectangle ends where the next row contains at least one uncovered cell.
   for(int row=0;row<ny;row++){
    for(int i=0;i<nx;i++){
     if(!filled[row*nx+i])start[i]=row+1;
     holes[i+1]=holes[i]+(filled[(row+1)*nx+i]?0:1);
    }
    int depth=0;
    for(int col=0;col<=nx;col++){
     int top=col==nx?row+1:start[col],left=col;
     while(depth>0&&stack[depth-1].top<top){
      var prev=stack[--depth];left=prev.left;
      if(holes[col]==holes[left])continue;
      float a=x[left],b=y[prev.top],c=x[col],d=y[row+1];
      if(c-a<.16f||d-b<.16f||!seen.Add(new Rect(a,b,c,d)))continue;
      result.Add(new Tri(Point(a,b),Point(c,b),Point(c,d),Point(a,d),true));
     }
     if(top<=row&&(depth==0||stack[depth-1].top>top))stack[depth++]=(left,top);
    }
   }
  }
  return result.ToArray();
 }
}

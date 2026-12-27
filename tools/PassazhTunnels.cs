using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using EFT.Ballistics;
using V=UnityEngine.Vector3;
using Surface=PassazhBoiler.Surface;
using Side=PassazhBoiler.Side;

internal static class PassazhTunnels {
 const float Deck=-2.6f, Height=2.412f, Span=1.21f, Portal=.89f;
 static readonly V Up=V.up;
 static readonly List<V[]> routes=new List<V[]>();

 internal static void Build(Scene scene){
  routes.Clear();
  var filters=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshFilter>(true))
    .Where(f=>f.sharedMesh && f.sharedMesh.name.StartsWith("b:")).ToArray();
  MeshFilter Source(string id,string kind)=>filters.First(f=>f.sharedMesh.name==id+"|"+id+"|"+kind);
  var source=Source("b:01","wall");
  var root=new GameObject("Подземные переходы").transform;
  root.SetParent(source.transform.parent.parent.parent,false);
  // This shower fitting used to be attached to the wall at the new opening.
  foreach(var f in filters.Where(f=>f.sharedMesh.name.StartsWith("b:35-02|")))f.gameObject.SetActive(false);
  // Move the original pump collision body with both pump models.
  foreach(var f in filters.Where(f=>f.sharedMesh.name.StartsWith("b:07-02|")))f.transform.position+=V.forward*2.15f;
  var holes=new Dictionary<string,List<Side>>();
  var path=Path.Combine(Application.dataPath,"../../../Data/subways.tsv");
  foreach(var line in File.ReadAllLines(path)){
   var a=line.Split('\t');
   float F(int i)=>float.Parse(a[i],CultureInfo.InvariantCulture);
   var p=Enumerable.Range(0,(a.Length-3)/2).Select(j=>new V(F(3+2*j),Deck,F(4+2*j))).ToArray();
   routes.Add(p);
   var id="b:"+a[0];
   var area=new GameObject(id+" Переход "+a[1]+"–"+a[2]).transform;
   area.SetParent(root,false);
   var deck=new Surface("floor");var wall=new Surface("wall");var cap=new Surface("soffit");
   var iron=new Surface("tubing");var edging=new Surface("trim");
   void Mouth(string room,V o,V into){
    V u=V.Cross(into,Up);
    if(!holes.TryGetValue(room,out var list))holes.Add(room,list=new List<Side>());
    var side=new Side(o.x,o.z,u,Span*2,Height);
    side.openings.Add(Rect.MinMaxRect(-Portal,Deck-.02f,Portal,Deck+2.18f));
    list.Add(side);
    // Slip a short collar into each skew or curved breach. It hides the
    // cut ends of the walls and the junction between the two floor slabs.
    foreach(int s in new[]{-1,1}){
     wall.Box(o+u*(s*Portal)-into*.23f,u*(s*.255f),Up*2.184f,into*.53f);
     edging.Box(o+u*(s*(Portal-.026f))-into*.239f,u*(s*.102f),Up*2.215f,into*.554f);
    }
    wall.Box(o-u*1.23f+Up*2.18f-into*.227f,u*2.46f,Up*.235f,into*.534f);
    edging.Box(o-u*.98f+Up*2.149f-into*.24f,u*1.96f,Up*.107f,into*.562f);
    edging.Box(o-u*.9f-Up*.01f-into*.25f,u*1.8f,Up*.023f,into*.57f);
   }
   Mouth("b:"+a[1],p.First(),(p[1]-p[0]).normalized);
   int last=p.Length-1;
   Mouth("b:"+a[2],p[last],(p[last-1]-p[last]).normalized);
   V Miter(int i){
    V l=V.Cross((p[Math.Max(1,i)]-p[Math.Max(0,i-1)]).normalized,Up);
    V r=V.Cross((p[Math.Min(last,i+1)]-p[Math.Min(last-1,i)]).normalized,Up);
    return (l+r)/(1+V.Dot(l,r));
   }
   int mount=int.Parse(a[0])%2==0?1:-1;
   for(int i=1;i<=last;i++){
    var start=p[i-1];var end=p[i];var ax=Miter(i-1);var bx=Miter(i);
    V d=(end-start).normalized;V right=V.Cross(d,Up);
    var A=start-(i==1?d*.06f:V.zero);var B=end+(i==last?d*.06f:V.zero);
    var rise=Height*Up;
    void Slab(Surface m,V h,float depth){
     V la=A-ax*Span+h,ra=A+ax*Span+h,lb=B-bx*Span+h,rb=B+bx*Span+h;
     m.Quad(la,lb,rb,ra,-Up*Mathf.Sign(depth));
     m.Quad(la+Up*depth,ra+Up*depth,rb+Up*depth,lb+Up*depth,Up*Mathf.Sign(depth));
    }
    Slab(deck,-Up*.002f,-.15f);Slab(cap,rise,.019f);
    foreach(int sign in new[]{-1,1}){
     V x=A+ax*(sign*Span),y=B+bx*(sign*Span);
     wall.Quad(x-Up*.006f,y-Up*.006f,y+rise,x+rise,-sign*right);
     edging.Quad(x-sign*.017f*ax,y-sign*.017f*bx,y-sign*.017f*bx+Up*.108f,x-sign*.017f*ax+Up*.108f,-sign*right);
    }
    int lines=int.Parse(a[0])%3+1;
    for(int k=0;k<lines;k++){
     float offset=(1.03f-.18f*k)*mount;
     V l=start+ax*offset+Up*2.261f,r=end+bx*offset+Up*2.261f;
     iron.Pipe(l-d*.022f,r+d*.022f,k==0?.069f:.041f,12);
     for(float j=.79f;j<(end-start).magnitude-.28f;j+=2.46f){
      var v=V.Lerp(l,r,j/(end-start).magnitude);
      iron.Pipe(v-d*.035f,v+d*.035f,k==0?.085f:.053f,12);
      if(k==0)iron.Beam(v,v+Up*.151f,.051f,.042f);
     }
    }
   }
   void Save(Surface m,bool solid){
    var sample=m==iron?filters.First(f=>f.sharedMesh.name=="b:10|b:10|tubing"):Source("b:01",m.Name);
    m.Save(area,(m==deck?sample:source).GetComponent<BallisticCollider>(),solid);
    var o=area.GetChild(area.childCount-1).gameObject;
    o.name=m.Name;
    o.GetComponent<MeshFilter>().sharedMesh.name=id+"|"+id+"|"+m.Name;
    o.AddComponent<MeshRenderer>().sharedMaterial=sample.GetComponent<MeshRenderer>().sharedMaterial;
   }
   Save(deck,true);Save(wall,true);Save(cap,true);Save(edging,false);Save(iron,false);
  }
  int cuts=0;
  foreach(var pair in holes){
   foreach(var f in filters.Where(f=>f.sharedMesh.name.StartsWith(pair.Key+"|"+pair.Key+"|"))){
    string role=f.sharedMesh.name.Split('|').Last();
    if(role=="wall"||role=="trim"||role=="chipped"||role=="edge")
     cuts+=PassazhBoiler.Cut(f,pair.Value,false,null,.65f);
   }
  }
  Debug.Log("PASSAZH SUBWAYS cuts="+cuts+" rooms="+holes.Count);
 }
 internal static void Check(){
  if(routes.Count!=6)throw new InvalidOperationException("Incomplete undercroft");
  foreach(var line in routes){
   var d1=(line[1]-line[0]).normalized;var d2=(line.Last()-line[line.Length-2]).normalized;
   V Probe(V p){
    if(!NavMesh.SamplePosition(p+Up*.09f,out var h,.55f,1))throw new InvalidOperationException("No route near "+p);
    return h.position;
   }
   var p1=Probe(line.First()-d1*1.04f);var p2=Probe(line.Last()+d2*1.04f);
   var nav=new NavMeshPath();
   float Length(V[] pts)=>pts.Zip(pts.Skip(1),(x,y)=>(x-y).magnitude).Sum();
   if(!NavMesh.CalculatePath(p1,p2,1,nav)||nav.status!=NavMeshPathStatus.PathComplete ||
      nav.corners.Any(v=>v.y>-2.25f)||Length(nav.corners)>Length(line)+4f)
     throw new InvalidOperationException("Underpass closed "+p1+" -> "+p2);
   Debug.Log("PASSAZH SUBWAY "+p1+" -> "+p2+" length="+Length(nav.corners));
  }
 }
}

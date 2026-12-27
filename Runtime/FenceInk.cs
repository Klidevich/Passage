using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using TarkovSDK.Editor;
using Pt=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // Project once onto the actual folded steel or the pyramids of a concrete
  // panel. The posts and braces are deliberately not part of the receiver.
  sealed class Receiver {
   public Pt[] p;
   public int[] indices;
   public Receiver(MeshFilter f,Transform root){
    var m=f.sharedMesh;
    var tr=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
    p=m.vertices.Select(tr.MultiplyPoint3x4).ToArray();
    indices=m.triangles;
   }
  }
  static void SliceInk(List<Pt> src,List<Pt> dst,int axis,float edge,float sign){
   dst.Clear();if(src.Count==0)return;
   Pt a=src[src.Count-1];float da=(a[axis]-edge)*sign;
   foreach(var b in src){
    float db=(b[axis]-edge)*sign;
    if((da<0)!=(db<0))dst.Add(Pt.Lerp(a,b,da/(da-db)));
    if(db>=0)dst.Add(b);
    da=db;a=b;
   }
  }
  bool StampFence(Transform host,Receiver[] faces,Pt centre,Pt normal,Island piece,float width,float height,int index){
   var pos=new List<Pt>();var uv=new List<Vector2>();var ix=new List<int>();
   var tangent=Pt.Cross(normal,Pt.up);
   var a=new List<Pt>(8);var b=new List<Pt>(8);
   Pt Project(Pt p){
    Pt q=p-centre;
    return new Pt(Pt.Dot(q,tangent)/width+.5f,q.y/height+.5f,Pt.Dot(q,normal));
   }
   foreach(var f in faces){
    var tri=f.indices;var p=f.p;
    for(int k=0;k<tri.Length;k+=3){
     var v=p[tri[k]];var e=p[tri[k+1]];var g=p[tri[k+2]];
     if((v-centre).sqrMagnitude>16 || Pt.Dot(Pt.Cross(e-v,g-v),normal)<=0)continue;
     var q=Project(v);if(Mathf.Abs(q.z)>.165f)continue;
     a.Clear();a.Add(q);a.Add(Project(e));a.Add(Project(g));
     SliceInk(a,b,0,0,1);SliceInk(b,a,0,1,-1);
     SliceInk(a,b,1,0,1);SliceInk(b,a,1,1,-1);
     if(a.Count<3)continue;
     int start=pos.Count;
     foreach(var t in a){
      pos.Add(centre+tangent*((t.x-.5f)*width)+Pt.up*((t.y-.5f)*height)+normal*(t.z+.0031f));
      uv.Add(piece.At(t.x,t.y));
     }
     for(int j=2;j<a.Count;j++){ix.Add(start);ix.Add(start+j-1);ix.Add(start+j);}
    }
   }
   if(ix.Count==0)return false;
   var m=Temp(new Mesh{name="Interior fence paint "+index});
   m.SetVertices(pos);m.SetUVs(0,uv);m.SetTriangles(ix,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
   var obj=Node(m.name,host);
   obj.AddComponent<MeshFilter>().sharedMesh=m;
   var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=piece.ink;mr.shadowCastingMode=ShadowCastingMode.Off;
   return true;
  }
  void InnerFence(Transform host,GameFiles files,List<Island> pool){
   if(!plant)return;
   var rng=new System.Random(271416);
   float Dice(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
   var active=pool.OrderBy(x=>rng.Next()).ToArray();
   int references=active.Count(x=>x.ink);
   if(references==0)return;
   var receivers=new Dictionary<string,Receiver>();
   Receiver Get(string name){
    if(receivers.TryGetValue(name,out var old))return old;
    var o=plant.Find("Plant_"+name);
    var mf=o?o.GetComponent<MeshFilter>():null;
    return receivers[name]=mf&&mf.sharedMesh&&mf.sharedMesh.isReadable?new Receiver(mf,host):null;
   }
   int count=0,groups=0,serial=0;
   var totals=new int[6];
   void Span(string key,float x1,float z1,float x2,float z2,int bays,Pt inside,params int[] sizes){
    bool sheet=key.StartsWith("perimeter_");
    var faces=sheet?new[]{Get(key),Get("perimeter_patch")}:new[]{Get("precast_"+key+"_relief"),Get("precast_"+key+"_stone")};
    if(faces.Any(f=>f==null))return;
    var from=new Pt(x1,0,z1);var span=new Pt(x2-x1,0,z2-z1);
    // Distribute unused bays between the ends and the islands, retaining at
    // least one empty bay between groups. All dimensions remain in a single bay.
    int free=bays-sizes.Sum()-sizes.Length+1;
    var gaps=new int[sizes.Length+1];
    while(free-->0)gaps[rng.Next(gaps.Length)]++;
    int at=gaps[0];
    for(int j=0;j<sizes.Length;j++){
     int placed=0;
     for(int k=0;k<sizes[j];k++,at++){
      var a=active[serial++%active.Length];
      // Roll even vacant slots so that removing a stencil leaves all
      // other graffiti at their authored positions on both laps.
      float height=Dice(.22f,.32f),level=Dice(0f,1f),offset=Dice(-.46f,.46f);
      if(!a.ink)continue;
      float lim=span.magnitude/bays-(sheet?.27f:.49f);
      // Give long phrases enough room for every letter. Shorter
      // stencils use the same height range without stretching.
      float w=Mathf.Min(lim,height/a.Aspect);
      float ht=w*a.Aspect;
      float y=Mathf.Lerp((sheet?.73f:.48f)+ht*.5f,(sheet?2.07f:2.52f)-ht*.5f,level);
      var centre=from+span*((at+.5f)/bays)+span.normalized*offset*(lim-w)+Pt.up*y;
      if(StampFence(host,faces,centre,inside,a,w,ht,count)){count++;placed++;}
     }
     if(placed>0){totals[placed]++;groups++;}
     at+=1+gaps[j+1];
    }
   }
   // Two laps through the shuffled stock, 15 slots on each half
   // of the perimeter. Walk the spans in order to separate repeats.
   Span("perimeter_west",-73,4.752f,-73,-62.02f,25,Pt.right,1,4);
   Span("perimeter_south",-73,-62.02f,-63.47f,-62.02f,4,Pt.forward,1);
   Span("perimeter_south",-57.55f,-62.02f,13.71f,-62.02f,27,Pt.forward,5);
   Span("perimeter_south",28.32f,-62.02f,65,-62.02f,14,Pt.forward,2,1);
   Span("perimeter_south",65,-62.02f,65,-56.61f,2,Pt.left,1);
   Span("east",65,11.5f,53.65f,11.5f,4,Pt.forward,1);
   Span("tyre",65,36.81f,65,11.5f,10,Pt.left,2);
   Span("workshops",65,73,65,47.6f,10,Pt.left,1);
   Span("north4",30.5f,73,65,73,13,Pt.back,2);
   Span("north3",-4,73,30.5f,73,13,Pt.back,3);
   Span("north2",-38.5f,73,-4,73,13,Pt.back,1);
   Span("north1",-73,73,-38.5f,73,13,Pt.back,2);
   Span("boiler",-73,47.19f,-73,73,10,Pt.right,1);
   Span("cargo",-73,36.35f,-73,5,12,Pt.right,1);
   Span("square",-73,5,-57.15f,5,6,Pt.forward,1);
   PassageClimate.Log.LogInfo("PASSAZH fence paint "+count+" in "+groups+" clusters "+string.Join("/",totals)+" from "+references+" references");
  }
 }
}

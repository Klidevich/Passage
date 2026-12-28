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
  bool StampFence(Transform host,Receiver[] faces,Pt centre,Pt normal,Island piece,float width,float height,int index,
     float low=0,float high=1,Material finish=null){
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
     SliceInk(a,b,1,low,1);SliceInk(b,a,1,high,-1);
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
   var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=finish?finish:piece.ink;mr.shadowCastingMode=ShadowCastingMode.Off;
   return true;
  }
  void InnerFence(Transform host,GameFiles files,List<Island> pool){
   // Keep the original atlas, normals and curvature of the main frontage.
   // At 86.97 degrees the reduced tag sits next to Paste 13, clear of the frame.
   var secondary=host.Find("Paste 10");
   if(secondary){
    var axis=new Pt(-15,0,5);
    var scale=.76f/1.96f;
    secondary.localScale=Pt.one*scale;
    secondary.localRotation=Quaternion.Euler(0,86.97f-87.57f,0);
    float rad=86.97f*Mathf.Deg2Rad;
    var moved=axis+new Pt(Mathf.Cos(rad),0,-Mathf.Sin(rad))*42.005f;
    secondary.localPosition=moved*(1-scale)+Pt.up*(.57f-.53f*scale);
   }
   if(!plant)return;
   // Stationary pier next to D194. Ink follows the wall rather than the leaf.
   if(pool.Count>5&&pool[5].ink){
    var paint=Temp(new Material(pool[5].ink));
    paint.SetColor("_Tint",new Color(.32f,.29f,.24f));
    paint.SetFloat("_Cut",.57f);
    var stop=new Island(paint,79,146,158,182);
    PrintOn(host,"Gatehouse traffic paint",stop,.66f,.66f*stop.Aspect,Pt.up,
     u=>new Pt(-67.68f+u,1.42f,46.995f));
   }
   var rng=new System.Random(271416);
   float Dice(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
   // Keep the original slot numbers from InstallInk, including retired slots.
   // Shuffle once so the other panels retain their original bay and size.
   var active=pool.Select((mark,slot)=>new {mark,slot}).OrderBy(x=>rng.Next()).ToArray();
   int references=active.Count(x=>x.mark.ink);
   if(references==0)return;
   var receivers=new Dictionary<string,Receiver>();
   Receiver Get(string name){
    if(receivers.TryGetValue(name,out var old))return old;
    var o=plant.Find("Plant_"+name);
    var mf=o?o.GetComponent<MeshFilter>():null;
    return receivers[name]=mf&&mf.sharedMesh&&mf.sharedMesh.isReadable?new Receiver(mf,host):null;
   }
   int count=0,groups=0,serial=0;
   // Closed west partition. The original metal sheet receives both texts.
   var partition=Get("market_red");
   if(partition!=null&&pool.Count>14){
    void SideText(int slot,float width,float y,float z,float tone,int label){
     if(!pool[slot].ink)return;
     var local=Temp(new Material(pool[slot].ink));
     local.SetColor("_Tint",new Color(tone,tone*.94f,tone*.87f));
     local.SetFloat("_Cut",slot==10?.64f:.4f);
     var stencil=slot==10?new Island(local,0,1,256,40):new Island(local,79,146,158,182);
     StampFence(host,new[]{partition},new Pt(31.7f,y,z),Pt.left,stencil,width,width*stencil.Aspect,label);
    }
    SideText(10,1.73f,1.49f,-30.51f,.27f,330);
    SideText(5,.50f,1.27f,-31.31f,.42f,331);
   }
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
      var entry=active[serial++%active.Length];
      var a=entry.mark;
      // Roll even vacant slots so that removing a stencil leaves all
      // other graffiti at their authored positions on both laps.
      float height=Dice(.22f,.32f),level=Dice(0f,1f),offset=Dice(-.46f,.46f);
      // These receivers are all blind fence bays. Never advertise mines or
      // an extract here (МИНЫ!, EVAC and ЭВАКУАЦИЯ on the two text sheets).
      if(!a.ink||entry.slot==7||entry.slot==8||entry.slot==11)continue;
      // Move the isolated STOP west of the rear approach, preserving RNG.
      if(key=="north2"&&entry.slot==4)continue;
      // In the long south run, leave the central bay bare and put the two
      // pairs on separate writing lines. Keep their original random drift.
      if(key=="perimeter_south"&&sizes[j]==5){
       if(k==2)continue;
       level=(k<2?.13f:.69f)+level*.18f;
      }
      float lim=span.magnitude/bays-(sheet?.27f:.49f);
      // Give long phrases enough room for every letter. Shorter
      // stencils use the same height range without stretching.
      float w=Mathf.Min(lim,height/a.Aspect);
      float ht=w*a.Aspect;
      float y=Mathf.Lerp((sheet?.73f:.48f)+ht*.5f,(sheet?2.07f:2.52f)-ht*.5f,level);
      var centre=from+span*((at+.5f)/bays)+span.normalized*offset*(lim-w)+Pt.up*y;
      if(key=="perimeter_south"&&sizes[j]==5&&k<2){
       var worn=Temp(new Material(a.ink));
       worn.SetColor("_Tint",new Color(.37f,.35f,.31f));
       worn.SetFloat("_Cut",.5f);
       bool bottom=StampFence(host,faces,centre,inside,a,w,ht,count,0,.61f);
       bool top=StampFence(host,faces,centre,inside,a,w,ht,count,.61f,1,worn);
       if(bottom||top){count++;placed++;}
       continue;
      }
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
   var pickupFaces=new[]{Get("precast_boiler_relief"),Get("precast_boiler_stone")};
   if(pool.Count>4&&pool[4].ink&&pickupFaces.All(f=>f!=null)){
    if(StampFence(host,pickupFaces,new Pt(-73,1.58f,48.48f),Pt.right,pool[4],.67f,.67f*pool[4].Aspect,count)){
     count++;groups++;totals[1]++;
    }
   }
   PassageClimate.Log.LogInfo("PASSAZH fence paint "+count+" in "+groups+" clusters "+string.Join("/",totals)+" from "+references+" references");
  }
 }
}

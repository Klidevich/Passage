using System;
using System.Collections.Generic;
using EFT.Interactive;
using UnityEngine;
using V=UnityEngine.Vector3;

internal static partial class DoorFit160 {
 // Slot numbers in yard.tsv. The scene keeps movement and interaction in
 // separate roots, so do not assume all visible leaves belong to Passazh.
 readonly struct Bay {
  internal readonly int id,slot;
  internal readonly V center;
  internal readonly float half,width;
  internal bool gate=>slot<16;
  internal int facing=>id==200||id==74?1:-1;
  internal Bay(int id,int slot,float x,float z,float half,float width){
   this.id=id;this.slot=slot;center=new V(x,0,z);this.half=half;this.width=width;
  }
 }
 static readonly Bay[] bays={
  new Bay(179,0,-59,50,1.9f,1.816f),new Bay(191,3,40.5f,51,2.5f,2.416f),
  new Bay(193,6,58,51,3,2.916f),new Bay(196,9,-25,55,2,1.916f),
  new Bay(200,12,56,36,2.5f,2.416f),new Bay(180,16,-44,50,1,.75f),
  new Bay(186,18,11,51,.9f,.55f),new Bay(187,20,25,51,.9f,.55f),
  new Bay(192,22,48.5f,51,.7f,.15f),new Bay(197,24,-13,55,.65f,.05f)
 };

 internal static bool IsGate(int id){
  foreach(var bay in bays)if(bay.id==id)return bay.gate;
  return false;
 }

 static int Number(string name,int start){
  int value=0;
  while(start<name.Length&&name[start]>='0'&&name[start]<='9'){
   value=10*value+name[start++]-'0';
   if(value>200)return 0;
  }
  return value;
 }

 static Mesh Copy(Models126 owner,MeshFilter f,V[] v,bool updateContact=false){
  var src=f.sharedMesh;
  var m=owner.Own(UnityEngine.Object.Instantiate(src));m.name=src.name;
  m.vertices=v;m.RecalculateBounds();
  f.sharedMesh=m;
  if(updateContact&&f.TryGetComponent<MeshCollider>(out var c)&&c.sharedMesh==src)c.sharedMesh=m;
  return m;
 }

 // The side jamb and the lintel are already profiled. Seat the innermost
 // edges of their steel sections over the leaf rebate. The moving box,
 // door handle, nav link and swept path remain those authored for this map.
 static void Rebate(Models126 owner,MeshFilter f,Bay b){
  var v=f.sharedMesh.vertices;
  float head=b.gate?3.154f:2.154f;
  for(int i=0;i<v.Length;i++){
   var p=v[i];
   float offset=b.half-Mathf.Abs(p.x);
   if(offset>.035f&&offset<.061f)
    p.x-=Mathf.Sign(p.x)*(offset-.035f)*4f;
   if(Mathf.Abs(p.y-head)<.001f)p.y=head-.043f;
   v[i]=p;
  }
  Copy(owner,f,v,true);
 }

 // Convert source mesh coordinates to door axes, using actual skin faces.
 // Bounds include hinge barrels, locking lugs and projecting handles.
 static void Seat(Transform host,MeshFilter donor,float sx,float sy,float sz,
    float originX,float originY,float originZ,bool reverse){
  var tr=donor.transform;
  host.localScale=V.one;
  var pose=tr.parent;
  pose.localPosition=V.zero;pose.localRotation=Quaternion.identity;pose.localScale=V.one;
  tr.localRotation=Quaternion.LookRotation(V.up,reverse?V.left:V.right);
  tr.localScale=new V(sx,sy,sz);
  tr.localPosition=new V(originX,originY,originZ);
 }

 static bool Yard(Models126 owner,Transform library,Transform pivot,MeshFilter frame,Bay b,DoorFinish161 finishes){
  if(!library||!pivot||!frame||frame.sharedMesh.vertexCount!=900||!frame.sharedMesh.isReadable)return false;
  string moving=b.gate?"Gate_metall_01_R":"Outside_Door_Metal_17_R_210-100_Door";
  string fixedPart=b.gate?"Gate_metall_01_L":"Outside_Door_Metal_17_R_210-140_Door_L";
  var left=library.Find("Yard_"+b.slot.ToString("000")+"_"+fixedPart+" · "+fixedPart);
  var right=pivot.Find("YardLeaf_"+b.id+" · "+moving);
  if(!left||!right)return false;
  var l=left.GetComponentInChildren<MeshFilter>(true);
  var r=right.GetComponentInChildren<MeshFilter>(true);
  if(!l||!r||!l.sharedMesh||!r.sharedMesh||l.sharedMesh.name!=fixedPart+"_LOD0"||
    r.sharedMesh.name!=moving+"_LOD0"||l.transform.parent.parent!=left||r.transform.parent.parent!=right)return false;
  var hardware=pivot.Find("Hardware YardLeaf_"+b.id);
  float lower=b.gate?.047f:.038f;
  right.localPosition=V.zero;right.localRotation=Quaternion.identity;
  if(b.gate){
   // The supplied pair has opposing spans and the same hinge face. With
   // +Y in the source pointing left, the barrels sit at the two *outer*
   // posts. One return bay faces north. Mirror depth there, not the hinge.
   float x=-b.facing;
   float z=(3.117f-.012f)/2.35989f;
   Seat(right,r,x,b.width/1.44076f,z,0,.012f-lower+2.04897f*z,-.03965f*x,true);
   left.position=b.center+V.left*b.width+V.forward*(b.facing*.102f)+V.up*lower;
   Seat(left,l,x,b.width/1.42511f,z,0,.012f-lower+2.04888f*z,-.0441f*x,true);
   // The vertical keeper belongs to the workshop side. It was generated
   // on the outside of an assumed 104 mm solid, clear of the actual sheet.
   if(hardware){
    hardware.localScale=new V(1,1,-.45f);
    hardware.localPosition=new V(0,0,b.facing*.017f);
   }
  }else{
   // The old manual correction was limited to D186. Rebase both halves
   // of every staff door from the same closed plane, including D192/D197.
   float z=(2.117f-.0135f)/2.03739f;
   float x=.058f/.059f;
   float span=1.092f/.92061f;
   Seat(right,r,x,span,z,.00240f*span,.0135f-lower+.85823f*z,-.04498f*x,false);
   // The top and bottom of the narrow stile stop at Y=.41777, before
   // the projecting .44032 lip. Use the full-height edge for the seal.
   // Recess the stationary plate a little so the lapped edges never
   // render on the same plane. The threshold is 15 mm high.
   left.position=b.center+new V(-b.half+.080f,lower,-.0465f);
   span=(b.width+.0065f)/(.41777f-.006f);
   Seat(left,l,x,span,z,-.006f*span,.0135f-lower+.85806f*z,-.04498f*x,false);
   if(hardware)Retire(hardware.GetComponent<MeshRenderer>());
  }
  Rebate(owner,frame,b);
  finishes.Add(b.id,r,l);
  return true;
 }

 internal static string Install(GameObject root){
  var owner=root.GetComponent<Models126>();
  if(!owner)return "P160 doors missing mesh owner";
  var frames=new MeshFilter[201];var leaves=new MeshFilter[201];var handles=new MeshFilter[201];
  var pivots=new Transform[201];var arms=new List<(Transform door,int id)>();
  var counts=new int[201];var cells=new List<MeshFilter>();
  Material cement=null;MeshFilter ret=null,board=null,post=null,profile=null;
  MeshFilter skin57=null,wall57=null,front57=null,back57=null;
  var layers57=new List<MeshFilter>(4);
  var library=root.transform.Find("Локальная библиотека EFT");
  foreach(var go in root.scene.GetRootGameObjects()){
   if(go==root||go.name=="Passazh service yard"){
    foreach(var f in go.GetComponentsInChildren<MeshFilter>(true)){
     var shape=f.sharedMesh;if(!shape)continue;
     string n=shape.name;
     if(n.StartsWith("Joinery ",StringComparison.Ordinal)){cells.Add(f);continue;}
     if(n=="Return105|Д047|frame"){profile=f;continue;}
     if(n=="1:11|1:11|skin"){skin57=f;continue;}
     if(n=="27|1:11|wood"||n=="27|1:11|cast"||n=="37|1:11|frame"||n=="37|1:11|cast"){
      layers57.Add(f);continue;
     }
     if(n=="1:11|1:11|wall"){wall57=f;continue;}
     if(n=="Д057 · штукатурка"){front57=f;continue;}
     if(n=="Д057 · откос"){back57=f;continue;}
     if(n=="Return105|Д057|frame"){ret=f;continue;}
     if(n=="Return105|Д057|board"){board=f;continue;}
     if(n=="Д075 · входное полотно"){post=f;continue;}
     if(n=="28|a:10|cement"){cement=f.GetComponent<MeshRenderer>()?.sharedMaterial;continue;}
     if(n.Length<7||n[0]!='Д'||n[4]!='|')continue;
     int id=Number(n,1);
     if(id==0)continue;
     if(n.EndsWith("|door",StringComparison.Ordinal))frames[id]=f;
     if(n.EndsWith("|mullion",StringComparison.Ordinal))leaves[id]=f;
     if(n.EndsWith("|hinge",StringComparison.Ordinal))handles[id]=f;
    }
   }
   foreach(var door in go.GetComponentsInChildren<Door>(true)){
    string n=door.name;
    if(n.StartsWith("YardLeaf_",StringComparison.Ordinal))pivots[Number(n,9)]=door.transform;
    else {
     int id=n.StartsWith("Passage Д",StringComparison.Ordinal)?Number(n,9):
       n.StartsWith("PZ",StringComparison.Ordinal)?Number(n,2):0;
     if(id>0&&id!=170&&id!=171){arms.Add((door.transform,id));counts[id]++;}
    }
   }
  }
  int moved=0,stays=0,gates=0;
  var finishes=new DoorFinish161(owner);
  foreach(var b in bays)if(Yard(owner,library,pivots[b.id],frames[b.id],b,finishes))gates++;
  if(LocalLibrary.DoorTimber160(out var wood,out var skin,out var secondSteel)){
   foreach(var arm in arms)if(Swing(arm.door,arm.id,counts[arm.id]==2,wood,skin,finishes))moved++;
  }
  var metal=ServiceSteel(pivots[180]);
  if(metal)for(int i=1;i<leaves.Length;i++)if(Fixed(leaves[i],handles[i],frames[i],metal,i,finishes))stays++;
  string result=$"P160 doors serviced={gates}/10 timber={moved}/120 fixed={stays}/53 cells={cells.Count}";
  int staff=Staff(owner,profile,frames,arms);
  bool east=East(owner,frames[57],ret,board,skin57,wall57,front57,back57);
  bool steel=Post(metal,post,finishes);
  int secondary=east?LowerSecondary57(owner,layers57):0;
  result+=$" staff={staff}/8 east={east} steel={steel} secondary={secondary}";
  Finish(owner,cement,east,stays==53,cells,ref result);
  return result+finishes.Apply(secondSteel);
 }
}

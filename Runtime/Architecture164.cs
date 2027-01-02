using System;
using System.Collections.Generic;
using UnityEngine;
using EFT.Interactive;
using V=UnityEngine.Vector3;

internal static class Architecture164 {
 static bool At(V p,float x,float z,float r=1)=>Mathf.Abs(p.x-x)<r&&Mathf.Abs(p.z-z)<r;
 static bool AlignBreach(Door d){
  if(!d||!d.Operatable||!d.CanBeBreached||!d.CanInteractWithBreach||
     d.Id==null||!d.Id.StartsWith("passazh_public_",StringComparison.Ordinal)||
     d.DoorAxis!=WorldInteractiveObject.EDoorAxis.Y||
     d.DoorForward!=WorldInteractiveObject.EDoorAxis.Z||!d.Handle)return false;
  // The two hands of a paired door have opposite world headings. EFT expects
  // the local axis along each panel, from hinge to handle, for the kick.
  var span=d.transform.InverseTransformPoint(d.Handle.position);
  if(Mathf.Abs(span.x)<.35f||Mathf.Abs(span.z)>.15f)return false;
  d.DoorForward=span.x>0?WorldInteractiveObject.EDoorAxis.X:WorldInteractiveObject.EDoorAxis.XNegative;
  return true;
 }
 static bool Has(Transform t,string key){
  while(t){if(t.name.Contains(key,StringComparison.Ordinal))return true;t=t.parent;}return false;
 }
 static void FixedDoor(MeshFilter original){
  // Only the leaf across the opening is bolted. Leave the existing outward leaf intact.
  var t=original.transform;
  var copy=UnityEngine.Object.Instantiate(t.gameObject,t.parent);
  copy.name="Д012 • задвижка";
  copy.transform.localScale=V.Scale(t.localScale,new V(.935f,1,1));
  copy.transform.rotation=Quaternion.AngleAxis(-90,V.up)*t.rotation;
  var hit=copy.GetComponent<MeshCollider>();
  copy.transform.position=new V(47,-2.566f,10.972f);
  if(hit)hit.enabled=true;
 }
 static bool Keg(MeshRenderer r,Transform stocks){
  var b=r.bounds;
  if(b.size.y<.46f||b.size.y>.91f||b.min.y<4.16f||b.min.y>4.26f||b.size.x>.82f||b.size.z>.82f)return false;
  // Use the traversal layer of Roof127's rails. On Terrain the native
  // obstacle probe classifies the keg as ground even at the correct height.
  int traversal=LayerMask.NameToLayer("LowPolyCollider");
  if(traversal<0)return false;
  if(!stocks||!r.transform.parent||!r.transform.parent.parent)return false;
  var key=r.transform.parent.parent.name.Split(' ')[0];
  var stock=stocks.Find("Stock "+key);
  if(stock&&stock.TryGetComponent<MeshCollider>(out var prior)){
   if(prior.isTrigger||prior.attachedRigidbody||!prior.enabled)return false;
   prior.enabled=false;
  }
  var c=new GameObject("Passage • keg");
  c.layer=traversal;c.transform.SetParent(r.transform.parent,true);
  c.transform.position=b.center;
  var box=c.AddComponent<BoxCollider>();
  // The vault probe accepts at most 0.41 m of uninterrupted lip. Bounds of
  // the rotated render mesh include the hose, beyond the circular body.
  float d=Mathf.Min(Mathf.Min(b.size.x,b.size.z),.38f);
  box.size=new V(d,b.size.y-.015f,d);
  return true;
 }
 internal static string Install(GameObject root){
  int tables=0,flakes=0,barrels=0,box=0,leaf=0,show=0,steel=0,cargo=0,breach=0,capOverlaps=0;
  var owner=root.GetComponent<Models126>();
  var stocks=root.transform.Find("Stock collision");
  bool panel=false,rubble=false;
  var all=new List<MeshFilter>();var terrace=new HashSet<string>();
  foreach(var g in root.scene.GetRootGameObjects()){
   foreach(var door in g.GetComponentsInChildren<Door>(true))if(AlignBreach(door))breach++;
   if(g.name=="Stock collision")stocks=g.transform;
   if(g.name=="Passazh_SearchBindings")
    foreach(var a in g.GetComponentsInChildren<WorldInteractiveObject>(true))
     if(a.Id=="passazh_search_s150_2_10"){
      a.transform.Rotate(0,180,0,Space.World);box++;
     }
   foreach(var f in g.GetComponentsInChildren<MeshFilter>(true)){
    if(!f.sharedMesh)continue;
    all.Add(f);
    string n=f.sharedMesh.name;
    if(n.StartsWith("Coffee_table_02",StringComparison.Ordinal)&&f.transform.parent&&f.transform.parent.parent){
     string key=f.transform.parent.parent.name;
     if(key.StartsWith("P105_r:07-",StringComparison.Ordinal))terrace.Add(key.Substring(5,7));
    }
    if(n.StartsWith("Boiler_Control_Panel_A",StringComparison.Ordinal)&&Has(f.transform,"Fit160_r:02-04"))panel=true;
    if(n.StartsWith("debris_rubble_pile",StringComparison.Ordinal)&&Has(f.transform,"Fit160_2:38-16"))rubble=true;
   }
  }
  foreach(var f in all){
   string n=f.sharedMesh.name;
   if(n=="Д012|b:11|mullion"){FixedDoor(f);leaf++;continue;}
   if(!f.TryGetComponent<MeshRenderer>(out var r))continue;
   // The two models use data anchors, while the level owns separate solid boxes.
   // Snap each original collider to its updated visual rather than duplicating it.
   if(stocks&&(n=="cardboard_box"||n=="Box_opened_07_LOD0")&&At(r.bounds.center,3.10f,13.47f,.92f)){
    var key=n=="cardboard_box"?"V19_1:Л5_0822":"V19_1:Л5_0820";
    if(Has(f.transform,key)){
     var source=stocks.Find("Stock "+key);
     if(source&&source.TryGetComponent<BoxCollider>(out var solid)&&solid.enabled)
      source.position+=r.bounds.center-solid.bounds.center;
    }
   }
   if(n=="Old_Control_Panel_A_LOD0"&&Coating164.Enamel(f,r,owner))steel++;
   if(n.StartsWith("Plant_cargo_",StringComparison.Ordinal)&&Coating164.Hardware(f,owner))cargo++;
   if(n is "47trim|Терраса|cast" or "47trim|Терраса|zinc")
    capOverlaps+=Coating164.TerraceCaps(f,owner,n=="47trim|Терраса|cast" ? .15708f : .0036552f);
   if(n.StartsWith("r:07-",StringComparison.Ordinal)&&n.EndsWith("|part",StringComparison.Ordinal)&&terrace.Contains(n.Substring(0,7))){
    r.enabled=false;tables++;continue;
   }
   if((rubble&&(n=="2:38-16|2:38|part"||(n.StartsWith("Bricks_Rubble",StringComparison.Ordinal)&&At(r.bounds.center,-49.4f,-14.4f))))||
      (panel&&n=="r:02-04|r:02|part")||
      n.StartsWith("84|Служебный настил|",StringComparison.Ordinal)||
      n is "92|Кровля и изоляторы|zinc" or "92|Кровля и изоляторы|iron" or
      "47trim|Площадка связиста|flood" or "47trim|Площадка связиста|soil" or
      "37|r:06|brick" or "37|r:06|cement" or "37|r:06|dust" or "37|r:06|paint" or "37|r:06|lime" or "37|r:06|flood"){
    r.enabled=false;flakes++;
    if(n=="2:38-16|2:38|part"&&f.TryGetComponent<Collider>(out var c))c.enabled=false;
   }
   if(n.StartsWith("Beer_Barrel",StringComparison.OrdinalIgnoreCase)&&r.enabled&&Keg(r,stocks))barrels++;
  }
  foreach(var l in root.GetComponentsInChildren<Light>(true))
   if(l.name=="2:38-20"&&l.type==LightType.Spot){
    l.intensity*=1.32f;l.range*=1.12f;l.spotAngle=Mathf.Min(l.spotAngle+8f,132);show++;
   }
  Physics.SyncTransforms();
  return $"P164 leaf={leaf} panel={panel} rubble={rubble} terrace={tables} flakes={flakes} toolbox={box} stage={show} kegs={barrels} enamel={steel} cargo={cargo} breach={breach} capOverlaps={capOverlaps} "+Landings164.Fit(root,all);
 }
}

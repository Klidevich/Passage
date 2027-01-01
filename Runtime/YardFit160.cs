using UnityEngine;
// The two yard tiles retain the 160 taxi poses. The L7 tile is now baked
// from Stair161, with the same ramps, opening and supports as in this scene.
internal static class YardFit160 {
 internal static bool Taxi(string id,Transform t){
  float x,z,yaw;
  switch(id){
   case "s:15-01":x=36.62f;z=-46.41f;yaw=43.8f;break;
   case "s:15-02":x=43.71f;z=-47.81f;yaw=66.3f;break;
   case "s:15-03":x=50.58f;z=-46.25f;yaw=79.7f;break;
   default:return false;
  }
  t.SetPositionAndRotation(new Vector3(x,t.position.y,z),Quaternion.Euler(0,yaw,0));
  return true;
 }
 static void ClearStairs(Transform root){
  var library=root.Find("Локальная библиотека EFT");
  if(library)foreach(string item in new[]{
   "Story73_a:Л7_0 · Towel_02","Story73_b:Л7_0 · Brick_broken_03",
   "V19_a:Л7_1746 · Audio_tape_02","V19_a:Л7_1747 · bottle_broken_003",
   "V19_a:Л7_1748 · bottle_broken_003","V19_a:Л7_1749 · Book_03",
   "V19_b:Л7_0588 · Brick_broken_04","V19_b:Л7_0589 · shoe_hall_boots_2",
   "V19_b:Л7_0590 · Brick_broken_03","V19_b:Л7_0591 · paper_musor2",
   "V19_b:Л7_0592 · bottle_broken_003","V27_a:Л7_0 · bottle_broken_003",
   "V27_b:Л7_0 · paper_musor1","V37_a:Л7_0#22 · paper_musor2",
   "V37_a:Л7_1#20 · bottle_broken_003","V37_b:Л7_0#9 · paper_musor2",
   "V37_b:Л7_1#0 · bottle_broken_003","V46_a:Л7_0#0 · paper_musor1",
   "V46_b:Л7_0#0 · paper_musor1","Passage92_a:Л7 · City_PostOffice_Paper1",
   "Passage92_b:Л7 · bottle_broken_005"
  }){
   var tr=library.Find(item);
   if(tr)tr.gameObject.SetActive(false);
  }
  // The slash in a renderer name such as "37/zinc" is literal. Find()
  // treats it as a hierarchy separator. Match the stable mesh keys instead.
  // Version 37 shares batches with the breaker and vent. Version 92 shares
  // batches with adjacent rooms. Remove only complete local triangles.
  bool Lower(Vector3 p)=>p.x>-52.70f;
  bool Upper(Vector3 p)=>p.y<.08f&&p.x>-52.90f&&p.z>52.40f&&p.z<53.32f;
  bool Room(Vector3 p)=>p.x>-52.9f&&p.x<-47.1f&&p.z>50.1f&&p.z<57.9f;
  foreach(var f in root.GetComponentsInChildren<MeshFilter>()){
    var src=f.sharedMesh;
    if(!src)continue;
    string key=src.name;
    if(key.StartsWith("28|a:Л7|",System.StringComparison.Ordinal)||
       key.StartsWith("28|b:Л7|",System.StringComparison.Ordinal)||
       key.StartsWith("46|a:Л7|",System.StringComparison.Ordinal)||
       key.StartsWith("46|b:Л7|",System.StringComparison.Ordinal)||
       key=="27|a:Л7|soil"||key=="27|a:Л7|flood"||key=="27|b:Л7|soil"||key=="27|b:Л7|flood"){
     f.gameObject.SetActive(false);
     continue;
    }
    System.Func<Vector3,bool> inside;
    if(key.StartsWith("37|b:Л7|",System.StringComparison.Ordinal))inside=Lower;
    else if(key.StartsWith("37|a:Л7|",System.StringComparison.Ordinal))inside=Upper;
    else if(key.StartsWith("92|Следы a 21|",System.StringComparison.Ordinal)||
            key.StartsWith("92|Следы b 6|",System.StringComparison.Ordinal))inside=Room;
    else continue;
    if(!src.isReadable||src.subMeshCount!=1)continue;
    Vector3[] v=src.vertices;int[] t=src.triangles;
    var to=f.transform.localToWorldMatrix;
    var keep=new System.Collections.Generic.List<int>(t.Length);
    for(int i=0;i<t.Length;i+=3){
     var a=to.MultiplyPoint3x4(v[t[i]]);
     var b=to.MultiplyPoint3x4(v[t[i+1]]);
     var c=to.MultiplyPoint3x4(v[t[i+2]]);
     if(inside(a)&&inside(b)&&inside(c))continue;
     keep.Add(t[i]);keep.Add(t[i+1]);keep.Add(t[i+2]);
    }
    if(keep.Count==t.Length)continue;
    if(keep.Count==0){f.gameObject.SetActive(false);continue;}
    var copy=LocalLibrary.OwnStairMesh(Object.Instantiate(src));
    copy.name=src.name;copy.triangles=keep.ToArray();
    f.sharedMesh=copy;
  }
 }
 static bool Landing(Transform root){
  var runs=root.Find("Подвал/b:Л7 Лестница котельной/b:Л7-01 · Два лестничных марша");
  var guard=root.Find("Дворовые корпуса/a:Л7 Лестница котельной/a:Л7-01 · Два лестничных марша");
  var slab=root.Find("Дворовые корпуса/a:Л7 Лестница котельной/Конструкция и следы");
  if(!runs||!guard||!slab)return false;
  if(Mathf.Abs(runs.position.x+50)>.01f||Mathf.Abs(runs.position.z-54)>.01f||
     Mathf.Abs(guard.position.x+50)>.01f||Mathf.Abs(guard.position.z-54)>.01f)return false;
  var parts=new[]{slab.Find("floor"),slab.Find("soffit"),runs.Find("stairs"),
                  runs.Find("concrete"),runs.Find("railing"),guard.Find("railing")};
  var filters=new MeshFilter[parts.Length];var hit=new MeshCollider[parts.Length];
  for(int i=0;i<parts.Length;i++){
   if(!parts[i])return false;
   filters[i]=parts[i].GetComponent<MeshFilter>();
   hit[i]=parts[i].GetComponent<MeshCollider>();
   if(!filters[i]||!filters[i].sharedMesh||(i!=1&&!hit[i]))return false;
  }
  var ramps=new System.Collections.Generic.List<BoxCollider>(3);
  foreach(var box in parts[2].GetComponentsInChildren<BoxCollider>())
   if(box.enabled&&box.name=="flight63")ramps.Add(box);
  if(ramps.Count!=3||hit[2].enabled)return false;
  if((parts[2].position-Stair161.Origin).sqrMagnitude<.000001f)return true;
  string Name(int i)=>filters[i].sharedMesh.name;
  var meshes=new[]{Stair161.Slab(Name(0),true,false),Stair161.Slab(Name(1),false,true),
    Stair161.Flights(Name(2)),Stair161.Landing(Name(3)),Stair161.Rails(Name(4),false),
    Stair161.Rails(Name(5),true)};
  var floorHit=LocalLibrary.OwnStairMesh(Stair161.Slab(Name(0)+" solid",true,true));
  // Save both original charts before moving either pivot. They are used
  // only to verify the identity of the rest of the baked layout.
  Visibility97.NoteL7(filters[0],meshes[0],filters[1],meshes[1]);
  for(int i=0;i<parts.Length;i++){
   parts[i].SetPositionAndRotation(Stair161.Origin,Quaternion.identity);
   filters[i].sharedMesh=LocalLibrary.OwnStairMesh(meshes[i]);
   if(hit[i])hit[i].sharedMesh=i==0?floorHit:meshes[i];
  }
  for(int i=0;i<ramps.Count;i++){
   Stair161.Ramp(i,out var centre,out var rotation,out var size);
   var box=ramps[i];
   box.transform.SetPositionAndRotation(Stair161.Origin+centre,rotation);
   box.size=size;box.center=Vector3.zero;
  }
  ClearStairs(root);
  return true;
 }
 internal static string Install(GameObject root){
  int contacts=0,poses=0;
  foreach(string id in new[]{"s:15-01","s:15-02","s:15-03"}){
   var body=root.transform.Find("Локальная библиотека EFT/"+id+" · Gazel_Taxi_off");
   var shell=root.transform.Find("Local contact volumes/Contact "+id+" taxi");
   if(!body||!shell||!Taxi(id,shell))continue;
   var off=body.position-shell.position;
   if(off.x*off.x+off.z*off.z<.000001f&&Vector3.Dot(body.right,shell.right)>.99999f)poses++;
   foreach(var box in shell.GetComponentsInChildren<BoxCollider>())if(box.enabled)contacts++;
  }
  bool moved=Landing(root.transform);
  Physics.SyncTransforms();
  return $"P160 yard taxi={poses}/3 contacts={contacts}/12 L7={moved}";
 }
}

internal static partial class LocalLibrary {
 internal static Mesh OwnStairMesh(Mesh mesh)=>linkSet?.StairMesh(mesh)??mesh;
 sealed partial class LocalSet09 {
  internal Mesh StairMesh(Mesh mesh)=>Temp(mesh);
  // The actual EFT sliding panel is a separate LOD0 mesh. Its source pose
  // parks it on the rear rail. Slide it to the B pillar and pull it inward
  // off the rail and into the aperture. Keep the original frame and glazing.
  static void ShutTaxi160(MeshFilter[] all,Transform tr){
   foreach(var f in all){
    if(f.name!="Gazel_Taxi_Side_Door_LOD0")continue;
    f.transform.position-=tr.right*1.012f+tr.forward*.098f;
    PassageClimate.Log.LogInfo("P160 taxi blue sliding panel seated");
    return;
   }
  }

  // Compress only the top of the bonnet. The field acts in metres on
  // both the bonnet and adjoining fenders; wheel rims and the sill stay
  // undisturbed. No replacement mesh, decal renderer or frame callback.
  static Vector3 Crease160(Vector3 d,Vector3 axis,Vector3 side){
   float x=Vector3.Dot(d,axis),z=Vector3.Dot(d,side);
   float ridge=Mathf.Clamp01(1f-Mathf.Abs(x+2.88f+.20f*z)*3.95f);
   float span=Mathf.Clamp01(1f-Mathf.Abs(z-.30f)*1.13f);
   // Fade off before the small centre grille triangles and keep the
   // undamaged half of the bonnet tied to its original cross-member.
   float flank=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.46f,z));
   float f=ridge*span*flank*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.80f,1.10f,d.y));
   return (axis*.071f+Vector3.up*.172f)*f;
  }

  void Exhaust160(MeshFilter[] all){
   if(!plant)return;
   var unit=plant.Find("Hall_3_Boiler_system");
   if(!unit||!unit.TryGetComponent<BoxCollider>(out var shell))return;
   foreach(var f in all){
    if(f.name!="Extractor_Hood_LOD0"||!f.sharedMesh||!f.sharedMesh.isReadable)continue;
    var src=f.sharedMesh;
    var points=src.vertices;
    var to=f.transform.localToWorldMatrix;
    var inv=to.inverse;
    var local=unit.worldToLocalMatrix;
    float low=float.MaxValue,high=float.MinValue;
    for(int k=0;k<points.Length;k++){
     var w=to.MultiplyPoint3x4(points[k]);
     low=Mathf.Min(low,w.y);high=Mathf.Max(high,w.y);
    }
    if(Mathf.Abs(low-1.655f)>.012f||Mathf.Abs(high-2.524f)>.012f)return;
    // The intake and flared shoulder are kept at full detail. Only the
    // last ring of the existing vertical duct rises into the 6.36 m soffit.
    for(int k=0;k<points.Length;k++){
     var w=to.MultiplyPoint3x4(points[k]);
     w.y=w.y>high-.002f?6.372f:w.y+(2.295f-low);
     points[k]=inv.MultiplyPoint3x4(w);
    }
    var raised=Temp(UnityEngine.Object.Instantiate(src));
    raised.name=src.name;raised.vertices=points;raised.RecalculateBounds();
    f.sharedMesh=raised;
    // The old single contact enclosed the free space under the hood from
    // floor to duct. Fit it to the two wall boilers and use the exact
    // raised surface for impacts, retaining the metal ballistic owner.
    for(int k=0;k<points.Length;k++)points[k]=local.MultiplyPoint3x4(to.MultiplyPoint3x4(points[k]));
    var hit=Temp(UnityEngine.Object.Instantiate(src));
    hit.name="Hall_3 extractor collision";hit.vertices=points;hit.RecalculateBounds();
    unit.gameObject.AddComponent<MeshCollider>().sharedMesh=hit;
    shell.center=new Vector3(.04f,1.262f,.408f);
    shell.size=new Vector3(1.61f,2.524f,.46f);
    PassageClimate.Log.LogInfo("P160 boiler extractor clear=2.295 top=6.372 contact=wall+hood");
    return;
   }
  }
 }
}

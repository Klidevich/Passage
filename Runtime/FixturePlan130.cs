using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

// Aperture ownership in Layout (ОКxxx|room|glass). The factory annexes
// have their own editor-built windows. The gatehouse is a blind room.
internal static class FixturePlan130 {
 internal static bool HasWindow(string room) {
  if(room==null||room.Length!=4||room[1]!=':')return false;
  if(room[0]=='r')return room=="r:02"||room=="r:03"||room=="r:04";
  if(room[0]=='2'&&room[2]=='Г')return room[3]>='1'&&room[3]<='3';
  if(room[2]=='Л')return (room[0]=='1'||room[0]=='2')&&room[3]=='4';
  if(!char.IsDigit(room[2])||!char.IsDigit(room[3]))return false;
  int i=(room[2]-'0')*10+room[3]-'0';
  if(room[0]=='a')return i>=1&&i<=20&&i!=15;
  if(room[0]!='1'&&room[0]!='2')return false;
  return (i>=5&&i<=9)||(i>=13&&i<=18)||(i>=20&&i<=(room[0]=='1'?38:40));
 }

 internal static string Room(string name) {
  if(name==null)return null;
  int colon=name.IndexOf(':');
  if(colon<1||colon+2>=name.Length||"12bar".IndexOf(name[colon-1])<0)return null;
  return name.Substring(colon-1,4);
 }

 internal static bool Powered(string name) {
  if(name=="Теплообменники • боковой отражатель")return false;
  var id=Room(name);
  if(id==null)return true;
  if(name.StartsWith("Window120 ",StringComparison.Ordinal))return HasWindow(id);
  // Lit escape routes end at room thresholds. A cellar stockroom,
  // washroom, back office or kitchen has no independent source.
  return HasWindow(id)||id[2]=='Л'||id[0]=='r'||id=="1:01"||id=="1:02"||
   id=="2:01"||id=="2:02"||id=="b:01"||id=="b:02"||
   id=="b:27"||id=="b:28"||id=="b:29"||id=="b:30"||id=="b:31";
 }

 internal static string Install(GameObject root) {
  int dark=0;
  foreach(var l in root.GetComponentsInChildren<Light>(true)){
   if(Powered(l.name))continue;
   l.enabled=false;l.intensity=0;dark++;
   var lens=l.transform.Find("Светильник");
   if(lens&&lens.TryGetComponent<MeshRenderer>(out var r))r.enabled=false;
   if(l.transform.parent&&l.transform.parent.name.StartsWith("Plafond119 ",StringComparison.Ordinal)){
    var diffuser=l.transform.parent.Find("diffuser");
    if(diffuser&&diffuser.TryGetComponent<MeshRenderer>(out var mr))mr.enabled=false;
   }
  }
  return "PASSAZH FIXTURES darkSources="+dark+" "+LocalLibrary.FitLamps130(root);
 }
}

internal static partial class LocalLibrary {
 internal static string FitLamps130(GameObject root) =>
  linkSet==null?"standard fittings":linkSet.FitLamps130(root);

 // One set per live source. Keep all submeshes in place and switch only the
 // glass slots, without allocating per-frame materials or editing shared assets.
 internal sealed class Diffuser130 {
  readonly List<(MeshRenderer mesh,Material[] on,Material[] off)> parts=
   new List<(MeshRenderer,Material[],Material[])>();
  bool lit;
  internal void Add(MeshRenderer mesh,Material[] on,Material[] off){
   parts.Add((mesh,on,off));
   mesh.sharedMaterials=off;
  }
  internal void Show(bool value){
   if(value==lit)return;
   lit=value;
   foreach(var part in parts)if(part.mesh)part.mesh.sharedMaterials=value?part.on:part.off;
  }
 }
 internal static Diffuser130 FindDiffuser130(Light source)=>linkSet?.LookupDiffuser130(source);

 internal static Vector3 FixtureSize132(string id)=>LocalSet09.FixtureSize132(id);
 sealed partial class LocalSet09 {
  internal static Vector3 FixtureSize132(string id)=>lamps130[(int)InteriorShade130(id,false)].size;
  readonly Dictionary<Light,Diffuser130> diffusers130=new Dictionary<Light,Diffuser130>();
  Material darkLens130;
  Material DarkLens130(){
   if(darkLens130)return darkLens130;
   darkLens130=Temp(new Material(Lookup("Passage/Local09")){name="Unlit diffuser"});
   darkLens130.SetColor("_Tint",new Color(.31f,.30f,.267f));
   darkLens130.SetFloat("_VExPower",0f);
   darkLens130.DisableKeyword("PASSAGE_RIGID102");
   return darkLens130;
  }
  internal Diffuser130 LookupDiffuser130(Light source)=>
   diffusers130.TryGetValue(source,out var group)?group:null;
  // The library shares one glass slot across warm and cool fixtures.
  // Keep the template, housing and switched-off glass intact.
  readonly Dictionary<Color,Material> litGlass130=new Dictionary<Color,Material>();
  Material[] MatchGlass130(Light main,Material[] on){
   if(!yardGlow||!yardGlow.HasProperty("_Color"))return on;
   Material[] result=null;
   for(int i=0;i<on.Length;i++){
    if(on[i]!=yardGlow)continue;
    var tint=main.color;
    if(!litGlass130.TryGetValue(tint,out var lens)){
     lens=Temp(new Material(yardGlow){name="Lit diffuser"});
     lens.SetColor("_Color",Color.Lerp(tint,Color.white,.46f));
     litGlass130.Add(tint,lens);
    }
    if(result==null)result=(Material[])on.Clone();
    result[i]=lens;
   }
   return result??on;
  }
  void LinkLens130(Light main,MeshRenderer mesh,Material[] on,Material[] off){
   if(!main){mesh.sharedMaterials=off;return;}
   if(!diffusers130.TryGetValue(main,out var group))diffusers130.Add(main,group=new Diffuser130());
   group.Add(mesh,MatchGlass130(main,on),off);
  }
  // Existing local reader normalises the longest horizontal axis to X.
  // Use only the client's mesh and material references for each variant.
  enum Shade130 { Linear, Twin, Grid, Dome, Brass, Spot, Pendant }
  sealed class Fitting130 {
   internal readonly string level,node,model;
   internal readonly Vector3 size;
   internal Fitting130(string level,string node,string model,float x,float y,float z){
    this.level=level;this.node=node;this.model=model;size=new Vector3(x,y,z);
   }
  }
  static readonly Fitting130[] lamps130={
   new Fitting130("13","49496","Fluorescent_lamp_01_source_on",1.27f,.15f,.171f),
   new Fitting130("13","41434","Fluorescent_lamp_02_source_on",1.41f,.165f,.19f),
   new Fitting130("372","22673","lamp_square_rezerv_destroyable",.626f,.071f,.626f),
   new Fitting130("191","42274","Lamp_Chalet_01_destroyable",.52f,.095f,.52f),
   new Fitting130("191","58034","Lamp_SummerHotel_destroyable",.664f,.067f,.145f),
   new Fitting130("379","18800","Lamp_cube_metal_02_on_destroyable",.202f,.305f,.202f),
   new Fitting130("373","14553","Lamp_Rectangle_01",.73f,.547f,.73f)
  };

  static Shade130 YardShade130(string id) {
   if(id.StartsWith("HallLight_",StringComparison.Ordinal))return Shade130.Pendant;
   if(id=="TyreCounter"||id=="Workshop_Desk"||id=="HallPanelLight"||
      id.StartsWith("Storage_6",StringComparison.Ordinal))return Shade130.Grid;
   if(id.StartsWith("YardPorch_",StringComparison.Ordinal)||
      id.StartsWith("Linen_126",StringComparison.Ordinal)||
      id.StartsWith("Linen_111",StringComparison.Ordinal))return Shade130.Brass;
   if(id.StartsWith("Transit_005",StringComparison.Ordinal)||id.StartsWith("Motor_07",StringComparison.Ordinal)||
      id.StartsWith("Grove_",StringComparison.Ordinal)||id.StartsWith("Yard_144_",StringComparison.Ordinal))return Shade130.Dome;
   if(id.StartsWith("Market_14",StringComparison.Ordinal))return Shade130.Spot;
   if(id.StartsWith("Workshop_",StringComparison.Ordinal)||id.StartsWith("Loading_",StringComparison.Ordinal)||
      id.StartsWith("Yard_09",StringComparison.Ordinal)||id.StartsWith("Tyre",StringComparison.Ordinal))return Shade130.Twin;
   return Shade130.Linear;
  }

  static void SelectYardLamp130(string[] row) {
   if(row[13]!="warm"&&row[13]!="cool")return;
   var type=YardShade130(row[3]);
   if(type==Shade130.Linear)return;
   var part=lamps130[(int)type];
   // Keep the bracket in contact with its original soffit. The spot is
   // placed relative to the new underside when FitYard creates it.
   float top=Num(row[6])+Num(row[11]);
   row[0]=part.level;row[1]=part.node;row[2]=part.model;
   string Value(float n)=>n.ToString("0.####",CultureInfo.InvariantCulture);
   row[6]=Value(top-part.size.y);row[9]=Value(part.size.x);
   row[10]=Value(part.size.z);row[11]=Value(part.size.y);
  }

  sealed class ShadePart130 {
   internal MeshFilter source;
   internal Material[] off,on;
   internal bool diffuser;
  }
  // References belong to one LocalSet09 and die with it. Sharing the mesh
  // avoids a second read of the scene and never brings along a stock script.
  readonly Dictionary<Shade130,List<ShadePart130>> styles130=new Dictionary<Shade130,List<ShadePart130>>();

  bool Lens130(Shade130 type,string mesh,string material) {
   switch(type){
    case Shade130.Linear:case Shade130.Twin:case Shade130.Grid:
     return mesh.IndexOf("_glass",StringComparison.OrdinalIgnoreCase)>=0;
    case Shade130.Dome:return material.StartsWith("Lab_yellow_light",StringComparison.OrdinalIgnoreCase);
    default:return material.IndexOf("emissive",StringComparison.OrdinalIgnoreCase)>=0;
   }
  }

  void RememberYardLamp130(GameObject host,string id,Light main) {
   var type=YardShade130(id);
   var pieces=new List<ShadePart130>();
   foreach(var filter in host.GetComponentsInChildren<MeshFilter>()){
    var renderer=filter.GetComponent<MeshRenderer>();
    if(!renderer||!filter.sharedMesh)continue;
    Material[] off=renderer.sharedMaterials;
    var on=(Material[])off.Clone();
    bool diffuser=false;
    for(int i=0;i<off.Length;i++){
     if(!yardGlow||!Lens130(type,filter.sharedMesh.name,off[i]?off[i].name:""))continue;
     on[i]=yardGlow;off[i]=DarkLens130();diffuser=true;
    }
    if(diffuser)LinkLens130(main,renderer,on,off);
    if(diffuser&&on.Length==1)renderer.shadowCastingMode=ShadowCastingMode.Off;
    pieces.Add(new ShadePart130{source=filter,off=off,on=on,diffuser=diffuser});
   }
   if(!styles130.ContainsKey(type)&&pieces.Count!=0)styles130.Add(type,pieces);
  }

  static Shade130 InteriorShade130(string id,bool compact) {
   if(compact||id[2]=='Л')return Shade130.Spot;
   switch(id){
    case "1:03":case "1:10":case "1:37":case "1:38":
    case "2:03":case "2:10":case "2:12":case "2:24":case "2:40":
    case "a:07":case "a:09":case "a:15":
    case "b:08":case "b:12":case "b:22":case "b:33":case "b:34":
    case "b:35":case "b:36":case "b:37":case "b:38":case "b:39":return Shade130.Dome;
    case "1:14":case "1:15":case "1:17":case "1:18":case "1:22":
    case "1:23":case "1:24":case "1:25":case "1:31":case "1:35":
    case "a:02":case "a:10":case "a:13":case "a:19":return Shade130.Grid;
    case "1:28":case "1:32":case "1:33":case "1:34":case "1:36":
    case "2:07":case "2:29":case "2:30":case "2:31":case "2:33":case "2:38":return Shade130.Pendant;
    case "1:19":case "1:27":case "2:32":case "2:34":
    case "2:35":case "2:37":case "2:39":return Shade130.Brass;
    case "2:08":case "2:09":case "2:36":case "2:19":return Shade130.Spot;
    case "1:07":case "1:08":case "1:16":case "1:29":case "1:30":
    case "2:13":case "2:16":case "a:11":case "a:12":case "a:14":
    case "a:18":case "b:03":case "b:04":case "b:05":case "b:18":return Shade130.Twin;
   }
   return id[0]=='2'?Shade130.Grid:Shade130.Linear;
  }

  bool Replace130(Transform parent,string room,Vector3 basePoint,float cap,bool compact,Light main,Material steel) {
   var type=InteriorShade130(room,compact);
   if(!styles130.TryGetValue(type,out var source)||source.Count==0)return false;
   var spec=lamps130[(int)type];
   var size=spec.size;
   // Do not widen a mounting pad on the low cellar ceilings.
   if(room[0]=='b'&&size.x>.88f)size.x=.88f;
   if(room[0]=='b'&&type==Shade130.Dome)size.x=size.z=.36f;
   if(type==Shade130.Spot&&cap-basePoint.y<.31f)size.y=Mathf.Max(.12f,cap-basePoint.y);
   if(size.y>cap-basePoint.y+.01f)size.y=Mathf.Max(.045f,cap-basePoint.y);
   var frame=source[0].source.transform.parent;
   var mounting=Node("Fixture130 "+room+" "+type,parent);
   // Mount the stock canopy against its actual soffit. The model
    // includes the shade and neck. Keep the beam independent of the mesh.
    basePoint.y=cap-size.y;
    mounting.transform.position=basePoint;
   var body=Node("Body",mounting.transform);
   body.transform.localScale=Vector3.Scale(frame.parent.localScale,
             new Vector3(size.x/spec.size.x,size.y/spec.size.y,size.z/spec.size.z));
   var pose=Node("Pose",body.transform);
   pose.transform.localPosition=frame.localPosition;
   pose.transform.localRotation=frame.localRotation;
   pose.transform.localScale=frame.localScale;
   foreach(var item in source){
    var tr=item.source.transform;
    var piece=Node(item.source.sharedMesh.name,pose.transform);
    piece.transform.localPosition=tr.localPosition;
    piece.transform.localRotation=tr.localRotation;
    piece.transform.localScale=tr.localScale;
    piece.AddComponent<MeshFilter>().sharedMesh=item.source.sharedMesh;
    var mesh=piece.AddComponent<MeshRenderer>();
    if(item.diffuser)LinkLens130(main,mesh,item.on,item.off);
    else mesh.sharedMaterials=item.off;
    mesh.shadowCastingMode=main&&item.diffuser&&item.on.Length==1?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
   }
   return true;
  }

  // Authored steel housings include suspension wires in the same mesh.
  // Read their bottom and top before hiding them, preserving both contacts.
  static bool CeilingPan130(string label) {
   return label.EndsWith("Потолочный плафон",StringComparison.Ordinal)||
          label.EndsWith("Плафон над площадкой",StringComparison.Ordinal)||
          label.EndsWith("· Плафон",StringComparison.Ordinal)||
          label.EndsWith("· Рабочая лампа",StringComparison.Ordinal)||
          label.EndsWith("· Подвесная лампа",StringComparison.Ordinal)||
          label.EndsWith("· Подвесной фонарь",StringComparison.Ordinal)||
          label.EndsWith("· Лампа",StringComparison.Ordinal)||
          label.EndsWith("· Люстра",StringComparison.Ordinal)||
          label.StartsWith("1:10-09 ",StringComparison.Ordinal)||label.StartsWith("1:10-10 ",StringComparison.Ordinal);
  }

  public string FitLamps130(GameObject root) {
   var receivers=root.GetComponentsInChildren<MeshRenderer>(true);
   Light[] lamps=root.GetComponentsInChildren<Light>(true);
   Material steel=null;
   foreach(var r in receivers)if(r.sharedMaterial&&r.sharedMaterial.name.Equals("zinc",StringComparison.OrdinalIgnoreCase)){
    steel=r.sharedMaterial;break;
   }
   int replaced=0,lit=0,missing=0,duplicates=0;
   // The refitted service buildings already have working ceiling fittings.
   // Preserve the practical and remove the old lower pan from the same bay.
   var practicals=Array.FindAll(lamps,l=>l.type==LightType.Spot&&l.enabled&&l.intensity>0&&
    l.name.StartsWith("Passage120 Yard ",StringComparison.Ordinal)&&
    !l.name.StartsWith("Passage120 Yard YardPorch_",StringComparison.Ordinal));
   var parent=Node("Lighting fittings",root.transform).transform;
   void Hide(MeshRenderer rr){
    if(!rr||rr.forceRenderingOff)return;
    rr.forceRenderingOff=true;muted.Add(rr);
   }
   void Fit(string room,Vector3 p,float cap,bool compact,MeshRenderer old,Transform service) {
    Light main=null;
    foreach(var l in lamps){
     if(l.type!=LightType.Spot||(l.transform.position-p).sqrMagnitude>.0576f||
        FixturePlan130.Room(l.name)!=room||l.name.StartsWith("Fill",StringComparison.Ordinal))continue;
     main=l;break;
    }
    bool powered=main&&main.isActiveAndEnabled&&main.intensity>0&&FixturePlan130.Powered(main.name);
    bool redundant=false;
    if(room[0]=='a')foreach(var l in practicals){
     var d=l.transform.position-p;
     if(Mathf.Abs(d.y)>.96f||d.x*d.x+d.z*d.z>1.45f*1.45f)continue;
     redundant=true;break;
    }
    if(redundant){
     if(main){main.enabled=false;main.intensity=0;}
     duplicates++;
    }else{
     if(!Replace130(parent,room,p,cap,compact,powered?main:null,steel)){missing++;return;}
     replaced++;
     if(powered)lit++;
    }
    Hide(old);
    if(main){
     var lens=main.transform.Find("Светильник");
     if(lens)Hide(lens.GetComponent<MeshRenderer>());
     if(!service&&main.transform.parent&&main.transform.parent.name.StartsWith("Plafond119 ",StringComparison.Ordinal))
      service=main.transform.parent;
    }
    if(service)foreach(var m in service.GetComponentsInChildren<MeshRenderer>(true))Hide(m);
   }
   foreach(var rr in receivers){
    if(!rr.enabled||rr.forceRenderingOff||!rr.transform.parent||!rr.TryGetComponent<MeshFilter>(out var f)||
       !f.sharedMesh||!f.sharedMesh.name.EndsWith("|top",StringComparison.Ordinal))continue;
    var label=rr.transform.parent.name;
    if(!CeilingPan130(label))continue;
    var room=FixturePlan130.Room(label);
    if(room==null)continue;
    var bounds=rr.bounds;
    var p=bounds.center;p.y=bounds.min.y;
    bool compact=label.Contains("над площадкой")||label.EndsWith("· Плафон",StringComparison.Ordinal)||
                 room=="b:06"||room=="b:13"||room=="b:28"||room=="1:04";
    Fit(room,p,bounds.max.y,compact,rr,null);
   }
   foreach(var l in lamps){
    if(l.type!=LightType.Spot||!l.name.EndsWith(" MainSpot",StringComparison.Ordinal))continue;
    var holder=l.transform.parent;
    if(!holder||!holder.name.StartsWith("Plafond119 ",StringComparison.Ordinal))continue;
    bool flush=holder.name=="Plafond119 1:01 service"||holder.name=="Plafond119 1:32 service";
    if(!flush&&!holder.Find("pan"))continue;
    var id=FixturePlan130.Room(l.name);
    if(id==null)continue;
    if(flush){
     var style=InteriorShade130(id,false);
     if(!styles130.TryGetValue(style,out var parts)||!parts.Exists(x=>x.diffuser)){
      foreach(var src in holder.GetComponentsInChildren<Light>(true)){src.enabled=false;src.intensity=0;}
      missing++;
      continue;
     }
     Fit(id,holder.position,holder.position.y+FixtureSize132(id).y,false,null,holder);
     continue;
    }
    var top=holder.position.y;
    foreach(var part in holder.GetComponentsInChildren<MeshRenderer>())top=Mathf.Max(top,part.bounds.max.y);
    Fit(id,holder.position,top,false,null,holder);
   }
   // The long gallery previously had one source for 70 m. Pool light over
   // the decision points and leave the thresholds between them in shade.
   // Every beam has a real ceiling fixture and a switchable diffuser.
   foreach(var seed in lamps){
    if(seed.name!="Passage120 2:01 MainSpot"&&seed.name!="Passage120 2:02 MainSpot")continue;
    if(!seed.enabled||seed.type!=LightType.Spot||seed.intensity<=0)continue;
    string room=FixturePlan130.Room(seed.name);
    bool along=room=="2:01";
    foreach(var axis in along?new[]{-11.9f,.25f,26.8f,39.6f}:new[]{16.65f,33.6f}){
     var point=along?new Vector3(axis,seed.transform.position.y,11.5f):new Vector3(-15,seed.transform.position.y,axis);
     var g=UnityEngine.Object.Instantiate(seed.gameObject,seed.transform.parent);
     g.name="Passage120 "+room+" service "+axis.ToString(System.Globalization.CultureInfo.InvariantCulture);
     g.transform.position=point;
     var l=g.GetComponent<Light>();
     foreach(var lamp in g.GetComponentsInChildren<Light>(true))lamp.intensity*=along?.45f:.39f;
     l.range=Mathf.Min(l.range,5.25f);
     l.spotAngle=Mathf.Min(l.spotAngle,78f);
     l.innerSpotAngle=Mathf.Min(l.innerSpotAngle,46f);
     foreach(var part in g.GetComponentsInChildren<MeshRenderer>(true))part.enabled=false;
     if(Replace130(parent,room,point,8.74f,false,l,steel)){replaced++;lit++;}
     else {g.SetActive(false);missing++;}
    }
   }
   // Three early emergency fixtures never went through the service lamp
   // path. Preserve the existing light, switch and beam direction.
   foreach(var main in lamps){
    if(main.name!="b:01-cold"&&main.name!="b:01-warm"&&main.name!="b:27-10")continue;
    var lens=main.transform.Find("Светильник");
    if(!lens||!lens.TryGetComponent<MeshRenderer>(out var old)||old.forceRenderingOff)continue;
    bool tunnel=main.name=="b:27-10";
    var p=old.bounds.center;p.y=tunnel?-.46f:-.345f;
    if(!Replace130(parent,tunnel?"b:27":"b:01",p,-.16f,main.name!="b:01-cold",main,steel)){missing++;continue;}
    Hide(old);
    var housing=main.transform.Find("Корпус светильника");
    if(housing)Hide(housing.GetComponent<MeshRenderer>());
    if(tunnel)foreach(var panel in receivers)
     if(panel&&panel.TryGetComponent<MeshFilter>(out var f)&&f.sharedMesh&&
        f.sharedMesh.name=="b:27-10|b:27|top")Hide(panel);
    replaced++;
   }
   int emissive=0;
   foreach(var entry in styles130)if(entry.Value.Exists(x=>x.diffuser))emissive++;
   return $"styles={styles130.Count} lenses={emissive} changed={replaced} lit={lit} missing={missing} duplicates={duplicates}";
  }
 }
}

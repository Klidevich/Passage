using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using EFT.Interactive;
using TarkovSDK.Editor;
using UnityEngine;
using UnityEngine.Rendering;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  readonly Dictionary<string,Transform> hinges = new Dictionary<string,Transform>();
  int yardBuilt, yardCount, yardLeaves, yardLamps;
  Material yardGlow;
  Mesh stackShell;
  Transform plant;
  int plantSurfaces,laundrySurfaces,tyreSurfaces,workshopSurfaces,storageSurfaces,loadingSurfaces,marketSurfaces,cargoSurfaces;
  int streetSurfaces,roofSurfaces;
  // Clear original ground plants around the paths, including their outer leaves.
  static bool WestPaving(float x,float z){
   if(x<-72 || x>-50 || z<-63 || z>3)return false;
   if(z>-16.5f && x<-60 && (x>-63.45f || z> -2.05f || z<-13.6f || (x>-69.45f && x<-65)))return true;
   if(z<-26.5f && z>-55 && (Mathf.Abs(x+56)<1.46f || (x<-53 && x>-59 && Mathf.Abs(z+28)<1.47f)))return true;
   if(z<-54 && Mathf.Abs(x+60.5f)<1.4f)return true;
   return (Mathf.Abs(x+62)<1.52f) ||
          (Mathf.Abs(z+38.06f)<1.55f && x<-56.5f) ||
          (Mathf.Abs(z+49.32f)<2.78f && x>-69.45f && x<-62.8f) ||
          (z>-54.98f && z<-51 && x>-67.5f) ||
          (z>-56.55f && z<-53.54f && x>-62f) ||
          (z>-42.95f && z<-38.98f && x>-68.5f && x<-58.5f) ||
          (Mathf.Abs(z+27.81f)<4.25f && Mathf.Abs(x+64.5f)<5f);
  }
  Shader autoGlass;
  Vector3? liftCentre;

  // The editor and the local scene reader consume the same dimensions, in metres.
  IEnumerable<string[]> YardRows(PassageRoot root) {
   yardGlow=root.GetComponentsInChildren<MeshRenderer>()
    .Select(r=>r.sharedMaterial).FirstOrDefault(m=>m&&m.name.Equals("Glow",StringComparison.OrdinalIgnoreCase));
   // The map's window shader is loaded with the scene, outside the shader registry.
   autoGlass=Resources.FindObjectsOfTypeAll<Shader>().FirstOrDefault(s=>s.name=="Passage/Glazing63" && s.isSupported);
   foreach(var parent in root.go.scene.GetRootGameObjects()){
    var stack=parent.name=="Passazh service yard"?parent.transform.Find("Yard_BrickStack"):null;
    if(stack){
     stackShell=stack.GetComponent<MeshCollider>().sharedMesh;
     plant=stack.parent;
    }
    foreach(var door in parent.GetComponentsInChildren<Door>(true))
     if(door.name.StartsWith("YardLeaf_",StringComparison.Ordinal))
      hinges.Add(door.name,door.transform);
   }
   using var stream=typeof(LocalLibrary).Assembly.GetManifestResourceStream("Passage.Yard");
   using var reader=new StreamReader(stream);
   string line;
   while((line=reader.ReadLine())!=null) {
    if(line.Length==0||line.StartsWith("#"))continue;
    var row=line.Split('\t');
    if(row.Length!=14||row[4]!="yard")throw new InvalidDataException("Malformed yard reference");
    // Keep the crossing in West Square readable between the two lampposts.
    // No collision, foliage beds or searchable containers are removed.
    if(row[13]=="visual"&&(row[3]=="Grove_097_newspaper_1"||row[3]=="Grove_098_box_juice_creased"||
       row[3]=="Grove_143_City_Leaves_A"||row[3]=="Grove_144_City_Leaves_A"))continue;
    if(row[13]=="overhaul")liftCentre=new Vector3(Num(row[5]),Num(row[6]),Num(row[7]));
    SelectYardLamp130(row);
    yardCount++;
    yield return row;
   }
   foreach(var row in DispatchDesk132().Concat(GardenMargin132())){
    yardCount++;
    yield return row;
   }
  }

  static bool YardPart(string mode,string name) {
   // Some scene roots include several independent LOD renderers at the same origin.
   if(Regex.IsMatch(name,@"(?i)_lod[ _]?[1-9]|_impostor|_billboard"))return false;
   if(mode=="service")return !Regex.IsMatch(name,@"(?i)wheel_F_L|tire_F_L");
   return true;
  }

  // Scene links use different tags from yard links. Ford uses a single
  // transparent lens material over both the seats and headlamp reflectors.
  static readonly Regex StreetVehicle = new Regex("^(truck|car|silver|burgundy|olive|petrol|service|freight|taxi|wreck|stripped)$");
  void WorkshopFinish(Material[] materials,MeshRenderer renderer,bool wreck,bool street=false,bool panesOnlyMode=false) {
   bool panesOnly=true;
   for(int i=0;i<materials.Length;i++){
    var source=materials[i];
    bool pane=source.name=="BMW5_E34_glass"||source.name=="Car_glass_D"||source.name=="glass"||source.name=="glass_dust";
    if(street && source.name.IndexOf("glass",StringComparison.OrdinalIgnoreCase)>=0)pane=true;
    panesOnly &= pane;
    if(panesOnlyMode && !pane)continue;
    var key=(street?"transit/":wreck?"workshop/":"e34/")+source.name;
    if(!styles.TryGetValue(key,out var finish)){
     if(pane){
      if(!autoGlass){
       if(materials.Length==1)renderer.enabled=false;
       PassageClimate.Log.LogWarning("Workshop pane shader unavailable: "+source.name);
       continue;
      }
      finish=Temp(new Material(autoGlass));
      finish.mainTexture=source.mainTexture;
      finish.SetColor("_Color",source.name=="LC_Glass_toned"
       ? new Color(.32f,.39f,.42f,.67f) : new Color(.55f,.65f,.66f,wreck?.16f:.12f));
      finish.SetFloat("_Shards126",1);
      finish.SetFloat("_Glossiness",.35f);
     }else{
      finish=Temp(new Material(source));
      // These atlases also contain upholstery, seals and instrument panels.
      finish.SetFloat("_Body",0);
      finish.SetFloat("_Veil",0);
      finish.SetFloat("_Wet",source.name=="Inside_D"?.08f:wreck?.14f:.205f);
      if(source.name=="Inside_D")finish.SetColor("_Tint",new Color(1.25f,1.21f,1.18f));
      if(source.name=="hull_crash_albedo" || source.name=="Hull_D")
       finish.SetColor("_Tint",new Color(.72f,.755f,.78f));
      if(source.name=="BMW5_E34_part_01"){
       finish.SetColor("_Tint",new Color(.79f,.91f,.95f));
       finish.SetFloat("_Finish104",2);
      }
     }
     finish.name=key;
     styles.Add(key,finish);
    }
    materials[i]=finish;
   }
   if(panesOnly)renderer.shadowCastingMode=ShadowCastingMode.Off;
  }

  // Keep the new masonry and windows in scene coordinates, sharing their
  // meshes with the ballistic surfaces and the existing model texture cache.
  void PlantFinish(string key,Material source,Color tint,float repeat,float yardWear=0){
   var tr=plant.Find("Plant_"+key);
   if(!tr || !tr.GetComponent<MeshFilter>().sharedMesh)throw new IOException("Missing plant surface "+key);
   var mat=Temp(new Material(source){name="Plant "+key});
   mat.mainTextureScale=Vector2.one*repeat;
   mat.SetColor("_Tint",tint);
   if(key.StartsWith("street_stop_",StringComparison.Ordinal)){
    // The booth and both canopies share weathered sheet stock. Keep the
    // ticket counter and the concrete landing out of the corrosion pass.
    bool painted=key=="street_stop_teal"||key=="street_stop_oxide";
    if(painted)mat.SetFloat("_Fleet78",1f);
    mat.SetFloat("_Wet",painted?.14f:.08f);
   }
   // Only the cloned finishes receive this treatment. The donor ladder and
   // folded tarp keep their original normal, colour and specular response.
   if(yardWear>0){
    mat.SetFloat("_YardWear",yardWear);
    mat.SetFloat("_Mix",yardWear==3?.6f:.26f);
    mat.SetFloat("_Wet",yardWear==3?.046f:.146f);
   }
   var rr=Temp(tr.gameObject.AddComponent<MeshRenderer>());
   rr.sharedMaterial=mat;
   rr.shadowCastingMode=ShadowCastingMode.TwoSided;
   // The small equipment assemblies use the same local materials as the
   // service buildings, but keep independent bounds and visibility.
   var equipment=plant.Find("Site equipment");
   if(equipment)foreach(Transform area in equipment){
    var part=area.Find("Plant_"+key);
    if(!part)continue;
    var surface=Temp(part.gameObject.AddComponent<MeshRenderer>());
    surface.sharedMaterial=mat;
    surface.shadowCastingMode=ShadowCastingMode.TwoSided;
   }
   if(key.StartsWith("roof_",StringComparison.Ordinal))roofSurfaces++;
   else if(key.StartsWith("wash_",StringComparison.Ordinal))laundrySurfaces++;
   else if(key.StartsWith("tyre_",StringComparison.Ordinal))tyreSurfaces++;
   else if(key.StartsWith("shop_",StringComparison.Ordinal))workshopSurfaces++;
   else if(key.StartsWith("store_",StringComparison.Ordinal))storageSurfaces++;
   else if(key.StartsWith("dock_",StringComparison.Ordinal))loadingSurfaces++;
   else if(key.StartsWith("market_",StringComparison.Ordinal))marketSurfaces++;
   else if(key.StartsWith("cargo_",StringComparison.Ordinal))cargoSurfaces++;
   else if(key.StartsWith("street_",StringComparison.Ordinal))streetSurfaces++;
   else if(!key.StartsWith("annex_",StringComparison.Ordinal)&&!key.StartsWith("stairs_",StringComparison.Ordinal)
     &&!key.StartsWith("perimeter_",StringComparison.Ordinal))plantSurfaces++;
  }

  void BoilerStack(GameObject host,GameModelData model) {
   if(!stackShell || stackShell.subMeshCount!=3)throw new IOException("Missing boiler stack surface");
   var materials=model.Parts.SelectMany(p=>p.Materials).Where(m=>m!=null).ToArray();
   Material Finish(string name,Color tint){
    var source=materials.First(m=>m.Name==name);
    var mat=Temp(new Material(Paint(source,"yard","Abandoned_power_smoke_tube")));
    mat.SetColor("_Tint",tint);
    mat.SetFloat("_Wet",.09f);
    mat.mainTextureScale=Vector2.one;
    return mat;
   }
   var brick=Finish("Custom_Brick_wall_VP",new Color(.97f,.84f,.76f));
   var baseRing=Finish("Custom_Concrete_rough",new Color(.83f,.81f,.78f));
   var soot=Finish("Custom_Brick_wall_VP",new Color(.22f,.19f,.17f));
   brick.mainTextureScale=soot.mainTextureScale=new Vector2(2,2.4f);
   host.AddComponent<MeshFilter>().sharedMesh=stackShell;
   host.AddComponent<MeshRenderer>().sharedMaterials=new[]{brick,baseRing,soot};
   PlantFinish("brick",brick,new Color(1.09f,.855f,.665f),.565f);
   PlantFinish("pier",brick,new Color(.87f,.646f,.49f),.565f);
   PlantFinish("stone",baseRing,new Color(.86f,.83f,.77f),.395f);
   PlantFinish("perimeter_sill",baseRing,new Color(.66f,.633f,.584f),.61f);
   PlantFinish("wash_concrete",baseRing,new Color(1.05f,1.025f,.936f),.51f);
   PlantFinish("wash_joint",baseRing,new Color(.37f,.37f,.32f),.64f);
   PlantFinish("wash_teal",baseRing,new Color(.24f,.84f,.89f),.72f);
   PlantFinish("wash_cream",baseRing,new Color(1.48f,1.32f,.92f),.70f);
   PlantFinish("tyre_joint",baseRing,new Color(.63f,.64f,.58f),.54f);
   PlantFinish("tyre_brick",brick,new Color(1.1f,.77f,.54f),.565f);
   PlantFinish("shop_stone",baseRing,new Color(.95f,.91f,.8f),.48f);
   PlantFinish("shop_brick",brick,new Color(1.06f,.78f,.61f),.565f);
   PlantFinish("store_concrete",baseRing,new Color(1.22f,1.15f,1.02f),.39f);
   PlantFinish("stairs_concrete",baseRing,new Color(1.29f,1.275f,1.21f),.393f);
   PlantFinish("stairs_cap",baseRing,new Color(.47f,.438f,.389f),.568f);
   PlantFinish("roof_cast",baseRing,new Color(.61f,.555f,.48f),.61f);
   PlantFinish("dock_concrete",baseRing,new Color(.525f,.535f,.519f),.39f);
   PlantFinish("dock_paint",baseRing,new Color(1.23f,.914f,.38f),.77f);
   foreach(string zone in new[]{"stop","lot","grove"})
    PlantFinish("street_"+zone+"_stone",baseRing,zone=="stop"?new Color(.31f,.29f,.253f):
     zone=="grove"?new Color(.419f,.395f,.358f):new Color(.596f,.576f,.515f),zone=="stop"?.68f:.46f);
   // Use local procedural ground materials, never tint the boiler concrete green.
   var ground=Temp(new Material(Lookup("Passage/Local09")));
   if(!ground.HasProperty("_ParkSurface"))throw new IOException("Missing garden shader");
   ground.EnableKeyword("PASSAGE_RIGID102");
   int kind=0;
   foreach(string key in new[]{"grove_soil","grove_grit","grove_walk","lot_paint"}){
    ground.SetFloat("_ParkSurface",++kind);
    PlantFinish("street_"+key,ground,Color.white,1);
   }
   PlantFinish("street_grove_cream",baseRing,new Color(.304f,.289f,.271f),.46f);
    var north=plant.Find("Rear_verge_soil");
    if(north){
     var soilRenderer=Temp(north.gameObject.AddComponent<MeshRenderer>());
     soilRenderer.sharedMaterial=plant.Find("Plant_street_grove_soil").GetComponent<MeshRenderer>().sharedMaterial;
     soilRenderer.shadowCastingMode=ShadowCastingMode.Off;
    }
   var meadow=Temp(new Material(ground){name="Courtyard and square grass"});
   meadow.DisableKeyword("PASSAGE_RIGID102");
   meadow.SetFloat("_ParkSurface",6);
   int patches=0;
   foreach(Transform bed in plant){
    if(!bed.name.StartsWith("Meadow_",StringComparison.Ordinal))continue;
    TrimWalk132(bed.GetComponent<MeshFilter>());
    var rr=Temp(bed.gameObject.AddComponent<MeshRenderer>());
    rr.sharedMaterial=meadow;
    rr.shadowCastingMode=ShadowCastingMode.Off;
    patches++;
   }
   if(patches==0)throw new IOException("Missing courtyard grass");
   Precast130();
   PlantFinish("store_brick",brick,new Color(1.19f,.785f,.588f),.567f);
   if(!autoGlass)throw new IOException("Missing plant glass shader");
   var glass=Temp(new Material(autoGlass){name="Plant glazing"});
   glass.SetColor("_Color",new Color(.49f,.57f,.55f,.34f));
   glass.SetFloat("_Glossiness",.46f);
   var panes=Temp(plant.Find("Plant_glazing").gameObject.AddComponent<MeshRenderer>());
   foreach(string zone in new[]{"lot","stop"}){
    var window=Temp(plant.Find("Plant_street_"+zone+"_glass").gameObject.AddComponent<MeshRenderer>());
    var clear=Temp(new Material(glass){name="Street glazing"});
    clear.SetColor("_Color",new Color(.58f,.63f,.62f,.17f));
    window.sharedMaterial=clear;
    window.shadowCastingMode=ShadowCastingMode.Off;
    streetSurfaces++;
   }
   panes.sharedMaterial=glass;
   panes.shadowCastingMode=ShadowCastingMode.Off;
   plantSurfaces++;
   var laundryGlass=Temp(new Material(glass){name="Laundry glazing"});
   laundryGlass.SetColor("_Color",new Color(.44f,.56f,.58f,.45f));
   laundryGlass.SetFloat("_Glossiness",.32f);
   var windows=Temp(plant.Find("Plant_wash_glass").gameObject.AddComponent<MeshRenderer>());
   windows.sharedMaterial=laundryGlass;
   windows.shadowCastingMode=ShadowCastingMode.Off;
   laundrySurfaces++;
   var garage=Temp(plant.Find("Plant_tyre_glass").gameObject.AddComponent<MeshRenderer>());
   garage.sharedMaterial=laundryGlass;
   garage.shadowCastingMode=ShadowCastingMode.Off;
   tyreSurfaces++;
   var shop=Temp(plant.Find("Plant_shop_pane").gameObject.AddComponent<MeshRenderer>());
   shop.sharedMaterial=laundryGlass;
   shop.shadowCastingMode=ShadowCastingMode.Off;
   workshopSurfaces++;
   var storage=Temp(plant.Find("Plant_store_pane").gameObject.AddComponent<MeshRenderer>());
   storage.sharedMaterial=laundryGlass;
   storage.shadowCastingMode=ShadowCastingMode.Off;
   storageSurfaces++;
  }

  // Reuse the stock split hoops and clamps, batched into one renderer.
  void StackHardware(GameObject host){
   var tr=host.transform;
   tr.localScale=Vector3.one;
   var parts=host.GetComponentsInChildren<MeshFilter>();
   var src=parts[0].GetComponent<MeshRenderer>().sharedMaterial;
   PlantFinish("annex_felt",src,new Color(.368f,.376f,.358f),.367f);
   PlantFinish("annex_tar",src,new Color(.149f,.146f,.134f),.533f);
   PlantFinish("annex_iron",src,new Color(.415f,.398f,.357f),.524f);
   PlantFinish("annex_sheet",src,new Color(.764f,.793f,.776f),.44f);
   PlantFinish("annex_zinc",src,new Color(1.026f,1.072f,1.081f),.683f);
   PlantFinish("annex_oxide",src,new Color(.689f,.328f,.175f),.86f);
   PlantFinish("annex_paint",src,new Color(.382f,.628f,.634f),.53f);
   PlantFinish("iron",src,new Color(.43f,.53f,.52f),.63f);
   PlantFinish("zinc",src,new Color(1.06f,1.1f,1.15f),.61f);
   PlantFinish("smoke",src,new Color(.35f,.34f,.33f),.42f);
   PlantFinish("wash_frames",src,new Color(.88f,.94f,.87f),.89f);
   PlantFinish("wash_steel",src,new Color(.4f,.42f,.39f),.68f);
   PlantFinish("tyre_steel",src,new Color(.38f,.4f,.404f),.87f);
   PlantFinish("tyre_zinc",src,new Color(1.38f,1.39f,1.44f),.69f);
   PlantFinish("tyre_blue",src,new Color(.21f,.73f,1.13f),.72f);
   PlantFinish("tyre_red",src,new Color(1.59f,.252f,.098f),.92f);
   PlantFinish("tyre_rubber",src,new Color(.144f,.12f,.081f),.96f);
   PlantFinish("shop_iron",src,new Color(.38f,.4f,.404f),.58f);
   PlantFinish("shop_zinc",src,new Color(1.38f,1.39f,1.44f),.35f);
   PlantFinish("shop_red",src,new Color(1.59f,.252f,.098f),.51f);
   PlantFinish("shop_green",src,new Color(.28f,.82f,.59f),.55f);
   PlantFinish("shop_hose",src,new Color(.144f,.12f,.081f),.96f);
   PlantFinish("store_iron",src,new Color(.344f,.387f,.367f),.61f);
   PlantFinish("roof_case",src,new Color(.53f,.625f,.606f),.61f);
   PlantFinish("roof_sheet",src,new Color(.875f,.921f,.911f),.45f);
   PlantFinish("roof_frame",src,new Color(.241f,.23f,.207f),.93f);
   PlantFinish("roof_flashing",src,new Color(.566f,.335f,.215f),.782f);
   PlantFinish("roof_shade",src,new Color(.063f,.065f,.054f),.38f);
   PlantFinish("roof_louvres",src,new Color(.45f,.505f,.472f),.524f);
   PlantFinish("dock_steel",src,new Color(.44f,.41f,.392f),.53f);
   PlantFinish("dock_zinc",src,new Color(.827f,.934f,.986f),.443f);
   PlantFinish("dock_blue",src,new Color(.27f,.735f,.871f),.74f);
   PlantFinish("dock_ochre",src,new Color(1.85f,1.044f,.19f),.684f);
   PlantFinish("dock_rubber",src,new Color(.144f,.137f,.106f),.92f);
   PlantFinish("dock_trim",src,new Color(.849f,.892f,.875f),.87f);
   PlantFinish("market_frame",src,new Color(.463f,.436f,.387f),.72f);
   PlantFinish("market_fixings",src,new Color(.689f,.618f,.52f),.83f);
   PlantFinish("market_ivory",src,new Color(1.878f,1.71f,1.226f),.75f);
   PlantFinish("market_wire",src,new Color(.15f,.157f,.134f),.85f);
   PlantFinish("store_zinc",src,new Color(1.173f,1.242f,1.228f),.63f);
   PlantFinish("store_rust",src,new Color(1.248f,.411f,.122f),.48f);
   PlantFinish("store_blue",src,new Color(.25f,.578f,.707f),.74f);
    PlantFinish("store_board",src,new Color(.718f,.806f,.72f),.6f);
   float Radius(float y)=>y<=15?Mathf.Lerp(1.7f,1.35f,(y-.61f)/14.39f):Mathf.Lerp(1.35f,1f,(y-15)/14f);
   var band=new List<CombineInstance>();
   var bounds=new Bounds();
   foreach(var part in parts){
    var matrix=tr.worldToLocalMatrix*part.transform.localToWorldMatrix;
    foreach(var v in part.sharedMesh.vertices)bounds.Encapsulate(matrix.MultiplyPoint3x4(v));
    part.GetComponent<MeshRenderer>().enabled=false;
   }
   for(int j=0;j<18;j++){
    float y=1.15f+1.62f*j;
    float d=(Radius(y)+.026f)*2;
    var frame=Matrix4x4.TRS(Vector3.up*y,Quaternion.Euler(0,15+45*(j%2),0),
     new Vector3(d/bounds.size.x,.09f/bounds.size.y,d/bounds.size.z));
    foreach(var part in parts)band.Add(new CombineInstance{mesh=part.sharedMesh,
     transform=frame*tr.worldToLocalMatrix*part.transform.localToWorldMatrix});
   }
   var hoops=Temp(new Mesh{name="Stack hoops"});
   hoops.CombineMeshes(band.ToArray(),true,true);
   host.AddComponent<MeshFilter>().sharedMesh=hoops;
   host.AddComponent<MeshRenderer>().sharedMaterial=src;

   // Round embedded step irons, including both returns into the masonry.
   var vertices=new List<Vector3>();
   var uv=new List<Vector2>();
   var triangles=new List<int>();
   for(int n=0;n<75;n++){
    float y=7.21f+n*.30f;
    float r=Radius(y);
    var path=new[]{new Vector3(-.2f,y,-r+.06f),new Vector3(-.2f,y,-r-.14f),
     new Vector3(-.18f,y,-r-.18f),new Vector3(-.14f,y,-r-.20f),new Vector3(.14f,y,-r-.20f),
     new Vector3(.18f,y,-r-.18f),new Vector3(.2f,y,-r-.14f),new Vector3(.2f,y,-r+.06f)};
    for(int j=0;j<path.Length;j++){
     var dir=(path[Math.Min(j+1,path.Length-1)]-path[Math.Max(j-1,0)]).normalized;
     var side=Vector3.Cross(dir,Vector3.up);
     for(int k=0;k<=8;k++){
      float a=Mathf.PI*.25f*k;
      int i=vertices.Count;
      vertices.Add(path[j]+.015f*(Mathf.Sin(a)*side+Mathf.Cos(a)*Vector3.up));
      uv.Add(new Vector2(k*.025f,j*.15f));
      if(j==0 || k==8)continue;
      triangles.Add(i-9);triangles.Add(i-8);triangles.Add(i);
      triangles.Add(i);triangles.Add(i-8);triangles.Add(i+1);
     }
    }
   }
   var steps=Temp(new Mesh{name="Stack access irons",vertices=vertices.ToArray(),uv=uv.ToArray(),triangles=triangles.ToArray()});
   steps.RecalculateNormals();
   steps.RecalculateTangents();
   var ladder=Node("Stack access irons",tr);
   ladder.transform.localRotation=Quaternion.Euler(0,-38,0);
   ladder.AddComponent<MeshFilter>().sharedMesh=steps;
   ladder.AddComponent<MeshRenderer>().sharedMaterial=src;
  }

  // The shelter's aluminium, wood and fluted sheet also occur elsewhere
  // in the city. Work on instance copies, never the scene material cache.
  void WeatherShelter(GameObject host,bool east) {
   foreach(var renderer in host.GetComponentsInChildren<MeshRenderer>()){
    var parts=renderer.sharedMaterials;
    for(int i=0;i<parts.Length;i++){
     var source=parts[i];
     if(!source||!source.HasProperty("_Tint"))continue;
     var skin=Temp(new Material(source){name=source.name+" terminal"});
     bool wood=source.name=="City_Wood_Wall";
     bool frame=source.name=="City_aluminium_clean";
     bool sheet=source.name=="City_Metal_Corrugated_grey";
     Color fade=wood?new Color(.61f,.48f,.33f):
      frame||sheet?(east?new Color(.443f,.412f,.353f):new Color(.36f,.42f,.39f)):
      new Color(.67f,.63f,.55f);
     skin.SetColor("_Tint",source.GetColor("_Tint")*fade);
     skin.SetFloat("_Mix",wood?.18f:.34f);
     skin.SetFloat("_Wet",wood?.056f:.12f);
     if(frame||sheet)skin.SetFloat("_Fleet78",1f);
     parts[i]=skin;
    }
    renderer.sharedMaterials=parts;
   }
  }

  void FitYard(GameObject host,string[] row,Vector3 size) {
   var mode=row[13];
   if(mode=="shelter")WeatherShelter(host,host.transform.position.x>43f);
   if(mode=="bands"){StackHardware(host);return;}
   if(row[3]=="Yard_030_Ladder_Fire_Escape_05"){
    // The ladder uses a tiling rust texture without the chimney strap atlas.
    var sheet=host.GetComponentInChildren<MeshRenderer>().sharedMaterial;
    // Local09 yard wear: painted shipping steel, market sheet, cotton fly.
    const float shipping=1, roofing=2;
    PlantFinish("perimeter_west",sheet,new Color(.861f,.908f,.896f),.463f,roofing);
    PlantFinish("perimeter_south",sheet,new Color(.887f,.919f,.915f),.492f,roofing);
    PlantFinish("perimeter_patch",sheet,new Color(.709f,.761f,.765f),.608f,roofing);
    PlantFinish("perimeter_frame",sheet,new Color(.339f,.359f,.354f),.684f,roofing);
    PlantFinish("market_zinc",sheet,new Color(1.05f,1.065f,1.02f),.43f,roofing);
    PlantFinish("market_green",sheet,new Color(.457f,.797f,.602f),.52f,roofing);
    PlantFinish("market_red",sheet,new Color(1.063f,.533f,.377f),.61f,roofing);
    PlantFinish("market_blue",sheet,new Color(.445f,.722f,.951f),.51f,roofing);
    PlantFinish("cargo_green",sheet,new Color(.425f,.683f,.539f),.513f,shipping);
    PlantFinish("cargo_red",sheet,new Color(1.001f,.465f,.355f),.52f,shipping);
    PlantFinish("cargo_locks",sheet,new Color(.932f,.872f,.774f),.74f,shipping);
    PlantFinish("cargo_blue",sheet,new Color(.437f,.634f,.939f),.48f,shipping);
    PlantFinish("cargo_zinc",sheet,new Color(1.056f,1.048f,.987f),.52f,roofing);
    PlantFinish("cargo_iron",sheet,new Color(.46f,.433f,.413f),.76f);
    PlantFinish("cargo_fittings",sheet,new Color(.774f,.731f,.653f),.81f,shipping);
    PlantFinish("cargo_yellow",sheet,new Color(1.576f,.991f,.319f),.71f);
    foreach(string zone in new[]{"stop","lot","grove"}){
     string id="street_"+zone+"_";
     if(zone=="stop"){
      PlantFinish(id+"steel",sheet,new Color(.398f,.404f,.36f),.79f);
      PlantFinish(id+"teal",sheet,new Color(.223f,.526f,.442f),.86f);
      PlantFinish(id+"cream",sheet,new Color(.94f,.843f,.695f),.72f);
      PlantFinish(id+"ochre",sheet,new Color(.86f,.584f,.331f),.91f);
      PlantFinish(id+"dark",sheet,new Color(.177f,.164f,.139f),.73f);
      PlantFinish(id+"oxide",sheet,new Color(.73f,.308f,.179f),.84f);
      continue;
     }
     PlantFinish(id+"steel",sheet,new Color(.51f,.545f,.492f),.83f);
     PlantFinish(id+"teal",sheet,zone=="lot"?new Color(.328f,.719f,1.178f):new Color(.249f,1.09f,1.037f),.66f);
     if(zone!="grove")PlantFinish(id+"cream",sheet,new Color(2.57f,2.4f,1.913f),.64f);
     PlantFinish(id+"ochre",sheet,new Color(2.392f,1.27f,.246f),.79f);
     PlantFinish(id+"dark",sheet,new Color(.226f,.251f,.235f),.67f);
     if(zone!="grove")PlantFinish(id+"oxide",sheet,new Color(1.885f,.393f,.246f),.72f);
    }
   }
   if(row[3].StartsWith("Motor_",StringComparison.Ordinal) && row[2]=="Chair_wood_01"){
    var timber=host.GetComponentInChildren<MeshRenderer>().sharedMaterial;
    foreach(string zone in new[]{"stop","lot","grove"})
     PlantFinish("street_"+zone+"_wood",timber,zone=="stop"?new Color(.868f,.727f,.531f):
      new Color(1.52f,1.23f,.923f),.493f);
   }
   if(row[3].StartsWith("Market_",StringComparison.Ordinal) && row[2]=="Tarp_04"){
    var tarp=host.GetComponentInChildren<MeshRenderer>().sharedMaterial;
    const float cloth=3;
    PlantFinish("market_canvas",tarp,new Color(.278f,.452f,.637f),.612f,cloth);
    PlantFinish("market_stripe",tarp,new Color(.83f,.731f,.569f),.612f,cloth);
   }
   if(row[3]=="Storage_Wrap"){
    var carton=host.GetComponentInChildren<MeshRenderer>().sharedMaterial;
    PlantFinish("store_kraft",carton,new Color(1.476f,1.203f,.966f),.84f);
    PlantFinish("store_paper",carton,new Color(1.85f,1.855f,1.746f),1.21f);
   }
   if(row[3]=="YardLeaf_196"||row[3]=="Yard_009_Gate_metall_01_L"){
    var colors=new MaterialPropertyBlock();
    foreach(var part in host.GetComponentsInChildren<MeshRenderer>()){
     part.GetPropertyBlock(colors);
     colors.SetColor("_Tint",new Color(.328f,.537f,.68f));
     part.SetPropertyBlock(colors);
    }
   }
   if(row[2]=="VAZ_2106_off"&&mode=="overhaul"){
    // Both axles sit on the runners. The bonnet on a 2106 hinges at the nose.
    var tr=host.transform;
    tr.localRotation*=Quaternion.AngleAxis(1.25f,Vector3.forward);
    var hingePoint=tr.TransformPoint(new Vector3(1.99f,.685f,-.328f));
    foreach(var mf in host.GetComponentsInChildren<MeshFilter>())
     if(mf.sharedMesh.name.IndexOf("2106_hood",StringComparison.OrdinalIgnoreCase)>=0)
      mf.transform.RotateAround(hingePoint,tr.forward,-52);
   }
   if(row[2]=="Vaz_2109_Crush"&&mode=="bodywork")
    host.transform.localRotation*=Quaternion.AngleAxis(1,Vector3.forward);
   var pos=host.transform.position;
   if(row[2].StartsWith("Gate_metall_01",StringComparison.Ordinal)&&pos.x>36&&pos.x<64&&pos.z>48&&pos.z<51){
    var props=new MaterialPropertyBlock();
    foreach(var part in host.GetComponentsInChildren<MeshRenderer>()){
     part.GetPropertyBlock(props);
     props.SetColor("_Tint",pos.x<45?new Color(1.04f,.47f,.33f):new Color(.53f,.78f,.69f));
     part.SetPropertyBlock(props);
    }
   }
   if(mode=="fixed" && row[2]=="Outside_Door_Metal_17_R_210-140_Door_L"
      && (host.transform.position-new Vector3(10.455f,.038f,50.952f)).sqrMagnitude<.0001f){
    // Cover the left reveal, leaving the latch at the edge of the moving leaf.
    var tr=host.transform;
    tr.localScale=Vector3.Scale(tr.localScale,new Vector3((size.x+.085f)/size.x,1.016f,1));
    tr.localPosition+=new Vector3(-.037f,-.004f,0);
   }
   if(mode=="left"||mode=="right") {
    if(!hinges.TryGetValue(row[3],out var hinge))throw new IOException("Missing hinge "+row[3]);
    // The door can already be open when the local meshes finish loading.
    var tr=host.transform;
    tr.SetParent(hinge,false);
    tr.localPosition=new Vector3((mode=="left"?1:-1)*size.x*.5f,0,0);
    if(row[3]=="YardLeaf_186"){
     // Hinge knuckles extend outside the skin. Seat the steel lip in the rebate.
     tr.localScale=Vector3.Scale(tr.localScale,new Vector3(1.056f,1.016f,1));
     tr.localPosition+=new Vector3(.020f,-.004f,0);
    }
    yardLeaves++;
   }
   if(mode!="warm"&&mode!="cool")return;
   // Register with District93's distance controller like the other practicals.
   bool entrance=row[3].StartsWith("YardPorch_",StringComparison.Ordinal);
   var mount=host.transform.position;
   if(entrance && host.GetComponentInChildren<MeshRenderer>() is MeshRenderer housing){
    // Keep the top of the original sconce on the canopy. Its brass lip
    // hides the recessed glass from eye level when it faces straight down.
    var before=housing.bounds;
    float tilt=row[3]=="YardPorch_200"?-54f:54f;
    host.transform.RotateAround(before.center,Vector3.right,tilt);
    host.transform.position+=Vector3.up*(before.max.y-housing.bounds.max.y);
   }
   var lamp=Node("Passage120 Yard "+row[3],host.transform);
   lamp.transform.position=mount+Vector3.down*.075f;
   lamp.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
   var light=lamp.AddComponent<Light>();
   light.type=LightType.Spot;
   light.color=mode=="warm"?new Color(1f,.77f,.47f):new Color(.78f,.91f,1f);
   // The three flush mounts are less than 14 cm from the leaf plane.
   // Aim towards the threshold to clear the top of the frame.
   bool flush=entrance&&(row[3]=="YardPorch_186"||row[3]=="YardPorch_187"||row[3]=="YardPorch_179");
   if(flush){
            lamp.transform.position+=Vector3.back*.38f;
            lamp.transform.rotation=Quaternion.LookRotation(Vector3.down+Vector3.back*.13f,Vector3.forward);
   }
   light.range=entrance?4.12f:6.45f;
        light.spotAngle=flush?124f:entrance?94f:105f;
        light.innerSpotAngle=flush?22f:entrance?41f:49f;
        light.intensity=flush?.58f:entrance?1.08f:4.75f;
   var position=mount;
   if(position.x>5 && position.x<28 && position.z>51 && position.z<66){
    // The ironing hall already has a working centre lamp. These flank it.
    bool pressing=position.x<15 && position.z>59;
    bool shower=position.x>22 && position.z>59;
    light.intensity=pressing?1.63f:shower?1.92f:position.x<17?3.46f:3.85f;
    if(pressing)light.color=new Color(1f,.88f,.71f);
   }
   if(row[3]=="HallPanelLight")light.intensity=3.15f;
   // Aim the existing cool pendant across the aisle, grazing the pump
   // housing. The warm tube covers the inlet on the other side of the pipe.
   if(row[3]=="HallLight_1"||row[3]=="HallLight_0"){
    bool cool=row[3]=="HallLight_1";
    var axis=cool?new Vector3(.65f,-1f,-.32f):new Vector3(.31f,-1f,.29f);
    lamp.transform.rotation=Quaternion.LookRotation(axis,Vector3.forward);
    light.range=cool?6.80f:6.45f;
    light.spotAngle=cool?110f:105f;
    light.innerSpotAngle=cool?57f:49f;
    light.intensity=cool?3.24f:2.16f;
   }
   if(row[3]=="TyreMachines")light.intensity=3.55f;
   if(row[3]=="TyreAir" || row[3]=="TyrePatch" || row[3]=="TyreDial"){
    light.range=5.1f;
    light.spotAngle=89;
    light.innerSpotAngle=42;
    light.intensity=row[3]=="TyreAir"?3.28f:3.75f;
   }
   if(row[3]=="TyreCounter")light.intensity=2.49f;
   if(row[3].StartsWith("Storage_",StringComparison.Ordinal)){
    bool outside=position.z<55;
    light.range=outside?5.71f:6.14f;
    light.spotAngle=outside?116:99;
    light.innerSpotAngle=outside?54:51;
    light.intensity=outside?3.15f:3.58f;
    if(mode=="warm")light.color=new Color(1f,.79f,.543f);
   }
   if(row[3].StartsWith("Loading_",StringComparison.Ordinal)){
    light.range=position.x<0?6.9f:5.48f;
    light.spotAngle=position.x<0?114:103;
    light.innerSpotAngle=position.x<0?58:45;
    light.intensity=position.x<0?4.7f:position.z<31?1.27f:position.x<26?1.12f:1.55f;
    if(mode=="warm")light.color=new Color(1f,.776f,.498f);
    // Aim the end tubes along the open strip between the two cargo rows.
    // The crate row (z=34.6) stays out of the core of the beam.
    if(row[3].StartsWith("Loading_40_",StringComparison.Ordinal)||
       row[3].StartsWith("Loading_42_",StringComparison.Ordinal)){
     var axis=new Vector3(position.x<26?.44f:-.44f,-1f,-.15f);
     lamp.transform.rotation=Quaternion.LookRotation(axis,Vector3.forward);
     light.spotAngle=74f;
     light.innerSpotAngle=32f;
    }
   }
   if(row[3].StartsWith("Market_",StringComparison.Ordinal)){
    light.range=4.88f;
    light.spotAngle=118;
    light.innerSpotAngle=64;
    light.intensity=mode=="warm"?1.9f:1.63f;
   }
   if(row[3].StartsWith("Cargo_",StringComparison.Ordinal)){
    bool inside=position.y<2.5f;
    light.range=inside?4.7f:5.25f;
    light.spotAngle=117;
    light.innerSpotAngle=69;
    light.intensity=inside?2.16f:2.55f;
   }
   if(row[3].StartsWith("Workshop_",StringComparison.Ordinal)){
    light.intensity=3f;
    if(row[3].StartsWith("Workshop_25_",StringComparison.Ordinal)){
     var jack=new Vector3(38.88f,.28f,64.21f);
     lamp.transform.rotation=Quaternion.LookRotation(jack-lamp.transform.position,Vector3.forward);
     light.spotAngle=72f;light.innerSpotAngle=37f;
    }
    if(position.x>45 && position.x<52 && position.z<58){
     light.color=new Color(1f,.846f,.641f);
     light.innerSpotAngle=65;
     light.intensity=row[3]=="Workshop_Desk"?5.25f:4.15f;
    }
   }
   // The car sits a metre closer to the fixtures than the adjacent workbenches.
   if(liftCentre.HasValue && !entrance) {
    var delta=host.transform.position-liftCentre.Value;
    if(Mathf.Abs(delta.x)<2f && Mathf.Abs(delta.z)<2.5f)
     light.intensity=delta.z<0?2.35f:3.85f;
   }
   if(row[3].StartsWith("Transit_",StringComparison.Ordinal)){
    // A weak tube in the outer bay and a confined warm pool over the desk.
    // The spot must fall off before it reaches the opposite side of the kerb.
    bool desk=row[3].StartsWith("Transit_005",StringComparison.Ordinal);
    light.range=desk?2.74f:3.74f;
    light.spotAngle=desk?87f:103f;
    light.innerSpotAngle=desk?39f:46f;
    if(row[3].StartsWith("Transit_002_",StringComparison.Ordinal)){
     // Keep the penumbra inside the outer posts of the 5.89 m shelter.
     light.spotAngle=93f;
     lamp.transform.rotation=Quaternion.LookRotation(new Vector3(0,-1f,-.175f),Vector3.forward);
    }
    light.intensity=desk?1.27f:mode=="warm"?.48f:.91f;
    light.color=desk?new Color(1f,.784f,.532f):mode=="warm"?
     new Color(.98f,.84f,.632f):new Color(.835f,.908f,.821f);
   }else if(row[3].StartsWith("Motor_",StringComparison.Ordinal)||
      row[3].StartsWith("Grove_",StringComparison.Ordinal)){
    light.range=4.86f;
    light.spotAngle=118;
    light.intensity=row[3].StartsWith("Grove_",StringComparison.Ordinal)?1.49f:mode=="warm"?2.42f:1.88f;
   }
   // Overlapping cones in the paper warehouse share a pale concrete floor.
  // Reserve headroom for the return from the floor and adjacent stacks.
  if(!entrance && position.x>-31 && position.x<-17 && position.z>55 && position.z<65)
   light.intensity*=.61f;
  else if(!entrance && light.intensity>3f)
   light.intensity*=.85f;
  light.shadows=LightShadows.Soft;
        // Simulate the wide diffuser at the shallow doors. A full-strength
        // shadow from the lintel otherwise cuts across the leaf at eye level.
        light.shadowStrength=flush?.18f:.91f;
   light.shadowBias=.012f;
   light.shadowNormalBias=.21f;
   light.shadowNearPlane=.085f;
   light.cullingMask=~LayerMask.GetMask("Player","FirstPerson","Hands")&~(1<<19);
   RememberYardLamp130(host,row[3],light);
   yardLamps++;
  }
 }
}

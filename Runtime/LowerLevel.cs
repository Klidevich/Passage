using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using TarkovSDK.Editor;
using P3=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 internal static void EmergencyLighting(GameObject root)=>linkSet?.LightsBelow(root.transform);
 sealed partial class LocalSet09 {
  const float BasementFloor=-2.6f;

  void Traces(Transform root,GameFiles files){
   FinishingPass(root,files);
   guard132=ReadFitting132(files,13,54736,"Plafond_lamp_02_A_on","Plafond_lamp_02_LOD0");
   stick132=ReadFitting132(files,29,1970,"glowstick_rezerv","chemlight_LOD0");
   var host=Node("Следы в подвале",root).transform;
   var drops=Pigment(files,5,549,"Blood_decal_D");
   var tracks=Pigment(files,5,1099,"Blood_decal_2_D");
   void Ground(Island clip,float x,float z,float w,float h,float yaw,string name="След"){
    var q=Quaternion.Euler(0,yaw,0);
    var direction=q*P3.forward;
    var start=new P3(x,BasementFloor+.0105f,z)-direction*(h*.5f);
    PrintOn(host,name,clip,w,h,direction,t=>start+q*P3.right*t);
   }
   void Wall(Island clip,float x,float z,P3 front,float baseY,float w,float h){
    var start=new P3(x,BasementFloor+baseY,z)+front.normalized*.005f;
    PrintOn(host,"Отпечаток",clip,w,h,P3.up,t=>start+P3.Cross(front.normalized,P3.up)*t);
   }
   Ground(new Island(RitualFloor()),49.79f,11.47f,3.28f,4.66f,90,"Волочение");
   Wall(new Island(SupperMark()),51.59f,13.264f,new P3(-1,0,-1),.807f,1.65f,1.6f);
   // Density changes along the walls. Marks step around both jambs,
   // the tarp and the rear chair, leaving the central silhouette intact.
   var eye=Pigment(files,43,916,"decals_cultists_sign_12");
   var ward=Pigment(files,43,675,"decals_cultists_sign_11");
   var omen=Pigment(files,43,552,"decals_cultists_sign_4");
   if(eye)eye.SetColor("_Tint",new Color(.23f,.096f,.041f));
   if(ward)ward.SetColor("_Tint",new Color(.082f,.048f,.031f));
   if(omen)omen.SetColor("_Tint",new Color(.47f,.275f,.115f));
   var upper=new P3(-1,0,-1);var lower=new P3(-1,0,1);
   Wall(new Island(eye),50.46f,8.606f,lower,.92f,1.30f,1.36f);
   Wall(new Island(ward),49.014f,15.84f,upper,.483f,1.49f,1.45f);
   Wall(new Island(omen),47.14f,13.964f,P3.right,.86f,1.31f,1.38f);
   void Marks(int seed,float x,float z,P3 normal,float low,float w=2.4f,float h=1.4f){
    // Align with the interior of the 120 mm wall, including the bevels.
    if(normal.x<0)z=normal.z<0?64.806f-x:x-41.806f;
    else x=47.157f;
    Wall(new Island(SupperScript(seed)),x,z,normal,low,w,h);
   }
   Marks(185,50.793f,9.038f,lower,.36f,1.522f,1.265f);
   Marks(204,49.071f,15.743f,upper,.95f,1.58f,1.32f);
   Marks(71,48.448f,6.609f,lower,.43f,2.77f,1.63f);
   Marks(45,52.543f,10.704f,lower,.29f,1.873f,1.796f);
   Marks(80,50.26f,14.54f,upper,.917f,1.527f,1.196f);
   Marks(26,52.806f,12.033f,upper,.64f,1.164f,1.608f);
   Marks(57,47.976f,16.863f,upper,.73f,1.51f,1.227f);
   Marks(94,47.158f,9.915f,P3.right,.87f,1.627f,1.392f);
   Marks(35,47.158f,12.804f,P3.right,.347f,1.07f,1.32f);
   Marks(169,47.15f,7.23f,P3.right,.63f,2.1f,1.671f);
   void Message(int seed,string message,float x,float z,P3 normal,float low,float w,float h){
    if(normal.x<0)z=normal.z<0?64.801f-x:x-41.801f;
    Wall(new Island(SupperScript(seed,message)),x,z,normal,low,w,h);
   }
   Message(133,"СЯДЬ",49.954f,0,upper,.653f,.935f,.316f);
   Message(434,"НАС БЫЛО",47.171f,14.07f,P3.right,1.56f,1.832f,.378f);
   Message(477,"ПЯТЬ",47.171f,13.858f,P3.right,1.17f,1.05f,.355f);
   Wall(new Island(drops,104,66,170,127,128),49.76f,15.083f,new P3(-1,0,-1),.13f,1.23f,.96f);
   Wall(new Island(tracks,3,82,138,254),51.14f,9.30f,new P3(-1,0,1),.29f,.98f,1.13f);
   Ground(new Island(tracks,140,101,183,167),45.79f,11.33f,.49f,.64f,83);
   Ground(new Island(drops,3,70,84,119,128),47.98f,11.54f,1.12f,.58f,7);
   // Independent atlas islands for the streak, palm drag, spatter and pools.
   Ground(new Island(tracks,8,1,133,72),-34.4f,56.74f,2.4f,1.2f,171);
   Ground(new Island(tracks,145,176,254,251),-14.9f,41.65f,1.1f,.88f,-58);
   Ground(new Island(drops,2,8,84,59,128),19.85f,11.2f,1.15f,.76f,8);
   Ground(new Island(drops,90,7,166,57,128),-22.24f,-14.53f,.78f,.69f,-23);
   Ground(new Island(drops,180,5,249,63,128),12.8f,-10.65f,.92f,.79f,-121);
   // The southbound drip trail starts in ServiceTracks at After_41.
   Wall(new Island(drops,104,66,170,127,128),40.94f,12.67f,P3.back,.20f,1.33f,1.58f);
   Wall(new Island(tracks,3,82,138,254),-13.627f,43.04f,P3.left,.13f,.91f,1.25f);
   Wall(new Island(drops,198,99,223,127,128),16,31.79f,P3.forward,.48f,.65f,.73f);
   Wall(new Island(drops,173,95,198,125,128),-35,55.124f,P3.forward,.24f,.75f,.91f);
  }
  // Resolve only the installed game's display meshes. The level reader omits
  // scripts and lower LODs. A missing model must never spawn an invisible light.
  GameModelData guard132,stick132;
  GameModelData ReadFitting132(GameFiles files,int level,int key,string model,string meshName) {
   try {
    var binding=SceneSources501.Find(level,key,model);
    level=binding.Level;key=binding.Id;model=binding.Name;
    var tree=GameSceneTree.ForPlacement(files,level,new long[]{key});
    var node=tree.Get(key);
    if(node==null||!(node.Name==model||node.Name.StartsWith(model+" (",StringComparison.Ordinal)))
     throw new InvalidOperationException("Unexpected root "+node?.Name);
    var data=GameModelReader.Model(files,tree,node,512);
    var names=string.Join(",",data.Parts.Select(p=>p.Mesh?.Name));
    PassageClimate.Log.LogInfo("Passazh stock132 "+model+" parts="+names);
    if(names.IndexOf(meshName,StringComparison.OrdinalIgnoreCase)<0)
     throw new InvalidOperationException("Missing first LOD");
    return data;
   } catch(Exception e){
    PassageClimate.Log.LogWarning("Passazh deferred "+model+" "+e.Message);
    return null;
   }
  }

  MeshRenderer FitBelow132(Transform parent,bool small) {
   var data=small?stick132:guard132;
   if(data==null)return null;
   var host=Node(small?"chemlight":"Plafond_lamp_02_A",parent);
   try {
    string match=small?"chemlight_LOD0":"Plafond_lamp_02_LOD0";
    var primary=data.Parts.First(p=>string.Equals(p.Mesh?.Name,match,StringComparison.OrdinalIgnoreCase));
    if(!System.Numerics.Matrix4x4.Decompose(primary.Matrix,out _,out var q,out _))
     throw new InvalidOperationException("Invalid attachment");
    // Spawn normalises the longest horizontal axis to X, then aligns the
    // bottom to the given plane. Preserve the mounting face of the lamp.
    var anchor=parent.localPosition;
    var heading=parent.localRotation;
    parent.localPosition=P3.zero;parent.localRotation=Quaternion.identity;
    try{
     Spawn(host,data,Quaternion.Inverse(Q(q)),new[]{"","",host.name,"StockLight132","finish","0",
      small?"0.0007":"-0.1379","0","0",small?"0.1383":"0.3349",small?"0.0164":"0.2325",small?"0.0164":"0.1406","-"});
    }finally{parent.localPosition=anchor;parent.localRotation=heading;}
    var all=host.GetComponentsInChildren<MeshRenderer>();
    var glass=all.First(m=>m.name.IndexOf(small?match:"glass",StringComparison.OrdinalIgnoreCase)>=0);
    foreach(var mr in all)mr.shadowCastingMode=ShadowCastingMode.Off;
    return glass;
   }catch(Exception e){
    host.SetActive(false);
    if(small)stick132=null;else guard132=null;
    PassageClimate.Log.LogWarning("Passazh deferred "+host.name+" "+e.Message);
    return null;
   }
  }

  void BindBelow132(Light lamp,MeshRenderer lens,Material glow){
   Material[] off=lens.sharedMaterials;
   var on=(Material[])off.Clone();
   for(int i=0;i<on.Length;i++){
    var original=off[i];
    if(!original||!original.HasProperty("_VExEmission")){on[i]=glow;continue;}
    var lit=Temp(new Material(original));
    lit.SetTexture("_VExEmission",glow.mainTexture);
    lit.SetFloat("_VExPower",glow.GetFloat("_VExPower"));
    lit.DisableKeyword("PASSAGE_RIGID102");
    on[i]=lit;
   }
   LinkLens130(lamp,lens,on,off);
  }

  Material Luminous(string name,Color colour,float gain){
   var tex=Temp(new Texture2D(1,1,TextureFormat.RGBA32,false,true));
   tex.SetPixel(0,0,colour);tex.Apply(false,true);
   var m=Temp(new Material(Lookup("Passage/Local09")){name=name,mainTexture=tex});
   m.SetTexture("_VExEmission",tex);m.SetFloat("_VExPower",gain);
   m.SetFloat("_Cut",.04f);m.DisableKeyword("PASSAGE_RIGID102");
   return m;
  }
  internal void LightsBelow(Transform root){
   ServiceGrates(root);
   BasementBrick(root);
   CellarStains(root);
   ServiceWiring(root);
   ServiceTracks(root);
   var service=Node("Питание от аккумуляторов",root).transform;
   var amber=Luminous("Amber lens",new Color(1,.51f,.212f),.52f);
   var red=Luminous("Ruby lens",new Color(1,.099f,.028f),.39f);
   var white=Luminous("Cold lens",new Color(.77f,.85f,.71f),.41f);
   var fire=Luminous("Пламя",new Color(1,.63f,.19f),1.71f);
   int lamps=0,fitted=0,sticks=0;
   MeshRenderer Part(Transform holder,PrimitiveType shape,Material m,P3 xyz,P3 sz){
    var go=Temp(GameObject.CreatePrimitive(shape));go.name=m.name;
    var col=go.GetComponent<Collider>();col.enabled=false;UnityEngine.Object.Destroy(col);
    go.transform.SetParent(holder,false);go.transform.localPosition=xyz;go.transform.localScale=sz;
    var mr=go.GetComponent<MeshRenderer>();mr.sharedMaterial=m;mr.shadowCastingMode=ShadowCastingMode.Off;
    return mr;
   }
   Light Beam(string id,P3 at,P3 dir,Color tint,float power,float radius,float angle){
    var l=Node("Passage120 "+id,service).AddComponent<Light>();
    l.transform.localPosition=at;l.color=tint;l.intensity=power;l.range=radius;
    l.cullingMask&=~(1<<19);
    if(angle>0){
     l.type=LightType.Spot;l.spotAngle=angle;l.innerSpotAngle=angle*.48f;
     l.transform.localRotation=Quaternion.LookRotation(dir.normalized,P3.forward);
     l.shadows=LightShadows.Soft;l.shadowNearPlane=.06f;l.shadowBias=.009f;l.shadowNormalBias=.183f;
    }else{l.type=LightType.Point;l.shadows=LightShadows.None;}
    return l;
   }
   void Cage(float x,float z,int mode,float yaw,float top=-.188f,float aim=.19f,float gain=1f,bool local=false){
    var at=new P3(x,top,z);
    var holder=Node("Аварийный свет "+(++lamps),service).transform;
    holder.localPosition=at;holder.localRotation=Quaternion.Euler(0,yaw,0);
    var light=mode==0?red:mode==1?amber:white;
    var tint=mode==0?new Color(1,.29f,.118f):mode==1?new Color(1,.71f,.425f):new Color(.72f,.81f,.686f);
    var lens=FitBelow132(holder,false);
    if(!lens)return;
    fitted++;
    var main=Beam("Emergency "+lamps,at-P3.up*.167f,holder.localRotation*new P3(aim,-1,0),tint,(mode==0?1.31f:mode==1?1.71f:1.04f)*gain,local?4.7f:5.75f,local?92:124);
    var spill=Beam("Emergency "+lamps+" Base",at-P3.up*.231f,P3.down,tint,.115f,1.23f,0);
    spill.transform.SetParent(main.transform,true);
    BindBelow132(main,lens,light);
   }
   // Different circuits. The switchbacks are legible, with dark stretches
   // along the straight runs. No light is placed behind a wall or above a slab.
   Cage(-36.36f,-1.43f,1,-17);
   Cage(-23.33f,-16.68f,1,-69);Cage(-18.91f,-9.07f,2,-76);
   Cage(-4.67f,-6.50f,1,60);Cage(1.37f,-13.26f,0,44);

   Cage(18.06f,3.3f,1,-90);
   Cage(-4.21f,33,1,0);Cage(12.96f,33,1,0);Cage(24.61f,33,1,0);
   Cage(28.075f,28.54f,1,90);Cage(28.075f,20.23f,0,90);
   // One small pool around a particular work surface or trail. Keep the
   // ceiling mounts inside the room and narrow these beams at the doors.
   void Work(float x,float z,int mode,float yaw,float gain)=>Cage(x,z,mode,yaw,-.16f,.246f,gain,true);
   Work(-11.621f,3.892f,1,39,.761f);
   Work(-17.408f,6.213f,2,125,.72f);


   Work(-17.946f,15.804f,1,41,.673f);

   Work(-19.459f,35.187f,2,-99,.93f);
   Work(-18.896f,29.729f,1,-57,.828f);
   Work(-10.699f,35.048f,1,-77,.85f);

   Work(-11.355f,19.852f,1,94,.824f);
   Work(.654f,15.748f,1,-31,.958f);

   Work(33.663f,15.423f,1,-24,.72f);

   Work(42.696f,14.986f,2,171,1.08f);

   Work(7.498f,6.894f,2,32,.863f);
   Work(30.412f,6.954f,1,56,.693f);
   Work(40.589f,6.771f,1,129,.814f);

   Work(-27.283f,-22.964f,2,153,.798f);
   Work(-24.984f,-27.377f,1,21,.773f);
   Work(-20.822f,-23.664f,0,-66,.577f);


   Work(-7.442f,-3.432f,1,178,.812f);
   Work(17.834f,33.014f,2,96,.781f);
   Work(9.692f,15.093f,1,156,.67f);
   Work(23.344f,6.724f,2,128,.743f);
   Work(-47.268f,-4.764f,2,145,.779f);
   Work(-16.312f,-23.966f,1,118,.629f);
   Work(-12.937f,6.897f,2,106,.691f);
   Work(-38.821f,56.288f,2,84,.814f);
   Cage(-21.26f,5.79f,2,85,-.16f,.19f,1.51f);
   Cage(40.81f,11.12f,1,16,-.16f,.28f,.61f);
   Cage(-18.4f,1.97f,1,45,-.16f);Cage(-12.2f,.96f,1,54,-.16f);
   Cage(-42.29f,56.11f,1,0,-.16f);Cage(-24.13f,56.11f,0,0,-.16f);
   Cage(-15.27f,51.58f,2,90,-.16f);Cage(-14.71f,39.88f,0,90,-.16f);
   Cage(-15.17f,30.26f,1,-18,-.16f,.69f,.76f);Cage(-14.84f,15.46f,0,90,-.16f);
   Cage(-9.03f,11.58f,2,0,-.16f,.19f,.81f);Cage(7.85f,11.44f,1,85,-.16f,.6f,.87f);
   Cage(21.54f,11.58f,1,-75,-.16f,.42f,.57f);Cage(34.15f,11.43f,2,0,-.16f);Cage(44.87f,11.5f,1,0,-.16f,.54f,.91f);
   Cage(-43.60f,.84f,1,12,-.16f);Cage(-28.2f,-20.71f,0,21,-.16f);Cage(-.26f,-20.04f,2,-37,-.16f);

   // A cold lamp grazes the broken brick face. Inside the beer store the red
   // lamp is canted towards the timber bracing rather than the passage floor.
   Cage(13.71f,7.36f,2,-14,-.16f,.68f,.84f);
   Cage(18.14f,8.19f,1,-90,-.16f,.43f,.64f);
   Cage(17.37f,11.67f,1,65,-.16f,.77f,.64f);
   // Each end of the service bypass has a light visible through the opening.
   Cage(-8.1f,33.57f,2,24,-.16f,.61f);
   Cage(29.35f,16.33f,1,-153,-.16f,.63f);
   // The placed wax references have irregular heights. Small emissive tips share
   // local pools of light instead of adding a shadow map for each wick.
   int wick=0;
   foreach(var row in anchors63){
    if(row.Length<12||!row[3].StartsWith("Rite_Lit_",StringComparison.Ordinal))continue;
    var point=new P3(Num(row[5]),Num(row[6])+Num(row[11])+.013f,Num(row[7]));
    Part(service,PrimitiveType.Sphere,fire,point,new P3(.011f,.027f,.011f));wick++;
   }
   var mint=new Color(.097f,.974f,.55f);
   var electric=new Color(.16f,.61f,1f);
   var orange=new Color(1f,.409f,.081f);
   var cherry=new Color(1f,.084f,.051f);
   var ice=new Color(.52f,.86f,1f);
   void Stick(float x,float z,float yaw,Color tint,float power,float span){
    var tube=Luminous("Колба "+x,tint,1.14f);
    var o=Node("Сигнальная палочка",service).transform;
    o.localPosition=new P3(x,BasementFloor,z);o.localRotation=Quaternion.Euler(0,yaw,0);
    var glass=FitBelow132(o,true);
    if(!glass)return;
    sticks++;
    bool blue=tint.b>tint.r&&tint.b>tint.g;
    // The shadow near plane is 45 mm. Keep the receiver below the ice tube outside it.
    bool fan=x==4.846f && z==-19.727f;
    var source=Beam("Chemical "+x,o.localPosition+P3.up*(fan?.115f:.21f),P3.down,tint,
     power*(fan?.67f:blue?.90f:.92f),span*(blue?1.27f:1.115f),0);
    BindBelow132(source,glass,tube);
   }
   Stick(-19.8f,5.08f,-34,mint,1.26f,2.23f);
   Stick(28.86f,32.96f,79,orange,1.23f,2.04f);
   Stick(4.1f,10.43f,27,electric,1.19f,2.13f);
   Stick(-30.866f,-19.537f,18,cherry,1.42f,2.14f);
   Stick(4.846f,-19.727f,-44,ice,1.02f,2.21f);
   Stick(9.436f,-12.912f,13,electric,1.32f,2.18f);
   Stick(-6.172f,-26.826f,-63,mint,1.51f,2.42f);
   Stick(13.13f,6.069f,94,orange,1.18f,2.06f);
   Stick(-11.625f,25.866f,148,cherry,1.48f,2.28f);
   var warm=new Color(1f,.642f,.285f);
   void Pool(float x,float y,float z,float gain,float distance)=>
    Beam("Wax "+x,new P3(x,y,z),P3.down,warm,gain,distance,0);
   Pool(-12.961f,-2.324f,7.283f,.746f,1.856f);
   Pool(-12.617f,-2.386f,10.994f,.956f,2.1f);
   Pool(11.712f,-2.337f,15.994f,.707f,2.157f);
   Pool(24.632f,-2.288f,16.046f,.871f,2.21f);
   Pool(-5.207f,-2.31f,7.218f,.54f,1.69f);
   Pool(-20.924f,-2.285f,-28.814f,.913f,2.06f);
   Pool(22.869f,-2.312f,6.797f,.799f,1.98f);
   Pool(-16.024f,-2.354f,-24.821f,.731f,1.824f);
   Pool(16.753f,-2.282f,9.301f,.688f,1.783f);
   Pool(47.918f,-2.251f,13.884f,.784f,2.38f);
   Beam("Wall chalk",new P3(49.566f,-1.647f,14.416f),new P3(.37f,.694f,.82f),warm,1.06f,2.56f,94);
   Pool(-11.48f,-1.756f,1.355f,.78f,2.09f);
   Pool(-18.93f,-2.321f,7.47f,.612f,1.81f);
   Pool(-12.824f,-2.34f,4.01f,.43f,1.54f);
   Pool(14.37f,-1.538f,6.476f,.527f,1.61f);
   Pool(-20.095f,-2.305f,7.62f,.648f,1.92f);
   Pool(48.67f,-2.324f,7.622f,.667f,1.95f);
   Pool(49.48f,-2.277f,14.896f,.713f,2.19f);
   Pool(-19.62f,-1.704f,.19f,.88f,2.18f);
   Pool(-19.90f,-2.36f,2.1f,.33f,1.34f);
   Pool(28.96f,-2.32f,31.12f,.47f,1.83f);
   // Separate low candlelight on the trail from the tabletop and its back wall.
   Pool(50.094f,-1.47f,13.134f,.93f,2.4f);
   Pool(51.262f,-1.51f,11.67f,.9f,2.2f);
   Pool(49.72f,-2.31f,11.19f,.62f,2.0f);
   Pool(49.506f,-1.364f,12.734f,.93f,1.72f);
   Pool(50.91f,-1.346f,11.238f,.88f,1.66f);
   Pool(49.56f,-1.63f,14.4f,1.08f,2.43f);
   Pool(50.562f,-1.46f,9.623f,.87f,2.27f);
   Pool(48.006f,-1.626f,12.99f,.616f,2.07f);
   Pool(51.849f,-2.18f,11.541f,.577f,1.84f);
   Pool(50.05f,-2.24f,12.04f,.78f,2.0f);
   Pool(48.28f,-2.32f,12.78f,.69f,1.62f);
   Pool(50.46f,-2.35f,9.33f,.54f,1.78f);
   Pool(51.81f,-2.26f,10.91f,.75f,1.71f);
   Beam("Supper",new P3(50.858f,-1.399f,11.299f),new P3(.36f,.333f,1.43f),warm,1.8f,3.38f,99);
   Beam("Embers",new P3(50.108f,-1.38f,13.192f),new P3(1.36f,.28f,.083f),warm,1.46f,2.98f,106);
   Pool(5.833f,-2.267f,33.847f,.63f,1.96f);
   Pool(11.62f,-2.282f,32.14f,.547f,1.87f);
   Pool(-13.238f,-2.24f,-24.99f,.56f,1.77f);
   Pool(-20.866f,-2.31f,5.47f,.45f,1.67f);
   Pool(46.43f,-2.33f,12.37f,.48f,1.34f);
   Pool(43.06f,-2.36f,10.58f,.32f,1.11f);
   Pool(29.76f,-2.40f,12.39f,.48f,1.28f);
   Pool(-14.86f,-2.30f,1.14f,.75f,2.30f);
   Pool(27.29f,-2.35f,31.12f,.65f,1.44f);
   guard132=stick132=null;
   PassageClimate.Log.LogInfo("PASSAZH lower level cages="+fitted+"/"+lamps+" sticks="+sticks+"/9 candles="+wick);
  }
 }
}

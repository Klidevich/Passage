using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using TarkovSDK.Editor;
using FinishV=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // Refit only the visible renderer of each known construction placeholder.
  // Read poses and materials through the same local scene path as yard props.
  void FinishingPass(Transform root,GameFiles files){
   var holder=Node("Подъёмники и опоры",root).transform;
   var loaded=new Dictionary<int,(GameModelData data,Quaternion pose)>();
   int replaced=0,closures=0,failed=0;
   var details=new List<string>();
   string F(float v)=>v.ToString("R",CultureInfo.InvariantCulture);
   bool Fit(string id,int scene,int index,string name,FinishV at,float yaw,float w,float d,float h){
    GameObject host=null;
    try{
     if(!loaded.TryGetValue(index,out var refModel)){
      var binding=SceneSources501.Find(scene,index,name);
      var tree=GameSceneTree.ForPlacement(files,binding.Level,new long[]{binding.Id});var n=tree.Get(binding.Id);
      if(n==null||!(n.Name==binding.Name||n.Name.StartsWith(binding.Name+" (",StringComparison.Ordinal)))
       throw new InvalidOperationException("Unexpected source "+name);
      if(!System.Numerics.Matrix4x4.Decompose(n.World,out _,out var rot,out _))
       throw new InvalidOperationException("Invalid pose "+name);
      var model=GameModelReader.Model(files,tree,n,1024);
      if(model.Parts.Count==0)throw new InvalidOperationException("Empty "+name);
      refModel=(model,Q(rot));loaded.Add(index,refModel);
     }
     host=Node("Finish "+id+" · "+name,holder);
     Spawn(host,refModel.data,refModel.pose,new[]{"","",name,"Finish_"+id,"finish",
      F(at.x),F(at.y),F(at.z),F(yaw),F(w),F(d),F(h),"-"});
     return true;
    }catch(Exception e){
     if(host)host.SetActive(false);
     failed++;PassageClimate.Log.LogWarning("Passazh finish "+id+" "+e.Message);return false;
    }
   }
   foreach(var pair in byId){
    string id=pair.Key;
    if(id.Length!=7||id[1]!=':'||id[4]!='-'||!int.TryParse(id.Substring(2,2),out int room)||
       !int.TryParse(id.Substring(5),out int slot)||slot<1)continue;
    bool shaft=(id[0]=='b'||id[0]=='1'||id[0]=='2')&&
      ((room==10&&slot<=4)||((room==12||room==19||room==25)&&slot==1));
    bool pier=id[0]=='s'&&((room==21&&slot<=5)||((room==22||room==23)&&slot<=6)||
      (room==26&&slot<=2)||(room==27&&slot==1));
    foreach(var r in pair.Value){
     if(!r||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy||
        !r.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh)continue;
     var mesh=filter.sharedMesh;
     string surface=id=="s:23-07"?"|top":"|part";
     if(mesh.name!=id+"|"+id.Substring(0,4)+surface||mesh.vertexCount>72)continue;
     var b=r.bounds;var size=b.size;var p=b.center;p.y=b.min.y;
     bool done=false;
     if(shaft&&Mathf.Abs(size.x-1.36f)<.03f&&Mathf.Abs(size.z-1.36f)<.03f){
      // Closed split shutters at counter height. The donor service front
      // faces local +Z after the scene reader has straightened its axes.
      float yaw=room==12||room==25?180:0;
      done=Fit(id,11,25101,"Hostel_01_hallway_pillar_02",p,0,size.x,size.z,size.y);
      if(done){
       var face=p+FinishV.up*.788f+Quaternion.Euler(0,yaw,0)*FinishV.back*(size.z*.5f+.052f);
       if(Fit(id+"_hatch",408,24359,"food_elevator_interactive",face,yaw+180,1.173f,.115f,1.481f))closures++;
      }
     }else if(pier&&Mathf.Abs(size.y-4.2f)<.04f){
      float yaw=slot%2==0?180:0;
      done=Fit(id,312,34998,"Concrete_fence_pillar_01",p,yaw,size.x,size.z,size.y);
      if(done&&(slot==1||slot==4||room==26))
       Fit(id+"_brace",171,172116,"Pillar_concrete_rough_05_reinforced",p+FinishV.up*.17f,
        yaw,size.x+.103f,size.z+.078f,3.83f);
     }else switch(id){
      case "b:01-02":
       done=Fit(id,43,115420,"Metal_sheet_hanging_02",p,180,1.36f,.134f,1.87f);break;
      case "a:01-16":
       done=Fit(id,233,64662,"ventilation_grille_cap",p,72,.909f,.075f,.91f);break;
      case "1:33-19":
       done=Fit(id,117,40895,"Plywood_board_01",p,13,1.46f,.139f,2.2f);break;
      case "s:23-07":
       done=Fit(id,233,65898,"ventilation_grille",p,59,1.13f,.106f,.29f);break;
      case "s:04-01":case "s:08-01":
       done=Fit(id,233,65898,"ventilation_grille",p,id=="s:04-01"?180:90,
        Mathf.Max(size.x,size.z),.075f,size.y);break;
      case "s:03-01":
       for(int j=-1;j<=1;j++){
        done=Fit(id+"_"+j,233,65898,"ventilation_grille",p+FinishV.right*(1.42f*j),180,1.413f,.074f,.54f);
        if(!done)break;
       }
       break;
      case "2:38-21":
       done=Fit(id,233,64662,"ventilation_grille_cap",p,52,1.04f,.035f,.055f);
       if(done){
        var cover=holder.GetChild(holder.childCount-1);
        cover.localRotation*=Quaternion.Euler(90,0,0);
        cover.position+=FinishV.up*.019f-cover.up*.0275f;
       }
       break;
     }
     if(done){r.forceRenderingOff=true;muted.Add(r);replaced++;if(!shaft)details.Add(id);}
    }
   }
   PassageClimate.Log.LogInfo($"Passazh finish replaced={replaced} dumbwaiters={closures} missing={failed} details="+string.Join(",",details));
  }
 }
}

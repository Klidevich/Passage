using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // Body coordinates are normalised about the vehicle's centreline and
  // measured up from its tyres. Depth and width of each strike are metres.
  struct Strike {
   public readonly Vector3 pos;
   public readonly float depth,width;
   public readonly Color paint;
   public Strike(float x,float y,float z,float crush,float radius,float r,float g,float b){
    pos=new Vector3(x,y,z);depth=crush;width=radius;paint=new Color(r,g,b);
   }
  }
  static readonly Dictionary<string,Strike> strikes=new Dictionary<string,Strike>{
   ["s:13-03"]=new Strike(-.55f,.81f,.71f,.108f,.79f,.44f,.327f,.216f),
   ["s:13-04"]=new Strike(.18f,.46f,-.95f,.064f,.72f,.91f,.86f,.72f),
   ["s:13-08"]=new Strike(.85f,.41f,.84f,.139f,.85f,.31f,.42f,.66f),
   ["s:13-11"]=new Strike(-.94f,.49f,-.47f,.093f,.77f,.62f,.647f,.644f),
   ["s:13-14"]=new Strike(.57f,.62f,.87f,.047f,.55f,.45f,.54f,.61f),
   // Eastern bays. A buckled rear quarter, a long side impact and a
   // caved roof on the already stripped saloon beside the gate.
   ["s:13-18"]=new Strike(-.89f,.52f,-.71f,.196f,1.14f,.29f,.472f,.416f),
   ["s:13-22"]=new Strike(.16f,.51f,.94f,.158f,1.25f,.522f,.267f,.218f),
   ["s:13-23"]=new Strike(.21f,.95f,-.46f,.193f,1.02f,.38f,.479f,.536f),
   ["s:15-01"]=new Strike(-.856f,.447f,.69f,.215f,1.06f,.754f,.486f,.174f),
   ["s:15-02"]=new Strike(.446f,.540f,.86f,.154f,1.07f,.765f,.69f,.474f),
   ["s:15-03"]=new Strike(.317f,.923f,.73f,.204f,1.23f,.259f,.463f,.639f),
   ["s:14-01"]=new Strike(.94f,.38f,.58f,.185f,.91f,.54f,.272f,.164f),
   ["s:14-02"]=new Strike(-.41f,.84f,-.75f,.141f,.872f,.327f,.358f,.234f),
   ["s:14-03"]=new Strike(.73f,.37f,-.93f,.104f,.64f,.644f,.573f,.289f),
   ["s:16-01"]=new Strike(-.72f,.36f,.81f,.142f,.81f,.416f,.317f,.289f),
   ["s:16-02"]=new Strike(.01f,.43f,-.93f,.063f,.98f,.272f,.358f,.421f),
   ["s:17-01"]=new Strike(.91f,.52f,-.7f,.116f,.831f,.621f,.602f,.489f),
   // UAZ sideswiped along the cargo bay, frontal impact on the
   // panel van, collapsed roof shoulder on the workshop runabout.
   ["s:09-01"]=new Strike(.38f,.402f,.838f,.134f,1.54f,.218f,.393f,.314f),
   ["s:09-02"]=new Strike(-.89f,.412f,.68f,.188f,1.03f,.321f,.508f,.704f),
   ["s:09-03"]=new Strike(.42f,.924f,.694f,.189f,1.13f,.682f,.595f,.433f),
   ["Workshop_00_VAZ_2106_off"]=new Strike(-.23f,.39f,.925f,.132f,.948f,.481f,.345f,.388f),
   ["Workshop_01_Vaz_2109_Crush"]=new Strike(.49f,.52f,-.91f,.172f,.884f,.581f,.565f,.484f)
  };
  static readonly Regex shellPaint=new Regex(@"^(vaz2106_outside|logan_outdoor|hull|exterior_d|gazel_kuzov|UAZ_buhanka_ext)",RegexOptions.IgnoreCase);
  // Keep the distribution fixed across raids and unrelated to draw order.
  // Choose different kinds of wear on vehicles parked next to one another.
  static Vector4 FinishPattern(string id,float halfLength){
   uint seed=17;
   foreach(char ch in id)seed=unchecked(seed*131+ch);
   int type;
   switch(id){
    case "s:13-03":case "s:13-23":case "s:09-02":type=3;break; // fire
    case "s:13-04":case "s:15-02":case "s:16-02":type=0;break; // chalky enamel
    case "s:13-08":case "s:09-01":case "s:14-02":type=4;break; // donor door
    case "s:13-14":case "s:09-03":case "s:17-01":case "s:15-01":type=5;break; // faded road salt along the sills
    case "s:13-18":case "s:15-03":case "s:14-03":case "s:13-11":type=1;break; // mud fan
    case "s:13-22":case "s:14-01":case "s:16-01":type=6;break; // ground down flank
    default:
     // Skip profile 2 everywhere. Its roof-to-sill streaks also appear
     // across the bonnet when projected onto the front of a vehicle.
     type=(int)(seed%6);
     if(type>=2)type++;
     break;
   }
   return new Vector4((seed%991)*.061f,((seed/991)%937)*.039f,halfLength,type);
  }

  // The coach has its own exterior atlas. Don't apply body paint to passengers'
  // seats, rubber, the lamps or the transparent window material.
  void CoachFinish(MeshFilter[] all,Transform tr){
   var finishes=new Dictionary<Material,Material>();
   foreach(var f in all){
    var rr=f.GetComponent<MeshRenderer>();
    Material[] mats=rr.sharedMaterials;
    for(int k=0;k<mats.Length;k++){
     var src=mats[k];
     if(!src||!src.HasProperty("_FleetMark")||
        Regex.IsMatch(src.name,"tyre|tire|rubber|wheel|glass|inside|interior|seat|salon|lamp|light|floor",RegexOptions.IgnoreCase))continue;
     if(!finishes.TryGetValue(src,out var m)){
      m=Temp(new Material(src){name=src.name});
      m.SetVector("_ServiceVan",new Vector4(tr.position.x,tr.position.y,tr.position.z,0));
      m.SetVector("_FleetAxis",new Vector4(tr.right.x,tr.right.z,0,0));
      m.SetVector("_FleetMark",new Vector4(0,0,0,8));
      finishes.Add(src,m);
     }
     mats[k]=m;
    }
    rr.sharedMaterials=mats;
   }
   if(finishes.Count==0)Debug.LogWarning("P_FLEET missing coach exterior");
  }
  // The closed Focus carries the reflectors in the opaque body atlas.
  // Isolate both lamp buckets independently of the names of the glass slots.
  void FocusLenses(MeshFilter[] all,Transform root,Vector3 size){
   int covers=0,buckets=0;
   bool InLamp(Vector3 p){
    // Mirrored tapered aperture in the vehicle's own coordinates. Project
    // obliquely to follow the wing where the lamp wraps around the nose.
    float x=-p.x*4.374f/size.x,z=Mathf.Abs(p.z)*1.95f/size.z,y=p.y*1.768f/size.y;
    if(x<1.38f||z<.30f||y<.49f||y>1.02f)return false;
    float d=5.81f-.832f*x-.546f*z-.098f*y;
    float u=(.549f*x-.836f*z+.012f)/d;
    float v=(.954f-.995f*y+.082f*x+.054f*z)/d;
    if(u<.050f||u>.201f)return false;
    float top=.053f+.254f*u+Mathf.Max(0,u-.15f)*.51f;
    float bottom=Mathf.Min(.047f+u*.785f,.098f+.204f*u)-Mathf.Max(0,u-.176f)*.43f;
    return v>=top&&v<=bottom;
   }
   foreach(var f in all){
    var mesh=f.sharedMesh;
    if(!mesh||!mesh.isReadable||mesh.name.IndexOf("trunk",StringComparison.OrdinalIgnoreCase)>=0)continue;
    var renderer=f.GetComponent<MeshRenderer>();
    Material[] mats=renderer.sharedMaterials;
    if(mats.Length!=mesh.subMeshCount)continue;
    var verts=mesh.vertices;
    var local=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
    Mesh split=null;
    for(int slot=0;slot<mesh.subMeshCount;slot++){
     var source=mats[slot];
     if(!source)continue;
     bool cover=source.name.IndexOf("glass",StringComparison.OrdinalIgnoreCase)>=0||source.shader.name.IndexOf("Glazing",StringComparison.OrdinalIgnoreCase)>=0;
     if(!cover&&!source.HasProperty("_VExPower"))continue;
     var indices=mesh.GetTriangles(slot);
     var pane=new List<int>(indices.Length);
     var lens=new List<int>();
     for(int k=0;k<indices.Length;k+=3){
      var p=local.MultiplyPoint3x4((verts[indices[k]]+verts[indices[k+1]]+verts[indices[k+2]])/3f);
      var part=InLamp(p)?lens:pane;
      part.Add(indices[k]);part.Add(indices[k+1]);part.Add(indices[k+2]);
     }
     if(lens.Count==0)continue;
     if(!split)split=Temp(UnityEngine.Object.Instantiate(mesh));
     split.subMeshCount=mats.Length+1;
     split.SetTriangles(pane,slot,false);
     split.SetTriangles(lens,mats.Length,false);
     var finish=Temp(new Material(source){name=cover?"Focus clear lenses":"Focus silver reflector bowls"});
     if(cover){
      finish.SetColor("_Color",new Color(.83f,.88f,.91f,.14f));
      if(finish.HasProperty("_Shards126"))finish.SetFloat("_Shards126",0);
      covers+=lens.Count/3;
     }else{
      // Keep the original ridged diffuse and normal maps. The same paint
      // pass that soils the doors otherwise blackens the aluminium bowls.
      finish.SetVector("_FleetStrike",Vector4.zero);
      finish.SetVector("_FleetMark",Vector4.zero);
      finish.SetVector("_ServiceVan",Vector4.zero);
      finish.SetFloat("_Fleet78",0);
      finish.SetFloat("_Veil",0);
      finish.SetFloat("_Body",0);
      finish.SetFloat("_Mix",.72f);
      finish.SetColor("_Tint",new Color(2.15f,2.25f,2.35f,1));
      finish.SetTexture("_VExEmission",Texture2D.whiteTexture);
      finish.SetFloat("_VExPower",.032f);
      buckets+=lens.Count/3;
     }
     Array.Resize(ref mats,mats.Length+1);
     mats[mats.Length-1]=finish;
    }
    if(!split)continue;
    f.sharedMesh=split;
    renderer.sharedMaterials=mats;
   }
   PassageClimate.Log.LogInfo("PASSAZH Focus lens triangles="+covers+" reflector triangles="+buckets);
  }
  void FleetWear(MeshFilter[] all,Transform tr,Vector3 original,string[] row){
   if(row[2]=="Bus_liaz_5256"){CoachFinish(all,tr);return;}
   string id=row[3];
   if(id=="Hall_3_Boiler_system"){Exhaust160(all);return;}
   if(row[2]=="Gazel_Taxi_off"){
    YardFit160.Taxi(id,tr);
    if(id=="s:15-03")ShutTaxi160(all,tr);
   }
   bool buckled=id=="s:15-01";
   if(!strikes.TryGetValue(id,out var hit)){
    if(row[4]!="car"||!id.StartsWith("Env46_",StringComparison.Ordinal)||!int.TryParse(id.Substring(6),out int n))return;
    float u=Mathf.Repeat(n*.618034f,1),v=Mathf.Repeat(n*.41183f,1);
    hit=new Strike(u*1.72f-.86f,.36f+.21f*v,n%2==0?.93f:-.93f,.052f+.091f*u,.51f+.64f*v,
     .28f+.47f*u,.326f+.31f*v,.31f+.38f*(1-u));
   }
   int van=id=="s:09-01"?1:id=="s:09-02"?2:id=="s:09-03"?3:0;
   Vector3 q=hit.pos;
   var centre=tr.TransformPoint(Vector3.Scale(original,new Vector3(q.x*.5f,q.y,q.z*.5f)));
   Vector3 axis=tr.right;
   Vector3 delta=tr.TransformDirection(new Vector3(-q.x*Mathf.Abs(q.x),-.13f-Mathf.SmoothStep(0,.98f,Mathf.InverseLerp(.6f,.93f,q.y)),-q.z).normalized)*hit.depth;
   var finishes=new Dictionary<Material,Material>();
   int moved=0;
   Vector3 forward=tr.forward;
   float halfLength=original.x*tr.localScale.x*.5f;
   foreach(var f in all){
    var renderer=f.GetComponent<MeshRenderer>();
    Material[] mats=renderer.sharedMaterials;
    bool changed=false;
    for(int k=0;k<mats.Length;k++){
     var source=mats[k];
     if(!source||!source.HasProperty("_FleetStrike")||!shellPaint.IsMatch(source.name.Substring(source.name.LastIndexOf('/')+1)))continue;
     if(!finishes.TryGetValue(source,out var paint)){
      paint=Temp(new Material(source){name=source.name});
      paint.SetVector("_FleetStrike",new Vector4(centre.x,centre.y,centre.z,hit.width));
      paint.SetVector("_FleetAxis",new Vector4(axis.x,axis.z,hit.depth,q.x));
      paint.SetColor("_FleetPaint",hit.paint);
      paint.SetFloat("_Body",0);
      paint.SetFloat("_Veil",0);
      paint.SetVector("_FleetMark",FinishPattern(id,halfLength));
      paint.SetVector("_ServiceVan",new Vector4(tr.position.x,tr.position.y,tr.position.z,van));
      finishes.Add(source,paint);
     }
     mats[k]=paint;changed=true;
    }
    if(changed)renderer.sharedMaterials=mats;
    var mesh=f.sharedMesh;
    if(!mesh||!mesh.isReadable||Regex.IsMatch(mesh.name,"wheel|koles|tire|tyre|shadow",RegexOptions.IgnoreCase))continue;
    var to=f.transform.localToWorldMatrix;var from=to.inverse;
    var verts=mesh.vertices;
    int count=0;
    for(int j=0;j<verts.Length;j++){
     var point=to.MultiplyPoint3x4(verts[j]);
     Vector3 d=point-centre;
     float x=Vector3.Dot(d,axis)/hit.width,z=Vector3.Dot(d,forward)/.884f,y=d.y/.62f;
     float influence=1-x*x-y*y-z*z;
     if(influence<=0&&van!=2&&!buckled)continue;
     float weight=Mathf.SmoothStep(0,1,influence)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.29f,.56f,point.y-tr.position.y));
     Vector3 displacement=delta*weight;
     if(buckled)displacement+=Crease160(point-tr.position,axis,forward);
     if(van==2){
      // Fold the leading edge of the bonnet back towards the cab. The same
      // field on adjacent parts keeps the seams continuous.
      var offset=point-tr.position;
      float nose=-Vector3.Dot(offset,axis)/halfLength;
      float crease=Mathf.Clamp01(1f-Mathf.Abs(nose-.884f)*6.45f);
      float crown=Mathf.Clamp01(1f-Mathf.Abs(Vector3.Dot(offset,forward)-.21f)*1.13f);
      float lift=crease*crown*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,1.03f,offset.y));
      displacement+=(axis*.074f+Vector3.up*.184f)*lift;
     }
     if(displacement.sqrMagnitude<.00000012f)continue;
     verts[j]=from.MultiplyPoint3x4(point+displacement);
     count++;
    }
    if(count==0)continue;
    var copy=Temp(UnityEngine.Object.Instantiate(mesh));copy.vertices=verts;copy.RecalculateBounds();
    f.sharedMesh=copy;moved+=count;
   }
   if(Diagnostics)Debug.Log("P_FLEET "+id+" paint="+finishes.Count+" moved="+moved);
  }
 }
}

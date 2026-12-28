using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

// Secondary fit-out is rendered once, before District93/Visibility97 collect
// the scene. The authored collision, mount transforms and loot anchors win.
internal sealed partial class Models126 {
 internal static string Inside132(GameObject root) {
  var owner=root.GetComponent<Models126>();
  if(!owner)return "Inside132 missing model library";
  Material enamel=null,iron=null,chalk=null;
  var filters=root.GetComponentsInChildren<MeshFilter>();
  var glazing=new List<MeshFilter>();
  foreach(var f in filters){
   if(!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var mr)||!mr.enabled)continue;
   var key=f.sharedMesh.name;
   if(key=="1:Л2|1:Л2|stairglass"||key=="2:Л2|2:Л2|stairglass")glazing.Add(f);
   if(enamel&&iron&&chalk)continue;
   var mat=mr.sharedMaterial;
   if(!mat||!mat.shader||mat.shader.name!="Passage/Faceted")continue;
   switch(mat.name){case "paper":chalk=mat;break;case "paint":enamel=mat;break;case "iron":iron=mat;break;}
  }
  // Pale stock diffuse texture so letters retain contrast in indirect light.
  if(chalk)enamel=chalk;
  if(!enamel)enamel=iron;
  if(!enamel)return "Inside132 missing enamel";
  if(!iron)iron=enamel;

  var b=new Builder(owner.printed);
  int built=0,skips=0,beads=0;
  var checks=new List<string>();
  void Add(string id,V at,Quaternion q,Material stock,Action<Builder> paint){
   var node=new GameObject("Пассаж • "+id);
   node.transform.SetParent(root.transform,false);
   node.transform.SetPositionAndRotation(at,q);
   var f=node.AddComponent<MeshFilter>();
   var renderer=node.AddComponent<MeshRenderer>();
   renderer.sharedMaterial=stock;
   b.Begin(f,at,q);
   paint(b);
   // Builder.Make takes a name from its source. Use one owned mesh for
   // every group and retain none of the short-lived scratch geometry.
   var scratch=new Mesh{name="Interior132 "+id};
   f.sharedMesh=b.Make(owner,scratch);
   UnityEngine.Object.Destroy(scratch);
   b.Bind(renderer);
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   built++;
  }
  // Confirm both ends of the stencil before placing anything. A lintel
  // replaced with an open span should never produce a floating decal.
  Physics.SyncTransforms();
  // Props and door leaves can mask the wall, and finish meshes can be
  // thinner than the matching collider. Only retry against visible wall
  // triangles in the local stencil bounds. Never invent a fallback plane.
  bool WallFace(V origin,V n,out V point,string required=null){
   point=V.zero;
   var ray=new Ray(origin,-n);
   float nearest=.96f;
   bool found=false;
   foreach(var f in filters){
    var mesh=f.sharedMesh;
    if(!mesh||!mesh.isReadable)continue;
    string key=mesh.name;
    if(required!=null?key!=required:(!key.EndsWith("|wall",StringComparison.Ordinal)&&
       !key.EndsWith("|skin",StringComparison.Ordinal)&&!key.EndsWith("|edge",StringComparison.Ordinal)))continue;
    if(!f.TryGetComponent<MeshRenderer>(out var renderer)||!renderer.enabled||
       !renderer.bounds.IntersectRay(ray,out float dist)||dist>nearest)continue;
    var vertices=mesh.vertices;
    var tri=mesh.triangles;
    var mx=f.transform.localToWorldMatrix;
    for(int k=0;k<vertices.Length;k++)vertices[k]=mx.MultiplyPoint3x4(vertices[k]);
    for(int k=0;k<tri.Length;k+=3){
     V a=vertices[tri[k]],e=vertices[tri[k+1]]-a,h=vertices[tri[k+2]]-a;
     V normal=V.Cross(e,h);
     float det=V.Dot(n,normal);
     if(det<=.90f*normal.magnitude)continue;
     V delta=origin-a;
     float depth=V.Dot(normal,delta)/det;
     if(depth<0||depth>=nearest)continue;
     float u=V.Dot(delta,V.Cross(-n,h))/det,v=V.Dot(V.Cross(delta,e),-n)/det;
     if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
     point=ray.GetPoint(depth);
     nearest=depth;found=true;
    }
   }
   return found;
  }
  void Wall(string id,V at,V n,float half,Action<Builder> draw,Material stock=null){
   n=n.normalized;
   var right=V.Cross(n,V.up);
   bool Probe(float u,out RaycastHit hit)=>Physics.Raycast(at+right*u+n*.57f,-n,out hit,.96f,
     (1<<9)|(1<<11)|(1<<18),QueryTriggerInteraction.Ignore)&&V.Dot(n,hit.normal)>.90f;
   bool left=Probe(-half,out var a),rightHit=Probe(half,out var c);
   V p=a.point,q=c.point;
   if(!left||!rightHit||Mathf.Abs(a.distance-c.distance)>.12f){
    bool fitL=WallFace(at-right*half+n*.57f,n,out p);
    bool fitR=WallFace(at+right*half+n*.57f,n,out q);
    bool fitted=fitL&&fitR&&Mathf.Abs(V.Dot(q-p,n))<=.12f;
    checks.Add($"{id} physics={left}/{rightHit} d={a.distance:F3}/{c.distance:F3} mesh={fitL}/{fitR} fitted={fitted}");
    if(!fitted){skips++;return;}
   }
   V facing=V.Cross(V.up,(q-p).normalized).normalized;
   Add(id,(p+q)*.5f+facing*.002f,Quaternion.LookRotation(-facing),stock?stock:enamel,draw);
  }

  Wall("Диспетчерская",new V(-69,2.61f,47),V.back,.91f,s=>s.Shop132("ДИСПЕТЧЕРСКАЯ",5));
  Wall("Л1 старый маркер",new V(-45.56f,1.45f,-.58f),new V(-.99252f,0,-.12204f),.115f,s=>s.Mark133("Л1",112,.45f));
  Wall("Сервис Д020",new V(45.31f,-.94f,12.8f),V.back,.28f,s=>s.Mark133("РЕМ",171,.56f));
  Wall("Д023 номер",new V(12.99f,-.89f,10.2f),V.forward,.155f,s=>s.Mark133("21",185,.72f));
  Wall("Д024 номер",new V(18.99f,-.89f,10.2f),V.forward,.155f,s=>s.Mark133("22",185,.82f));
  // PassazhBreach.Barricade, left 124 mm cleat. Above the refrigerator
  // and the upper brace, towards the opening between rooms 21 and 22.
  bool Cleat134(){
   foreach(float x in new[]{17.322f,17.408f})foreach(float y in new[]{-.602f,-.474f})
    if(!WallFace(new V(x,y,9.91f),V.back,out var hit,"Breach22|b:22|wood")||
       Mathf.Abs(hit.z-9.997f)>.002f)return false;
   return true;
  }
  if(Cleat134())Add("Д024 остаток",new V(17.365f,-.538f,9.995f),Quaternion.identity,enamel,s=>s.OldTwo134());
  else skips++;
  for(int j=0;j<2;j++){
   float centerZ=j==0?34:28;
   string id=j==0?"Д109":"Д110";
   float sign=-1;
   foreach(var f in filters){
    if(!f.sharedMesh||!f.sharedMesh.name.StartsWith(id+"|",StringComparison.Ordinal)||
       !f.sharedMesh.name.EndsWith("|hinge",StringComparison.Ordinal))continue;
    var z=f.transform.TransformPoint(f.sharedMesh.bounds.center).z;
    if(Mathf.Abs(z-centerZ)>.32f)sign=Mathf.Sign(centerZ-z);
    break;
   }
   Wall(id+" кабинет",new V(-16.5f,5.87f,centerZ+sign*1.16f),V.right,.306f,
      s=>s.Mark133(j==0?"05":"06",177,.83f,j==0?"ДИРЕКТОР":"БУХГАЛТЕРИЯ"));
  }
  Wall("Ряд почты",new V(39.5f,2.60f,10.2f),V.forward,.65f,s=>s.Mark133("21-25",215,.73f));
  Wall("Старая почта",new V(43,2.60f,10.2f),V.forward,.73f,s=>s.Mark133("25 ПОЧТА",196,.91f));
  Wall("Приёмка 01",new V(-5.04f,2.96f,18),V.forward,.34f,s=>s.Mark133("01",422,.93f));
  foreach(int bay in new[]{1,3}){
   float x=bay==1?40.5f:58;
   Wall("Бокс снаружи "+bay,new V(x,3.65f,51),V.back,.41f,s=>s.Mark133("Б0"+bay,317,.76f));
   Wall("Бокс внутри "+bay,new V(x,3.55f,51),V.forward,.35f,s=>s.Mark133("Б0"+bay,241,.61f));
  }
  Wall("Моторный из конторы",new V(48.5f,2.62f,58),V.back,.35f,s=>s.Mark133("Б02",244,.76f));
  Wall("Моторный из цеха",new V(48.5f,2.62f,58),V.forward,.35f,s=>s.Mark133("Б02",208,.61f));
  // The three stationary welders share level 199 / transform 45277.
  // Use the exposed steel side of their own LOD0, never the nearby table.
  void WelderCode(string key,string code){
   foreach(var f in filters){
    var mesh=f.sharedMesh;
    if(!mesh||mesh.vertexCount!=3747||!mesh.isReadable||
       !f.TryGetComponent<MeshRenderer>(out var renderer)||!renderer.enabled||renderer.forceRenderingOff)continue;
    var item=f.transform;
    while(item&&item.name!=key+" · tool_WeldingMachine")item=item.parent;
    if(!item)continue;
    // Two coplanar triangles cover the casing. Require all four corners
    // before stamping so a replacement model cannot inherit a loose label.
    int corners=0;
    foreach(var p in mesh.vertices){
     if(Mathf.Abs(p.x+.07441f)>.0001f)continue;
     int col=Mathf.Abs(p.y+.15217f)<.0001f?0:Mathf.Abs(p.y-.19435f)<.0001f?1:-1;
     int row=Mathf.Abs(p.z-.01982f)<.0001f?0:Mathf.Abs(p.z-.19244f)<.0001f?1:-1;
     if(col>=0&&row>=0)corners|=1<<(2*row+col);
    }
    if(corners!=15)continue;
    var tr=f.transform;
    var at=tr.TransformPoint(new V(-.07441f,.015f,.135f));
    var normal=tr.worldToLocalMatrix.transpose.MultiplyVector(V.left).normalized;
    var up=tr.TransformVector(V.forward).normalized;
    if(up.y<.92f||tr.TransformVector(V.up).magnitude<.68f||tr.TransformVector(V.forward).magnitude<.60f)continue;
    Add("Комплект "+code,at+normal*.0012f,Quaternion.LookRotation(-normal,up),enamel,builder=>builder.Mark133(code,29,.82f));
    checks.Add(code+" welder="+at.ToString("F3"));
    return;
   }
   skips++;
  }
  WelderCode("P108_a:11-04","Б01");
  WelderCode("P061_a:12_0533","Б02");
  WelderCode("P061_a:14_0541","Б03");
  Wall("Прачечная 01",new V(5.75f,1.29f,51),V.forward,.11f,s=>s.Mark133("01",142,.69f));
  Wall("Прачечная 02",new V(7.455f,1.29f,51),V.forward,.11f,s=>s.Mark133("02",142,.69f));
  Wall("Прачечная 03",new V(17,1.29f,57.156f),V.left,.11f,s=>s.Mark133("03",142,.69f));
  Wall("Восточный адрес",new V(45.31f,1.87f,5),V.back,.91f,s=>s.Mark133("УЛ ВОСТОЧНАЯ",171,.84f));
  string[] names={"ТЕЛЕФОНЫ","ЗАПЧАСТИ","ФОТО","ПРЕССА"};
  float[] centers={24.5f,31,37,43.5f};
  for(int j=0;j<4;j++)Wall(names[j],new V(centers[j],2.676f,12.8f),V.back,.73f,s=>s.Shop132(names[j],j));
  Wall("Восточный пассаж",new V(14,2.685f,10.2f),V.forward,1.08f,s=>s.Shop132("ВОСТОЧНЫЙ",4));
  for(int i=0;i<2;i++){
   float floor=i*4.2f;
   Wall("Фабрика № "+(i+1),new V(-15,floor+2.665f,10.2f),V.forward,.96f,s=>s.Shop132(i==0?"КУХНЯ":"ГОРЯЧИЙ ЦЕХ",5));
   for(int j=0;j<3;j++){
    float yaw=new[]{83f,31f,-31f}[j];
    var axis=Quaternion.Euler(0,yaw,0)*V.back;
    var side=V.Cross(axis,V.up);
    V at=new V(-15,1.72f+floor,5)+axis*40.12f+side*3.51f;
    Wall("Л"+(j+1)+" этаж "+(i+1),at,-side,.196f,s=>s.Storey132(i+1));
   }
  }
  // Gallery end and kitchen end face opposite ways.
  V[] doors={new V(-22.94f,6.875f,4.025f),new V(-41.799f,7.86f,1.71f),
             new V(-19.12f,6.875f,-1.857f),new V(-28.906f,7.86f,-18.144f),
             new V(-10.88f,6.875f,-1.857f),new V(-1.094f,7.86f,-18.144f)};
  for(int j=0;j<doors.Length;j++){
   var n=Quaternion.Euler(0,new[]{83f,31f,-31f}[j/2],0)*V.forward;
   Wall("Галерея Д"+(136+j),doors[j],j%2==0?n:-n,.262f,s=>s.Bridge132(j/2+1));
  }
  Wall("Бюро переводов • старая смена",new V(38.28f,5.88f,12.8f),V.forward,.41f,s=>s.Hours133(false));
  Wall("Бюро переводов • новая смена",new V(38.28f,5.66f,12.8f),V.forward,.41f,s=>s.Hours133(true));
  foreach(var f in glazing){
   var mesh=f.sharedMesh;
   if(!mesh.isReadable){checks.Add(mesh.name+" unreadable");continue;}
   int edges=0;
   Add("Прижим "+mesh.name,V.zero,Quaternion.identity,iron,s=>{edges=s.Beading132(f);});
   checks.Add($"{mesh.name} vertices={mesh.vertexCount} edges={edges}");
   beads+=edges;
  }
  return $"Inside132 attached={built} skipped={skips} pane edges={beads} glazing={glazing.Count} "+string.Join(" | ",checks);
 }
}

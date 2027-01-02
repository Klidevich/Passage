using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Keep all material changes local to renderers in this scene. The materials
// in the common library are also used by the inventory and other locations.
internal sealed class Ground126 : MonoBehaviour {
 public Ground126(System.IntPtr ptr) : base(ptr) { }
 readonly Dictionary<(Material,int,int),Material> variants=new Dictionary<(Material,int,int),Material>();
 Mesh galleryFloor;
 void OnDestroy(){
  if(galleryFloor)Destroy(galleryFloor);
  foreach(var m in variants.Values)if(m)Destroy(m);
  variants.Clear();
 }
 // The west end of the gallery lies behind the window return. Its pale
 // slab kept the same brightness with lamps and indirect transport off.
 // Bake the falloff into the top surface's diffuse vertex tint before
 // static batching. Leave the underside, east wing and collision intact.
 int ShadeGallery(MeshFilter f){
  var src=f.sharedMesh;
  if(galleryFloor||!src.isReadable)return 0;
  var points=src.vertices;
  var normals=src.normals;
  var tint=src.colors32;
  var world=f.transform.localToWorldMatrix;
  int changed=0;
  if(tint.Length!=points.Length||normals.Length!=points.Length)return 0;
  for(int i=0;i<points.Length;i++){
   var p=world.MultiplyPoint3x4(points[i]);
   if(normals[i].y<.99f||p.x>-41f||Mathf.Abs(p.y-4.2f)>.012f||p.z<.9f)continue;
   float k=Mathf.SmoothStep(1f,.21f,Mathf.InverseLerp(.9f,4.35f,p.z));
   var c=tint[i];
   tint[i]=new Color32((byte)Mathf.RoundToInt(c.r*k),(byte)Mathf.RoundToInt(c.g*k),(byte)Mathf.RoundToInt(c.b*k),c.a);
   changed++;
  }
  if(changed==0)return 0;
  galleryFloor=Instantiate(src);
  galleryFloor.name=src.name;
  galleryFloor.hideFlags=HideFlags.DontSave;
  galleryFloor.colors32=tint;
  f.sharedMesh=galleryFloor;
  return changed;
 }
 // Only the named street floors. The park, pedestrian paths, background
 // roads and interior slabs can all share the source material.
 static int StreetFinish(string key){
  if(!key.EndsWith("|floor"))return 0;
  int index=key.IndexOf("|s:",System.StringComparison.Ordinal);
  if(index<0||index+5>=key.Length||key[index+5]!='|'||!int.TryParse(key.Substring(index+3,2),out int id))return 0;
  return id>=9&&id<=28&&id!=12?id:0;
 }
 Material GetVariant(Material source,int kind,int street){
  if(variants.TryGetValue((source,kind,street),out var found))return found;
  var m=new Material(source){name=source.name};
  if(kind>=6)m.SetFloat("_StairStone",kind-5);
  else if(kind==3){
   m.SetFloat("_Shards126",1f);
   if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.16f);
  }else m.SetFloat("_Slab126",kind);
  if(street!=0&&m.HasProperty("_YardPaving"))m.SetFloat("_YardPaving",street);
  variants.Add((source,kind,street),m);
  return m;
 }
 public static string Install(GameObject root){
  var owner=Plugin.Attach<Ground126>(root);
  int pavement=0,garage=0,dry=0,shards=0,missing=0,upper=0,shaded=0;
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
   if(!r.enabled||r.forceRenderingOff||!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh||!r.sharedMaterial)continue;
   string key=f.sharedMesh.name;
   if(key=="2:26|2:26|floor")shaded+=owner.ShadeGallery(f);
   var film=r.sharedMaterial;
   if(film.shader && film.shader.name=="Passage/Residue27" && film.HasProperty("_FilmSrc") &&
      film.GetFloat("_Gloss")>.5f && film.GetFloat("_FilmSrc")!=(float)UnityEngine.Rendering.BlendMode.DstColor)
    film.SetFloat("_FilmSrc",(float)UnityEngine.Rendering.BlendMode.DstColor);
   bool street=key.Contains("|s:");
   bool upperDeck=key.Contains("|2:")||key.Contains("|r:");
   if((upperDeck&&(key.EndsWith("|flood")||key.EndsWith("|stain")))||
      (street&&key.EndsWith("|flood"))||key=="37|1:29|flood"||key=="trim|1:29|flood"||key=="1:29|1:29|stain"){
    r.enabled=false;dry++;continue;
   }
   bool tower=key.Contains(":Л1|")||key.Contains(":Л2|")||key.Contains(":Л3|");
   if(tower && !key.StartsWith("b:") && (key.EndsWith("|stairs")||key.EndsWith("|mosaic")||key.EndsWith("|floor")) &&
      r.sharedMaterial.HasProperty("_StairStone")){
    r.sharedMaterial=owner.GetVariant(r.sharedMaterial,key.EndsWith("|stairs")?6:7,0);
    r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    continue;
   }
   // The terrace mesh stops exactly at the two stair towers. Select it
   // directly so the angled thresholds don't cut through the roofing.
   int kind=key=="r:07|r:07|floor"?5:upperDeck&&key.EndsWith("|floor")?4:key=="1:29|1:29|floor"?2:
    (street&&key.EndsWith("|floor"))||key.EndsWith("|back08Road")?1:
    key.StartsWith("84|Салон")&&key.EndsWith("|glass")?3:0;
   if(kind==0)continue;
   if(!r.sharedMaterial.HasProperty(kind==3?"_Shards126":"_Slab126")){missing++;continue;}
   r.sharedMaterial=owner.GetVariant(r.sharedMaterial,kind,kind==1?StreetFinish(key):0);
   r.reflectionProbeUsage=ReflectionProbeUsage.Off;
   if(kind==3)shards++;else if(kind==1)pavement++;else if(kind>=4)upper++;else garage++;
  }
  return $"Ground126 pavement={pavement} garage={garage} dry={dry} shards={shards} upper={upper} missing={missing} shadedGalleryVertices={shaded}";
 }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Loose raid items keep the game's interactive component, shaders and pickup
// state. Darken only their world renderers, including pooled objects on reuse.
internal sealed class Loot130 {
 sealed class Entry {
  internal Renderer renderer;
  internal Material material;
  internal int slot;
  readonly MaterialPropertyBlock saved=new MaterialPropertyBlock(), block=new MaterialPropertyBlock();
  internal readonly WeaponReflections weapon;
  float applied=-1;
  readonly LightProbeUsage light;
  readonly ReflectionProbeUsage reflection;
  internal int frame;
  internal Entry(Renderer r,int i,Material m,Entry sibling,bool gun){
   renderer=r;material=m;slot=i;
   light=sibling?.light??r.lightProbeUsage;reflection=sibling?.reflection??r.reflectionProbeUsage;
   r.GetPropertyBlock(saved,i);
   if(gun){
    if(saved.isEmpty)r.GetPropertyBlock(block);
    weapon=new WeaponReflections(m,saved.isEmpty?block:saved);
   }
  }
  float appliedReturn;
  internal void Shade(float amount,float bounced){
   var r=renderer;
   if(applied==amount&&Mathf.Abs(bounced-appliedReturn)<.002f)return;
   applied=amount;appliedReturn=bounced;
   if(saved.isEmpty)r.GetPropertyBlock(block);
   else {
    // Always tint from the unmodified slot, even if a drop changes rooms.
    r.SetPropertyBlock(saved,slot);
    r.GetPropertyBlock(block,slot);
   }
   // Outside, only change the packed surface values of a dropped gun.
   if(amount==1f){
    weapon.Apply(block,.51f,.51f);
    r.SetPropertyBlock(block,slot);
    return;
   }
   foreach(var id in channels){
    if(!material.HasProperty(id))continue;
    if(material.shader.GetPropertyType(material.shader.FindPropertyIndex(id))!=ShaderPropertyType.Color)continue;
    var c=block.HasColor(id)?block.GetColor(id):material.GetColor(id);
    float gain=id=="_Color"||id=="_BaseColor"?amount+bounced:amount;
    block.SetColor(id,new Color(c.r*gain,c.g*gain,c.b*gain,c.a));
   }
   foreach(var id in specular){
    if(!material.HasProperty(id))continue;
    var type=material.shader.GetPropertyType(material.shader.FindPropertyIndex(id));
    if(type==ShaderPropertyType.Range||type==ShaderPropertyType.Float)
     block.SetFloat(id,amount*(block.HasFloat(id)?block.GetFloat(id):material.GetFloat(id)));
   }

   weapon?.Apply(block,.084f,.084f+bounced);
   r.SetPropertyBlock(block,slot);
  }
  internal void SetSheltered(bool sheltered){
   renderer.lightProbeUsage=sheltered?LightProbeUsage.Off:light;
   renderer.reflectionProbeUsage=sheltered?ReflectionProbeUsage.Off:reflection;
  }
  internal void Restore(){
   if(!renderer)return;
   renderer.lightProbeUsage=light;renderer.reflectionProbeUsage=reflection;
   if(slot<renderer.sharedMaterials.Length)renderer.SetPropertyBlock(saved.isEmpty?null:saved,slot);
  }
 }
 static readonly string[] channels={"_Color","_BaseColor","_SpecColor","_ReflectColor","_EmissionColor"};
 static readonly string[] specular={"_Specularness","_Glossness","_ReflectionStrength"};
 readonly Dictionary<(Renderer,int),Entry> edits=new Dictionary<(Renderer,int),Entry>();
 readonly List<(Renderer,int)> expired=new List<(Renderer,int)>();
 readonly List<Renderer> renderers=new List<Renderer>();
 readonly List<Material> mats=new List<Material>();
 int frame;
 float next;
 bool reported;
 internal void Tick(){
  if(Time.unscaledTime<next)return;
  next=Time.unscaledTime+.41f;
  var list=Comfort.Common.Singleton<EFT.GameWorld>.Instance?.LootItems;
  int dark=0;
  frame++;
  for(int j=0;list!=null&&j<list.Count;j++){
   var item=list.GetByIndex(j);
   if(!item||!item.gameObject.activeInHierarchy)continue;
   var pos=item.transform.position;
   bool closed=Interior108.Closed(pos);
   bool firearm=item.Item is EFT.InventoryLogic.Weapon;
   bool sheltered=closed||Roof92.Dry(pos);
   if(!sheltered&&!firearm)continue;
   float amount=!sheltered?1f:closed?.32f:pos.y<0?.37f:.49f;
   var f=sheltered?Bounce129.Irradiance(pos+Vector3.up*.08f):Color.clear;
   float bounced=Mathf.Min(.16f,.26f*f.a+.18f*f.maxColorComponent);
   item.GetComponentsInChildren<Renderer>(false,renderers);
   foreach(var r in renderers){
    if(!r.enabled||!(r is MeshRenderer || r is SkinnedMeshRenderer)||r.gameObject.layer==19)continue;
    r.GetSharedMaterials(mats);
    Entry sibling=null;
    for(int i=0;i<mats.Count;i++){
     var m=mats[i];
     if(!m||!m.shader||m.renderQueue>2500)continue;
     bool gun=firearm&&WeaponReflections.Supports(m);
     if(!gun&&!sheltered)continue;
     var key=(r,i);
     if(!edits.TryGetValue(key,out var e)||e.material!=m||(e.weapon!=null)!=gun){
      e?.Restore();
      edits[key]=e=new Entry(r,i,m,sibling??e,gun);
     }
     sibling=e;
     e.frame=frame;
     if(closed)dark++;
     e.Shade(amount,bounced);
    }
    sibling?.SetSheltered(sheltered);
   }
  }
  foreach(var pair in edits)if(pair.Value.frame!=frame){
   pair.Value.Restore();expired.Add(pair.Key);
  }
  foreach(var id in expired)edits.Remove(id);
  expired.Clear();renderers.Clear();mats.Clear();
  if(!reported&&edits.Count>0){
   PassageClimate.Log.LogInfo($"PASSAZH LOOT world={list.Count} shadedSlots={edits.Count} unlitSlots={dark}");
   reported=true;
  }
 }
 internal void Restore(){
  foreach(var e in edits.Values)e.Restore();
  edits.Clear();next=0;reported=false;
 }
}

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
  float applied=-1;
  readonly LightProbeUsage light;
  readonly ReflectionProbeUsage reflection;
  internal int frame;
  internal Entry(Renderer r,int i,Material m,Entry sibling){
   renderer=r;material=m;slot=i;
   light=sibling?.light??r.lightProbeUsage;reflection=sibling?.reflection??r.reflectionProbeUsage;
   r.GetPropertyBlock(saved,i);
  }
  internal void Shade(float amount){
   var r=renderer;
   if(applied==amount)return;
   applied=amount;
   if(saved.isEmpty)r.GetPropertyBlock(block);
   else {
    // Always tint from the unmodified slot, even if a drop changes rooms.
    r.SetPropertyBlock(saved,slot);
    r.GetPropertyBlock(block,slot);
   }
   foreach(var id in channels){
    if(!material.HasProperty(id))continue;
    if(material.shader.GetPropertyType(material.shader.FindPropertyIndex(id))!=ShaderPropertyType.Color)continue;
    var c=block.HasColor(id)?block.GetColor(id):material.GetColor(id);
    block.SetColor(id,new Color(c.r*amount,c.g*amount,c.b*amount,c.a));
   }
   foreach(var id in specular){
    if(!material.HasProperty(id))continue;
    var type=material.shader.GetPropertyType(material.shader.FindPropertyIndex(id));
    if(type==ShaderPropertyType.Range||type==ShaderPropertyType.Float)
     block.SetFloat(id,amount*(block.HasFloat(id)?block.GetFloat(id):material.GetFloat(id)));
   }

   r.SetPropertyBlock(block,slot);
  }
  internal void DisableProbes(){
   renderer.lightProbeUsage=LightProbeUsage.Off;
   renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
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
   if(!closed&&!Roof92.Dry(pos))continue;
   float amount=closed?.32f:pos.y<0?.37f:.49f;
   item.GetComponentsInChildren<Renderer>(false,renderers);
   foreach(var r in renderers){
    if(!r.enabled||!(r is MeshRenderer || r is SkinnedMeshRenderer)||r.gameObject.layer==19)continue;
    r.GetSharedMaterials(mats);
    Entry sibling=null;
    for(int i=0;i<mats.Count;i++){
     var m=mats[i];
     if(!m||!m.shader||m.renderQueue>2500)continue;
     var key=(r,i);
     if(!edits.TryGetValue(key,out var e)||e.material!=m){
      e?.Restore();
      edits[key]=e=new Entry(r,i,m,sibling??e);
     }
     sibling=e;
     e.frame=frame;
     if(closed)dark++;
     e.Shade(amount);
    }
    sibling?.DisableProbes();
   }
  }
  foreach(var pair in edits)if(pair.Value.frame!=frame){
   pair.Value.Restore();expired.Add(pair.Key);
  }
  foreach(var id in expired)edits.Remove(id);
  expired.Clear();renderers.Clear();mats.Clear();
  if(!reported&&edits.Count>0){
   PassageClimate.Log.LogInfo($"PASSAZH LOOT world={list.Count} indoorSlots={edits.Count} unlitSlots={dark}");
   reported=true;
  }
 }
 internal void Restore(){
  foreach(var e in edits.Values)e.Restore();
  edits.Clear();next=0;reported=false;
 }
}

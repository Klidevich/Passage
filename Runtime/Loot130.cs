using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Loose raid items keep the game's interactive component, shaders and pickup
// state. World firearm plastics, wood and coated steel need their own diffuse
// response, including parts which do not use the reflective shader.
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
  internal void Shade(float amount,float bounced,bool firearm){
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
    weapon?.Apply(block,.51f,.51f);
    r.SetPropertyBlock(block,slot);
    return;
   }
   // The player build strips Shader.GetPropertyType. Only use the known
   // colour and float slots below and keep any pre-existing slot overrides.
   bool hasOverrides = !block.isEmpty;
   // A sheltered firearm needs the diffuse lift on its stock and receiver.
   // Do not amplify reflection, gloss or a sight's emissive reticle with it.
   float surface=firearm?1f:amount;
   foreach(var id in channels){
    if(!material.HasProperty(id))continue;
    var c=hasOverrides&&block.HasColor(id)?block.GetColor(id):material.GetColor(id);
    float gain=id=="_Color"||id=="_BaseColor"?amount+bounced:surface;
    block.SetColor(id,new Color(c.r*gain,c.g*gain,c.b*gain,c.a));
   }
   foreach(var id in specular){
    if(!material.HasProperty(id))continue;
    block.SetFloat(id,surface*(hasOverrides&&block.HasFloat(id)?block.GetFloat(id):material.GetFloat(id)));
   }

   weapon?.Apply(block,.40f,Mathf.Clamp(.52f*amount+bounced,.32f,.63f));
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
 readonly Il2CppSystem.Collections.Generic.List<Renderer> renderers=new();
 readonly Il2CppSystem.Collections.Generic.List<Material> mats=new();
 int frame;
 float next;
 bool reported,reportedWeapons;
 internal void Tick(){
  if(Time.unscaledTime<next)return;
  next=Time.unscaledTime+.41f;
  var list=Comfort.Common.Singleton<EFT.GameWorld>.Instance?.LootItems;
  int dark=0,weaponSlots=0,packedSlots=0;
  float minGain=float.MaxValue,maxGain=0;
  frame++;
  for(int j=0;list!=null&&j<list.Count;j++){
   var item=list.GetByIndex(j);
   if(!item||!item.gameObject.activeInHierarchy)continue;
   var pos=item.transform.position;
   bool closed=Interior108.Closed(pos);
   bool firearm=item.Item?.TryCast<EFT.InventoryLogic.Weapon>() != null;
   bool sheltered=closed||Roof92.Dry(pos);
   // The game removes dead actors from AllAlivePlayersList. Their bodies
   // move to LootItems and still need the same outdoor probe treatment.
   var corpse=item.TryCast<EFT.Interactive.Corpse>();
   bool shadeBody=sheltered||corpse;
   if(!shadeBody&&!firearm)continue;
   // Keep the dark polymer above the indoor exposure floor. The usual loot
   // attenuation is too strong on an already black albedo with metal packing.
   float amount=sheltered?(firearm?(closed?1.13f:pos.y<0?1.21f:1.16f):closed?.32f:pos.y<0?.37f:.49f):
                 corpse?Actor127.GroundExposure(pos):1f;
   var f=sheltered?Bounce129.Irradiance(pos+Vector3.up*.08f):Color.clear;
   float bounced=Mathf.Min(.16f,.26f*f.a+.18f*f.maxColorComponent);
   var body=corpse?corpse.PlayerBody:null;
   if(body&&!body.transform.IsChildOf(item.transform))
    body.GetComponentsInChildren<Renderer>(false,renderers);
   else item.GetComponentsInChildren<Renderer>(false,renderers);
   foreach(var r in renderers){
    if(!r.enabled||(r.TryCast<MeshRenderer>()==null && r.TryCast<SkinnedMeshRenderer>()==null)||r.gameObject.layer==19)continue;
    r.GetSharedMaterials(mats);
    Entry sibling=null;
    for(int i=0;i<mats.Count;i++){
     var m=mats[i];
     if(!m||!m.shader||m.renderQueue>2500)continue;
     bool gun=firearm&&WeaponReflections.Supports(m);
     if(!gun&&!shadeBody)continue;
     var key=(r,i);
     if(!edits.TryGetValue(key,out var e)||e.material!=m||(e.weapon!=null)!=gun){
      e?.Restore();
      edits[key]=e=new Entry(r,i,m,sibling??e,gun);
     }
     sibling=e;
     e.frame=frame;
     if(closed)dark++;
     e.Shade(amount,bounced,firearm);
     if(!reportedWeapons&&firearm&&sheltered){
      weaponSlots++;
      if(gun)packedSlots++;
      minGain=Mathf.Min(minGain,amount+bounced);
      maxGain=Mathf.Max(maxGain,amount+bounced);
     }
    }
    sibling?.SetSheltered(shadeBody&&!firearm);
   }
  }
  foreach(var pair in edits)if(pair.Value.frame!=frame){
   pair.Value.Restore();expired.Add(pair.Key);
  }
  foreach(var id in expired)edits.Remove(id);
  expired.Clear();renderers.Clear();mats.Clear();
  if(weaponSlots>0){
   PassageClimate.Log.LogInfo($"PASSAZH LOOT shelteredWeaponSlots={weaponSlots} packed={packedSlots} diffuseGain={minGain:F3}..{maxGain:F3}");
   reportedWeapons=true;
  }
  if(!reported&&edits.Count>0){
   PassageClimate.Log.LogInfo($"PASSAZH LOOT world={list.Count} shadedSlots={edits.Count} unlitSlots={dark}");
   reported=true;
  }
 }
 internal void Restore(){
  foreach(var e in edits.Values)e.Restore();
  edits.Clear();next=0;reported=reportedWeapons=false;
 }
}

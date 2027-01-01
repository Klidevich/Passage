using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using EquipmentSlot=EFT.InventoryLogic.EquipmentSlot;

// The opaque weapon shaders read packed surface controls even when
// _SpecColor is dark. Keep original values per material slot, including any
// property block supplied by the game. Never modify a shared material.
internal sealed class WeaponReflections {
 static readonly int Spec=Shader.PropertyToID("_SpecVals"),Defaults=Shader.PropertyToID("_DefVals");
 readonly bool hasSpec,hasDefaults;
 readonly Vector4 spec,defaults;
 internal static bool Supports(Material m){
  if(m.renderQueue>2500)return false;
  var shader=m.shader.name;
  return (shader.StartsWith("p0/Reflective/",System.StringComparison.OrdinalIgnoreCase)
       || shader.StartsWith("p0/Rain/",System.StringComparison.OrdinalIgnoreCase))
      && (m.HasProperty(Spec)||m.HasProperty(Defaults));
 }
 internal WeaponReflections(Material m,MaterialPropertyBlock block){
  hasSpec=m.HasProperty(Spec);hasDefaults=m.HasProperty(Defaults);
  if(hasSpec)spec=block.HasVector(Spec)?block.GetVector(Spec):m.GetVector(Spec);
  if(hasDefaults)defaults=block.HasVector(Defaults)?block.GetVector(Defaults):m.GetVector(Defaults);
 }
 internal void Apply(MaterialPropertyBlock block,float exposure,float diffuse){
  float strength=Mathf.Max(0,exposure-.09f)*.16f;
  // Some attachments are authored above unity. Keep lower material
  // values but give every weapon the same exposure-dependent ceiling.
  Vector4 Scale(Vector4 v)=>new Vector4(Mathf.Clamp01(v.x)*strength,Mathf.Clamp01(v.y)*strength,v.z,v.w);
  if(hasSpec)block.SetVector(Spec,Scale(spec));
  if(hasDefaults){
   // The daylight response disappeared when _DefVals.x was clamped
   // like a glint. Keep the existing limit on Y and preserve authored ZW.
   var value=Scale(defaults);
   float lit=Mathf.Sqrt(Mathf.InverseLerp(.054f,.54f,diffuse));
   value.x=Mathf.Clamp01(defaults.x)*Mathf.Lerp(strength,.92f,lit);
   block.SetVector(Defaults,value);
  }
 }
}

// Lighting belongs to the character, including a weapon held outside its
// transform tree. Only the first person view samples the observer's camera.
internal sealed class RaidActors127 {
    readonly Actor127 local=new Actor127();
    readonly Dictionary<EFT.Player,Actor127> others=new Dictionary<EFT.Player,Actor127>();
    readonly Dictionary<EFT.Player,(Vector3 position,Cell room)> tracked=new Dictionary<EFT.Player,(Vector3,Cell)>();
    readonly List<EFT.Player> expired=new List<EFT.Player>();
    static readonly Light[] NoLights=System.Array.Empty<Light>();
 readonly HashSet<Light> fills=new HashSet<Light>();

    // The map's room volumes are world-aligned SDK boxes. Use the individual
    // footprints, not a room's enclosing bounds or the observer's audio state.
    // A null room means a street or roof bot. Environment alone is unreliable
    // here: even parts of the underground passages report Outdoor.
    sealed class Cell {
        internal readonly List<Bounds> rooms=new List<Bounds>();
        internal readonly List<Light> lights=new List<Light>();
        internal bool Contains(Vector3 p){
            foreach(var b in rooms)if(b.Contains(p))return true;
            return false;
        }
    }
    readonly Dictionary<(int,int),Cell> cells=new Dictionary<(int,int),Cell>();
    static int Tile(float v)=>Mathf.FloorToInt(v/8f);
    internal void Setup(GameObject map){
        cells.Clear();
  fills.Clear();
        foreach(var root in map.scene.GetRootGameObjects())
        foreach(var room in root.GetComponentsInChildren<SpatialAudioRoom>(true)){
            if(room.Outdoor||room.Areas==null)continue;
            foreach(var area in room.Areas){
                if(!area||!area.TryGetComponent<BoxCollider>(out var box))continue;
                var t=box.transform;
                var b=new Bounds(t.TransformPoint(box.center),Vector3.Scale(box.size,t.lossyScale));
                for(int x=Tile(b.min.x);x<=Tile(b.max.x);x++)
                for(int z=Tile(b.min.z);z<=Tile(b.max.z);z++){
                    if(!cells.TryGetValue((x,z),out var cell))cells.Add((x,z),cell=new Cell());
                    cell.rooms.Add(b);
                }
            }
        }
        // Index fixed map fixtures at their original range. RainLight99 can
        // shorten that range at runtime, so Exposure still tests the live light.
        var lamps=map.GetComponentsInChildren<Light>(true);
        foreach(var l in lamps){
            if(l.type!=LightType.Spot&&l.type!=LightType.Point)continue;
   if(District93.IsFill(l))fills.Add(l);
            var p=l.transform.position;
   // The chest selects a tile, but a knee or boot can be in the next one.
   float range=l.range+1.8f;
            for(int x=Tile(p.x-range);x<=Tile(p.x+range);x++)
            for(int z=Tile(p.z-range);z<=Tile(p.z+range);z++)
            {
                if(!cells.TryGetValue((x,z),out var cell))cells.Add((x,z),cell=new Cell());
                cell.lights.Add(l);
            }
        }
    }
    internal void Update(EFT.GameWorld world,Camera cam){
        var observer=world?.MainPlayer;
        var live=world?.AllAlivePlayersList;
        tracked.Clear();
        for(int i=0;live!=null&&i<live.Count;i++){
            var p=live[i];
            if(!p||p==observer||!p.gameObject.activeInHierarchy||p.HealthController?.IsAlive!=true)continue;
            var root=((Component)p).transform;
            var chest=p.PlayerBones?.Ribcage;
            var point=chest!=null&&chest.Original?chest.position:root.position+Vector3.up*1.1f;
            if(cells.TryGetValue((Tile(point.x),Tile(point.z)),out var cell)&&cell.Contains(point))
                tracked[p]=(point,cell);
            else if(p.Position.y>=-.25f && (p.IsAI || p.AIData?.BotOwner!=null))
                tracked[p]=(point,null);
        }
        // Restore before another actor or the loot pass can adopt pooled gear.
        foreach(var pair in others)if(!tracked.ContainsKey(pair.Key)){
            pair.Value.Restore();
            expired.Add(pair.Key);
        }
        foreach(var p in expired)others.Remove(p);
        expired.Clear();
  if(observer&&observer.HealthController?.IsAlive==true){
   var eye=cam.transform.position-Vector3.up*.21f;
   IReadOnlyList<Light> nearby=cells.TryGetValue((Tile(eye.x),Tile(eye.z)),out var tile)?tile.lights:NoLights;
   local.Update(observer,eye,nearby,false,view:cam.transform);
  }
        else local.Restore();
        foreach(var pair in tracked){
            var p=pair.Key;
   if(!others.TryGetValue(p,out var actor))others.Add(p,actor=new Actor127(fills));
            var (point,cell)=pair.Value;
            actor.Update(p,point,cell?.lights,true,cell==null);
        }
        tracked.Clear();
    }
    internal void Restore(){
        local.Restore();
        foreach(var actor in others.Values)actor.Restore();
        others.Clear();
        tracked.Clear();
        expired.Clear();
    }
}

// The room shader applies the building's sky visibility to the ambient
// term. The stock clothing/weapon shaders have no knowledge of the roof.
// Work on local renderer slots only. Never write into a shared material.
internal sealed class Actor127 {
 const int Solid=(1<<11)|(1<<18)|(1<<9);
 readonly Il2CppSystem.Collections.Generic.List<Renderer> gear=new();
 readonly Il2CppSystem.Collections.Generic.List<Material> mats=new();
 readonly Il2CppSystem.Collections.Generic.List<Renderer> weapon=new();
 readonly HashSet<Renderer> activeRenderers=new HashSet<Renderer>();
 Transform held;
 bool drawnKnife;
 readonly Dictionary<(Renderer,int),Slot> slots=new Dictionary<(Renderer,int),Slot>();
 readonly List<(Renderer,int)> expired=new List<(Renderer,int)>();
 readonly Dictionary<Renderer,(LightProbeUsage,ReflectionProbeUsage)> probes=new Dictionary<Renderer,(LightProbeUsage,ReflectionProbeUsage)>();
 readonly List<Renderer> stale=new List<Renderer>();
 float nextScan,nextSample,current=-1,target=1;
 int powerRevision;
 Vector3 upperLight,lowerLight,targetUpper,targetLower;
 Vector3 faceLight,targetFace,footLight,targetFoot;
 Vector3 bounce,targetBounce,heldLight,targetHeld;
 readonly HashSet<Light> fills;
 internal Actor127(HashSet<Light> fills=null){this.fills=fills;}
 bool wasOutside;
 int stamp;
 static readonly string[] colors={"_Color","_BaseColor","_SpecColor","_ReflectColor"};
 static readonly string[] strengths={"_Specularness","_Glossness"};
 sealed class Slot {
  internal Material mat;
  internal int generation;
  internal float applied=-1;
  internal float bodyHeight;
  internal bool inHands;
  internal Vector3 appliedColour;
  internal MaterialPropertyBlock before=new MaterialPropertyBlock(), active=new MaterialPropertyBlock();
  internal readonly List<(string,Color)> tints=new List<(string,Color)>();
  internal readonly List<(string,float)> levels=new List<(string,float)>();
  readonly WeaponReflections spec;
  internal readonly bool gun,weaponPart;
  internal Slot(Renderer r,int index,Material m,bool gun,bool weaponPart){
   this.gun=gun;
   this.weaponPart=weaponPart;
   mat=m;
   r.GetPropertyBlock(before,index);
   if(before.isEmpty)r.GetPropertyBlock(active);else r.GetPropertyBlock(active,index);
   if(gun)spec=new WeaponReflections(m,active);
   // The retail Unity 6 player strips shader property type introspection.
   // Read only the explicit colour and scalar slots known to these materials.
   bool hasOverrides=!active.isEmpty;
   foreach(string id in colors)if(m.HasProperty(id))
     tints.Add((id,hasOverrides&&active.HasColor(id)?active.GetColor(id):m.GetColor(id)));
   foreach(string id in strengths)if(m.HasProperty(id))
     levels.Add((id,hasOverrides&&active.HasFloat(id)?active.GetFloat(id):m.GetFloat(id)));
  }
  internal void Apply(Renderer r,int index,float scale,Vector3 diffuse){
   applied=scale;
   appliedColour=diffuse;
   foreach(var (id,c) in tints){
    var rgb=id=="_Color"||id=="_BaseColor"?diffuse:Vector3.one*scale;
    active.SetColor(id,new Color(c.r*rgb.x,c.g*rgb.y,c.b*rgb.z,c.a));
   }
   foreach(var (id,f) in levels)active.SetFloat(id,f*scale);
   spec?.Apply(active,scale,Mathf.Max(diffuse.x,Mathf.Max(diffuse.y,diffuse.z)));
   r.SetPropertyBlock(active,index);
  }
  internal void Restore(Renderer r,int index){
   if(!r||applied<0||index>=r.sharedMaterials.Length)return;
   r.SetPropertyBlock(before.isEmpty?null:before,index);
  }
 }
 internal void Restore(){
  foreach(var pair in probes)RestoreProbes(pair.Key,pair.Value);
  probes.Clear();
  foreach(var pair in slots)pair.Value.Restore(pair.Key.Item1,pair.Key.Item2);
  slots.Clear();held=null;drawnKnife=false;current=-1;
  upperLight=lowerLight=targetUpper=targetLower=Vector3.zero;
  faceLight=footLight=targetFace=targetFoot=Vector3.zero;
  bounce=targetBounce=heldLight=targetHeld=Vector3.zero;
  nextScan=nextSample=0;
 }
 static void RestoreProbes(Renderer r,(LightProbeUsage,ReflectionProbeUsage) saved){
  if(!r)return;
  r.lightProbeUsage=saved.Item1;r.reflectionProbeUsage=saved.Item2;
 }
 void Scan(EFT.Player player,Transform root,Transform item,bool remote,bool weaponInHands){
  stamp++;
  var views=player.PlayerBody?.SlotViews;
  Transform Equipped(EquipmentSlot slot){
   var model=views!=null&&views.ContainsKey(slot)?views.GetByKey(slot)?.Model:null;
   return model&&model.activeInHierarchy?model.transform:null;
  }
  var primary=Equipped(EquipmentSlot.FirstPrimaryWeapon);
  var sling=Equipped(EquipmentSlot.SecondPrimaryWeapon);
  var holster=Equipped(EquipmentSlot.Holster);
  var ribs=player.PlayerBones?.Ribcage;
  float ground=root.position.y;
  float height=remote&&ribs?.Original?Mathf.Max(.45f,ribs.position.y-ground):1.4f;
  root.GetComponentsInChildren<Renderer>(false,gear);
  held=item;
  if(item&&!item.IsChildOf(root)){
   item.GetComponentsInChildren<Renderer>(false,weapon);
   gear.AddRange(weapon);
  }
  foreach(var r in gear){
   if(!r||r.gameObject.layer==19||!r.enabled||
      (!r.TryCast<SkinnedMeshRenderer>()&&!r.TryCast<MeshRenderer>()))continue;
   var node=r.transform;
   bool drawn=weaponInHands&&item&&node.IsChildOf(item);
   bool part=drawn||(primary&&node.IsChildOf(primary))
      ||(sling&&node.IsChildOf(sling))||(holster&&node.IsChildOf(holster));
   // Relative to the rib cage, including when crouched.
   float weight=remote&&!part?(r.bounds.center.y-ground)/height:0;
   r.GetSharedMaterials(mats);
   for(int i=0;i<mats.Count;i++){
    var m=mats[i];
    if(!m||!m.shader||m.renderQueue>2500)continue;
    var name=m.shader.name;
    bool gun=part&&WeaponReflections.Supports(m);
    if(!gun&&!name.StartsWith("p0/Reflective/",System.StringComparison.OrdinalIgnoreCase)
      &&name!="Diffuse"&&name!="Standard")continue;
    if(!slots.TryGetValue((r,i),out var slot)||slot.mat!=m||slot.gun!=gun||slot.weaponPart!=part){
     slot?.Restore(r,i);
     slot=new Slot(r,i,m,gun,part);
     if(!gun&&slot.tints.Count==0&&slot.levels.Count==0)continue;
     slots[(r,i)]=slot;
    }
    slot.bodyHeight=weight;
    slot.inHands=drawn;
    slot.generation=stamp;
    activeRenderers.Add(r);
    if(!probes.ContainsKey(r))probes.Add(r,(r.lightProbeUsage,r.reflectionProbeUsage));
    r.lightProbeUsage=LightProbeUsage.Off;
    r.reflectionProbeUsage=ReflectionProbeUsage.Off;
   }
  }
  if(!remote&&stamp==9&&LocalLibrary.Diagnostics){
   int armed=0;
   foreach(var r in weapon)if(activeRenderers.Contains(r))armed++;
   PassageClimate.Log.LogInfo($"P127 lighting body={activeRenderers.Count-armed} held={armed} slots={slots.Count}");
  }
  foreach(var pair in probes)if(!activeRenderers.Contains(pair.Key)){
   RestoreProbes(pair.Key,pair.Value);stale.Add(pair.Key);
  }
  foreach(var r in stale)probes.Remove(r);
  stale.Clear();gear.Clear();weapon.Clear();mats.Clear();activeRenderers.Clear();
  foreach(var pair in slots)if(pair.Value.generation!=stamp){
   pair.Value.Restore(pair.Key.Item1,pair.Key.Item2);expired.Add(pair.Key);
  }
  foreach(var k in expired)slots.Remove(k);
  expired.Clear();
 }
 static bool Open(Vector3 p,Vector3 d,float distance)=>!Physics.Raycast(p,d,distance,Solid,QueryTriggerInteraction.Ignore);
 static float Exterior(float sky,float sun)=>Mathf.Lerp(.36f,.51f,sky)+.11f*sun;
 internal static float GroundExposure(Vector3 position){
  var sample=position+Vector3.up*.4f;
  return Exterior(Open(sample,Vector3.up,24f)?1f:0f,
                  Open(sample,FixedSky100.Direction,68f)?Bounce129.Beam:0f);
 }
 static float Incident(Vector3 point,Vector3 source,float range,float power,Vector3 forward,float cone){
  Vector3 d=source-point;
  float sq=d.sqrMagnitude;
  if(sq>=range*range||sq<.0004f)return 0;
  float len=Mathf.Sqrt(sq);
  d/=len;
  float f=power*(1-len/range)/(1+len*len*.38f);
  if(cone>=0)f*=Mathf.InverseLerp(cone,1f,-Vector3.Dot(forward,d));
  return f>.015f&&Open(point,d,len-.02f)?f:0;
 }
 // Only compensate the diffuse part lost to roof attenuation. Native lights
 // still supply per-pixel direction, shadows and specular. Neutral ambient
 // stays neutral, even next to a fully saturated chemical light.
 static Vector3 Response(Vector3 flux,float ambient,float inside,float cap,float sky,bool linear){
  float peak=Mathf.Max(flux.x,Mathf.Max(flux.y,flux.z));
  if(peak<=.015f)return Vector3.zero;
  float t=Mathf.InverseLerp(.015f,1.2f,peak);
  float amount=(cap-ambient)*(3f*t/(1f+2f*t));
  Vector3 hue=flux/peak;
  if(linear){
   var c=new Color(hue.x,hue.y,hue.z).gamma;
   hue=new Vector3(c.r,c.g,c.b);
  }
  // SetColor expects sRGB. Avoid tinting the same light twice when the
  // stock shader already receives a strong, warm overhead spot.
  float saturation=1f-Mathf.Min(hue.x,Mathf.Min(hue.y,hue.z));
  var tint=Vector3.Lerp(Vector3.one,hue,.82f*saturation);
  return (amount*tint-Vector3.one*Mathf.Min(inside-ambient,amount))*(1f-sky);
 }
 float Exposure(Vector3 p,IReadOnlyList<Light> lamps,bool outside,EFT.Player subject,out Vector3 top,out Vector3 bottom){
  targetFace=targetFoot=top=bottom=Vector3.zero;
  // Sample a body-width patch. A seam between two slabs must not expose
  // both hands to full sunlight, nor should a thin railing black them out.
  float Visibility(Vector3 direction,float range){
   float v=Open(p,direction,range)?.36f:0;
   foreach(var delta in Footprint128)if(Open(p+delta,direction,range))v+=.16f;
   return Mathf.Clamp01(v);
  }
  float sky=Visibility(Vector3.up,24f),sun=Visibility(FixedSky100.Direction,68f)*Bounce129.Beam;
  // An open sky does not guarantee direct sun at the body. Attenuate only
  // the bot's materials, never add light to the environment.
  if(outside)return Exterior(sky,sun);
  if(sky>.99f)return .34f+.17f*sun;
  bool body=subject!=null;
  Vector3 head=p,hips=p,knee=p,ankle=p;
  if(body){
   var bones=subject.PlayerBones;
   var root=subject.Position;
   head=bones?.Head?.Original?bones.Head.position:p+Vector3.up*.21f;
   hips=bones?.Pelvis?.Original?bones.Pelvis.position:Vector3.Lerp(root,p,.64f);
   knee=Vector3.Lerp(root,hips,.54f);
   ankle=Vector3.Lerp(root,hips,.17f);
  }
  float light=0;
  Vector3 high=Vector3.zero,low=Vector3.zero,face=Vector3.zero,foot=Vector3.zero;
  bool linear=body&&GraphicsSettings.lightsUseLinearIntensity;
  for(int i=0;i<lamps.Count;i++){
   var l=lamps[i];
   if(!l||!l.isActiveAndEnabled||(l.type!=LightType.Spot&&l.type!=LightType.Point)||l.intensity<=0)continue;
   var tr=l.transform;
   Vector3 source=tr.position;
   float range=l.range,bound=range+(body?1.8f:0);
   if((source-p).sqrMagnitude>bound*bound)continue;
   bool spot=l.type==LightType.Spot;
   Vector3 forward=spot?tr.forward:Vector3.zero;
   float cone=spot?Mathf.Cos(l.spotAngle*Mathf.Deg2Rad*.5f):-1f;
   float power=l.intensity;
   float At(Vector3 point)=>Incident(point,source,range,power,forward,cone);
   float chest=At(p);
   light+=chest;
   if(body&&!fills.Contains(l)){
    // Test the cone and cover separately at each height. Accumulate all
    // colours before saturating, so the first bright lamp cannot win.
    float waist=At(hips);
    float brow=At(head),shin=At(knee),shoe=At(ankle);
    float above=Mathf.Max(chest,.32f*waist);
    float below=Mathf.Max(.68f*waist,.86f*shin);
    if(above>0||below>0||brow>0||shoe>0){
     var c=l.color;
     if(linear)c=c.linear;
     var rgb=new Vector3(c.r,c.g,c.b);
     high+=rgb*above;
     low+=rgb*below;
     face+=rgb*brow;
     foot+=rgb*shoe;
    }
   }
   if(!body&&light>=1.2f)break;
  }
  float upper=Mathf.InverseLerp(-1.6f,.22f,p.y);
  float ambient=Mathf.Lerp(.054f,.084f,upper);
  float inside=ambient+Mathf.Lerp(.108f,.18f,upper)*Mathf.Clamp01(light/1.2f);
  if(body){
   float cap=Mathf.Lerp(.34f,.264f,upper);
   // Remove the chest contribution from parts in full shadow.
   Vector3 Local(Vector3 flux){
    float peak=Mathf.Max(flux.x,Mathf.Max(flux.y,flux.z));
    float ramp=Mathf.InverseLerp(.015f,.16f,peak);
    return Vector3.Lerp(Vector3.one*((ambient-inside)*(1f-sky)),
                        Response(flux,ambient,inside,cap,sky,linear),ramp);
   }
   top=Local(high);bottom=Local(low);targetFace=Local(face);targetFoot=Local(foot);
  }
  return Mathf.Lerp(inside,.34f,sky)+sun*Mathf.Lerp(.23f,.17f,sky);
 }
 static readonly Vector3[] Footprint128={Vector3.right*.19f,Vector3.left*.19f,Vector3.forward*.14f,Vector3.back*.14f};
 // Convert the shared irradiance into a small diffuse-only response for
 // stock materials. Never drive the packed specular controls with GI.
 static Vector3 ReturnLight(Vector3 p){
  var f=Bounce129.Irradiance(p);
  var rgb=new Vector3(f.r+.40f*f.a,f.g+.52f*f.a,f.b+.68f*f.a);
  return rgb*(.48f/(1f+2f*Mathf.Max(rgb.x,Mathf.Max(rgb.y,rgb.z))));
 }
 Vector3 HeldLight(Vector3 p,Transform view,IReadOnlyList<Light> lamps){
  // Sample the handguard and retain the rear sample if pressed against
  // cover. The camera itself can still be in the shadow of a door jamb.
  var offset=view.forward*.44f+view.right*.10f;
  var front=Open(p,offset.normalized,offset.magnitude)?p+offset:p;
  var reflected=Vector3.Lerp(targetBounce,ReturnLight(front),.65f);
  float sky=Open(front,Vector3.up,24f)?1f:0f;
  float beam=Open(front,FixedSky100.Direction,68f)?Bounce129.Beam:0f;
  float rear=Mathf.InverseLerp(.084f,.51f,target);
  var direct=new Vector3(.94f,.98f,1f)*(.23f*sky)+new Vector3(1f,.91f,.80f)*(.12f*beam);
  // Prefer existing direct-light shading. Lift the diffuse response only
  // where incident energy exists, including warm and cool practicals.
  var rgb=Vector3.zero;
  for(int i=0;i<lamps.Count;i++){
   var l=lamps[i];
   if(!l||!l.isActiveAndEnabled||l.intensity<=0||(l.type!=LightType.Spot&&l.type!=LightType.Point))continue;
   var d=l.transform.position;
   if((d-front).sqrMagnitude>l.range*l.range)continue;
   bool spot=l.type==LightType.Spot;
   float at=Incident(front,d,l.range,l.intensity,spot?l.transform.forward:Vector3.zero,
    spot?Mathf.Cos(l.spotAngle*Mathf.Deg2Rad*.5f):-1f);
   var c=l.color;
   rgb+=new Vector3(c.r,c.g,c.b)*at;
  }
  rgb*=.44f/(1f+Mathf.Max(rgb.x,Mathf.Max(rgb.y,rgb.z)));
  // Recover the shaded finish under open sky. A window or direct sun
  // already supplies a strong key, so taper both the fill and its ceiling.
  float key=Mathf.Clamp01(beam);
  var fill=new Vector3(.94f,.98f,1f)*(.27f*sky*(1f-key));
  var indirect=rgb+reflected*1.65f;
  // A dark receiver was attenuating weak, already occluded light a
  // second time. Re-map just the measured lamp and bounce energy, keeping
  // its hue, a zero response in darkness and a soft shoulder near a bulb.
  float energy=Mathf.Max(indirect.x,Mathf.Max(indirect.y,indirect.z));
  float response=1f+(1f-sky)*(1f-key)*4.2f/(1f+7f*energy);
  var lit=Vector3.one*(target+.12f*rear)+direct+indirect*response+fill;
  // Directly underneath a fixture the surface already receives a strong
  // per-pixel light. Roll off the extra fill without clipping the warm channel.
  if(sky==0f&&key==0f){
   float peak=Mathf.Max(lit.x,Mathf.Max(lit.y,lit.z));
   if(peak>.66f)lit*=(.66f+.2f*(peak-.66f)/(.2f+peak-.66f))/peak;
  }
  var diffuse=Vector3.Min(Vector3.one*Mathf.Lerp(1f,.86f,key),lit);
  // Recover the steel's low diffuse response in open shade. Taper under
  // direct sun, keep the same lamp response and add nothing in darkness.
  return drawnKnife?diffuse*(1f+sky*Mathf.Lerp(.42f,.20f,key)):diffuse;
 }
 internal void Update(EFT.Player player,Vector3 sample,IReadOnlyList<Light> lamps,bool remote,bool outside=false,Transform view=null){
  var root=((Component)player).transform;
  if(!root){if(slots.Count!=0||probes.Count!=0)Restore();return;}
  // Drop flags the controller as destroyed before HideWeapon finishes.
  // The current firearm still owns its visible model until Destroy releases it.
  var hands=player.HandsController;
  var gun=hands?.TryCast<EFT.Player.FirearmController>();
  var go=hands!=null&&(!hands.Destroyed||(gun!=null&&gun._weaponPrefab))?hands.ControllerGameObject:null;
  var item=go&&go.activeInHierarchy?go.transform:null;
  // A drawn knife has its own hands controller. Use the same light sample
  // as a firearm, without brightening a sheathed blade or another player.
  float now=Time.unscaledTime;
  bool switched=item!=held;
  if(now>=nextScan||switched){
   drawnKnife=!remote&&item&&gun==null&&hands.TryCast<EFT.Player.KnifeController>()!=null;
   Scan(player,root,item,remote,gun!=null||drawnKnife);
   nextScan=now+(remote?.5f:.25f);
  }
  bool changed=powerRevision!=District93.PowerRevision;
  if(switched||changed||now>=nextSample||outside!=wasOutside){
   powerRevision=District93.PowerRevision;
   target=Exposure(sample,lamps,outside,remote?player:null,out targetUpper,out targetLower);
   targetBounce=ReturnLight(sample);
   targetHeld=!remote&&(gun!=null||drawnKnife)&&view?HeldLight(sample,view,lamps):Vector3.zero;
   if(switched)heldLight=targetHeld;
   // Blend across the map cell boundary as well as within a room.
   if(current<0){bounce=targetBounce;heldLight=targetHeld;}
   if(current<0){upperLight=targetUpper;lowerLight=targetLower;faceLight=targetFace;footLight=targetFoot;}
   wasOutside=outside;
   nextSample=now+(remote?.16f:.055f);
  }
  float blend=changed?1f:1f-Mathf.Exp(-Time.unscaledDeltaTime*8);
  current=current<0?target:Mathf.Lerp(current,target,blend);
  upperLight=Vector3.Lerp(upperLight,targetUpper,blend);
  lowerLight=Vector3.Lerp(lowerLight,targetLower,blend);
  faceLight=Vector3.Lerp(faceLight,targetFace,blend);
  footLight=Vector3.Lerp(footLight,targetFoot,blend);
  bounce=Vector3.Lerp(bounce,targetBounce,blend);
  heldLight=Vector3.Lerp(heldLight,targetHeld,blend);
  var baseColour=Vector3.one*current+bounce;
  foreach(var entry in slots){
   // Opaque grips and stocks can use ordinary diffuse materials, too.
   var slot=entry.Value;
   bool blade=drawnKnife&&slot.inHands;
   bool firstPersonGun=!remote&&slot.weaponPart&&gun!=null;
   var diffuse=blade||firstPersonGun?heldLight:baseColour;
   if(remote&&!outside&&!slot.weaponPart){
    var y=slot.bodyHeight;
    diffuse+=y<.39f?Vector3.Lerp(footLight,lowerLight,Mathf.InverseLerp(.13f,.39f,y)):
             y<.93f?Vector3.Lerp(lowerLight,upperLight,Mathf.InverseLerp(.39f,.93f,y)):
                    Vector3.Lerp(upperLight,faceLight,Mathf.InverseLerp(.93f,1.1f,y));
   }
   // The clothing shader receives the actual shadowed key and practicals
   // already. A second linear attenuation of the sRGB tint compounded
   // those shadows. Restore diffuse reflectance with a soft shoulder,
   // keeping hue, gear variation and genuinely unlit rooms intact.
   if(remote){
    float energy=Mathf.Max(diffuse.x,Mathf.Max(diffuse.y,diffuse.z));
    if(energy>.0001f)diffuse*=Mathf.Min(.99f,1.31f*energy/(.285f+energy))/energy;
   }
   // The specular lobe is independent of the diffuse fill above.
   float spec=blade?Mathf.Min(.46f,current):firstPersonGun?Mathf.Min(.32f,current):current;
   if(Mathf.Abs(slot.applied-spec)<.002f&&(slot.appliedColour-diffuse).sqrMagnitude<.000012f)continue;
   var (r,i)=entry.Key;
   if(r&&r.enabled&&r.gameObject.activeInHierarchy)slot.Apply(r,i,spec,diffuse);
  }
 }
}

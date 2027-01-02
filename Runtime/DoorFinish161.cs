using System;
using System.Collections.Generic;
using TarkovSDK.Editor;
using UnityEngine;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // Level 43 uses a second albedo and normal on exactly the same 538-vertex
  // steel door as our service halls. No other door shares this substitution.
  internal Material DoorEnamel161(GameFiles files,GameSceneTree tree){
   try {
    const string leaf="Outside_Door_Metal_17_R_210-100_Door_LOD0";
    var node=tree.Get(107839);
    if(node==null||node.Name!=leaf)return null;
    var model=GameModelReader.Model(files,tree,node,1024);
    if(model.Parts.Count!=1)return null;
    var part=model.Parts[0];
    if(part.MeshKey!="sharedassets5.assets:4255"||part.Mesh?.Name!=leaf||
       part.Mesh.VertexCount!=538||part.Materials.Length!=1||
       part.Materials[0]?.Key!="sharedassets2.assets:8"||
       part.Materials[0].Main==null||part.Materials[0].Normal27==null)return null;
    var m=Paint(part.Materials[0],"yard",leaf);
    return m&&m.mainTexture?m:null;
   } catch(Exception e){
    Debug.LogWarning("P161 keeping factory steel atlas: "+e.Message);
    return null;
   }
  }
 }
}

// Created once per map. Delay assignment until D180 has supplied its original
// material and mesh to all 54 fixed leaves. Do not retain assets between raids.
internal sealed class DoorFinish161 {
 readonly Models126 owner;
 readonly List<(int id,MeshFilter leaf,MeshFilter mate)> leaves=new(184);
 readonly Dictionary<int,Mesh> sections=new();
 readonly Dictionary<(int,Finish),Material> paints=new();
 internal DoorFinish161(Models126 owner){this.owner=owner;}
 internal void Add(int id,MeshFilter leaf,MeshFilter mate=null)=>leaves.Add((id,leaf,mate));

 sealed class Finish {
  internal readonly string label;
  internal readonly Color tint;
  internal readonly float mix,gloss,relief;
  internal readonly bool enamel;
  internal Finish(string label,float r,float g,float b,float mix,float gloss,float relief,bool enamel=false){
   this.label=label;tint=new Color(r,g,b,1);this.mix=mix;this.gloss=gloss;this.relief=relief;this.enamel=enamel;
  }
 }

 // Retain the source wear and grain on stained timber. The utility enamel
 // colours neutralise most of the ochre already in the factory door texture.
 static readonly Finish
  honey=new("Honey",.88f,.68f,.44f,.07f,.27f,.72f),
  walnut=new("Walnut",.58f,.39f,.27f,.08f,.30f,.84f),
  chestnut=new("Chestnut",.66f,.30f,.24f,.15f,.34f,.75f),
  cream=new("Cream",.94f,.85f,.67f,.18f,.18f,.80f),
  sage=new("Sage",.62f,.72f,.55f,.60f,.16f,.67f),
  lagoon=new("Petrol",.29f,.55f,.53f,.78f,.24f,.67f),
  blue=new("Blue grey",.45f,.61f,.73f,.78f,.20f,.75f),
  graphite=new("Graphite",.38f,.43f,.48f,.80f,.26f,.70f),
  iron=new("Iron grey",.78f,.86f,.91f,.96f,.12f,.88f),
  navy=new("Service blue",.48f,.79f,1.08f,.98f,.23f,.74f,true),
  moss=new("Moss",.67f,.90f,.65f,.92f,.16f,.80f),
  jade=new("Jade",.47f,.84f,.81f,.99f,.29f,.66f,true),
  brick=new("Red oxide",1.20f,.58f,.46f,.77f,.17f,.83f),
  pewter=new("Pearl grey",1.15f,1.16f,1.12f,.95f,.27f,.71f,true),
  // Both halves of an unequal entrance use the factory atlas. The narrow
  // leaf does not have a verified alternate material in the local scenes.
  entryBlue=new("Marine",.51f,.83f,1.12f,.99f,.26f,.74f),
  entryGreen=new("Pine",.48f,.83f,.71f,.98f,.21f,.80f),
  gateCoal=new("Coal",.42f,.47f,.52f,.58f,.11f,.86f),
  gateRed=new("Oxide",.95f,.44f,.32f,.11f,.16f,.83f),
  gateMint=new("Sea green",.48f,.76f,.64f,.27f,.22f,.72f),
  gateBlue=new("Slate",.34f,.54f,.73f,.41f,.14f,.79f),
  gateOchre=new("Ochre",.85f,.65f,.34f,.15f,.19f,.81f);

 // Stable by opening, including the paired leaves whose hinges are under
 // separate roots. Keep some original off-white and mustard service doors.
 internal static bool DarkTimber(int id){
  var finish=Schedule(id);
  return finish==walnut||finish==chestnut;
 }
 internal static bool PaintedEntry(int id){
  var finish=Schedule(id);
  return finish==entryBlue||finish==entryGreen;
 }
 static Finish Schedule(int id)=>id switch {
  // Basement workshops, auxiliary buildings and post office
  3 or 9 or 15 or 20 or 24 or 30 or 37 or 75 or 178 or 184 or 190 => navy,
  4 or 10 or 13 or 17 or 22 or 26 or 33 or 40 or 176 or 185 or 198 => iron,
  12 => new Finish("Cellar iron",.56f,.44f,.37f,.85f,.08f,.65f),
  5 or 16 or 21 or 28 or 35 or 42 or 175 or 188 or 195 => moss,
  6 or 14 or 18 or 25 or 36 or 41 or 181 or 194 => jade,
  7 or 19 or 31 or 38 or 177 or 189 or 199 => brick,
  8 or 23 or 32 or 39 or 183 => pewter,
  // Food preparation, arcades, shops, offices, club and upstairs gallery
  45 or 52 or 61 or 68 or 89 or 96 or 108 or 121 or 128 or 144 or 154 or 168 => blue,
  46 or 53 or 63 or 69 or 86 or 94 or 101 or 109 or 116 or 125 or 138 or 146 or 165 => sage,
  47 or 57 or 65 or 73 or 90 or 102 or 112 or 119 or 129 or 140 or 152 or 163 => lagoon,
  50 or 56 or 60 or 71 or 82 or 92 or 100 or 110 or 118 or 127 or 142 or 155 or 172 => cream,
  51 or 55 or 64 or 67 or 87 or 93 or 107 or 114 or 120 or 131 or 145 or 158 or 164 => honey,
  54 or 62 or 70 or 88 or 103 or 111 or 115 or 123 or 135 or 143 or 149 or 157 or 160 or 173 => walnut,
  66 or 95 or 104 or 113 or 126 or 147 or 153 or 161 or 169 => chestnut,
  91 or 122 or 136 or 148 or 151 or 162 or 166 or 174 => graphite,
  // Service entrances and garage bays
  180 => brick,186 => entryBlue,192 => iron,197 => entryGreen,
  179 => gateCoal,191 => gateRed,193 => gateMint,196 => gateBlue,200 => gateOchre,
  _=>null
 };

 // Only the full-height connected component is the panel. Weld positions
 // for classification across UV seams without changing a single vertex.
 // Hinges, keyholes, locks, bolts, knobs and kick plates stay in slot 1.
 Mesh Split(Mesh src){
  int key=src.GetInstanceID();
  if(sections.TryGetValue(key,out var existing))return existing;
  int faces=src.name switch {
   "Inside_Door_Wood_21_L_210-110_Door_LOD0"=>336,
   "Outside_Door_Metal_17_R_210-100_Door_LOD0"=>28,
   "Outside_Door_Metal_17_R_210-140_Door_L_LOD0"=>38,
   "Gate_metall_01_L_LOD0"=>28,
   "Gate_metall_01_R_LOD0"=>44,
   _=>0
  };
  if(faces==0||!src.isReadable||src.subMeshCount!=1)return null;
  Vector3[] v=src.vertices;
  int[] t=src.triangles;
  var first=new Dictionary<(float,float,float),int>(v.Length);
  int[] parent=new int[v.Length];
  int top=0,bottom=0;
  for(int i=0;i<v.Length;i++){
   var p=v[i];
   var point=(p.x,p.y,p.z);
   if(!first.TryGetValue(point,out int w))first.Add(point,w=i);
   parent[i]=w;
   if(p.z>v[top].z)top=i;
   if(p.z<v[bottom].z)bottom=i;
  }
  int Root(int n){
   while(parent[n]!=n){parent[n]=parent[parent[n]];n=parent[n];}
   return n;
  }
  for(int i=0;i<t.Length;i+=3){
   int a=Root(t[i]);
   parent[Root(t[i+1])]=a;
   parent[Root(t[i+2])]=a;
  }
  int panel=Root(top);
  if(panel!=Root(bottom)||v[top].z-v[bottom].z<1.95f)return null;
  var paint=new List<int>(faces*3);
  var fittings=new List<int>(t.Length);
  for(int i=0;i<t.Length;i+=3){
   var dst=Root(t[i])==panel?paint:fittings;
   dst.Add(t[i]);dst.Add(t[i+1]);dst.Add(t[i+2]);
  }
  if(paint.Count!=faces*3||fittings.Count==0)return null;
  var copy=owner.Own(UnityEngine.Object.Instantiate(src));
  copy.name=src.name;
  copy.subMeshCount=2;
  copy.SetTriangles(paint,0,false);
  copy.SetTriangles(fittings,1,false);
  copy.bounds=src.bounds;
  sections.Add(key,copy);
  return copy;
 }

 Material Paint(Material source,Finish coat){
  var key=(source.GetInstanceID(),coat);
  if(paints.TryGetValue(key,out var found))return found;
  var m=owner.Own(new Material(source));
  m.name=source.name+" / "+coat.label;
  m.SetColor("_Tint",coat.tint);
  m.SetFloat("_Mix",coat.mix);
  m.SetFloat("_Wet",coat.gloss);
  m.SetFloat("_Depth27",coat.relief);
  paints.Add(key,m);
  return m;
 }

 bool Prepare(MeshFilter f,out Mesh mesh,out MeshRenderer rr){
  mesh=null;rr=null;
  if(!f||!f.sharedMesh||!f.TryGetComponent(out rr))return false;
  var material=rr.sharedMaterial;
  if(!material||!material.mainTexture||!material.HasProperty("_Depth27"))return false;
  mesh=Split(f.sharedMesh);
  return mesh!=null;
 }

 void Assign(MeshFilter f,Mesh mesh,MeshRenderer rr,Material paint){
  var original=rr.sharedMaterial;
  // Remove whole-renderer colour overrides applied by ServiceYard to the
  // red, green and blue gates before the two material slots existed.
  if(mesh.name.StartsWith("Gate_metall_01_",StringComparison.Ordinal))rr.SetPropertyBlock(null);
  f.sharedMesh=mesh;
  rr.sharedMaterials=new[]{paint,original};
 }

 internal string Apply(Material secondSteel){
  int total=0,painted=0,kept=0,alternate=0;
  foreach(var (id,leaf,mate) in leaves){
   int count=mate?2:1;
   total+=count;
   var coat=Schedule(id);
   if(coat==null){kept+=count;continue;}
   Mesh mateMesh=null;MeshRenderer mateRenderer=null;
   if(!Prepare(leaf,out var mesh,out var rr)||
      (mate&&!Prepare(mate,out mateMesh,out mateRenderer)))continue;
   var source=rr.sharedMaterial;
   if(coat.enamel&&secondSteel&&!mate&&mesh.name=="Outside_Door_Metal_17_R_210-100_Door_LOD0"){
    source=secondSteel;alternate++;
   }
   var paint=Paint(source,coat);
   Assign(leaf,mesh,rr,paint);
   if(mate)Assign(mate,mateMesh,mateRenderer,paint);
   painted+=count;
  }
  return $" P161 finishes={painted}+{kept}/{total} mesh={sections.Count} palette={paints.Count} enamel={alternate}";
 }
}

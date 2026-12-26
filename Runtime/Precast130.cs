using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // Share the two existing finishes. Divide the long north wall into chunks
  // so its relief and the shadow casters cull with the nearest service block.
  void Precast130(){
   var concrete=plant.Find("Plant_street_grove_stone").GetComponent<MeshRenderer>().sharedMaterial;
   var relief=plant.Find("Plant_street_grove_cream").GetComponent<MeshRenderer>().sharedMaterial;
   int count=0;
   foreach(Transform child in plant){
    if(!child.name.StartsWith("Plant_precast_",StringComparison.Ordinal))continue;
    var rr=Temp(child.gameObject.AddComponent<MeshRenderer>());
    rr.sharedMaterial=child.name.EndsWith("_stone",StringComparison.Ordinal)?concrete:relief;
    rr.shadowCastingMode=ShadowCastingMode.TwoSided;
    count++;
   }
   if(count!=20)throw new IOException("Incomplete Passazh perimeter ("+count+"/20)");
  }
 }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

internal static partial class LocalLibrary {
 // Work on the placement copy before scene deserialization. Never change a
 // baked support, loot point, search binding, corpse, door or NavMesh.
 static string[][] CellarLayout132(string[][] rows) {
  var output=new List<string[]>(rows.Length+8);
  var donor=new Dictionary<string,string[]>(StringComparer.Ordinal);
  string Num132(float f)=>f.ToString("0.#####",CultureInfo.InvariantCulture);
  void Place(string[] v,float x,float z,float yaw) {
   v[5]=Num132(x);v[7]=Num132(z);v[8]=Num132(yaw);
  }
  // Coordinates in metres relative to Watch_0, which is rotated 45 degrees.
  // Leave two bare patches for D1/D2 and maintain the E1 notebook support.
  void Table(string[] v,float u,float depth,float yaw) {
   Place(v,50.52f+.70710678f*(u+depth),12.26f+.70710678f*(depth-u),yaw+45);
  }
  foreach(var row in rows) {
   if(row[4]=="set19"&&!donor.ContainsKey(row[2]))donor.Add(row[2],row);
   switch(row[3]) {
    case "Watch_1":Table(row,-.748f,-.254f,34);break;
    case "Watch_4":Table(row,-.476f,-.319f,87);break;
    case "Watch_6":Table(row,.672f,-.254f,-32);break;
    case "Watch_7":Table(row,.908f,-.214f,88);break;
    case "Watch_8":Table(row,.148f,.218f,7);break;
    case "Watch_9":Table(row,.338f,.274f,3);break;
    case "Watch_10":Table(row,-.175f,.201f,0);break;
    case "Watch_11":Table(row,.741f,.302f,-3);break;
    case "Rite_Lit_watch22":Table(row,-.678f,.193f,21);break;
    // The four C positions sit inside the shelf apertures. Clear the
    // foreground, leaving the shelves and their colliders exactly in place.
    case "Watch_38":Place(row,49.266f,8.903f,73);break;
    case "Watch_36":Place(row,47.781f,9.933f,-8);break;

    // Consolidate spillover at the camp, surgery and TV. The direct walk
    // from Д011 and the lines between 41, 42 and 43 stay free of props.
    case "After_3":case "After_5":case "After_37":case "Watch_79":case "Hub81_12":
    case "Hub81_14":case "Late82_21":case "Watch_84":
    case "V37_b:10_1#6":case "V46_b:10_1#0":case "V28_b:10_0143":continue;
    case "After_11":Place(row,-18.54f,2.035f,22);row[6]="-2.597";break;
    case "After_4":Place(row,-18.97f,1.987f,29);break;
    case "Hub81_18":Place(row,-17.638f,1.894f,-16);break;
    case "Hub81_19":Place(row,-18.484f,5.383f,64);break;
    case "Watch_73":Place(row,-19.52f,6.859f,48);break;
    case "Watch_74":Place(row,-21.991f,4.647f,-54);break;
    case "Watch_83":Place(row,-19.856f,5.971f,-43);break;
    case "Late82_17":Place(row,-12.256f,8.674f,153);break;
    case "Late82_20":Place(row,-11.655f,6.566f,-26);break;
    case "Hub81_8":Place(row,-12.671f,2.393f,99);break;
    case "Hub81_9":Place(row,-12.68f,2.36f,12);row[6]="-2.578";break;
    case "Hub81_11":Place(row,-10.052f,3.951f,137);break;
    // A toolbox is optional. Give it a clear outline without furnishing
    // its footprint when absent. Leave the vise, bench and stool fixed.
    case "V37_b:18_0#9":Place(row,44.92f,17.486f,48);break;
    // Take the carton off the searchable crate; the player should see
    // the lid. Keep the two secondary braces seated near the appliance.
    case "Late82_2":case "Late82_10":continue;
    case "Late82_4":Place(row,17.285f,8.035f,-7);break;
    case "Late82_5":Place(row,17.985f,8.598f,0);row[9]="1.952";row[10]="0.096";break;
    case "P061_b:21_0673":continue;
    case "P061_b:22_0676":continue;
    // The welder at the mouth of 42 used to sit on the centre line.
    case "P061_b:10_0624":Place(row,-22.122f,3.862f,33);break;
    case "P061_b:10_0625":case "P061_b:10_0626":continue;
   }
   output.Add(row);
  }
  // Reuse already scheduled models, with no second bundle read. These
  // are small loose components on the floor, along the outer edges.
  void Part(string zone,string model,float x,float z,float yaw,float w,float d,float h){
   if(!donor.TryGetValue(model,out var original))return;
   var v=(string[])original.Clone();
   v[3]="Cellar132_"+zone+"_"+model;v[6]="-2.598";
   v[9]=Num132(w);v[10]=Num132(d);v[11]=Num132(h);
   v[13]=zone;v[14]="low130";v[15]="-";
   Place(v,x,z,yaw);
   output.Add(v);
  }
  Part("b:41","extension_coil",-23.979f,3.19f,-23,.35f,.29f,.45f);
  Part("b:41","tool_WeldingMachine",-39.762f,-3.308f,-20,.52f,.26f,.26f);
  Part("b:42","Flange_valve_03",-16.542f,-3.59f,73,.51f,.37f,.52f);
  Part("b:42","Pipe_valve_01_A",-25.03f,-18.967f,99,.347f,.228f,.451f);
  Part("b:43","fan_snail_free",-8.09f,-1.207f,49,.62f,.647f,.505f);
  Part("b:43","fan_snail_free_rezerve",2.99f,-13.913f,-119,.565f,.562f,.574f);
  Part("b:10","Audio_tape_02",-12.614f,1.519f,38,.104f,.072f,.02f);
  Part("b:18","Hammer_1",44.971f,17.04f,73,.356f,.141f,.061f);
  return output.ToArray();
 }
}

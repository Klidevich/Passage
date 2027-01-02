using System;
using System.Collections.Generic;
using System.Globalization;
using EFT.Ballistics;
using UnityEngine;

// Scene 48982 only. These rows go through the same file/Transform lookup,
// local-pose correction, material slots and lifetime as the rest of LocalSet09.
// Never search GameWorld for loot, or modify templates, probabilities or the
// views linked to passazh_search_* (including the open toolbox at Market_060).
internal static class PropsFit160
{
    // Static dressing in the sweep volume of a server spawn. The support
    // itself stays. Each key has no dependants in the placement manifest.
    static readonly HashSet<string> Overlap = new(StringComparer.Ordinal)
    {
        "V19_1:18_0881", "V19_1:25_0960", "V19_1:34_1072",
        "V19_1:36_1092", "V19_1:36_1095", "V19_2:06_1183",
        "V37_1:33_display_3099", "V19_2:05_1168", "R130_1:35_0245",
        "R130_1:29_0213", "V19_a:02_1722", "Watch_13", "P061_1:31_0175",
        "V19_2:35_1524", "Workshop_10_PC_MonitorCRT", "R130_2:38_0531"
    };

    internal static bool Keep(string[] row)
    {
        string model = row[2], id = row[3];
        if (id.StartsWith("S150_", StringComparison.Ordinal) ||
            id.StartsWith("PC150_", StringComparison.Ordinal)) return true;
        if (model.StartsWith("item_", StringComparison.OrdinalIgnoreCase) ||
            model.StartsWith("scontainer_", StringComparison.OrdinalIgnoreCase)) return false;
        // The drawing tube and both scenery hammers don't have the item_
        // prefix. The two P108 tube replacements also covered old rolls.
        return model != "Paper_tube_01" && model != "Hammer_1" && model != "Hammer_2 (6)"
            && !Overlap.Contains(id);
    }

    // Only keys with a dedicated visual mesh. The facade/construction
    // batches, search rays, doors and all physical supports stay in place.
    // Listed small items lack a matching non-loot high-detail asset in the
    // local catalog. Omit them instead of keeping a primitive silhouette.
    static readonly HashSet<string> Omit = new(StringComparer.Ordinal)
    {
        "1:13-05", "b:14-02",
        "s:14-21", "s:14-22", "s:14-24", "s:18-08",
        "a:03-03", "a:04-03", "a:05-03", "a:10-02", "a:12-05", "a:13-03", "a:13-04",
        "b:06-03", "b:06-04", "b:13-05", "b:14-03", "b:15-02", "b:15-03",
        "b:15-05", "b:15-06", "b:16-04", "b:16-05", "b:22-02", "b:23-02", "b:25-05",
        "b:27-08", "b:32-05", "b:32-06", "b:36-05",
        "1:03-02", "1:03-04", "1:06-05", "1:08-05", "1:10-06", "1:13-04",
        "1:14-02", "1:14-04", "1:14-06", "1:15-02", "1:15-03", "1:16-06",
        "1:18-04", "1:22-03", "1:22-04", "1:22-05", "1:23-04", "1:28-06", "1:29-06",
        "1:34-06", "1:35-03", "1:36-03",
        "2:05-05", "2:07-02", "2:09-04", "2:09-05", "2:12-04", "2:13-05", "2:15-02",
        "2:15-04", "2:17-04", "2:20-05", "2:22-03", "2:22-04", "2:23-03", "2:25-03",
        "2:27-03", "2:29-05", "2:32-03", "2:33-06", "2:34-02", "2:35-03", "2:36-02",
        // Keep the four authored pieces of the 2:38 kit together on stage.
        "2:36-03", "2:37-05", "r:03-06", "r:04-04", "r:04-05", "r:07-05"
    };

    const string Prefix = "Fit160_";
    static string[] Put(string id, int level, int transform, string model,
                        float x,float y,float z,float yaw,float w,float d,float h)
    {
        static string Number(float value) => value.ToString("R",CultureInfo.InvariantCulture);
        return new[] { level.ToString(CultureInfo.InvariantCulture),
            transform.ToString(CultureInfo.InvariantCulture),model,Prefix+id,"fit160",
            Number(x),Number(y),Number(z),Number(yaw),Number(w),Number(d),Number(h),"-","visual" };
    }

    internal static IEnumerable<string[]> Sources()
    {
        // Same panel next to toggle_light_001 in the installed Laboratory.
        // The serialized button on the Passage roof is centred at y=10.557.
        yield return Put("r:02-04",108,995,"Boiler_Control_Panel_A",-16.716f,10.189f,16.375f,90,.559f,.213f,.736f);
        yield return Put("2:38-16",9,28543,"debris_rubble_pile_01_a",-49.63f,4.2f,-14.1f,147,2.1f,1.28f,.315f);
        // Small, non-searchable dressing beside existing furniture. Keep the
        // centre, all door sweeps, landing pads and the broken glass open.
        yield return Put("index164",5,67652,"Folders_01",-6.53f,4.205f,12.41f,171,.47f,.38f,.09f);
        yield return Put("spill164",11,25248,"Folder_01",-6.95f,4.207f,12.08f,42,.56f,.37f,.03f);
        yield return Put("ledger164",199,43793,"BooksFall_1",22.13f,4.204f,10.72f,175,.82f,.61f,.247f);
        yield return Put("sheets164",5,98315,"Paper_stack_02",22.81f,4.204f,10.56f,19,.34f,.24f,.04f);
        yield return Put("brief164",199,39319,"book_open_01",32.96f,4.207f,12.36f,11,.44f,.29f,.06f);
        yield return Put("news164",11,17484,"newspaper_1",-16.02f,4.206f,31.12f,78,.69f,.5f,.03f);
        yield return Put("pack164",297,25228,"paper_box_musor4",-15.97f,4.208f,30.47f,148,.52f,.43f,.003f);
        yield return Put("return164",529,71148,"Box_opened_07",-32.91f,4.204f,1.69f,99,.69f,.63f,.34f);
        yield return Put("crease164",297,25228,"paper_box_musor4",-32.3f,4.208f,1.92f,28,.52f,.43f,.003f);
        yield return Put("leaf164",11,17484,"newspaper_1",-27.32f,4.206f,4.57f,152,.69f,.5f,.03f);
        // A03. Keep both ends of the bench free for a:03-01 and a:03-N2.
        // The clamp and travelling jaw share a pivot and retain both slots.
        yield return Put("a:03-02",9,25056,"Vise",-41.38f,.760f,59.70f,90,.298f,.185f,.134f);
        yield return Put("b:06-02",9,25056,"Vise",-19.214f,-1.840f,25.511f,180,.378f,.235f,.169f);
        yield return Put("b:18-02",199,55168,"industrial_Grinder",43.63f,-1.840f,17.355f,178,.424f,.256f,.282f);
        yield return Put("a:04-05",16,15298,"fire_extinguisher_attached",-42.50f,.765f,50.198f,0,.306f,.182f,.643f);
        yield return Put("a:18-04",43,92672,"tool_jackscrew",62.70f,.002f,29.205f,90,.717f,.39f,.786f);

        // A03. Local shelf LOD0 has six intermediate bearing planes at
        // .3054, .5891, .8722, 1.1552, 1.4384, 1.7216 m (height 2.0034).
        // Fit each independent carton to the new shelf, not to the old
        // five-deck frame. No procedural boxes, labels or duplicate shadow.
        yield return Put("a:03-04",199,56541,"shelf_store_small_01",-43.70f,0f,65.705f,0,1.58f,.458f,1.64f);
        yield return Put("a:03-05",171,111537,"Pipe_valve_01_A",-43.492f,.9455f,65.677f,9,.141f,.092f,.180f);
        yield return Put("rack-A",415,51007,"Box_closed_02",-44.082f,.2499f,65.676f,1,.435f,.291f,.126f);
        yield return Put("rack-B",199,38163,"cardboard_box",-43.313f,.2499f,65.701f,-6,.242f,.185f,.176f);
        yield return Put("rack-C",415,51007,"Box_closed_02",-43.83f,.4822f,65.713f,178,.345f,.227f,.098f);
        yield return Put("rack-D",199,38163,"cardboard_box",-43.419f,.7139f,65.652f,84,.183f,.151f,.158f);
        yield return Put("rack-E",199,38163,"cardboard_box",-43.198f,.7139f,65.685f,-3,.212f,.168f,.179f);
        yield return Put("rack-F",415,51007,"Box_closed_02",-44.116f,.9455f,65.716f,177,.372f,.248f,.107f);
        yield return Put("rack-G",199,38163,"cardboard_box",-43.813f,1.1775f,65.647f,15,.198f,.173f,.17f);
        yield return Put("rack-H",415,51007,"Box_closed_02",-43.356f,1.4093f,65.684f,4,.392f,.258f,.113f);

        yield return Put("a:02-03",199,50598,"Radio",-50.213f,.760f,65.467f,179,.389f,.168f,.246f);
        yield return Put("a:15-02",201,25460,"Phone_disk_01",-68.01f,.760f,52.491f,175,.236f,.209f,.148f);
        yield return Put("b:33-04",201,25460,"Phone_disk_01",-23.68f,-1.589f,-24.709f,180,.21f,.184f,.134f);
        yield return Put("2:05-02",201,25460,"Phone_disk_01",-17.814f,4.96f,36.491f,188,.254f,.226f,.160f);
        yield return Put("2:08-03",201,25460,"Phone_disk_01",-12.991f,4.96f,29.686f,94,.24f,.214f,.151f);
        yield return Put("2:27-02",201,25460,"Phone_disk_01",23.539f,4.96f,-1.08f,172,.245f,.218f,.154f);
        yield return Put("b:16-06",13,36951,"Desk_lamp_01_source_off",28.57f,-1.84f,13.296f,177,.275f,.15f,.375f);
        yield return Put("1:33-16",43,126483,"Desk_lamp_03_source_off",-9.52f,.660f,-33.9f,21,.356f,.174f,.385f);
        yield return Put("2:35-04",43,126483,"Desk_lamp_03_source_off",-21.774f,4.96f,-27.224f,-9,.29f,.141f,.312f);
        yield return Put("1:10-08",117,34175,"Tray_02",-19.336f,.757f,-1.064f,7,.362f,.260f,.019f);
        yield return Put("1:36-02",117,34175,"Tray_02",-41.46f,.761f,-19.85f,136,.375f,.269f,.0197f);
        yield return Put("2:33-21",199,50603,"Dirty_Bowl",-4.842f,4.95f,-31.636f,33,.166f,.166f,.03f);
        yield return Put("2:02-02",103,5662,"Wall_clock_02",-16.38f,5.647f,29.622f,90,.42f,.025f,.42f);
        yield return Put("2:20-07",103,5662,"Wall_clock_02",1.12f,5.647f,8.575f,90,.42f,.025f,.42f);

        // Isolated remnants of the original furniture set. Preserve the
        // overlock assembly and the objects resting on top of the cable reel.
        yield return Put("1:14-03",43,120599,"Metal_table_01",20.555f,0f,15.075f,90,1.59f,.78f,.76f);
        yield return Put("2:38-17",16,19360,"Cabel_pallet_01",-45.9f,4.2f,-13.6f,0,1.13f,1.13f,.772f);
        yield return Put("b:01-05",43,89931,"Cart_ceh",-1.708f,-2.6f,10.55f,180,.94f,.55f,.891f);
        yield return Put("r:07-26",141,3692,"Bench_park",-1.5f,8.9f,-31.50f,345,1.78f,.68f,.681f);
        // Two cable reels preserve the brake seat at 9.67 m. Move away
        // from the east wall and the welder at the foot of the old drum.
        yield return Put("r:03-01",16,19360,"Cabel_pallet_01",7.55f,8.90f,16.96f,0,.63f,.63f,.385f);
        yield return Put("reel-upper",16,19360,"Cabel_pallet_01",7.55f,9.285f,16.96f,90,.63f,.63f,.385f);

        // Match the six corrected sockets along the curved wall. The other
        // five Radiator_03 in the yard already use these full material slots.
        static string[] Heater(string id,float x,float z,float yaw) =>
            Put(id,5,73051,"Radiator_03",x,.195f,z,yaw,1.144f,.1898f,.6202f);
        yield return Heater("1:26-04",10.111f,-5.659f,113f);
        yield return Heater("1:26-05",.255f,-17.616f,146f);
        yield return Heater("1:26-06",-11.203f,-22.015f,172f);
        yield return Heater("1:26-07",-28.1966f,-18.8761f,208.93f);
        yield return Heater("1:26-08",-30.7018f,-17.3086f,215.14f);
        yield return Heater("1:26-09",-38.135f,-9.456f,238f);
    }

    // Keep the original layer and BallisticCollider. Move its actual
    // MeshCollider with the source pose instead of leaving a chair-shaped
    // obstacle under the new wall mount.
    static bool Refit(MeshCollider col,Transform host,bool metal)
    {
        if (!col || !host || col.isTrigger || col.attachedRigidbody || !col.enabled) return false;
        var parts=host.GetComponentsInChildren<MeshFilter>();
        if (parts.Length!=1 || !parts[0].sharedMesh || !parts[0].sharedMesh.isReadable) return false;
        var t=parts[0].transform;
        var tr=col.transform;
        var scale=t.lossyScale;
        var parent=tr.parent.lossyScale;
        if (parent.x<=0 || parent.y<=0 || parent.z<=0 || tr.childCount!=0) return false;
        tr.SetPositionAndRotation(t.position,t.rotation);
        tr.localScale=new Vector3(scale.x/parent.x,scale.y/parent.y,scale.z/parent.z);
        col.sharedMesh=parts[0].sharedMesh;
        if (metal && col.TryGetComponent<BallisticCollider>(out var bc))
        {
            bc._typeOfMaterial=MaterialType.MetalThin;
            bc.SurfaceSound=BaseBallistic.ESurfaceSound.MetalThin;
        }
        return true;
    }

    internal static string Install(GameObject root)
    {
        var lib=root.transform.Find("Локальная библиотека EFT");
        if (!lib) return "P160 props: local library unavailable";
        int replaced=0,omitted=0,cooked=0,missing=0,calculators=0,cleared=0;
        // These are the only two independent collision objects left after
        // filtering the dressing. The room one sat across b:11-E1.
        foreach (var group in root.scene.GetRootGameObjects())
        {
            string key=group.name switch
            {
                "Passazh room equipment" => "Watch_13",
                "Passazh service yard" => "Market_034_item_barter_energy_batterymilitary",
                _ => null
            };
            if (key==null) continue;
            var item=group.transform.Find(key);
            if (item && item.childCount==0 && item.TryGetComponent<BoxCollider>(out var box) &&
                box.enabled && !box.isTrigger && !box.attachedRigidbody)
            {
                box.enabled=false;
                ++cleared;
            }
        }
        var replacements=new Dictionary<string,Transform>(StringComparer.Ordinal);
        foreach (var row in Sources())
        {
            var tr=lib.Find(row[3]+" · "+row[2]);
            if (!tr || !tr.gameObject.activeInHierarchy || !tr.GetComponentInChildren<MeshFilter>())
            { ++missing;continue; }
            replacements.Add(row[3].Substring(Prefix.Length),tr);
        }
        bool crane=LocalLibrary.RestoreCrane160(root,lib);
        if (!crane)++missing;
        Material counter=null;
        MeshRenderer cap=null;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || r.forceRenderingOff || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh)continue;
            string name=f.sharedMesh.name;
            if (name.StartsWith("Wash121 a:03-04|a:03|ply ",StringComparison.Ordinal) &&
                replacements.ContainsKey("a:03-04"))
            {
                r.forceRenderingOff=true;
                continue;
            }
            int sep=name.IndexOf('|');
            // Dedicated calculator batches use room|room|enamel and ten
            // cuboids per calculator. Stair markings and machine enamel
            // use item|room|enamel. They have their own physical geometry.
            if (sep>0 && name.Length==2*sep+8 && name.EndsWith("|enamel",StringComparison.Ordinal)
                && string.CompareOrdinal(name,0,name,sep+1,sep)==0 && !r.GetComponent<Collider>()
                && f.sharedMesh.vertexCount>0 && f.sharedMesh.vertexCount%360==0)
            {
                calculators+=f.sharedMesh.vertexCount/360;
                r.forceRenderingOff=true;
                continue;
            }
            if (sep<=0 || !name.EndsWith("|part",StringComparison.Ordinal))continue;
            string id=name.Substring(0,sep);
            if (id=="2:38-01")counter=r.sharedMaterial;
            if (id=="2:38-02")cap=r;
            if (crane && id=="s:11-10")
            {
                r.forceRenderingOff=true;
                ++omitted;
                continue;
            }
            if (replacements.TryGetValue(id,out var tr))
            {
                if (r.TryGetComponent<MeshCollider>(out var col))
                {
                    bool ok=id=="r:03-01"
                        ? replacements.TryGetValue("reel-upper",out var top) && LocalLibrary.FitReels160(col,tr,top)
                        : Refit(col,tr,id=="a:04-05"||id=="a:18-04"||id=="a:03-04"||
                            id=="b:01-05"||id=="1:14-03"||id.StartsWith("1:26-",StringComparison.Ordinal));
                    if (ok)++cooked;
                    else ++missing;
                }
                r.forceRenderingOff=true;
                ++replaced;
            }
            else if (Omit.Contains(id) && !r.GetComponent<Collider>())
            {
                r.forceRenderingOff=true;
                ++omitted;
            }
        }
        // The end plate belongs to the same laminate worktop.
        if (cap && counter)cap.sharedMaterial=counter;
        return $"P160 props: fitted={replaced} small={omitted} sources={replacements.Count} physical={cooked} calculators={calculators} cleared={cleared} crane={crane} missing={missing}";
    }
}

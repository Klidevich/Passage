using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using EFT.Ballistics;
using UnityEngine;
using UnityEngine.AI;

// LocalLibrary has already posed the stock meshes. Build hit surfaces before batching.
// The visual culler must never toggle these shapes, including for a second optic camera.
internal static class Interiors165
{
    const string Prefix="P165_";
    static GameObject pending;
    internal static void EnableNavigation()
    {
        if(!pending)return;
        // The raid installs its NavMesh after the scenery has loaded. Register
        // these stationary obstacles once, against that live surface.
        pending.SetActive(true);
        pending=null;
    }
    static HashSet<MeshRenderer> visuals;
    internal static HashSet<MeshRenderer> TakeVisuals()
    {
        var result=visuals;
        visuals=null;
        return result;
    }
    internal static void Reset(){pending=null;visuals=null;}
    static float F(string s)=>float.Parse(s,CultureInfo.InvariantCulture);

    static Dictionary<string,BallisticCollider> Presets(GameObject root)
    {
        var result=new Dictionary<string,BallisticCollider>();
        foreach(var c in root.GetComponentsInChildren<BallisticCollider>(true))
        {
            if(!c)continue;
            string type=c._typeOfMaterial.ToString().ToLowerInvariant();
            string key=type.Contains("wood")?"wood":type.Contains("metal")?"metal":
                type.Contains("fabric")||type.Contains("cardboard")||type.Contains("plastic")?"soft":null;
            if(key==null)continue;
            if(!result.ContainsKey(key)||type=="metalthin"||type=="woodthin"||type=="fabric")result[key]=c;
        }
        return result;
    }

    static void Copy(BallisticCollider c,BallisticCollider b)
    {
        c.SurfaceSound=b.SurfaceSound;
        c._presetId=b._presetId;
        c.HitType=b.HitType;
        c._typeOfMaterial=b._typeOfMaterial;
        c.PenetrationLevel=b.PenetrationLevel;
        c.PenetrationChance=b.PenetrationChance;
        c.RicochetChance=b.RicochetChance;
        c.FragmentationChance=b.FragmentationChance;
        c.TrajectoryDeviationChance=b.TrajectoryDeviationChance;
        c.TrajectoryDeviation=b.TrajectoryDeviation;
    }

    internal static string Install(GameObject root)
    {
        var library=root.transform.Find("Локальная библиотека EFT");
        if(!library)return "P165 missing library";
        visuals=new HashSet<MeshRenderer>();
        var hosts=new Dictionary<string,Transform>(StringComparer.Ordinal);
        foreach(var t in library.GetComponentsInChildren<Transform>())
            if(t.name.StartsWith(Prefix,StringComparison.Ordinal))hosts[t.name.Split(' ')[0]]=t;
        var surfaces=Presets(root);
        var staticNav=new GameObject("Passage • Interior navigation");
        staticNav.SetActive(false);
        pending=staticNav;
        staticNav.transform.SetParent(root.transform,false);
        // A player can vault these kegs. Ground agents need to walk around their
        // physical footprint, including those moved away from shelves and doors.
        int kegs=0;
        foreach(var box in library.GetComponentsInChildren<BoxCollider>())
        {
            if(!box.enabled||box.isTrigger||box.name!="Passage • keg")continue;
            var shape=box.bounds;
            var foot=new GameObject("Carve keg "+(++kegs));
            foot.transform.SetParent(staticNav.transform,false);
            foot.transform.position=shape.center;
            var carve=foot.AddComponent<NavMeshObstacle>();
            carve.shape=NavMeshObstacleShape.Box;
            carve.size=shape.size+new Vector3(.06f,.46f,.06f);
            carve.carveOnlyStationary=true;
            carve.carving=true;
        }
        int expected=0,placed=0,solid=0,parts=0,nav=0,defaults=0,failed=0;
        foreach(var line in File.ReadLines(Path.Combine(LocalLibrary.dir,"scene-links.tsv")))
        {
            if(line.IndexOf("\t"+Prefix,StringComparison.Ordinal)<0)continue;
            var row=line.Split('\t');
            if(row.Length<13||row[4]!="interior")continue;
            expected++;
            if(!hosts.TryGetValue(row[3],out var host))continue;
            bool detail=row[12]=="detail";
            var meshes=host.GetComponentsInChildren<MeshFilter>();
            if(meshes.Length==0)continue;
            placed++;
            // Include the small props too. Registration is consumed once, before batching.
            foreach(var part in meshes)
                if(part.sharedMesh&&part.TryGetComponent<MeshRenderer>(out var visual)&&visual.enabled)
                    visuals.Add(visual);
            if(detail)continue;
            if(!surfaces.TryGetValue(row[12],out var preset))surfaces.TryGetValue("wood",out preset);
            int count=0;
            foreach(var mf in meshes)
            {
                if(!mf.sharedMesh||!mf.sharedMesh.isReadable||
                   !mf.TryGetComponent<MeshRenderer>(out var draw)||!draw.enabled)continue;
                // Keep the full donor transform including non-uniform scale. No box across
                // a table's legs, open shelving or chair backs.
                var go=new GameObject("Passage • "+row[3]);
                go.SetActive(false);
                go.layer=11;
                go.transform.SetParent(mf.transform,false);
                var shape=go.AddComponent<MeshCollider>();
                shape.sharedMesh=mf.sharedMesh;
                if(preset)Copy(go.AddComponent<BallisticCollider>(),preset);
                else defaults++;
                go.SetActive(true);
                count++;
            }
            if(count==0){failed++;continue;}
            solid++;
            parts+=count;
            float h=F(row[11]),w=F(row[9]),d=F(row[10]);
            if(h<.36f||Math.Max(w,d)<.47f)continue;
            // Keep static navigation separate from interaction triggers and room visibility.
            var target=new GameObject("Carve "+row[3]);
            target.SetActive(false);
            target.transform.SetParent(staticNav.transform,false);
            target.transform.SetPositionAndRotation(host.position,host.rotation);
            var obstacle=target.AddComponent<NavMeshObstacle>();
            obstacle.shape=NavMeshObstacleShape.Box;
            obstacle.size=new Vector3(w+.06f,h+.46f,d+.06f);
            obstacle.center=Vector3.up*(h*.5f);
            obstacle.carveOnlyStationary=true;
            obstacle.carving=true;
            target.SetActive(true);
            nav++;
        }
        return $"P165 placed={placed}/{expected} solid={solid} hitParts={parts} nav={nav} surfaces={surfaces.Count} defaults={defaults} failed={failed} kegNav={kegs}";
    }
}

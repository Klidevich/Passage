using System;
using System.Collections.Generic;
using UnityEngine;

internal static class Wheels160
{
    // Positions refer to the original horizontal hubs, not to the order in
    // which Unity walks the split meshes. The second pair of coordinates
    // clears the shards, the stripped cars and the four pallet decks.
    static readonly (float x,float z,float tx,float tz)[] Seats =
    {
        (-44.0800f,-58.6900f, -43.80f,-58.69f),
        ( 21.8659f,-45.2346f,  22.15f,-45.30f),
        ( 33.7098f,-16.6933f,  33.91f,-16.55f),
        ( 45.4902f,-19.3067f,  45.59f,-19.41f),
        ( 57.7098f,-16.6933f,  57.71f,-16.45f),
        (-37.8085f, 16.5137f, -37.85f, 16.39f),
        (-31.5980f, 13.0900f, -31.34f, 13.25f),
        ( 36.2147f, 29.3815f,  36.07f, 29.50f),
        (  5.2522f, 31.0067f,   4.81f, 30.75f)
    };

    internal static bool Fit(List<Vector3> centres)
    {
        foreach (var s in Seats)
        {
            int i=centres.FindIndex(p=>Mathf.Abs(p.x-s.x)<.005f && Mathf.Abs(p.z-s.z)<.005f);
            if (i<0)return false;
            centres[i]=new Vector3(s.tx,.0082f,s.tz);
        }
        return true;
    }

    static bool Apron(GameObject root)
    {
        // The second bare tyre was already part of the yard. Move the
        // original parent once. Cloning the wheel would leave a duplicate.
        var loose=root.transform.Find("Локальная библиотека EFT/Env48_1138 · Cruze_wheel_01");
        var tread=loose?loose.Find("pose/Cruze_wheel_01_LOD0"):null;
        if (!tread || loose.GetComponentInChildren<Collider>() ||
            !tread.TryGetComponent<MeshRenderer>(out var tyre))return false;
        var p=tyre.bounds.center;
        if (Mathf.Abs(p.x-5.67f)>.01f || Mathf.Abs(p.z-29.88f)>.01f)return false;
        loose.position+=new Vector3(5.43f-p.x,0f,29.64f-p.z);
        return true;
    }

    static bool ClearDrape(GameObject root)
    {
        // This isolated, faceted plane passed through the top carton. The
        // fitted carton already has its own closed lid, label and straps.
        // The imported name contains literal slashes. Transform.Find treats
        // them as hierarchy separators and cannot address this renderer.
        foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)){
            if (!f.sharedMesh || f.sharedMesh.name!="84|Разгрузка • брезент|fabric")continue;
            if (f.GetComponent<Collider>() || !f.TryGetComponent<MeshRenderer>(out var r))continue;
            if ((r.bounds.center-new Vector3(5.7905f,.4407f,30.7618f)).sqrMagnitude>.0004f)continue;
            r.enabled=false;
            r.forceRenderingOff=true;
            return true;
        }
        return false;
    }

    internal static string Install(GameObject root)
    {
        string wheels=LocalLibrary.ReplaceWheels160(root);
        return $"{wheels} loose={Apron(root)} drape={ClearDrape(root)}";
    }
}

internal static partial class LocalLibrary
{
    internal static string ReplaceWheels160(GameObject root)
    {
        var group=root.transform.Find("Passage 14");
        var pair=root.transform.Find("Локальная библиотека EFT/Market_018_Cruze_wheel_01_with_disk_set · Cruze_wheel_01_with_disk_set/pose");
        if (!group || !pair || linkSet==null) return "P160 wheels: no source";
        return linkSet.Wheels(group,pair);
    }

    sealed partial class LocalSet09
    {
        public string Wheels(Transform group,Transform pair)
        {
            var tyre=pair.Find("Cruze_wheel_01_LOD0");
            var rim=pair.Find("Cruze_wheel_01_Disk_LOD0");
            if (!tyre || !rim) return "P160 wheels: incomplete pair";
            var sources=new[]{tyre,rim};
            foreach (var t in sources)
                if (!t.TryGetComponent<MeshFilter>(out var mf) || !mf.sharedMesh ||
                    !t.TryGetComponent<MeshRenderer>(out var mr) || !mr.sharedMaterial)
                    return "P160 wheels: missing material";

            var centres=new List<Vector3>();
            var iron=new List<MeshRenderer>();
            var edits=new Dictionary<MeshFilter,Mesh>();
            int metal=0, rubber=0, debris=0;
            foreach (var f in group.GetComponentsInChildren<MeshFilter>())
            {
                var m=f.sharedMesh;
                if (!m || (!m.name.StartsWith("14_iron_",StringComparison.Ordinal) &&
                           !m.name.StartsWith("14_rubber_",StringComparison.Ordinal))) continue;
                if (!m.isReadable || f.GetComponent<Collider>() || m.subMeshCount!=1) return "P160 wheels: unexpected geometry";
                int[] tri=m.triangles;
                if (m.name.StartsWith("14_iron_",StringComparison.Ordinal))
                {
                    metal+=tri.Length/3;
                    iron.Add(f.GetComponent<MeshRenderer>());
                    continue;
                }
                // The steel is split at cell boundaries. Each rubber hub cap
                // has a complete 14-sided fan with duplicated centre vertices.
                Vector3[] vv=m.vertices;
                var mat=group.worldToLocalMatrix*f.transform.localToWorldMatrix;
                var caps=new Dictionary<Vector3,int>();
                for (int i=0;i<vv.Length;i++)
                {
                    var p=vv[i]=mat.MultiplyPoint3x4(vv[i]);
                    if (Mathf.Abs(p.y-.249f)>.0002f)continue;
                    caps.TryGetValue(p,out int count);
                    caps[p]=count+1;
                    if (count==14)centres.Add(p);
                }
                var keep=new List<int>();
                // A scrap lies within one tyre's footprint. Keep it by
                // checking all three heights, including the underside fan.
                for (int i=0;i<tri.Length;i+=3)
                {
                    var a=vv[tri[i]];var b=vv[tri[i+1]];var c=vv[tri[i+2]];
                    if (Mathf.Max(a.y,Mathf.Max(b.y,c.y))>.1f ||
                        (Mathf.Abs(a.y-.0075f)<.0002f && Mathf.Abs(b.y-.0075f)<.0002f &&
                         Mathf.Abs(c.y-.0075f)<.0002f))
                    { rubber++;continue; }
                    keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);
                }
                debris+=keep.Count/3;
                if (keep.Count==tri.Length) continue;
                var copy=Temp(UnityEngine.Object.Instantiate(m));
                copy.name="Rubber scraps "+m.name.Substring(10);
                copy.SetTriangles(keep,0);
                edits.Add(f,copy);
            }
            if (centres.Count!=9 || metal!=3024 || rubber!=1008 || debris!=324 || !Wheels160.Fit(centres))
                return $"P160 wheels: unchanged {centres.Count}/{metal}/{rubber}/{debris}";
            foreach (var e in edits)e.Key.sharedMesh=e.Value;
            foreach (var r in iron){r.enabled=false;r.forceRenderingOff=true;}
            // Both stock LOD0 parts share the same pivot, axis and material.
            // Reuse the assets and keep the original decorative collision policy.
            int number=0;
            foreach (var p in centres)
            {
                var host=Node("Cruze wheel "+(++number),group).transform;
                host.localPosition=p;
                host.localRotation=Quaternion.Euler(-90f,number*47f,0f);
                host.localScale=new Vector3(.592f/.645f,.592f/.645f,.2415f/.218f);
                foreach (var t in sources)
                {
                    var piece=Node(t.name,host);
                    piece.AddComponent<MeshFilter>().sharedMesh=t.GetComponent<MeshFilter>().sharedMesh;
                    var rr=piece.AddComponent<MeshRenderer>();
                    rr.sharedMaterial=t.GetComponent<MeshRenderer>().sharedMaterial;
                    rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                }
            }
            return $"P160 wheels: fitted={number} iron={metal} rubber={rubber} scraps={debris}";
        }
    }
}

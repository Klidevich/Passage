using System;
using System.Collections.Generic;
using UnityEngine;

internal static partial class LocalLibrary
{
    // One static collision surface per original ballistic owner. Use the
    // resolved LOD0 transforms, including vehicle crush and the reel stack.
    sealed partial class LocalSet09
    {
        public Mesh ContactSurface160(Transform owner,string name,List<MeshFilter> sources)
        {
            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            foreach (var filter in sources)
            {
                if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable)return null;
                var mesh=filter.sharedMesh;
                int start=vertices.Count;
                var toLocal=owner.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                foreach (var point in mesh.vertices)vertices.Add(toLocal.MultiplyPoint3x4(point));
                foreach (int i in mesh.triangles)triangles.Add(start+i);
            }
            if (vertices.Count==0 || triangles.Count==0)return null;
            var result=Temp(new Mesh{name=name,hideFlags=HideFlags.DontSave});
            if (vertices.Count>65534)result.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            result.SetVertices(vertices);
            result.SetTriangles(triangles,0);
            result.RecalculateBounds();
            return result;
        }
    }

    internal static bool FitReels160(MeshCollider owner,Transform lower,Transform upper)
    {
        if (linkSet==null || !owner.enabled || owner.isTrigger || owner.attachedRigidbody)return false;
        var filters=new List<MeshFilter>{lower.GetComponentInChildren<MeshFilter>(),upper.GetComponentInChildren<MeshFilter>()};
        var fitted=linkSet.ContactSurface160(owner.transform,"R03 cable drums",filters);
        if (!fitted)return false;
        owner.sharedMesh=fitted;
        return true;
    }

    internal static bool RestoreCrane160(GameObject root,Transform lib)
    {
        var owner=root.transform.Find("Local contact volumes/Contact s:11-08 truck/car");
        var truck=lib.Find("s:11-08 · Hyundai_HD78_off");
        if (linkSet==null || !owner || !truck || !owner.TryGetComponent<BoxCollider>(out var shell) ||
            !shell.enabled || shell.isTrigger || shell.attachedRigidbody)return false;
        Material crane=null;
        var filters=new List<MeshFilter>();
        foreach (var mf in truck.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh || !mf.TryGetComponent<MeshRenderer>(out var r) || !r.enabled || r.forceRenderingOff)continue;
            string name=mf.sharedMesh.name;
            if (!name.StartsWith("Hyundai_HD78_",StringComparison.Ordinal) || name.Contains("Glass"))continue;
            filters.Add(mf);
            if (!name.StartsWith("Hyundai_HD78_Hull",StringComparison.Ordinal))continue;
            foreach (var mat in r.sharedMaterials)
                if (mat && mat.name.StartsWith("Hyundai_HD78_Krane",StringComparison.Ordinal))crane=mat;
        }
        // Keep the legacy body and its contact together on an unknown SDK layout.
        if (!crane || !crane.HasProperty("_Cut") || filters.Count!=5)return false;
        var actual=linkSet.ContactSurface160(owner,"S11 Hyundai HD78",filters);
        if (!actual)return false;
        owner.gameObject.AddComponent<MeshCollider>().sharedMesh=actual;
        shell.enabled=false;
        crane.SetFloat("_Cut",-1f);
        return true;
    }
}

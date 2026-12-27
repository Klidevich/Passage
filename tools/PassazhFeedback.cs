using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using EFT.Ballistics;
using EFT.Interactive;
using UnityEngine;
using V = UnityEngine.Vector3;

internal static class PassazhFeedback
{
    // One ballistic surface per moving wooden leaf. Leave both the separate
    // movement collider and the door interaction trigger to the SDK.
    static bool Wood(Door door)
    {
        if (door.Id == null || !door.Id.StartsWith("passazh_",StringComparison.Ordinal)) return false;
        var plate = door.transform.Find("HighPoly")?.GetComponent<BallisticCollider>();
        if (!plate || plate._typeOfMaterial != MaterialType.WoodThin) return false;
        var leaf = door.GetComponentsInChildren<MeshCollider>(true).Single(m => m.name=="doorleaf");
        if (leaf.GetComponent<BallisticCollider>()._typeOfMaterial != MaterialType.WoodThick)
            throw new InvalidDataException("Mixed leaf " + door.Id);
        // EFT compares both quantities strictly. Include zero-power rounds
        // and the upper endpoint of the random draw without altering ammo.
        plate.PenetrationLevel = -1f;
        plate.PenetrationChance = 1.0001f;
        plate.RicochetChance = 0;
        UnityEngine.Object.DestroyImmediate(leaf.GetComponent<BallisticCollider>());
        UnityEngine.Object.DestroyImmediate(leaf);
        return true;
    }

    static GameObject Solid(Transform parent, string key, V pivot, Quaternion rotation, MaterialType mat)
    {
        var obj=new GameObject(key){layer=LayerMask.NameToLayer("Terrain")};
        obj.transform.SetParent(parent,false);
        obj.transform.SetPositionAndRotation(pivot,rotation);
        var hit=obj.AddComponent<BallisticCollider>();
        hit._typeOfMaterial=mat;
        hit.SurfaceSound=mat==MaterialType.MetalThin ? BaseBallistic.ESurfaceSound.MetalThin :
            mat==MaterialType.Plastic ? BaseBallistic.ESurfaceSound.Plastic : BaseBallistic.ESurfaceSound.Wood;
        return obj;
    }

    static void Taxi(Transform root)
    {
        // Measured on Gazel_Taxi_off after placement scaling. Its two rear
        // doors are at different angles, both outside the bumper.
        var body=root.GetComponentsInChildren<BoxCollider>().OrderByDescending(b=>b.size.x).ToArray();
        if(body.Length!=2)throw new InvalidDataException(root.name);
        body[0].center=new V(-.413f,.763f,0);
        body[0].size=new V(5.96f,1.246f,2.025f);
        body[1].center=new V(.597f,1.85f,0);
        body[1].size=new V(3.88f,.93f,1.937f);
        void Panel(V a,V b){
            var obj=Solid(root,"Taxi rear leaf",root.TransformPoint((a+b)*.5f),
                root.rotation*Quaternion.FromToRotation(V.right,b-a),MaterialType.MetalThin);
            obj.AddComponent<BoxCollider>().size=new V((b-a).magnitude,1.66f,.075f);
        }
        // Stop just inside the rolled lip so a capsule can round the corner.
        Panel(new V(2.49f,1.41f,-.84f),new V(2.863f,1.41f,-.105f));
        Panel(new V(2.49f,1.41f,.84f),new V(3.38f,1.41f,.716f));
    }

    static void Ceiling(MeshFilter underside)
    {
        // The gallery is 45 cm higher than the rest of the ground floor.
        // Match the basement wall heads even under steps and courtyard seams.
        // Reuse each room's own downward triangles instead of spanning stairs.
        var obj=new GameObject("Basement lining");
        obj.transform.SetParent(underside.transform,false);
        obj.transform.position+=V.up*(-.166f-underside.GetComponent<Renderer>().bounds.center.y);
        obj.AddComponent<MeshFilter>().sharedMesh=underside.sharedMesh;
        var rr=obj.AddComponent<MeshRenderer>();
        rr.sharedMaterial=underside.GetComponent<Renderer>().sharedMaterial;
        rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // The local model loader aligns a resting drum's long axis with X before
    // applying yaw. Keep the two flat ends and the round cross-section in both
    // poses. The anchor is at ground level, not on the centre of the barrel.
    internal static bool Drum(GameObject obj, string model, V size)
    {
        bool resting=model=="Beer_Barrel" || model=="Beer_barrel_01";
        if(!resting && model!="barrel_metal_1" && model!="barrel_plastic1" &&
            model!="Beer_barrel_01_blue" && model!="Metal_barrel_04_closed_old_green" &&
            model!="Metal_barrel_04_closed_old_blue")return false;

        const int N=20;
        var v=new V[N*2];
        var idx=new List<int>(12*(N-1));
        for(int j=0;j<N;j++){
            float a=2*Mathf.PI*j/N;
            float c=Mathf.Cos(a),z=Mathf.Sin(a)*size.z*.5f;
            v[j]=resting ? new V(-size.x*.5f,(1-c)*size.y*.5f,z) : new V(size.x*.5f*c,0,z);
            v[j+N]=v[j]+(resting ? V.right*size.x : V.up*size.y);
            int k=(j+1)%N;
            idx.AddRange(new[]{j,j+N,k,k,j+N,k+N});
            if(j>0 && k!=0)idx.AddRange(new[]{0,j,k,N,k+N,j+N});
        }
        var mesh=new Mesh{name="Drum "+obj.name,vertices=v,triangles=idx.ToArray()};
        obj.AddComponent<MeshCollider>().sharedMesh=PassazhContacts.Save(mesh);
        return true;
    }

    static void Props(Transform[] scene)
    {
        var models=new HashSet<string>{
            "Box_plastic_01","Box_opened_07","cardboard_box","Cardboard_box_broken_02",
            "Cardboard_box_broken_03","barrel_metal_1","barrel_plastic1","Beer_barrel_01_blue",
            "Beer_Barrel","Metal_barrel_04_closed_old_green","Metal_barrel_04_closed_old_blue","locker_close"
        };
        var data=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Data"));
        var rows=new[]{"anchors63.tsv","scene-links.tsv"}.SelectMany(name=>File.ReadLines(Path.Combine(data,name)))
            .Select(s=>s.Split('\t')).Where(r=>r.Length>=13 && models.Contains(r[2])).ToArray();
        var ids=new HashSet<string>(rows.Select(r=>r[3]));
        var replaced=new HashSet<string>(rows.SelectMany(r=>r[12].Split(',')).Where(s=>s!="-"));
        foreach(var t in scene){
            if(!t.TryGetComponent<Collider>(out var old))continue;
            string[] id=t.name.Split(' ');
            if(ids.Contains(id[0]) || (id[0]=="Contact" && id.Length>1 && ids.Contains(id[1])) ||
               (t.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh &&
                replaced.Contains(f.sharedMesh.name.Split('|')[0]) && t.name=="part"))
                old.enabled=false;
        }
        var parent=new GameObject("Stock collision").transform;
        int drums=0;
        foreach(var r in rows){
            float F(int i)=>float.Parse(r[i],CultureInfo.InvariantCulture);
            V pos=new V(F(5),F(6),F(7)), size=new V(F(9),F(11),F(10));
            bool drum=r[2].IndexOf("barrel",StringComparison.OrdinalIgnoreCase)>=0;
            // RoomFurniture130 builds these contacts later in the same scene.
            if(drum && r[3].StartsWith("R130_",StringComparison.Ordinal))continue;
            bool plastic=r[2]=="Box_plastic_01"||r[2]=="barrel_plastic1";
            var mat=plastic ? MaterialType.Plastic :
                (drum||r[2]=="locker_close") ? MaterialType.MetalThin : MaterialType.Cardboard;
            var obj=Solid(parent,"Stock "+r[3],pos,Quaternion.Euler(0,F(8),0),mat);
            if(Drum(obj,r[2],size)){
                drums++;
            }else{
                var box=obj.AddComponent<BoxCollider>();
                box.center=V.up*(size.y*.5f);
                box.size=size;
            }
        }
        Debug.Log($"PASSAZH STOCK solids={rows.Length} drums={drums}");
    }

    public static void Apply(Transform[] scene)
    {
        int leaves=0,vans=0,ceilings=0;
        foreach(var t in scene){
            if(t.TryGetComponent<Door>(out var door)&&Wood(door))leaves++;
            if(t.name.StartsWith("Contact s:15-0")&&t.name.EndsWith(" taxi")){ Taxi(t);vans++; }
            if(t.name=="soffit" && t.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh &&
               f.sharedMesh.name.StartsWith("b:") && char.IsDigit(f.sharedMesh.name[2])){
                Ceiling(f);
                ceilings++;
            }
        }
        Debug.Log($"PASSAZH FEEDBACK wood={leaves} taxis={vans} ceilings={ceilings}");
        if(leaves!=124 || vans!=3 || ceilings!=39)throw new InvalidDataException("Unexpected feedback anchors");
        Props(scene);
    }
}

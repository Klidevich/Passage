using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using EFT.Ballistics;
using EFT.Interactive;
using TarkovSDK.Editor;
using V = UnityEngine.Vector3;

internal static class PassazhYard
{
    static readonly HashSet<int> Entries = new HashSet<int>{179,180,186,187,191,192,193,196,197,200};

    static void Metal(BallisticCollider c)
    {
        c._typeOfMaterial = MaterialType.MetalThin;
        c.SurfaceSound = BaseBallistic.ESurfaceSound.MetalThin;
    }

    static void Hinge(Transform parent, Door reference, string key, V pos, V size, bool right)
    {
        int id = int.Parse(key.Substring("YardLeaf_".Length));
        var door = TarkovPrefabTools.CreateDoor(parent,size.x,size.y,size.z,right,id==200);
        var frame = door.transform.parent;
        frame.name = "Yard service " + id;
        frame.SetPositionAndRotation(pos, Quaternion.identity);
        door.name = key;
        door.Id = "passazh_yard_" + id;
        // The SDK creates the interaction point without the curves required by EFT.
        var handle = door.GetComponentInChildren<DoorHandle>(true);
        handle.DefaultRotation = handle.transform.localRotation;
        handle.OpenRotation = Quaternion.Euler(0,0,right ? 24 : -24);
        handle.OpenAnimation = new AnimationCurve(new Keyframe(0,0),
            new Keyframe(.09f,1), new Keyframe(.16f,1), new Keyframe(.27f,0));
        handle.LockedAnimation = AnimationCurve.EaseInOut(0,0,.14f,.22f);
        door.OpenAngle = (right ? -1 : 1) * (id==200 ? -90 : 90);
        door.OpenSound = reference.OpenSound;
        door.ShutSound = reference.ShutSound;
        door.HitClip = reference.HitClip;
        door.SqueakSound = reference.SqueakSound;
        door.BreachSound = reference.BreachSound;
        door.CanBeBreached = false;
        door.CanInteractWithBreach = false;
        Metal(door.GetComponentInChildren<BallisticCollider>());
        UnityEngine.Object.DestroyImmediate(door.GetComponentInChildren<MeshRenderer>().gameObject);
    }

    // Narrow the actual shell rather than covering the opening with another panel.
    // UV28 splits the plaster at the 2.20 m datum. Collapse the strip above
    // that seam and keep the original UV density on the new returns.
    static void Laundry(MeshFilter filter, string key)
    {
        var src = filter.sharedMesh;
        var copy = UnityEngine.Object.Instantiate(src);
        copy.name = key;
        var v = copy.vertices;
        var uv = copy.uv;
        bool shell = key == "a:08|a:08|skin" || key == "a:08|a:08|wall";
        int changed = 0;
        for (int i = 0; i < v.Length; i++) {
            var p = filter.transform.TransformPoint(v[i]);
            if (p.z > 51.23f || p.z < 50.8f) continue;
            float side = p.x - 11f;
            if (Mathf.Abs(Mathf.Abs(side)-1.75f)<.16f) p.x -= Mathf.Sign(side)*.85f;
            if (p.y > 3.02f && p.y < 3.35f) p.y -= 1f;
            var local = filter.transform.InverseTransformPoint(p);
            var d = local - v[i];
            if (d.sqrMagnitude < 1e-8f) continue;
            if (shell) {
                if (uv[i].x > 18f) uv[i].x += d.x/4.05f;
                if (uv[i].y > -.01f) uv[i].y += d.y/4.05f;
            }
            v[i] = local;
            changed++;
        }
        if (changed==0) {
            UnityEngine.Object.DestroyImmediate(copy);
            if (shell || key.StartsWith("Д186|")) throw new InvalidOperationException("Laundry geometry: "+key);
            return;
        }
        copy.vertices=v;
        copy.uv=uv;
        if (shell) for (int s=0;s<copy.subMeshCount;s++) {
            var t=copy.GetTriangles(s);
            var kept=new List<int>(t.Length);
            for(int i=0;i<t.Length;i+=3) {
                var a=v[t[i]];
                if(V.Cross(v[t[i+1]]-a,v[t[i+2]]-a).sqrMagnitude<1e-12f)continue;
                kept.Add(t[i]); kept.Add(t[i+1]); kept.Add(t[i+2]);
            }
            copy.SetTriangles(kept,s);
        }
        copy.RecalculateBounds();
        filter.sharedMesh=PassazhContacts.Save(copy);
        foreach (var hit in filter.GetComponents<MeshCollider>())
            if(hit.sharedMesh==src)hit.sharedMesh=copy;
        Debug.Log($"PASSAZH LAUNDRY {key} moved={changed} bounds={filter.GetComponent<Renderer>().bounds.size}");
    }

    // The same mesh provides the ballistic surface and the runtime material slots.
    // Radial profile in metres, with a 1.5 m clear bore at the cap.
    static Mesh Stack(float height, float radius)
    {
        const int steps=64;
        var points=new List<V>();
        var uv=new List<Vector2>();
        var ix=new[]{new List<int>(),new List<int>(),new List<int>()};
        void Course(int slot,float y0,float r0,float y1,float r1,int wraps=2) {
            var tri=ix[slot];
            int start=points.Count;
            float lip=Mathf.Abs(y1-y0)<.0001f ? Mathf.Abs(r1-r0) : 0;
            for(int i=0;i<=steps;i++){
                float u=i/(float)steps, a=u*Mathf.PI*2;
                var dir=new V(Mathf.Sin(a),0,Mathf.Cos(a));
                points.Add(dir*r0+V.up*y0);
                points.Add(dir*r1+V.up*y1);
                uv.Add(new Vector2(u*wraps,y0*.25f));
                uv.Add(new Vector2(u*wraps,(y1+lip)*.25f));
                if(i==steps)break;
                int k=start+2*i;
                tri.Add(k);tri.Add(k+2);tri.Add(k+1);
                tri.Add(k+1);tri.Add(k+2);tri.Add(k+3);
            }
        }
        Course(1,0,radius,.52f,radius);
        Course(1,.52f,radius,.61f,1.81f);
        Course(1,.61f,1.81f,.61f,1.7f);
        Course(0,.61f,1.7f,15f,1.35f);
        Course(0,15f,1.35f,height-1,1f);
        Course(0,height-1,1f,height-.81f,1.10f);
        Course(0,height-.81f,1.10f,height-.22f,1.10f);
        Course(2,height-.22f,1.10f,height-.16f,1.15f);
        Course(2,height-.16f,1.15f,height,1.15f);
        Course(2,height,1.15f,height,.75f);
        Course(2,height,.75f,.5f,1.12f);
        Course(2,.5f,1.12f,.5f,0);
        var mesh=new Mesh{name="Boiler stack",vertices=points.ToArray(),uv=uv.ToArray(),subMeshCount=3};
        for(int i=0;i<ix.Length;i++)mesh.SetTriangles(ix[i],i);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return PassazhContacts.Save(mesh);
    }

    // Fit the rooftop equipment to its supports. A bounding box around
    // the canopy would seal off the entire bivouac, including the cot.
    static void RoofEquipment(GameObject obj, string mode, V size)
    {
        void Part(float x,float y,float z,float w,float h,float d) {
            var hit=obj.AddComponent<BoxCollider>();
            hit.center=new V(x,y,z);
            hit.size=new V(w,h,d);
        }
        if(mode=="shade") {
            Part(-2.405f,1.34f,1.88f,.075f,2.68f,.075f);
            Part(-2.40f,1.34f,-1.71f,.075f,2.68f,.075f);
            Part(2.255f,1.34f,1.84f,.075f,2.68f,.075f);
            Part(2.18f,1.34f,-1.87f,.075f,2.68f,.075f);
        } else if(mode=="dish") {
            Part(.22f,.085f,.03f,1.77f,.17f,1.74f);
            Part(-.08f,.64f,-.1f,.88f,1.12f,.58f);
            Part(.31f,1.17f,-.1f,.23f,.69f,1.61f);
            Part(.41f,1.91f,-.1f,.23f,.79f,1.52f);
            Part(-.74f,1.09f,-.1f,.90f,.15f,.23f);
        } else {
            const int count=20;
            var vertices=new V[count*2];
            var tri=new List<int>();
            for(int i=0;i<count;i++){
                var radial=Quaternion.Euler(0,360f*i/count,0)*V.forward;
                int k=i*2,j=(k+2)%vertices.Length;
                vertices[k]=radial*1.46f;
                vertices[k+1]=radial*1.60f+V.up*size.y;
                tri.AddRange(new[]{k,j,k+1,k+1,j,j+1});
                if(i>0&&i<count-1)tri.AddRange(new[]{0,j,k,1,k+1,j+1});
            }
            obj.AddComponent<MeshCollider>().sharedMesh=PassazhContacts.Save(
                new Mesh{name="Roof extractor fan",vertices=vertices,triangles=tri.ToArray()});
        }
        Metal(obj.AddComponent<BallisticCollider>());
    }

    public static void Install(Scene scene)
    {
        var roots=scene.GetRootGameObjects();
        var reference=roots.SelectMany(r=>r.GetComponentsInChildren<Door>(true)).First(d=>d.name=="PZ45");
        var laundry=new HashSet<string>{"a:08|a:08|skin","a:08|a:08|wall","a:08|a:08|trim",
            "a:08|a:08|edge","Д186|a:08|door","27|a:08|frame","27|a:08|cast"};
        // Remove the old fixed open leaf AND its physics. Keep the existing recessed jambs.
        foreach(var f in roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).ToArray()) {
            if(!f || !f.sharedMesh)continue;
            var key=f.sharedMesh.name;
            if(laundry.Remove(key))Laundry(f,key);
            var parts=key.Split('|');
            if(parts.Length!=3 || !parts[0].StartsWith("Д") || !int.TryParse(parts[0].Substring(1),out var n)
                || !Entries.Contains(n))continue;
            if(parts[2]=="hinge" || parts[2]=="mullion")UnityEngine.Object.DestroyImmediate(f.gameObject);
        }
        if(laundry.Count>0)throw new InvalidOperationException("Missing laundry geometry: "+string.Join(",",laundry));
        var yard=new GameObject("Passazh service yard").transform;
        SceneManager.MoveGameObjectToScene(yard.gameObject,scene);
        PassazhBoiler.Install(roots,yard);
        PassazhLaundry.Install(roots,yard);
        PassazhTyres.Install(roots,yard);
        PassazhWorkshops.Install(roots,yard);
        var gates = new HashSet<int>();
        var keys = new HashSet<string>();
        int solids=0;
        var path = Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Data/yard.tsv"));
        PassazhStorage.Install(roots,yard,path);
        PassazhLoading.Install(roots,yard);
        PassazhMarket.Install(roots,yard);
        PassazhCargo.Install(roots,yard);
        PassazhStreet.Install(roots,yard);
        PassazhMeadow.Install(roots,yard);
        PassazhAnnexRoofs.Install(scene,yard);
        PassazhRoof.Install(roots,yard);
        PassazhStairs.Install(roots,yard);
        // Local wall art is resolved from the client after scene load.
        // These two original site props have standalone colliders. Move both
        // parts together, leaving no obstacle in the new boiler/pump footprint.
        var oldContacts=roots.SelectMany(r=>r.GetComponentsInChildren<BoxCollider>(true))
            .Where(b=>b.name.StartsWith("Contact Env48_1183 ") || b.name.StartsWith("Contact Env48_1185 "))
            .ToDictionary(b=>b.name.Split(' ')[1]);
        if(oldContacts.Count!=2)throw new InvalidOperationException("Missing boiler furniture contacts");
        foreach(var line in File.ReadLines(Path.Combine(Path.GetDirectoryName(path),"scene-links.tsv"))){
            var link=line.Split('\t');
            if(link.Length<12 || !oldContacts.TryGetValue(link[3],out var box))continue;
            float Value(int i)=>float.Parse(link[i],CultureInfo.InvariantCulture);
            var at=new V(Value(5),Value(6),Value(7));
            box.transform.SetPositionAndRotation(at,Quaternion.Euler(0,Value(8),0));
            box.size=new V(Value(9),Value(11),Value(10))*.94f;
            box.center=V.up*(box.size.y*.5f);
            oldContacts.Remove(link[3]);
        }
        if(oldContacts.Count!=0)throw new InvalidDataException("Unplaced boiler furniture");
        foreach(var line in File.ReadLines(path)) {
            if(line.Length==0 || line.StartsWith("#"))continue;
            var r=line.Split('\t');
            if(r.Length!=14 || r[4]!="yard" || !keys.Add(r[3]))throw new InvalidDataException(line);
            float F(int i)=>float.Parse(r[i],CultureInfo.InvariantCulture);
            var pos = new V(F(5),F(6),F(7));
            var size = new V(F(9),F(11),F(10));
            if(Mathf.Min(size.x,size.y,size.z)<=0)throw new InvalidDataException(line);
            string mode=r[13];
            if(mode=="left" || mode=="right") {
                int n=int.Parse(r[3].Substring("YardLeaf_".Length));
                if(!gates.Add(n))throw new InvalidDataException(line);
                Hinge(yard,reference,r[3],pos,size,mode=="right");
                continue;
            }
            // The extraction vehicle owns its moving colliders and carves the
            // navmesh only while parked. No permanent box in the exit lane.
            if(mode=="vex" || mode=="plant" || mode=="visual" || mode=="cool" || mode=="warm" || mode=="bands")continue;
            var obj=new GameObject(r[3]){layer=LayerMask.NameToLayer("Terrain")};
            obj.transform.SetParent(yard,false);
            obj.transform.SetPositionAndRotation(pos, Quaternion.Euler(0,F(8),0));
            if(mode=="shade" || mode=="dish" || mode=="rotor"){
                RoofEquipment(obj,mode,size);
                solids++;
                continue;
            }
            if(PassazhFeedback.Drum(obj,r[2],size)){
                Metal(obj.AddComponent<BallisticCollider>());
                solids++;
                continue;
            }
            if(mode=="trailer" && r[2]=="Tractor_Belarus_trailer"){
                PassazhMarket.Trailer(obj);
                Metal(obj.AddComponent<BallisticCollider>());
                solids++;
                continue;
            }
            if(mode=="forklift" && r[2]=="Loader_01_off"){
                PassazhLoading.Loader(obj);
                Metal(obj.AddComponent<BallisticCollider>());
                solids++;
                continue;
            }
            if(mode=="overhaul" && r[2]=="VAZ_2106_off"){
                LiftCar(obj);
                solids++;
                continue;
            }
            if(mode=="circulator" || mode=="boiler"){
                PassazhBoiler.EquipmentContacts(obj,mode,size);
                Metal(obj.AddComponent<BallisticCollider>());
                solids++;
                continue;
            }
            if(mode=="masonry"){
                if((pos-PassazhBoiler.StackCentre).sqrMagnitude>.0001f)
                    throw new InvalidDataException("Chimney misses roof penetration");
                obj.AddComponent<MeshCollider>().sharedMesh=Stack(size.y,size.x*.5f);
                var wall=roots.SelectMany(r0=>r0.GetComponentsInChildren<MeshFilter>(true))
                    .First(f=>f.sharedMesh && f.sharedMesh.name=="a:01|a:01|wall").GetComponent<BallisticCollider>();
                var masonry=obj.AddComponent<BallisticCollider>();
                masonry._typeOfMaterial=wall._typeOfMaterial;
                masonry.SurfaceSound=wall.SurfaceSound;
                solids++;
                continue;
            }
            if(mode=="shelter" || mode=="inbound" || mode=="outbound" || mode=="gantrysign"){
                PassazhStreet.StreetProp(obj,mode);
                solids++;
                continue;
            }
            if(mode=="coach" || mode=="parked"){
                PassazhStreet.Vehicle(obj,mode,size);
                solids++;
                continue;
            }
            if(mode=="signPost"){
                var post=obj.AddComponent<CapsuleCollider>();
                post.height=size.y;
                post.center=V.up*(size.y*.5f);
                post.radius=.046f;
                var panel=obj.AddComponent<BoxCollider>();
                panel.center=V.up*(size.y-.30f);
                panel.size=new V(.6f,.60f,.083f);
                Metal(obj.AddComponent<BallisticCollider>());
                solids++;
                continue;
            }
            if(mode=="parkTree"){
                // Only the trunk blocks movement. The catalog size includes the crown.
                var trunk=obj.AddComponent<CapsuleCollider>();
                trunk.height=size.y*.65f;
                trunk.center=V.up*(trunk.height*.5f);
                trunk.radius=.156f;
                var bark=obj.AddComponent<BallisticCollider>();
                bark._typeOfMaterial=MaterialType.WoodThin;
                bark.SurfaceSound=BaseBallistic.ESurfaceSound.Wood;
                solids++;
                continue;
            }
            var box=obj.AddComponent<BoxCollider>();
            float trim = mode=="fixed" ? 0f : Mathf.Min(.06f,.065f*Mathf.Min(size.x,size.z));
            box.center = V.up * (size.y*.5f);
            box.size = size-new V(trim,0f,trim);
            var surface=obj.AddComponent<BallisticCollider>();
            Metal(surface);
            if(mode=="goods") {
                surface._typeOfMaterial=MaterialType.WoodThin;
                surface.SurfaceSound=BaseBallistic.ESurfaceSound.Wood;
            }
            solids++;
        }
        if(!Entries.SetEquals(gates))throw new InvalidOperationException("Missing yard doors");
        PassazhOpenings.Install(roots,yard);
        Physics.SyncTransforms();
        var lift=yard.Cast<Transform>().First(t=>t.name.EndsWith("_VAZ_2106_off",StringComparison.Ordinal));
        var posts=yard.Cast<Transform>().Where(t=>t.name.EndsWith("_Telfer_base",StringComparison.Ordinal))
            .Where(t=>V.Distance(lift.position,t.position)<4f).Select(t=>t.GetComponent<BoxCollider>()).ToArray();
        if(posts.Length!=4)throw new InvalidDataException("Missing workshop lift posts");
        foreach(var part in lift.GetComponentsInChildren<BoxCollider>())
            foreach(var post in posts)
                if(Physics.ComputePenetration(part,part.transform.position,part.transform.rotation,
                    post,post.transform.position,post.transform.rotation,out _,out _))
                    throw new InvalidDataException("Lift post intersects "+part.name);
        Debug.Log($"PASSAZH WORKSHOPS car contacts={lift.GetComponentsInChildren<BoxCollider>().Length} posts={posts.Length} clear");
        Debug.Log($"PASSAZH YARD refs={keys.Count} contacts={solids} doors={gates.Count}");
    }

    // The full model bounds include the swinging rear door. Keep the four
    // lift posts clear and leave space under the car between the tyres.
    static void LiftCar(GameObject car){
        car.transform.localRotation*=Quaternion.AngleAxis(1.25f,V.forward);
        void Panel(string name,V center,V size,float yaw=0,float tilt=0){
            var part=new GameObject(name){layer=car.layer};
            part.transform.SetParent(car.transform,false);
            part.transform.localPosition=center;
            part.transform.localRotation=Quaternion.Euler(0,yaw,tilt);
            part.AddComponent<BoxCollider>().size=size;
            Metal(part.AddComponent<BallisticCollider>());
        }
        Panel("Chassis",new V(0,.558f,-.322f),new V(4.086f,.642f,1.614f));
        Panel("Cabin",new V(-.156f,1.15f,-.322f),new V(2.044f,.598f,1.451f));
        Panel("Rear door",new V(-.332f,.851f,.811f),new V(.947f,.973f,.084f),52);
        Panel("Bonnet",new V(1.812f,1.158f,-.325f),new V(1.008f,.061f,1.376f),0,-69.4f);
        foreach(float z in new[]{-1.03f,.39f}){
            Panel("Front wheel",new V(1.405f,.308f,z),new V(.549f,.604f,.194f));
            Panel("Rear wheel",new V(-1.01f,.365f,z),new V(.549f,.604f,.194f));
        }
    }

    public static void Check()
    {
        int checkedPaths=0;
        void Walk(float x,float z,float x1,float z1,float from=0,float to=0,float limit=0) {
            var a=new V(x,from+.05f,z);var b=new V(x1,to+.05f,z1);
            var route = new NavMeshPath();
            if(!NavMesh.SamplePosition(a,out var aa,.7f,1) || !NavMesh.SamplePosition(b,out var bb,.7f,1) ||
               !NavMesh.CalculatePath(aa.position,bb.position,1,route) || route.status!=NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException($"Yard route fails {a} -> {b}");
            var corners=route.corners;
            float distance=0;
            for(int i=1;i<corners.Length;i++)distance+=V.Distance(corners[i-1],corners[i]);
            if(limit>0 && (distance>limit || Mathf.Abs(aa.position.y-from)>.18f || Mathf.Abs(bb.position.y-to)>.18f))
                throw new InvalidOperationException($"Yard detour {aa.position} -> {bb.position}, length={distance}");
            Debug.Log($"YARD ROUTE {a} -> {b} corners={corners.Length} length={distance:F2}");
            checkedPaths++;
        }
        // Check the real turns of the five flights, including both roof exits.
        PassazhStairs.CheckRoutes((x,z,xx,zz,h,hh,limit)=>Walk(x,z,xx,zz,h,hh,limit));
        // Covered paths through the rest garden, between the gallery piers.
        Walk(-19.89f,-3.14f,-28.01f,-16.64f,0,0,20);
        Walk(-10.11f,-3.14f,-1.99f,-16.64f,0,0,20);
        Walk(-24.44f,3.84f,-39.81f,1.95f,0,0,20);
        // Preserve the main roof circulation past both ventilation monitors.
        foreach(float z in new[]{5f,10.2f})Walk(14,z-1.5f,14,z+1.5f,8.9f,8.9f,4.0f);
        Walk(-15,11.4f,-17.4f,33,8.9f,8.9f,35);
        Walk(36,11.5f,7,11.5f,8.9f,8.9f,38);
        Walk(-25,-27.5f,-5,-27.5f,8.9f,8.9f,39);
        Walk(-59.65f,46,-59.6f,55.25f);
        Walk(-59.6f,55.25f,-59.51f,59.45f);
        Walk(-59.5f,58.05f,-63.72f,58.05f);
        Walk(-59.46f,65.2f,-54.1f,62.01f);
        Walk(-59.60f,51.25f,-52.25f,54);
        Walk(-54.1f,62.01f,-50.74f,62.01f);
        Walk(-44,47,-44,55);
        Walk(-25.8f,52,-25,61.2f);
        Walk(-13,52,-13,60);
        Walk(11.25f,48,11.25f,54);
        Walk(-66.5f,54,-66.5f,61);
        Walk(-59.51f,59.45f,-59.46f,65.2f);
        Walk(25,48,25,55);
        Walk(39,48,43.5f,63);
        Walk(48.5f,48,48.5f,56);
        Walk(57,47,56,63);
        Walk(55,40,50,33);
        Walk(50,33,46,26);
        Walk(56,39,56,33);
        Walk(50,33,51.57f,26.86f);
        Walk(51.57f,26.86f,53.08f,25.79f);
        Walk(53.08f,25.79f,56.58f,25.82f);
        Walk(56.58f,25.82f,59.42f,28.28f);
        Walk(59.42f,28.28f,60.09f,33.13f);
        Walk(60.09f,33.13f,56,33);
        Walk(43,63,54,63);
        Walk(10,55,25,55);
        Walk(11.25f,54,6.97f,54.4f);
        Walk(10,55,10,62.5f);
        Walk(10,62.5f,18.3f,62.6f);
        Walk(16,57.95f,16.3f,61.5f);
        Walk(25,55,25,62.5f);
        Walk(-25,60,-13,60);
        // Workshop gates, lift aisle, motor room, office and body shop.
        Walk(40.5f,47,40.5f,53);
        Walk(40.5f,53,43.72f,58);
        Walk(43.72f,58,44.1f,63);
        Walk(43.9f,63,50.9f,63);
        Walk(48.5f,48,49.12f,56.91f);
        Walk(49.12f,56.91f,49.25f,62.9f);
        Walk(58,47,58,53.42f);
        Walk(58,53.42f,57,63);
        // Storage: apron to press, intake, side aisle and caretaker entrance.
        Walk(-25,50,-25,58);
        Walk(-25,58,-25,61.07f);
        Walk(-25,60,-30.13f,60.12f);
        Walk(-25,60,-22.12f,56.92f);
        Walk(-25,60,-17.18f,60);
        Walk(-17.18f,60,-13.02f,60);
        Walk(-13.02f,60,-12.98f,52);
        Walk(-13,60,-10.93f,64.14f);
        // Bound each leg: a path that goes around to the other entrance fails.
        Walk(19.04f,33.15f,23.1f,33.15f,0,1.15f,5.1f);
        Walk(23.1f,33.15f,33.67f,33.24f,1.15f,1.15f,12);
        Walk(33.67f,33.24f,34.3f,29.67f,1.15f,1.15f,5);
        Walk(34.3f,29.67f,21.13f,29.67f,1.15f,0,14.4f);
        Walk(19,39,19.04f,33.15f,0,0,7);
        Walk(19.04f,33.15f,19.95f,24,0,0,11);
        Walk(19.95f,24,36,23,0,0,20);
        Walk(19.95f,24,11.38f,24);
        Walk(11.38f,24,-2.53f,19.51f);
        Walk(12.1f,39,37,39,0,0,27);
        // Parts market. Check both cross aisles, the gap between the rows,
        // the passage behind the counters and the two approaches from the street.
        Walk(47,-38,47,-26.4f,0,0,12.4f);
        Walk(47,-26.4f,47,-21.5f,0,0,5.6f);
        Walk(47,-21.5f,51,-21.5f,0,0,5);
        Walk(51,-21.5f,51,-15.8f,0,0,7);
        Walk(51,-15.8f,47,-15.8f,0,0,5);
        Walk(47,-15.8f,47,-8.6f,0,0,8.2f);
        Walk(31.7f,-26.4f,63,-26.4f,0,0,32.4f);
        Walk(34.8f,-21.5f,62.9f,-21.5f,0,0,29.3f);
        Walk(38,-26.4f,38,-21.5f,0,0,6.6f);
        Walk(57,-26.4f,57,-21.5f,0,0,6.6f);
        Walk(37,-16,43.2f,-16,0,0,7);
        Walk(49,-15.8f,62.2f,-15.8f,0,0,14.4f);
        Walk(38.9f,-26.6f,38.9f,-30.45f,0,0,5);
        Walk(38.9f,-30.45f,41.8f,-30.45f,0,0,4.4f);
        Walk(51,-15.8f,50.7f,-12.1f,0,0,5);
        Walk(63,-26.4f,63,-35.3f,0,0,9.95f);
        // Through routes along the 40-foot unit and through both 20-foot doors.
        Walk(-52.2f,14,-52.2f,39,0,0,26);
        Walk(-60.28f,27.7f,-41.95f,27.7f,0,0,19);
        Walk(-57.36f,27.7f,-57.36f,33.38f,0,.153f,6.35f);
        Walk(-52.2f,24.93f,-45.37f,24.93f,0,.153f,7.36f);
        Walk(-64.27f,16,-64.27f,33.42f,0,0,18.3f);
        Walk(-64.27f,33.42f,-61.04f,38.2f,0,0,8);
        Walk(-60.3f,36.03f,-52.2f,36.03f,0,0,9.5f);
        Walk(-60.3f,19,-60.3f,36.03f,0,0,18);
        Walk(-52.2f,19,-52.2f,28.6f,0,0,10.3f);
        Walk(-60.87f,18.83f,-52.2f,18.83f,0,0,9.6f);
        Walk(-52.2f,21.69f,-41.98f,21.69f,0,0,11.3f);
        Walk(-41.98f,21.69f,-41.98f,28.6f,0,0,7.6f);
        Walk(-44.2f,28.6f,-44.2f,38,0,0,10.7f);
        Walk(-44.2f,38,-39.79f,38,0,0,5.2f);
        Walk(-39.79f,38,-38.97f,35.14f,0,0,4.8f);
        Walk(-38.97f,35.14f,-38.97f,30.05f,0,0,6.2f);
        Walk(-38.97f,30.05f,-32.12f,30.05f,0,0,7.6f);
        Walk(-34.19f,24.5f,-34.19f,38.6f,0,0,15);
        // Terminal. Bound route lengths to reject detours around the bus.
        Walk(32,-55.83f,49.05f,-55.83f,0,0,18.3f);
        Walk(37.32f,-57.19f,47.73f,-57.16f,.07f,.07f,11.8f);
        Walk(32,-55.82f,35.35f,-56.88f,0,.07f,4.87f);
        Walk(51.8f,-56.14f,51.8f,-54,0,.69f,3.32f);
        Walk(51.8f,-54,60.39f,-54,.69f,.69f,9.71f);
        Walk(60.39f,-54,60.39f,-56.17f,.69f,0,3.28f);
        Walk(31.5f,-51.67f,63,-51.67f,0,0,32.1f);
        Walk(39.93f,-51.62f,39.93f,-42.25f,0,0,11.7f);
        Walk(46.25f,-51.64f,46.25f,-42.32f,0,0,11.6f);
        // Both approaches from the visitor lot and the shelter returns.
        Walk(-30.2f,-55,-30.2f,-51.83f,0,0,4.2f);
        Walk(-52,-52,30,-52,0,0,83.8f);
        Walk(-35.55f,-51.66f,-35.55f,-48,0,0,4.53f);
        Walk(5.38f,-52.24f,5.38f,-55.84f,0,0,4.6f);
        Walk(9.43f,-57.15f,13.07f,-57.1f,0,.074f,4.62f);
        Walk(16.46f,-51.8f,16.46f,-60.26f,0,0,9.25f);
        Walk(-16.8f,-53.4f,-16.8f,-41.41f,0,0,13.66f);
        Walk(-45.55f,-52.22f,-45.55f,-42.25f,0,0,11.53f);
        // The west spawn may reach the extraction from either side of the fountain.
        Walk(-67.3f,-23.14f,-68.05f,-38.06f,0,0,18.4f);
        Walk(-67.3f,-23.14f,-61.94f,-31.66f,0,0,14.51f);
        Walk(-54.11f,-38.06f,-68.05f,-38.06f,0,0,14.65f);
        Walk(-62,-56.82f,-62,-38.06f,0,0,19.65f);
        Walk(-62,-38.06f,-62,-17.4f,0,0,22.72f);
        Walk(-62,-47.48f,-66.24f,-47.43f,0,0,5.2f);
        Walk(-55.44f,-52.48f,-62,-52.48f,0,0,7.44f);
        Walk(39.94f,-55.72f,39.94f,-58.63f,0,.07f,3.54f);
        Walk(46.84f,-55.72f,46.84f,-58.63f,0,.07f,3.54f);
        Walk(25.55f,-66,25.55f,-52,0,0,14.61f);
        Walk(20.45f,-52,20.45f,-57,0,0,5.45f);
        Debug.Log($"PASSAZH YARD routes={checkedPaths}");
    }
}

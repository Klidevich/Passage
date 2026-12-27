using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using V = UnityEngine.Vector3;

// Generate the verge once in the editor. Each root is interpolated on the
// actual ground triangle. No overdraw from transparent cards, no physics,
// no per-blade components and no runtime scatter.
internal sealed class PassazhMeadow
{
    sealed class Patch
    {
        public readonly List<V> points=new List<V>(), normals=new List<V>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public readonly List<int> indices=new List<int>();

        public void Blade(V root,V lean,V side,float length,float tone){
            int i=points.Count;
            V mid=root+V.up*(.59f*length)+lean*.28f;
            V n=(V.up*.87f+lean.normalized*.50f).normalized;
            void Vertex(V p,float t){
                points.Add(p); normals.Add(n);
                uv.Add(new Vector2(tone,t));
            }
            Vertex(root-side,0); Vertex(root+side,0);
            Vertex(mid-side*.55f,.59f); Vertex(mid+side*.55f,.59f);
            Vertex(root+V.up*length+lean,1);
            indices.Add(i);indices.Add(i+2);indices.Add(i+1);
            indices.Add(i+1);indices.Add(i+2);indices.Add(i+3);
            indices.Add(i+2);indices.Add(i+4);indices.Add(i+3);
        }

        public void Save(Transform yard,int index){
            var mesh=new Mesh{name="Meadow_"+index};
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            var b=mesh.bounds; b.Expand(.06f); mesh.bounds=b;
            var go=new GameObject(mesh.name){layer=LayerMask.NameToLayer("Terrain")};
            go.transform.SetParent(yard,false);
            go.AddComponent<MeshFilter>().sharedMesh=PassazhContacts.Save(mesh);
        }
    }

    readonly Dictionary<Vector2Int,Patch> cells=new Dictionary<Vector2Int,Patch>();
    readonly System.Random random=new System.Random(614);
    float Unit()=>(float)random.NextDouble();
    int clumps,meshes,blades;

    void Tuft(V p,Transform yard,float growth,float edge,float trim){
        var cell=new Vector2Int(Mathf.FloorToInt(p.x/14),Mathf.FloorToInt(p.z/14));
        if(!cells.TryGetValue(cell,out Patch patch))patch=cells[cell]=new Patch();
        if(patch.points.Count>64000){
            patch.Save(yard,meshes++);
            patch=cells[cell]=new Patch();
        }
        // Long, fine blades and untidy offsets let neighbours grow together.
        // Growth, degree of drying and lean vary on different length scales.
        float h=(.172f+.339f*growth)*(.72f+.5f*Unit())*edge*trim;
        float local=Mathf.PerlinNoise(p.x*.57f+43,p.z*.57f+12);
        float straw=Mathf.Clamp01(.22f+.93f*local-.40f*growth+.45f*(Unit()-.5f));
        int count=9+(int)(Unit()*7);
        float angle=6.28f*Unit();
        for(int i=0;i<count;i++){
            angle+=2.4f+Unit()*.27f;
            var d=new V(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var side=new V(-d.z,0,d.x);
            V root=p-V.up*.012f+d*(.011f+.072f*Unit())*edge;
            float length=h*(.48f+.71f*Unit());
            float lay=i%4==0?.58f+.49f*Unit():.12f+.47f*Unit();
            patch.Blade(root,(d*lay+V.right*.10f)*length,
                (side+.45f*(Unit()-.5f)*d)*(.0041f+.0056f*Unit()),length,
                Mathf.Clamp01(straw+.53f*(Unit()-.5f)));
        }
        blades+=count;clumps++;
    }

    void Scatter(MeshFilter ground,Transform yard,bool square){
        var mesh=ground.sharedMesh;
        var points=mesh.vertices.Select(p=>ground.transform.TransformPoint(p)).ToArray();
        var tris=mesh.triangles;
        int before=clumps;
        for(int i=0;i<tris.Length;i+=3){
            var a=points[tris[i]]; var b=points[tris[i+1]]; var c=points[tris[i+2]];
            if(Mathf.Min(a.y,b.y,c.y)<-.001f)continue;
            // The shared loam also holds the garden's trampled trails and
            // shrub beds. Those never receive the tall West Square scatter.
            if(square && Mathf.Min(a.x,b.x,c.x)>-40f)continue;
            float area=.5f*Mathf.Abs(V.Cross(b-a,c-a).y);
            int samples=(int)(area*27f+Unit());
            for(int j=0;j<samples;j++){
                float u=Unit(),v=Unit();
                if(u+v>1){u=1-u;v=1-v;}
                V p=a+(b-a)*u+(c-a)*v;
                // Thin bare margins around the paths, circular facade and
                // courtyard bridges. Keep the landings and doors unobstructed.
                if(square && p.y<.021f)continue;
                float trim=1;
                if(!square){
                    float x=p.x+15,z=5-p.z, radius=Mathf.Sqrt(x*x+z*z);
                    if(radius<8.9f||radius>26.15f||z<.85f)continue;
                    trim=PassazhStreet.CourtTrim(p,radius);
                    if(trim<.065f)continue;
                }
                float cover=.68f*Mathf.PerlinNoise(p.x*.41f+36,p.z*.41f+9)
                           +.32f*Mathf.PerlinNoise(p.x*1.93f+64,p.z*1.93f+38);
                float growth=Mathf.SmoothStep(0,1,(cover-.247f)*2.34f);
                float edge=square?Mathf.SmoothStep(.29f,1,(p.y-.021f)*47):1;
                if(Unit()<(.092f+.89f*growth)*(square?1:.70f))Tuft(p,yard,growth,edge,trim);
            }
        }
        if(clumps==before)throw new InvalidOperationException("Empty grass bed "+mesh.name);
        Debug.Log("PASSAZH MEADOW "+mesh.name+" tufts="+(clumps-before));
    }

    // S:24. The precast panels have a 145 mm foot and 155 mm posts.
    // Bury the lip of the earth just inside that foot. The south edge
    // tapers into the hard apron behind the buildings at z=66.
    const float West=-72.864f,East=64.864f,South=66.31f,North=72.864f;
    const int Columns=552,Rows=26;
    const float Dx=(East-West)/Columns,Dz=(North-South)/Rows;

    static float RearTraffic(float x,float z){
        // The trodden route bends between the drain and the birch line.
        // Short spurs follow the gaps between the service buildings.
        float track=68.16f+.53f*Mathf.Sin(.163f*x)+.29f*Mathf.Sin(.34f*x+1);
        float width=.37f+.24f*Mathf.PerlinNoise(x*.21f+24,14);
        float along=1-Mathf.SmoothStep(0,1,(Mathf.Abs(z-track)-.13f)/(width+.28f));
        float gap=Mathf.Min(Mathf.Abs(x+36.5f),Mathf.Abs(x-32));
        float spur=(1-Mathf.SmoothStep(0,1,(gap-.18f)/1.07f))*
            (1-Mathf.SmoothStep(0,1,(z-track+.16f)/.91f));
        // Passage_Rear is centred on (-4.5, 69.5), 3 m short of
        // the back of the trigger. Keep the whole approach legible.
        float exit=1-Mathf.SmoothStep(0,1,(Mathf.Abs(x+4.5f+.18f*(z-69.5f))-2.97f)/1.53f);
        return Mathf.Max(exit,Mathf.Max(along,spur));
    }

    static float RearSoil(float x,float z){
        float edge=Mathf.SmoothStep(0,1,(z-South-.19f*Mathf.PerlinNoise(x*1.41f+112,11))/.38f);
        float rough=.64f*Mathf.PerlinNoise(x*.47f+63,z*.58f)+.36f*Mathf.PerlinNoise(x*1.73f+146,z*1.13f);
        float path=RearTraffic(x,z);
        float height=Mathf.Lerp(.022f+.042f*rough,.006f+.008f*rough,path);
        // Existing refuse and papers in the west corner sit at grade.
        float pocket=Mathf.SmoothStep(0,1,Mathf.Max((x+67.18f)/1.1f,(68-z)/.51f));
        return Mathf.Lerp(-.004f,Mathf.Lerp(.002f,height,pocket),edge);
    }

    static void SettleOldMounds(MeshFilter ground){
        // This visual mesh is shared with the rest of the block. Sink only
        // the old island tops under the continuous soil inside the fence.
        var source=ground.sharedMesh;
        var p=source.vertices;
        var world=ground.transform.localToWorldMatrix;
        var local=world.inverse;
        int changed=0;
        for(int i=0;i<p.Length;i++){
            V at=world.MultiplyPoint3x4(p[i]);
            if(at.x<West||at.x>East||at.z<66||at.z>North||at.y<-.001f)continue;
            at.y=-.065f;
            p[i]=local.MultiplyPoint3x4(at); changed++;
        }
        if(changed==0)return;
        var copy=UnityEngine.Object.Instantiate(source);
        copy.name=source.name; copy.vertices=p; copy.RecalculateBounds();
        ground.sharedMesh=PassazhContacts.Save(copy);
    }

    void RearVerge(Transform yard){
        // Keep the live tree positions in sync with the scene link file.
        // Bushes thin the understorey while trunks exclude roots entirely.
        var shrubs=new List<Vector3>();
        var path=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../../../Data/scene-links.tsv"));
        foreach(string row in System.IO.File.ReadLines(path)){
            var f=row.Split('\t');
            if(f.Length<12 || (f[4]!="birch"&&f[4]!="brush"))continue;
            float Number(int i)=>float.Parse(f[i],System.Globalization.CultureInfo.InvariantCulture);
            float x=Number(5),z=Number(7);
            if(x<West||x>East||z<South||z>North)continue;
            shrubs.Add(new V(x,f[4]=="birch"?.235f:.42f*Number(9),z));
        }
        int stride=Columns+1;
        var points=new V[stride*(Rows+1)];
        var uv=new Vector2[points.Length];
        var faces=new List<int>(6*Columns*Rows);
        for(int j=0;j<=Rows;j++)for(int i=0;i<=Columns;i++){
            float x=West+i*Dx,z=South+j*Dz;
            int k=j*stride+i;
            points[k]=new V(x,RearSoil(x,z),z);
            uv[k]=new Vector2(x,z);
            if(i==Columns||j==Rows)continue;
            faces.Add(k); faces.Add(k+stride); faces.Add(k+1);
            faces.Add(k+1); faces.Add(k+stride); faces.Add(k+stride+1);
        }
        var mesh=new Mesh{name="Rear_verge_soil",vertices=points,uv=uv};
        mesh.SetTriangles(faces,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        var soil=new GameObject(mesh.name){layer=LayerMask.NameToLayer("Terrain")};
        soil.transform.SetParent(yard,false);
        soil.AddComponent<MeshFilter>().sharedMesh=PassazhContacts.Save(mesh);

        // Evaluate each root on the same diagonal used by the soil mesh.
        V Root(float x,float z){
            float a=(x-West)/Dx,b=(z-South)/Dz;
            int i=Mathf.Clamp((int)a,0,Columns-1),j=Mathf.Clamp((int)b,0,Rows-1);
            int k=j*stride+i;
            a-=i; b-=j;
            float y=a+b<=1 ? points[k].y*(1-a-b)+points[k+1].y*a+points[k+stride].y*b
                :points[k+stride+1].y*(a+b-1)+points[k+stride].y*(1-a)+points[k+1].y*(1-b);
            return new V(x,y-.009f,z);
        }
        // Stratified sampling has a hard upper bound of 143,520 blades,
        // including the denser patches of waist-high growth by the fence.
        int before=blades;
        for(int j=0;j<Rows;j++)for(int i=0;i<Columns;i++){
            float x=West+(i+Unit())*Dx,z=South+(j+Unit())*Dz;
            float border=Mathf.Min(Mathf.Min(x-West,East-x),Mathf.Min(z-South,North-z));
            if(border<.15f||z<South+.22f)continue;
            if(x< -67.25f && z>67.66f)continue;
            if(Mathf.Abs(x+18.73f)<.91f && z<66.96f)continue;
            float shade=1;
            foreach(V bush in shrubs){
                float dist=(x-bush.x)*(x-bush.x)+(z-bush.z)*(z-bush.z);
                if(dist<2.1f)shade=Mathf.Min(shade,Mathf.SmoothStep(0,1,(Mathf.Sqrt(dist)-bush.y-.09f)/.39f));
            }
            float traffic=RearTraffic(x,z);
            float lush=.67f*Mathf.PerlinNoise(x*.31f+55,z*.55f)+.33f*Mathf.PerlinNoise(x*1.24f+114,z*1.84f);
            if(Unit()>=shade*(1-.59f*traffic)*(.76f+.38f*lush))continue;
            float edge=Mathf.SmoothStep(.25f,1,(border-.15f)/.48f);
            float growth=Mathf.SmoothStep(0,1,(lush-.21f)/.58f);
            float h=Mathf.Lerp(.36f,.88f,growth)*(.84f+.32f*Unit())*edge*(1-.89f*traffic);
            float dry=Mathf.Clamp01(.68f-.67f*growth+.32f*traffic+.38f*(Unit()-.5f));
            var key=new Vector2Int(Mathf.FloorToInt(x/14),Mathf.FloorToInt(z/14));
            if(!cells.TryGetValue(key,out Patch patch))patch=cells[key]=new Patch();
            if(patch.points.Count>64000){
                patch.Save(yard,meshes++);
                patch=cells[key]=new Patch();
            }
            int count=8+(int)(Unit()*3);
            float angle=Unit()*6.283f;
            for(int t=0;t<count;t++){
                angle+=2.4f+Unit()*.32f;
                V d=new V(Mathf.Cos(angle),0,Mathf.Sin(angle));
                float r=.019f+.075f*Unit();
                V root=Root(x+d.x*r,z+d.z*r);
                float length=h*(.59f+.52f*Unit());
                V lean=d*length*(.14f+Unit()*.43f)+V.right*(.11f*length+traffic*.145f);
                lean=V.ClampMagnitude(lean,border-.127f);
                V side=new V(-d.z,0,d.x)*(.005f+.006f*Unit());
                patch.Blade(root,lean,side,length,Mathf.Clamp01(dry+.42f*(Unit()-.5f)));
            }
            blades+=count;clumps++;
        }
        int added=blades-before;
        if(added<=0||added>150000)throw new InvalidOperationException("Rear verge grass budget: "+added);
        Debug.Log($"PASSAZH MEADOW rear blades={added} treesAndBushes={shrubs.Count}");
    }

    internal static void Install(GameObject[] roots,Transform yard){
        var field=new PassazhMeadow();
        field.Scatter(yard.Find("Plant_street_grove_soil").GetComponent<MeshFilter>(),yard,true);
        var beds=new HashSet<string>{"s:18|s:18|floor","s:19|s:19|floor","s:20|s:20|floor"};
        foreach(var f in roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))){
            if(f && f.sharedMesh && beds.Remove(f.sharedMesh.name))field.Scatter(f,yard,false);
        }
        if(beds.Count>0)throw new InvalidOperationException("Missing courtyard beds");
        SettleOldMounds(roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
            .Single(f=>f && f.sharedMesh && f.sharedMesh.name=="46|s:24|grass"));
        field.RearVerge(yard);
        foreach(var patch in field.cells.Values)patch.Save(yard,field.meshes++);
        Debug.Log($"PASSAZH MEADOW blades={field.blades} chunks={field.meshes}");
    }
}

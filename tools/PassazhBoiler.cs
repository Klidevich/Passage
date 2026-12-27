using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;

// Architectural work on the original utility block. Coordinates are in metres.
// The lower storey, internal partitions and door hinges retain the original plan.
internal sealed class PassazhBoiler
{
    internal static readonly V StackCentre=new V(-57,0,62.6f);
    const float Ceiling=6.36f, Roof=Ceiling+.16f, Head=6.72f;
    const float Port=1.65f;
    readonly Surface brick=new Surface("brick");
    readonly Surface pier=new Surface("pier");
    readonly Surface stone=new Surface("stone");
    readonly Surface iron=new Surface("iron");
    readonly Surface zinc=new Surface("zinc");
    readonly Surface panes=new Surface("glazing");
    readonly Surface dark=new Surface("smoke");
    static readonly V Up=V.up;

    internal sealed class Surface
    {
        public readonly string Name;
        readonly List<V> v=new List<V>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> triangles=new List<int>();
        public Surface(string name){Name=name;}
        public void Quad(V a,V b,V c,V d,V facing)
        {
            var n=V.Cross(b-a,c-a);
            if(V.Dot(n,facing)<0){var q=b;b=d;d=q;}
            int i=v.Count;
            var axis=new V(Mathf.Abs(facing.x),Mathf.Abs(facing.y),Mathf.Abs(facing.z));
            void Add(V p){
                v.Add(p);
                uv.Add(axis.y>.7f ? new Vector2(p.x,p.z) : new Vector2(axis.x>axis.z?p.z:p.x,p.y));
            }
            Add(a);Add(b);Add(c);Add(d);
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            if((a-d).sqrMagnitude>1e-10f){triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);}
        }
        public void Box(V p,V x,V y,V z){
            Quad(p,p+x,p+x+y,p+y,-z.normalized);
            Quad(p+z,p+x+z,p+x+y+z,p+y+z,z.normalized);
            Quad(p,p+z,p+y+z,p+y,-x.normalized);
            Quad(p+x,p+x+z,p+x+y+z,p+x+y,x.normalized);
            Quad(p,p+x,p+x+z,p+z,-y.normalized);
            Quad(p+y,p+x+y,p+x+y+z,p+y+z,y.normalized);
        }
        public void Beam(V a,V b,float w,float h){
            var n=(b-a).normalized;
            var x=V.Cross(n,Mathf.Abs(n.y)>.95f?V.right:Up).normalized*w;
            var y=V.Cross(n,x).normalized*h;
            Box(a-.5f*(x+y),x,y,b-a);
        }
        public void Pipe(V a,V b,float radius,int steps=16){
            var n=(b-a).normalized;
            var x=V.Cross(n,Mathf.Abs(n.y)>.95f?V.right:Up).normalized;
            var y=V.Cross(n,x);
            V P(int i)=>radius*(Mathf.Sin(2*Mathf.PI*i/steps)*x+Mathf.Cos(2*Mathf.PI*i/steps)*y);
            for(int j=0;j<steps;j++){
                var m=P(j);var k=P(j+1);
                Quad(a+m,b+m,b+k,a+k,(m+k).normalized);
            }
        }
        public void Save(Transform root,BallisticCollider reference,bool solid){
            if(v.Count==0 || v.Count>65000)throw new InvalidOperationException("Bad boiler surface "+Name+" "+v.Count);
            var mesh=new Mesh{name="Plant_"+Name};
            mesh.SetVertices(v);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            var obj=new GameObject(mesh.name){layer=LayerMask.NameToLayer("Terrain")};
            obj.transform.SetParent(root,false);
            obj.AddComponent<MeshFilter>().sharedMesh=PassazhContacts.Save(mesh);
            if(!solid)return;
            obj.AddComponent<MeshCollider>().sharedMesh=mesh;
            var hit=obj.AddComponent<BallisticCollider>();
            hit._typeOfMaterial=reference._typeOfMaterial;
            hit.SurfaceSound=reference.SurfaceSound;
        }
    }

    // Local horizontal axis along each elevation, and distance out of the wall.
    internal sealed class Side {
        public V start,u,n;
        public float width,height;
        public readonly List<Rect> openings=new List<Rect>();
        public Side(float x,float z,V axis,float length,float h){
            start=new V(x,0,z);u=axis;n=V.Cross(Up,u);width=length;height=h;
        }
        public V At(float s,float y,float d)=>start+s*u+y*Up+d*n;
        public float U(V p)=>V.Dot(p-start,u);
        public float D(V p)=>V.Dot(p-start,n);
        public void Block(Surface mat,float a,float b,float lo,float hi,float d0,float d1){
            mat.Box(At(a,lo,d0),u*(b-a),Up*(hi-lo),n*(d1-d0));
        }

        // A separate light in each bay. The upper ventilator is hinged on
        // its bottom rail and opens towards the room, clear of burglar bars.
        // All pieces stay in the building's existing material batches.
        public void Light(Surface pane,Surface frame,float a,float b,float lo,float hi,float depth,bool vent=false){
            float tilt=vent?Mathf.Min(.115f,(hi-lo)*.185f):0f;
            V bottom=At(a,lo,depth),wide=u*(b-a),rise=Up*(hi-lo)-n*tilt;
            pane.Quad(bottom,bottom+wide,bottom+wide+rise,bottom+rise,n);
            if(!vent)return;
            var up=rise.normalized;
            var outwards=(n+Up*(tilt/(hi-lo))).normalized;
            var p=bottom-.028f*outwards;
            foreach(float f in new[]{0f,b-a-.051f})
                frame.Box(p+u*f,u*.051f,rise,outwards*.055f);
            foreach(var q in new[]{p,p+rise-up*.049f})
                frame.Box(q+u*.051f,wide-u*.102f,up*.049f,outwards*.055f);
            var latch=p+rise+wide*.5f-up*.033f;
            frame.Box(latch-u*.016f-outwards*.038f,u*.032f,up*.026f,outwards*.041f);
            frame.Box(latch-u*.011f-outwards*.045f-up*.075f,u*.022f,up*.094f,outwards*.018f);
        }
        public void Pair(Surface pane,Surface frame,int cells,float a,float b,float lo,float transom,float hi,float depth){
            for(int i=0;i<cells;i++){
                float l=Mathf.Lerp(a,b,(float)i/cells),r=Mathf.Lerp(a,b,(i+1f)/cells);
                Light(pane,frame,l,r,lo,transom,depth);
                Light(pane,frame,l,r,transom,hi,depth,i==(cells-1)/2);
            }
        }
    }

    // Cut each triangle against the four jamb planes. Keep the existing UVs,
    // baked UV channel, normals, tangents and vertex colour across each cut.
    struct Vertex {
        public V p,n;
        public Vector4 tan;
        public Vector2 uv,uv2;
        public Color color;
        public static Vertex Between(Vertex a,Vertex b,float t)=>new Vertex {
            p=V.Lerp(a.p,b.p,t),n=V.Lerp(a.n,b.n,t).normalized,tan=Vector4.Lerp(a.tan,b.tan,t),
            uv=Vector2.Lerp(a.uv,b.uv,t),uv2=Vector2.Lerp(a.uv2,b.uv2,t),color=Color.Lerp(a.color,b.color,t)
        };
    }
    static void Subtract(List<Vertex> poly,Func<V,float>[] inside,List<List<Vertex>> outside){
        if(inside.Any(edge=>poly.All(v=>edge(v.p)<=.00001f))){outside.Add(poly);return;}
        foreach(var edge in inside){
            if(poly.Count<3)return;
            var keep=new List<Vertex>();var next=new List<Vertex>();
            var a=poly.Last();float fa=edge(a.p);
            foreach(var b in poly){
                float fb=edge(b.p);
                if((fa<0)!=(fb<0)){
                    var mid=Vertex.Between(a,b,fa/(fa-fb));
                    keep.Add(mid);next.Add(mid);
                }
                (fb<0?keep:next).Add(b);a=b;fa=fb;
            }
            if(keep.Count>=3)outside.Add(keep);
            poly=next;
        }
    }

    internal static int Cut(MeshFilter f,List<Side> sides,bool roof,Rect? floorMask=null,float portalDepth=0){
        var m=f.sharedMesh;
        var t=f.transform;
        var verts=m.vertices;var normal=m.normals;var tangent=m.tangents;
        var uv=m.uv;var lightmap=m.uv2;var colors=m.colors;
        var source=new Vertex[verts.Length];
        for(int i=0;i<source.Length;i++){
            var p=t.TransformPoint(verts[i]);
            if(roof && p.y>4.03f)p.y+=Ceiling-4.05f;
            source[i]=new Vertex{p=p,n=normal.ElementAtOrDefault(i),tan=tangent.ElementAtOrDefault(i),
                uv=uv.ElementAtOrDefault(i),uv2=lightmap.ElementAtOrDefault(i),color=colors.ElementAtOrDefault(i)};
        }
        if(m.subMeshCount!=1)throw new InvalidOperationException("Unexpected plant layout "+m.name);
        var tri=m.triangles;
        var result=new List<Vertex>();
        int cuts=0;
        var sc=StackCentre;
        for(int i=0;i<tri.Length;i+=3){
            var original=new List<Vertex>{source[tri[i]],source[tri[i+1]],source[tri[i+2]]};
            var polys=new List<List<Vertex>>{original};
            if(floorMask.HasValue){
                var box=floorMask.Value;
                polys.Clear();
                Subtract(original,new Func<V,float>[]{p=>p.x-box.xMin,p=>box.xMax-p.x,
                    p=>p.z-box.yMin,p=>box.yMax-p.z},polys);
            }else if(roof && original.All(v=>v.p.y>6.3f)){
                polys.Clear();
                Subtract(original,new Func<V,float>[]{p=>p.x-sc.x+Port,p=>sc.x+Port-p.x,
                    p=>p.z-sc.z+Port,p=>sc.z+Port-p.z},polys);
            }else if(!roof){
                foreach(var side in sides){
                    if(portalDepth<=0 && !original.All(v=>Mathf.Abs(side.D(v.p))<.122f))continue;
                    foreach(var hole in side.openings){
                        if(hole.yMin>=4.05f || hole.yMin==0)continue; // existing gate and personnel door
                        var kept=new List<List<Vertex>>();
                        var planes=new Func<V,float>[]{p=>side.U(p)-hole.xMin,p=>hole.xMax-side.U(p),
                            p=>p.y-hole.yMin,p=>hole.yMax-p.y};
                        // Curved rooms have long chords and interior returns. Limit
                        // the cutter in depth instead of rejecting an entire triangle.
                        if(portalDepth>0)planes=planes.Concat(new Func<V,float>[]{
                            p=>portalDepth+side.D(p),p=>portalDepth-side.D(p)}).ToArray();
                        foreach(var poly in polys)Subtract(poly,planes,kept);
                        polys=kept;
                    }
                }
            }
            if(polys.Count!=1 || polys[0]!=original)cuts++;
            foreach(var poly in polys)for(int j=1;j+1<poly.Count;j++){
                if(V.Cross(poly[j].p-poly[0].p,poly[j+1].p-poly[0].p).sqrMagnitude<1e-12f)continue;
                result.Add(poly[0]);result.Add(poly[j]);result.Add(poly[j+1]);
            }
        }
        if(cuts==0 && !roof)return 0;
        var copy=new Mesh{name=m.name,vertices=result.Select(v=>t.InverseTransformPoint(v.p)).ToArray()};
        if(uv.Length>0)copy.uv=result.Select(v=>v.uv).ToArray();
        if(lightmap.Length>0)copy.uv2=result.Select(v=>v.uv2).ToArray();
        if(normal.Length>0)copy.normals=result.Select(v=>v.n).ToArray();
        if(tangent.Length>0)copy.tangents=result.Select(v=>v.tan).ToArray();
        if(colors.Length>0)copy.colors=result.Select(v=>v.color).ToArray();
        copy.triangles=Enumerable.Range(0,result.Count).ToArray();
        copy.RecalculateBounds();
        f.sharedMesh=PassazhContacts.Save(copy);
        // The source scene stores a second, separately imported copy for physics.
        // Keep the new window openings and raised slab in that copy as well.
        foreach(var hit in f.GetComponents<MeshCollider>())hit.sharedMesh=copy;
        return cuts;
    }

    // Keep floor debris but discard the gauges and pipes batched with the
    // original drums. These assemblies no longer have anything to mount on.
    static int RetireFittings(MeshFilter f){
        var src=f.sharedMesh;
        var world=src.vertices.Select(v=>f.transform.TransformPoint(v)).ToArray();
        var tri=src.triangles;
        var keep=new List<int>(tri.Length);
        for(int i=0;i<tri.Length;i+=3){
            var p=(world[tri[i]]+world[tri[i+1]]+world[tri[i+2]])/3;
            if(p.y>.105f)continue;
            keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);
        }
        if(keep.Count==tri.Length)return 0;
        if(keep.Count==0)UnityEngine.Object.DestroyImmediate(f.gameObject);
        else{
            if(src.subMeshCount!=1)throw new InvalidOperationException(src.name);
            var copy=UnityEngine.Object.Instantiate(src);
            copy.name=src.name;
            copy.triangles=keep.ToArray();
            f.sharedMesh=PassazhContacts.Save(copy);
        }
        return (tri.Length-keep.Count)/3;
    }

    int paneCount;
    void Window(Side wall,float mid,float width,float sill,float head,int nx,int ny){
        float a=mid-width*.5f,b=mid+width*.5f;
        wall.openings.Add(Rect.MinMaxRect(a,sill,b,head));
        void Strip(float u,float v,float l,float h,float d,float e)=>wall.Block(iron,u,v,l,h,d,e);
        wall.Block(stone,a-.16f,b+.16f,head,head+.185f,.048f,.104f);
        wall.Block(stone,a-.083f,b+.083f,sill-.103f,sill+.006f,-.176f,.183f);
        wall.Block(zinc,a-.085f,b+.085f,sill+.006f,sill+.024f,.052f,.193f);
        Strip(a-.033f,a+.045f,sill+.02f,head,-.126f,.077f);
        Strip(b-.045f,b+.033f,sill+.02f,head,-.126f,.077f);
        Strip(a+.045f,b-.045f,sill+.02f,sill+.084f,-.114f,.061f);
        Strip(a+.045f,b-.045f,head-.063f,head,-.114f,.061f);
        float step=(width-.09f)/nx, rise=(head-sill-.147f)/ny;
        for(int i=1;i<nx;i++){
            float x=a+.045f+step*i;
            float w=i*2==nx?.031f:.0185f;
            Strip(x-w,x+w,sill+.084f,head-.063f,-.078f,.033f);
            Strip(x-w-.006f,x+w+.006f,sill+.084f,head-.063f,.032f,.048f);
        }
        for(int j=1;j<ny;j++){
            float y=sill+.084f+rise*j;
            float w=j%3==0?.043f:.023f;
            Strip(a+.045f,b-.045f,y-w,y+w,-.089f,.036f);
        }
        for(int i=0;i<nx;i++)for(int j=0;j<ny;j++){
            float x=a+.045f+step*i,y=sill+.084f+rise*j;
            // Each pane terminates inside its own glazing bar.
            wall.Light(panes,zinc,x,x+step,y,y+rise,-.021f,j==ny-1&&i==nx/2);
            paneCount++;
        }
    }

    void Elevation(Side wall,params float[] posts){
        float h=wall.height;
        var xs=new SortedSet<float>{0,wall.width};
        var ys=new SortedSet<float>{0,.48f,4.05f,h};
        foreach(var opening in wall.openings){
            xs.Add(opening.xMin);xs.Add(opening.xMax);
            ys.Add(opening.yMin);ys.Add(opening.yMax);
        }
        var x=xs.ToArray();var y=ys.ToArray();
        for(int i=1;i<x.Length;i++)for(int j=1;j<y.Length;j++){
            var mid=new Vector2((x[i-1]+x[i])*.5f,(y[j-1]+y[j])*.5f);
            if(wall.openings.Any(w=>w.Contains(mid)))continue;
            // Ground level retains the original load bearing wall. Upper panels
            // also form the inside of the raised boiler hall.
            bool plinth=mid.y<.48f;
            wall.Block(plinth?stone:brick,x[i-1],x[i],y[j-1],y[j],mid.y>=4.05f?-.19f:-.016f,plinth?.092f:.062f);
        }
        foreach(float post in posts){
            wall.Block(pier,post-.19f,post+.19f,.44f,h-.28f,.041f,.185f);
            wall.Block(stone,post-.221f,post+.221f,0,.51f,.056f,.204f);
            wall.Block(stone,post-.222f,post+.222f,h-.445f,h-.302f,.056f,.214f);
        }
        wall.Block(pier,0,wall.width,h-.311f,h-.188f,.057f,.132f);
        wall.Block(stone,0,wall.width,h-.184f,h-.037f,.04f,.194f);
        wall.Block(zinc,-.022f,wall.width+.022f,h-.037f,h+.01f,-.215f,.216f);
    }

    void Drain(Side side,float line){
        float top=side.height-.24f;
        V P(float y,float d)=>side.At(line,y,d);
        zinc.Pipe(P(.49f,.199f),P(top,.199f),.067f);
        zinc.Pipe(P(.52f,.199f),P(.297f,.436f),.067f);
        zinc.Pipe(P(.297f,.436f),P(.21f,.436f),.067f);
        for(float y=.64f;y<top-.19f;y+=1.38f){
            iron.Pipe(P(y,.199f),P(y+.052f,.199f),.074f);
            side.Block(iron,line-.05f,line+.05f,y,y+.043f,.052f,.16f);
        }
        side.Block(zinc,line-.146f,line+.146f,top-.187f,top+.036f,.105f,.28f);
    }

    void RoofSeal(){
        // A two-sided square flashing around the circular flue closes the
        // penetration at the actual roof elevation. The flue remains hollow.
        V Point(float a,float y,float r,bool square){
            var v=new V(Mathf.Cos(a),0,Mathf.Sin(a));
            if(square)v/=Mathf.Max(Mathf.Abs(v.x),Mathf.Abs(v.z));
            return StackCentre+Up*y+v*r;
        }
        for(int i=0;i<64;i++){
            float a=2*Mathf.PI*i/64,b=2*Mathf.PI*(i+1)/64;
            V A(float y,float r,bool square=false)=>Point(a,y,r,square);
            V B(float y,float r,bool square=false)=>Point(b,y,r,square);
            var normal=(A(0,1)-StackCentre).normalized;
            zinc.Quad(A(Roof+.016f,1.83f,true),B(Roof+.016f,1.83f,true),B(Roof+.23f,1.559f),A(Roof+.23f,1.559f),Up);
            iron.Quad(A(Ceiling-.012f,1.72f,true),B(Ceiling-.012f,1.72f,true),B(Ceiling-.012f,1.538f),A(Ceiling-.012f,1.538f),-Up);
            iron.Quad(A(Roof+.215f,1.58f),B(Roof+.215f,1.58f),B(Roof+.315f,1.58f),A(Roof+.315f,1.58f),normal);
            iron.Quad(A(Roof+.315f,1.58f),B(Roof+.315f,1.58f),B(Roof+.321f,1.52f),A(Roof+.321f,1.52f),Up);
        }
    }

    void Services(){
        // Pitched-web trusses, spanning the same clear distance as the old hall.
        foreach(float z in new[]{50.46f,55.55f,60.0f,65.48f}){
            V P(int i,float y)=>new V(-64.89f+11.78f*i/10,y,z);
            iron.Beam(P(0,5.48f),P(10,5.48f),.123f,.13f);
            iron.Beam(P(0,6.27f),P(10,6.27f),.166f,.18f);
            for(int i=0;i<10;i++)
                iron.Beam(P(i,i%2==0?5.48f:6.27f),P(i+1,i%2==0?6.27f:5.48f),.066f,.068f);
            foreach(int i in new[]{0,10})iron.Beam(P(i,5.41f),P(i,6.29f),.174f,.145f);
        }
        // Lighting rails are above the service aisle, clear of the pump risers.
        foreach(float x in new[]{-59.51f,-54.42f}){
            iron.Beam(new V(x,5.36f,50.4f),new V(x,5.36f,65.55f),.115f,.122f);
            foreach(float z in x< -58?new[]{53.2f,58.4f,62.2f}:new[]{54.1f,62.18f})
                foreach(float d in new[]{-.38f,.38f})
                    iron.Pipe(new V(x,4.02f,z+d),new V(x,5.37f,z+d),.012f,8);
        }
        // Both horizontal boilers discharge into the header at the west wall.
        const float header=-62.26f;
        V Flue(float y,float z)=>new V(header,y,z);
        dark.Pipe(Flue(4.5f,52.8f),Flue(4.5f,62.6f),.318f,24);
        dark.Pipe(Flue(4.5f,62.6f),new V(-58.31f,4.5f,62.6f),.32f,24);
        foreach(float z in new[]{53.12f,60.54f}){
            dark.Pipe(Flue(2.84f,z),Flue(4.51f,z),.221f,24);
            foreach(float y in new[]{3.13f,4.09f})iron.Pipe(Flue(y,z),Flue(y+.073f,z),.271f,24);
            foreach(float offset in new[]{-.074f,.074f})iron.Pipe(Flue(4.5f,z+offset),Flue(4.5f,z+offset+.033f),.34f,24);
        }
        foreach(float z in new[]{55.55f,60f}){
            iron.Pipe(Flue(4.5f,z-.052f),Flue(4.5f,z+.052f),.351f);
            iron.Beam(Flue(4.77f,z),Flue(5.5f,z),.063f,.072f);
        }
        foreach(float z in new[]{52.8f,62.6f}){
            var point=Flue(4.5f,z);
            for(int i=0;i<24;i++){
                V Rim(int j)=>point+.318f*new V(Mathf.Cos(j*Mathf.PI/12),Mathf.Sin(j*Mathf.PI/12),0);
                dark.Quad(point,Rim(i+1),Rim(i),point,z<55?V.back:V.forward);
            }
        }
        // The imported factory skid has a 600 mm gap below its steel bedplate.
        // Leave the return pipe to its west at floor level.
        stone.Box(new V(-56.80f,0,54.05f),V.right*1.50f,Up*.605f,V.forward*4.32f);
        // The capped branch projects beyond the pump foundation.
        foreach(float z in new[]{52.56f,53.79f}){
            stone.Box(new V(-57.21f,0,z-.082f),V.right*.385f,Up*.086f,V.forward*.164f);
            iron.Pipe(new V(-57.02f,.21f,z-.035f),new V(-57.02f,.21f,z+.035f),.143f,24);
        }
        foreach(float z in new[]{54.18f,56.2f,58.24f}){
            foreach(float x in new[]{-56.714f,-55.39f}){
                iron.Pipe(new V(x,.60f,z),new V(x,.65f,z),.051f,6);
                zinc.Pipe(new V(x,.65f,z),new V(x,.683f,z),.025f,8);
            }
        }
    }

    // Orient shapes in the normalized stock model's local frame. A single
    // envelope would block empty space over the floor pipe and between risers.
    internal static void EquipmentContacts(GameObject obj,string mode,V size){
        void Add(V p,V extent){
            var box=obj.AddComponent<BoxCollider>();
            box.center=p;box.size=extent;
        }
        if(mode=="boiler"){
            if(Mathf.Abs(size.x-5.264f)>.01f)throw new InvalidOperationException("Unexpected boiler length");
            Add(new V(-.28f,1.14f,-.04f),new V(4.64f,2.28f,2.23f));
            Add(new V(2.29f,1.95f,-.04f),new V(.64f,.43f,.43f));
            foreach(float x in new[]{-1.98f,1.21f})Add(new V(x,2.66f,-.05f),new V(1.11f,.86f,1.98f));
            return;
        }
        if(Mathf.Abs(size.x-6.866f)>.01f)throw new InvalidOperationException("Unexpected pump run");
        Add(new V(-.32f,1.45f,.13f),new V(4.28f,1.70f,1.36f));
        Add(new V(-1.91f,3.21f,0),new V(.44f,2.02f,1.96f));
        Add(new V(-2.87f,1.53f,.12f),new V(.77f,3.06f,.61f));
        Add(new V(-2.87f,2.77f,.87f),new V(.67f,.55f,.81f));
        Add(new V(.59f,.21f,-.82f),new V(5.61f,.26f,.26f));
        foreach(float x in new[]{-1.54f,.24f,1.34f})
            Add(new V(x,.87f,-.82f),new V(.26f,1.38f,.26f));
    }

    void ReturnToWall(float y,float sign){
        const float radius=.1635f, bend=.24f, z=49.687f;
        var tangent=V.right*sign;
        var origin=new V(-50.12f+sign*1.7f,y,z);
        V Sweep(int i)=>tangent*Mathf.Sin(i*Mathf.PI/20)-V.forward*Mathf.Cos(i*Mathf.PI/20);
        V Ring(int i,int j){
            float theta=j*Mathf.PI/12;
            return origin+V.forward*bend+Sweep(i)*(bend+radius*Mathf.Cos(theta))+Up*(radius*Mathf.Sin(theta));
        }
        for(int i=0;i<10;i++)for(int j=0;j<24;j++){
            float a=(j+.5f)*Mathf.PI/12;
            iron.Quad(Ring(i,j),Ring(i+1,j),Ring(i+1,j+1),Ring(i,j+1),
                Sweep(i)*Mathf.Cos(a)+Up*Mathf.Sin(a));
        }
        iron.Pipe(origin-tangent*.055f,origin+tangent*.016f,.171f,24);
        var exit=origin+(tangent+V.forward)*bend;
        iron.Pipe(exit,exit+V.forward*.09f,radius,24);
        iron.Pipe(exit,exit+V.forward*.053f,.195f,24);
        for(int j=0;j<24;j++){
            V Rim(int k)=>Up*Mathf.Sin(k*Mathf.PI/12)+V.right*Mathf.Cos(k*Mathf.PI/12);
            iron.Quad(exit+Rim(j)*radius,exit+Rim(j)*.195f,exit+Rim(j+1)*.195f,exit+Rim(j+1)*radius,V.back);
        }
    }

    void Build(GameObject[] roots,Transform root){
        var front=new Side(-65,50,V.right,12,Head);
        var west=new Side(-65,66,V.back,16,Head);
        var back=new Side(-53,66,V.left,12,Head);
        var cheek=new Side(-53,50,V.forward,16,Head);
        var annex=new Side(-53,50,V.right,12,4.38f);
        var east=new Side(-41,50,V.forward,16,4.38f);
        var rear=new Side(-41,66,V.left,12,4.38f);
        front.openings.Add(Rect.MinMaxRect(4.10f,0,7.90f,3.2f));
        annex.openings.Add(Rect.MinMaxRect(8,0,10,2.2f));
        // The tall panes light the work floor. The centre fanlight clears the canopy.
        Window(front,2.05f,2.56f,1.04f,5.86f,4,7);
        Window(front,6,3.68f,4.32f,5.86f,6,2);
        Window(front,9.95f,2.56f,1.04f,5.86f,4,7);
        foreach(float u in new[]{2.68f,8,13.32f}){
            Window(west,u,3.56f,2.21f,5.86f,5,5);
            Window(cheek,u,3.56f,4.61f,5.86f,5,2);
        }
        Window(back,9,3.45f,2.21f,5.86f,5,5);
        Window(back,3,3.45f,4.4f,5.86f,5,2);
        Window(annex,9,2.73f,2.88f,3.8f,4,2);
        foreach(float u in new[]{3.96f,12})Window(east,u,3.56f,1.74f,3.55f,5,3);
        foreach(float u in new[]{3f,9f})Window(rear,u,2.78f,1.91f,3.55f,4,3);
        var sides=new List<Side>{front,west,back,annex,east,rear};
        var filters=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.sharedMesh).ToArray();
        var reference=filters.First(f=>f.sharedMesh.name=="a:01|a:01|wall").GetComponent<BallisticCollider>();
        var metal=filters.First(f=>f.sharedMesh.name=="Д179|a:01|door").GetComponent<BallisticCollider>();
        int cut=0,roof=0,cleared=0,retired=0;
        var rooms=new HashSet<string>{"a:01","a:02","a:03","a:04","a:Л7"};
        foreach(var f in filters){
            if(!f)continue;
            string key=f.sharedMesh.name;
            // Obsolete eaves and two standalone piers from the old yard.
            if(key=="a:01|a:01|edge" || key=="s:25-01|s:25|part" || key=="s:25-02|s:25|part"){
                UnityEngine.Object.DestroyImmediate(f.gameObject);
                continue;
            }
            if(key.StartsWith("27|a:01|") || key.StartsWith("37|a:01|") || key.StartsWith("46|a:01|")){
                retired+=RetireFittings(f);
                continue;
            }
            if(key.StartsWith("48|boilers|")){
                UnityEngine.Object.DestroyImmediate(f.gameObject);
                continue;
            }
            if(key.StartsWith("a:01-") && (key.EndsWith("|a:01|part") || key.EndsWith("|a:01|top"))){
                UnityEngine.Object.DestroyImmediate(f.gameObject);cleared++;
                continue;
            }
            if(key=="a:01|a:01|cap" || key=="a:01|a:01|soffit"){
                roof+=Cut(f,sides,true);
                continue;
            }
            var p=key.Split('|');
            if(p.Length!=3 || !rooms.Contains(p[0]) || p[0]!=p[1])continue;
            if(p[2]=="wall" || p[2]=="skin" || p[2]=="chipped")cut+=Cut(f,sides,false);
        }
        if(cut==0||roof==0||cleared!=18||retired==0)throw new InvalidOperationException($"Unexpected plant geometry {cut}/{roof}/{cleared}/{retired}");
        Elevation(front,.19f,3.69f,8.31f,11.81f);
        Elevation(west,.19f,5.34f,10.66f,15.81f);
        Elevation(back,.19f,6,11.81f);
        // Only the part rising above the service wing is an exterior wall.
        cheek.openings.Add(Rect.MinMaxRect(0,0,16,4.05f));
        Elevation(cheek);
        Elevation(annex,6,11.81f);
        Elevation(east,.19f,8,15.81f);
        Elevation(rear,.19f,6,11.81f);
        Drain(front,.56f);Drain(west,10.26f);Drain(back,5.55f);
        Drain(annex,11.33f);Drain(east,8.47f);Drain(rear,5.57f);
        // Cradles and short wall returns for both district heating pipes.
        foreach(float y in new[]{1.139f,1.564f}){
            ReturnToWall(y,-1);
            ReturnToWall(y,1);
            foreach(float x in new[]{-51.71f,-50.12f,-48.53f}){
                iron.Pipe(new V(x-.035f,y,49.687f),new V(x+.035f,y,49.687f),.182f);
                iron.Beam(new V(x,y-.19f,49.47f),new V(x,y-.19f,50),.06f,.067f);
            }
        }
        RoofSeal();
        Services();
        brick.Save(root,reference,true);
        pier.Save(root,reference,true);
        stone.Save(root,reference,true);
        iron.Save(root,metal,true);
        zinc.Save(root,metal,true);
        panes.Save(root,reference,false);
        dark.Save(root,metal,true);
        Debug.Log($"PASSAZH BOILER cuts={cut} roof={roof} stack={StackCentre} panes={paneCount} cleared={cleared}");
    }

    internal static void Install(GameObject[] roots,Transform yard)=>new PassazhBoiler().Build(roots,yard);
}

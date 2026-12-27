using System.Numerics;
using System.IO.Compression;
using V = System.Numerics.Vector3;

internal static class Bake {
    // All bounds are in scene space. A set bit is a proof of occlusion, not a sampled miss.
    readonly record struct Box(V C, V H) {
        public Box Union(Box b) {
            V lo=V.Min(C-H,b.C-b.H), hi=V.Max(C+H,b.C+b.H);
            return new Box((lo+hi)*.5f,(hi-lo)*.5f+new V(.0005f));
        }
    }
    readonly record struct Plane(V N, V Abs, float D) {
        public Plane(V n,V p):this(n,V.Abs(n),V.Dot(n,p)+.024f){}
        public int Side(in Box b) {
            float x=V.Dot(N,b.C)-D, r=V.Dot(Abs,b.H);
            return x < -r ? 0 : x > r ? 2 : 1;
        }
    }
    readonly record struct Edge(V P,V T) {
        public Plane Wedge(in Box eye,V away,float depth,float depthError) {
            // Worst-case edge slope for every point of the eye cell.
            float a=V.Dot(T,eye.C-P)-V.Dot(V.Abs(T),eye.H);
            return new Plane(T+away*(a/(depth+(a>0?depthError:-depthError))),P);
        }
    }
    record Face(V N,V C,float Area,bool Quad,Edge A,Edge B,Edge D,Edge E);
    struct Node { public Box Box; public int End,First; }
    static Node[] tree=null!;
    static int used;
    static Box[] items=null!;
    static Face[] faces=null!;
    static readonly float[] Y={-5,-.74f,.74f,2.45f,4.3f,6.85f,8.8f,11.8f,16.4f,24f};
    const int Radius=128, Step=4, Width=Radius*2/Step;
    static int Tree(int start,int count) {
        int i=used++;
        if(count==1)tree[i].Box=items[start];
        else {
            int a=Tree(start,count/2), b=Tree(start+count/2,count-count/2);
            tree[i].Box=tree[a].Box.Union(tree[b].Box);
        }
        tree[i].End=used; tree[i].First=start;
        return i;
    }
    static V Vec(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static void Write(BinaryWriter w,V v){w.Write(v.X);w.Write(v.Y);w.Write(v.Z);}
    static Edge ReadEdge(BinaryReader r)=>new(Vec(r),Vec(r));
    sealed class Solver {
        readonly float[] scores=new float[faces.Length];
        readonly int[] ids=new int[faces.Length];
        public byte[] Mask(in Box eye) {
            var bits=new byte[(items.Length+7)>>3];
            int count=0;
            for(int i=0;i<faces.Length;i++){
                Face f=faces[i];
                V d=f.C-eye.C;
                float depth=Math.Abs(V.Dot(f.N,d));
                if(depth<V.Dot(V.Abs(f.N),eye.H)+.58f)continue;
                float s=f.Area*depth/(d.LengthSquared()*d.Length());
                if(s<.00014f)continue;
                scores[count]=-s;ids[count++]=i;
            }
            Array.Sort(scores,ids,0,count);
            for(int k=0;k<Math.Min(count,400);k++) {
                Face f=faces[ids[k]];
                float z=V.Dot(f.N,f.C-eye.C);
                V away=z>0?f.N:-f.N;
                float h=V.Dot(V.Abs(f.N),eye.H);
                z=Math.Abs(z);
                Plane back=new(away,f.C),a=f.A.Wedge(eye,away,z,h),b=f.B.Wedge(eye,away,z,h),
                      d=f.D.Wedge(eye,away,z,h),e=f.Quad?f.E.Wedge(eye,away,z,h):default;
                for(int i=0;i<used;){
                    ref var node=ref tree[i];ref var box=ref node.Box;
                    int m=back.Side(box);
                    if(m==0||(m*=a.Side(box))==0||(m*=b.Side(box))==0||(m*=d.Side(box))==0||
                        (f.Quad&&(m*=e.Side(box))==0)){ i=node.End;continue; }
                    if(m!=(f.Quad?32:16)){i++;continue;}
                    int end=node.First+(node.End-i+1)/2;
                    for(int j=node.First;j<end;j++)bits[j>>3]|=(byte)(1<<(j&7));
                    i=node.End;
                }
            }
            return bits;
        }
    }
    static ulong Fingerprint() {
        ulong total=0;
        foreach(var f in faces){
            ulong h=14695981039346656037UL;
            void Add(float x){h=unchecked((h^(uint)(int)Math.Round(x*1024))*1099511628211UL);}
            void Point(V p){Add(p.X);Add(p.Y);Add(p.Z);}
            Point(f.A.P);Point(f.B.P);Point(f.D.P);if(f.Quad)Point(f.E.P);
            total=unchecked(total+h);
        }
        return total;
    }
    // Merge only full tiles, never a room's bounding box. A tile is inside one
    // convex source polygon iff its four corners are inside all edge halfspaces.
    static IEnumerable<Face> Slab(float height) {
        const int half=192,n=2*half;
        const float unit=.5f;
        bool[,] full=new bool[n,n];
        foreach(var f in faces){
            if(Math.Abs(f.C.Y-height)>.0001f || Math.Abs(f.N.Y)<.999999f)continue;
            Edge[] edges=f.Quad?[f.A,f.B,f.D,f.E]:[f.A,f.B,f.D];
            if(edges.Any(e=>Math.Abs(e.P.Y-height)>.0001f))continue;
            int x0=Math.Max(0,half+(int)Math.Floor(edges.Min(e=>e.P.X)/unit));
            int x1=Math.Min(n,half+(int)Math.Ceiling(edges.Max(e=>e.P.X)/unit));
            int z0=Math.Max(0,half+(int)Math.Floor(edges.Min(e=>e.P.Z)/unit));
            int z1=Math.Min(n,half+(int)Math.Ceiling(edges.Max(e=>e.P.Z)/unit));
            for(int z=z0;z<z1;z++)for(int x=x0;x<x1;x++) {
                V c=new V((x-half+.5f)*unit,height,(z-half+.5f)*unit);
                bool ok=true;
                foreach(var e in edges)
                    if(V.Dot(e.T,c-e.P)<(Math.Abs(e.T.X)+Math.Abs(e.T.Z))*(unit/2)){ok=false;break;}
                if(ok)full[z,x]=true;
            }
        }
        // Maximal horizontal runs extended through successive rows.
        int[] left=new int[n],right=new int[n],depth=new int[n];Array.Fill(right,n);
        var all=new HashSet<(int x0,int x1,int z0,int z1)>();
        for(int z=0;z<n;z++){
            int lo=0,hi=n;
            for(int x=0;x<n;x++){
                if(full[z,x]){left[x]=Math.Max(left[x],lo);depth[x]++;}
                else{left[x]=depth[x]=0;lo=x+1;}
            }
            for(int x=n-1;x>=0;x--){
                if(!full[z,x]){right[x]=n;hi=x;continue;}
                right[x]=Math.Min(right[x],hi);
                if(depth[x]<8||right[x]-left[x]<8)continue;
                int j=left[x];
                if(z<n-1)while(j<right[x]&&full[z+1,j])j++;
                if(j<right[x])all.Add((left[x],right[x],z+1-depth[x],z+1));
            }
        }
        foreach(var r in all.OrderByDescending(r=>(r.x1-r.x0)*(r.z1-r.z0)).ThenBy(r=>r).Take(100)){
            float a=(r.x0-half)*unit,b=(r.x1-half)*unit,c=(r.z0-half)*unit,d=(r.z1-half)*unit;
            V p=new V(a,height,c),q=new V(b,height,d);
            yield return new Face(V.UnitY,(p+q)*.5f,(b-a)*(d-c),true,
               new Edge(p,V.UnitX),new Edge(p,V.UnitZ),new Edge(q,-V.UnitX),new Edge(q,-V.UnitZ));
        }
    }
    static int Main(string[] args) {
        if(args.Length!=2){Console.Error.WriteLine("Usage: VisibilityBake PassageStatic.bin Data/cells131.bin");return 2;}
        using(var r=new BinaryReader(File.OpenRead(args[0]))) {
            faces=new Face[r.ReadInt32()];items=new Box[r.ReadInt32()];
            for(int i=0;i<faces.Length;i++)
                faces[i]=new Face(Vec(r),Vec(r),r.ReadSingle(),r.ReadBoolean(),ReadEdge(r),ReadEdge(r),ReadEdge(r),ReadEdge(r));
            for(int i=0;i<items.Length;i++){items[i]=new Box(Vec(r),Vec(r));r.ReadInt32();}
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
        }
        tree=new Node[items.Length*2];Tree(0,items.Length);
        Console.WriteLine($"{items.Length} objects, {faces.Length} surfaces, hash {Fingerprint():x16}, bounds {tree[0].Box}");
        ulong fingerprint=Fingerprint();
        var merged=new[]{0f,4.2f,8.9f}.SelectMany(Slab).ToArray();
        Console.WriteLine($"{merged.Length} additional covered rectangles");
        faces=faces.Concat(merged).ToArray();
        int count=Width*Width*(Y.Length-1);
        var cells=new byte[count][];
        Parallel.For(0,count,new ParallelOptions{MaxDegreeOfParallelism=Math.Max(1,Environment.ProcessorCount-2)},()=>new Solver(),(i,_,s)=>{
            int x=i%Width,z=i/Width%Width,y=i/(Width*Width);
            V center=new V((x+.5f)*Step-Radius,(Y[y]+Y[y+1])*.5f,(z+.5f)*Step-Radius);
            V half=new V(Step*.5f,(Y[y+1]-Y[y])*.5f,Step*.5f);
            cells[i]=s.Mask(new Box(center,half+new V(.05f)));
            return s;
        },s=>{});
        // Eight adjacent cells per independently inflatable page. No full-size mask allocation in game.
        using(var w=new BinaryWriter(File.Create(args[1]))) {
            w.Write(0x50565331);w.Write(fingerprint);w.Write(items.Length);
            w.Write(Width);w.Write(Step);w.Write(Y.Length);
            foreach(float y in Y)w.Write(y);
            foreach(var b in items){Write(w,b.C);Write(w,b.H);}
            for(int i=0;i<cells.Length;i+=8){
                for(int j=7;j>0;j--)
                    for(int k=0;k<cells[i+j].Length;k++)cells[i+j][k]^=cells[i+j-1][k];
                using var buf=new MemoryStream();
                using(var d=new DeflateStream(buf,CompressionLevel.Optimal,true))
                    for(int j=0;j<8;j++)d.Write(cells[i+j]);
                w.Write((int)buf.Length);w.Write(buf.GetBuffer(),0,(int)buf.Length);
            }
        }
        Console.WriteLine($"{cells.Length} cells, {new FileInfo(args[1]).Length} bytes");
        return 0;
    }
}

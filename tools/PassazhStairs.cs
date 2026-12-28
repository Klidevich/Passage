using System;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;
using Surface = PassazhBoiler.Surface;

// The three glazed public stairs. Preserve flight63, the terrazzo treads,
// half landings, basement access and the exact side of each upper exit.
internal sealed class PassazhStairs
{
    readonly Surface cast=new Surface("stairs_concrete");
    readonly Surface edge=new Surface("stairs_cap");
    static readonly V Up=V.up;
    static readonly V[] origins={
        new V(-50.12917f,0,.68611f),new V(-33.18703f,0,-25.36355f),new V(3.18703f,0,-25.36355f)
    };
    static readonly V[] axes={
        new V(-.992546f,0,-.121869f),new V(-.529919f,0,-.848048f),new V(.529919f,0,-.848048f)
    };

    // Along the local axis, the street window is at 10.05 m. Keep the basement
    // opening in place. The upper wells start farther out, with a landing on
    // the floor line across the full width of the curved window.
    const float Mirror=7.85f, Back=Mirror-5.7f, Front=Mirror+.02f;

    static Mesh MoveWell(Mesh source,Transform owner,int index){
        var m=UnityEngine.Object.Instantiate(source);
        m.name=source.name;
        var verts=m.vertices;
        var faces=m.triangles;
        V axis=axes[index],side=V.Cross(axis,Up);
        var local=verts.Select(v=>owner.TransformPoint(v)-origins[index]).ToArray();
        float Along(int k)=>V.Dot(axis,local[k]);
        float Across(int k)=>V.Dot(side,local[k]);
        bool Near(float a,float b)=>Mathf.Abs(a-b)<.006f;
        V Area(int j,V[] v)=>V.Cross(v[faces[j+1]]-v[faces[j]],v[faces[j+2]]-v[faces[j]]);
        var original=source.vertices;
        var uv=m.uv;
        var oldUV=source.uv;
        var shift=owner.InverseTransformVector(axis*(Back+.02f));
        var moved=new bool[verts.Length];
        for(int k=0;k<verts.Length;k++){
            if(!Near(Mathf.Abs(Across(k)),1.69f)||!(Near(Along(k),-.02f)||Near(Along(k),5.70f)))continue;
            moved[k]=true;
            verts[k]+=shift;
        }
        // The two small notches at the tangent of the rotunda are concave.
        // Swap the diagonal with the adjacent long triangle on each flank.
        // Keep the winding, including that of the downward-facing soffit.
        var normals=new V[faces.Length/3];
        for(int j=0;j<faces.Length;j+=3)normals[j/3]=Area(j,original);
        for(int j=0;j<faces.Length;j+=3){
            var normal=normals[j/3];
            if(V.Dot(normal,Area(j,verts))>=0)continue;
            var tri=new[]{j,j+1,j+2};
            int corner=tri.Single(a=>moved[faces[a]]);
            int outer=tri.OrderByDescending(a=>Mathf.Abs(Across(faces[a]))).First();
            int inner=tri.Single(a=>a!=corner&&a!=outer);
            bool swapped=false;
            for(int k=0;k<faces.Length;k+=3){
                if(k==j)continue;
                int shared=-1,lip=-1,start=-1;
                for(int a=k;a<k+3;a++){
                    if((original[faces[a]]-original[faces[corner]]).sqrMagnitude<1e-6f)shared=a;
                    if((original[faces[a]]-original[faces[outer]]).sqrMagnitude<1e-6f)lip=a;
                    if(moved[faces[a]]&&Near(Along(faces[a]),-.02f))start=a;
                }
                if(shared<0||lip<0||start<0)continue;
                faces[corner]=faces[start];
                faces[lip]=faces[inner];
                swapped=true;
                break;
            }
            if(!swapped)throw new InvalidOperationException("Stair rim "+source.name);
        }
        // Extrapolate the existing planar UVs to the new corners.
        for(int j=0;j<faces.Length;j+=3){
            if(V.Dot(normals[j/3],Area(j,verts))<0)throw new InvalidOperationException("Inverted stair rim "+source.name);
            if(uv.Length==0)continue;
            int a=faces[j],b=faces[j+1],c=faces[j+2];
            V x=original[b]-original[a],z=original[c]-original[a],n=V.Cross(x,z);
            if(n.sqrMagnitude<1e-9f)continue;
            var du=(oldUV[b]-oldUV[a])*(V.Dot(V.Cross(shift,z),n)/n.sqrMagnitude)
                  +(oldUV[c]-oldUV[a])*(V.Dot(V.Cross(x,shift),n)/n.sqrMagnitude);
            for(int k=j;k<j+3;k++){
                int v=faces[k];
                if(moved[v]){uv[v]+=du;moved[v]=false;}
            }
        }
        m.vertices=verts;m.triangles=faces;
        if(uv.Length>0){m.uv=uv;m.RecalculateTangents();}
        m.RecalculateBounds();
        return PassazhContacts.Save(m);
    }

    static void Landing(MeshFilter f,int index){
        var source=f.sharedMesh;
        f.sharedMesh=MoveWell(source,f.transform,index);
        foreach(var hit in f.GetComponents<MeshCollider>()){
            if(hit.sharedMesh==source)hit.sharedMesh=f.sharedMesh;
            else if(hit.sharedMesh)hit.sharedMesh=MoveWell(hit.sharedMesh,f.transform,index);
        }
    }

    // Four facade bricks extend through the jamb of the ground-floor S2
    // window. Keep the 24-vertex groups intact for the runtime rubble pass.
    static void ClearWindowReveal(MeshFilter f){
        var source=f.sharedMesh;
        var vertices=source.vertices;
        var remap=new int[vertices.Length];
        V axis=axes[1],side=V.Cross(axis,Up);
        int kept=0;
        for(int k=0;k<vertices.Length;k++){
            var p=f.transform.TransformPoint(vertices[k])-origins[1];
            float s=V.Dot(axis,p),v=V.Dot(side,p);
            bool omit=s>6.35f&&s<6.65f&&v>2.95f&&v<3.82f&&p.y>3.25f&&p.y<3.6f;
            remap[k]=omit?-1:kept++;
            if(k%24!=0 && omit!=(remap[k-1]<0))
                throw new InvalidOperationException("Split brick at S2");
        }
        var indices=source.triangles;
        int n=0;
        for(int j=0;j<indices.Length;j+=3){
            int a=remap[indices[j]],b=remap[indices[j+1]],c=remap[indices[j+2]];
            if(a<0&&b<0&&c<0)continue;
            if(a<0||b<0||c<0)throw new InvalidOperationException("Split brick face at S2");
            indices[n++]=a;indices[n++]=b;indices[n++]=c;
        }
        if(source.subMeshCount!=1||kept!=vertices.Length-96||n!=indices.Length-144)
            throw new InvalidOperationException("Unexpected brick layout at S2");
        T[] Filter<T>(T[] data)=>data.Where((_,k)=>remap[k]>=0).ToArray();
        var mesh=new Mesh {name=source.name,indexFormat=source.indexFormat};
        mesh.vertices=Filter(vertices);
        if(source.normals.Length>0)mesh.normals=Filter(source.normals);
        if(source.tangents.Length>0)mesh.tangents=Filter(source.tangents);
        if(source.colors32.Length>0)mesh.colors32=Filter(source.colors32);
        if(source.uv.Length>0)mesh.uv=Filter(source.uv);
        if(source.uv2.Length>0)mesh.uv2=Filter(source.uv2);
        Array.Resize(ref indices,n);
        mesh.triangles=indices;
        mesh.RecalculateBounds();
        f.sharedMesh=PassazhContacts.Save(mesh);
        foreach(var hit in f.GetComponents<MeshCollider>())
            if(hit.sharedMesh==source)hit.sharedMesh=f.sharedMesh;
    }

    static V Pivot(int index)=>origins[index]+axes[index]*(Mirror*.5f);

    // The Aftermath detail batches share their mesh with stationary posters
    // and litter. Rotate only the trim and debris on the old treads.
    static int ReverseDetails(MeshFilter f,int index,bool upper){
        var source=f.sharedMesh;
        var owner=f.transform;
        var v=source.vertices;
        var normals=source.normals;
        var tangents=source.tangents;
        var moved=new bool[v.Length];
        var axis=axes[index];
        var side=V.Cross(axis,Up);
        var pivot=Pivot(index);
        var turn=Quaternion.AngleAxis(180f,Up);
        var localTurn=Quaternion.Inverse(owner.rotation)*turn*owner.rotation;
        int count=0;
        for(int k=0;k<v.Length;k++){
            var point=owner.TransformPoint(v[k]);
            var delta=point-origins[index];
            float along=V.Dot(axis,delta);
            if(along<=-.05f||along>=4.2f||Mathf.Abs(V.Dot(side,delta))>=1.69f)continue;
            if(upper?(point.y<=4.3f||point.y>=8.8f):(point.y<=.1f||point.y>=4.1f))continue;
            moved[k]=true;
            count++;
            v[k]=owner.InverseTransformPoint(pivot+turn*(point-pivot));
            if(normals.Length>0)normals[k]=localTurn*normals[k];
            if(tangents.Length>0){
                V tangent=localTurn*(V)tangents[k];
                tangents[k]=new Vector4(tangent.x,tangent.y,tangent.z,tangents[k].w);
            }
        }
        if(count==0)return 0;
        var faces=source.triangles;
        for(int j=0;j<faces.Length;j+=3)
            if(moved[faces[j]]!=moved[faces[j+1]]||moved[faces[j]]!=moved[faces[j+2]])
                throw new InvalidOperationException("Split stair detail "+source.name);
        var m=UnityEngine.Object.Instantiate(source);
        m.name=source.name;
        m.vertices=v;
        if(normals.Length>0)m.normals=normals;
        if(tangents.Length>0)m.tangents=tangents;
        m.RecalculateBounds();
        f.sharedMesh=PassazhContacts.Save(m);
        foreach(var hit in f.GetComponents<MeshCollider>())
            if(hit.sharedMesh==source)hit.sharedMesh=f.sharedMesh;
        return count;
    }

    static void Reverse(MeshFilter f,int index){
        if(f.sharedMesh.name.EndsWith("|stairs") &&
           f.GetComponentsInChildren<BoxCollider>(true).Count(c=>c.name=="flight63")!=3)
            throw new InvalidOperationException("Missing stair ramps "+f.sharedMesh.name);
        // Keep the original ramps, treads, enamel and terrazzo in register.
        f.transform.RotateAround(Pivot(index),Up,180f);
    }

    internal static void CheckRoutes(Action<float,float,float,float,float,float,float> walk){
        for(int i=0;i<axes.Length;i++){
            V d=axes[i],n=V.Cross(d,Up);
            V P(float s,float v)=>origins[i]+s*d+v*n;
            void Path(V a,V b,float from,float to,float limit)=>walk(a.x,a.z,b.x,b.z,from,to,limit);
            V low=P(8.52f,-.83f),high=P(8.52f,.83f);
            Path(low,high,0,4.2f,19);
            Path(high,low,4.2f,0,19);
            if(i!=0){
                Path(low,high,4.2f,8.9f,19);
                Path(high,low,8.9f,4.2f,19);
                V door=P(1.40f,i==2?-2.36f:2.36f);
                Path(high,door,8.9f,8.9f,15);
                Path(door,P(-3.28f,0),8.9f,8.9f,8);
            }
            foreach(float floor in new[]{0f,4.2f}){
                foreach(float sign in new[]{-1f,1f}){
                    V mid=P(3.8f,2.38f*sign);
                    V glass=P(8.82f,1.42f*sign);
                    Path(P(-3.34f,0),mid,floor,floor,10);
                    Path(mid,glass,floor,floor,8);
                    // Ground level has the entrance and its open leaves here.
                    Path(glass,P(floor==0?8.74f:9.43f,0),floor,floor,floor==0?5:3);
                }
            }
        }
    }

    void Guard(V a,V b,bool pierced){
        var run=b-a;
        var n=V.Cross(run,Up).normalized;
        void Panel(Surface s,float h,float height,float width,float start=0,float end=1){
            s.Box(a+Up*h-n*(width*.5f)+start*run,run*(end-start),Up*height,n*width);
        }
        // Broad cast stringer and a continuous cap. Rectangular lights on
        // the level returns leave a view of the wraparound glazing.
        if(!pierced)Panel(cast,-.145f,1.016f,.114f);
        else {
            Panel(cast,-.069f,.479f,.114f);
            Panel(cast,.766f,.105f,.114f);
            int count=Mathf.Max(2,Mathf.RoundToInt(run.magnitude/.45f));
            for(int i=0;i<=count;i++){
                float half=i==0||i==count?.24f:.128f;
                Panel(cast,.41f,.356f,.114f,Mathf.Max(0,(i-half)/count),Mathf.Min(1,(i+half)/count));
            }
        }
        Panel(edge,.871f,.053f,.143f);
        Panel(cast,.924f,.025f,.123f);
    }

    // The treads stop 68/69 mm short of the centre line. Each sloping
    // cheek extends to that line and down to its own sloping soffit.
    // The two caps meet at half a riser, including at the gallery turn.
    void Cheek(V a,V b,float baseA,float baseB){
        V n=V.Cross(b-a,Up).normalized;
        V w=n*.132f,lo=a+Up*(baseA-a.y),hi=b+Up*(baseB-b.y);
        V c=a+Up*.871f,d=b+Up*.871f;
        cast.Quad(lo,hi,d,c,-n);
        cast.Quad(lo+w,hi+w,d+w,c+w,n);
        cast.Quad(lo,hi,hi+w,lo+w,-Up);
        cast.Quad(lo,c,c+w,lo+w,a-b);
        cast.Quad(hi,d,d+w,hi+w,b-a);
        edge.Box(c,b-a,Up*.053f,n*.143f);
        cast.Box(a+Up*.924f,b-a,Up*.025f,n*.123f);
    }

    // A continuous bullnose closes the two ends of the parapet without
    // leaving a daylight slit, or extending across the walking line.
    void Turn(V centre,V outwards,float bottom){
        V side=V.Cross(outwards,Up);
        void Arc(Surface s,float radius,float low,float high){
            V a=centre+Up*low,b=centre+Up*high;
            V prev=-side*radius;
            for(int j=1;j<=10;j++){
                float t=Mathf.PI*(j*.1f-.5f);
                V next=radius*(outwards*Mathf.Cos(t)+side*Mathf.Sin(t));
                s.Quad(a+prev,a+next,b+next,b+prev,(prev+next).normalized);
                s.Quad(a,a+prev,a+next,a,-Up);
                s.Quad(b,b+prev,b+next,b,Up);
                prev=next;
            }
        }
        Arc(cast,.132f,bottom-centre.y,.871f);
        Arc(edge,.143f,.871f,.924f);
        Arc(cast,.123f,.924f,.949f);
    }

    void Tower(int i){
        V axis=axes[i],side=V.Cross(axis,Up);
        V At(float s,float v,float h)=>origins[i]+axis*s+side*v+h*Up;
        // The cellar still descends from the hall, with the opposite half closed.
        // The cellar post on L2 begins at -56 mm. Seat the return 8 mm into it.
        Guard(At(-.02f,i==1?-.064f:.02f,0),At(-.02f,1.69f,0),true);
        Guard(At(5.70f,0,0),At(5.70f,1.69f,0),true);
        Guard(At(5.70f,0,0),At(Front,0,0),true);
        foreach(float sign in new[]{-1f,1f}){
            float v=sign*1.68f;
            Guard(At(-.02f,v,0),At(5.70f,v,0),true);
        }
        // Seal the low space below the foot of the up flight.
        Cheek(At(Front,-1.54f,.16f),At(5.70f,-1.54f,1.14f),-.08f,-.08f);
        for(int level=1;level<=(i==0?1:2);level++){
            bool first=level==1,continues=first&&i!=0;
            float y=first?0:4.20f,l=Mirror-(first?4f:4.14f);
            float mid=first?2.10f:6.55f,top=first?4.20f:8.90f;
            float rise=first?2.1f/13:2.35f/14;
            V start=At(Front,0,y+rise*.5f);
            V turn=At(l,0,mid+rise*.5f);
            V finish=At(Front,0,top+(continues?2.35f/28:0f));
            Cheek(start,turn,y-.15f,mid-rise-.165f);
            Cheek(turn,finish,mid-.15f,top-rise-.165f);
            // Both L2 half-landings have their soffit at mid - 190 mm.
            Turn(turn,-axis,mid-(i==1?.178f:.19f));
            Turn(finish,axis,top-.16f);
            // Outer slope, half-landing and floor edge have separate guards.
            if(first)Guard(At(5.70f,-1.606f,1.14f),At(l,-1.606f,mid),false);
            else Guard(At(Front,-1.606f,y+rise),At(l,-1.606f,mid),false);
            Guard(At(l,1.606f,mid+rise),At(Front,1.606f,top),false);
            foreach(float sign in new[]{-1f,1f}){
                Guard(At(Back+.06f,sign*1.606f,mid),At(l,sign*1.606f,mid),false);
                Guard(At(Back,sign*1.736f,top),At(Front,sign*1.736f,top),true);
            }
            Guard(At(Back+.06f,-1.64f,mid),At(Back+.06f,1.64f,mid),true);
            Guard(At(Back,-1.73f,top),At(Back,1.73f,top),true);
            if(!continues)Guard(At(Front,-1.73f,top),At(Front,0,top),true);
        }
    }

    internal static void Install(GameObject[] roots,Transform yard){
        var all=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.sharedMesh).ToArray();
        var reference=all.First(f=>f.sharedMesh.name=="s:11|s:11|floor").GetComponent<BallisticCollider>();
        PassazhStairGlass.Install(roots);
        ClearWindowReveal(all.Single(f=>f.sharedMesh.name=="27|s:01|brick"));
        int rails=0,flights=0,decks=0,details=0,signs=0;
        foreach(var f in all){
            string[] key=f.sharedMesh.name.Split('|');
            if(key.Length!=3||key[1].Length!=4||key[1][2]!='Л'||key[1][3]<'1'||key[1][3]>'3')continue;
            int index=key[1][3]-'1';
            string kind=key[2];
            if(kind=="railing"||kind=="banister"){
                if(key[1][0]=='b')continue;
                if(f.transform.childCount!=0)throw new InvalidOperationException("Unexpected stair children "+key[0]);
                if(kind=="railing")rails++;
                UnityEngine.Object.DestroyImmediate(f.gameObject);
                continue;
            }
            char storey=key[1][0];
            bool upper=storey=='2'||storey=='r';
            if(kind=="part"&&(key[0]=="1:Л1-02"||key[0]=="2:Л1-02")){
                // Neither storey has a wall to support this sign in the window bay.
                UnityEngine.Object.DestroyImmediate(f.gameObject);
                signs++;
                continue;
            }
            if(key[0]=="37"&&(storey=='1'||storey=='2'&&index!=0)&&
               (kind=="zinc"||kind=="cast"||kind=="lime"||kind=="dust"||kind=="soil")){
                details+=ReverseDetails(f,index,upper);
                continue;
            }
            if((kind=="floor"||kind=="soffit")&&storey!='b'){
                if(upper)Landing(f,index);
                decks++;
            }else if(kind=="stairs"||kind=="mosaic"||kind=="enamel"){
                if(storey!='b')Reverse(f,index);
                if(kind=="stairs")flights++;
            }
        }
        if(rails!=8||flights!=8||decks!=16)
            throw new InvalidOperationException($"Unexpected tower geometry {rails}/{flights}/{decks}");
        if(details!=66464||signs!=2)
            throw new InvalidOperationException($"Unexpected stair detail vertices {details} or signs {signs}");
        var stair=new PassazhStairs();
        for(int i=0;i<axes.Length;i++)stair.Tower(i);
        stair.cast.Save(yard,reference,true);
        stair.edge.Save(yard,reference,false);
        Debug.Log($"PASSAZH PUBLIC STAIRS guards={rails} flights={flights} deckFaces={decks} rotundas=3 reversed=5 detailVertices={details} removedSigns={signs} removedRevealBricks=4");
    }
}

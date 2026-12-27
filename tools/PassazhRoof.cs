using System;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;
using Surface = PassazhBoiler.Surface;

// The crescent in front of the two stair towers remains an open café.
// Concentrate the large air handling equipment above the former kitchens.
internal sealed class PassazhRoof
{
    const float Deck=8.9f, Cap=12.01f;
    static readonly V X=V.right, Y=V.up, Z=V.forward;
    readonly Surface plinth=new Surface("roof_cast");
    readonly Surface casework=new Surface("roof_case");
    readonly Surface sheet=new Surface("roof_sheet");
    readonly Surface frame=new Surface("roof_frame");
    readonly Surface patina=new Surface("roof_flashing");
    readonly Surface voids=new Surface("roof_shade");
    readonly Surface lining=new Surface("roof_louvres");

    static void Block(Surface s,V p,V u,float width,float height,float depth){
        var n=V.Cross(u,Y);
        s.Box(p-u*(width*.5f)-n*(depth*.5f),u*width,Y*height,n*depth);
    }

    // The top sheets fall away from the head seam. Flanges and overlapping
    // drip edges are separate from the structural collision.
    void Shed(V p,V u,float len,float depth,float rise){
        V n=V.Cross(u,Y);
        V peak=p+Y*rise;
        int count=Mathf.CeilToInt(len/.62f);
        foreach(int sign in new[]{-1,1}){
            V foot=p+sign*.5f*depth*n, v=peak-foot;
            V a=foot-.5f*len*u, b=a+u*len;
            sheet.Quad(a,b,b+v,a+v,Y);
            frame.Beam(a-Y*.029f,b-Y*.029f,.065f,.069f);
            for(int i=0;i<=count;i++){
                V low=a+u*(len*i/count);
                patina.Beam(low+Y*.013f,low+v+Y*.013f,.024f,.034f);
            }
            foreach(V end in new[]{a,b})
                frame.Quad(end,end+v,end-sign*.5f*depth*n,end,end==a?-u:u);
        }
        lining.Beam(peak-u*(len*.5f+.027f),peak+u*(len*.5f+.027f),.094f,.072f);
    }

    // Banks of louvres along the monitor with clerestory dividers.
    void Monitor(V p,V u,int bays,float width,float height){
        float len=bays*1.14f;
        V n=V.Cross(u,Y);
        Block(plinth,p,u,len+.19f,.19f,width+.19f);
        Block(casework,p+Y*.19f,u,len,height,width);
        foreach(int sign in new[]{-1,1}){
            V at=p+sign*n*(width*.5f)+Y*.29f;
            for(int i=0;i<bays;i++){
                V centre=at+u*(i-(bays-1)*.5f)*1.14f;
                Block(voids,centre+sign*.014f*n,u,1.015f,height-.16f,.023f);
                int rows=Mathf.Max(3,Mathf.FloorToInt((height-.21f)/.125f));
                for(int l=0;l<rows;l++){
                    V a=centre-.515f*u+sign*n*.026f+Y*(.115f+.123f*l);
                    V b=a+sign*n*.096f-Y*.071f;
                    lining.Quad(a,b,b+1.03f*u,a+1.03f*u,Y);
                }
                Block(patina,centre-.538f*u+sign*n*.043f,u,.053f,height-.06f,.081f);
            }
            Block(frame,at-.039f*Y+sign*.071f*n,u,len+.05f,.042f,.193f);
        }
        Shed(p+Y*(height+.192f),u,len+.26f,width+.34f,width*.137f);
    }

    void Extract(V p,float size,float height){
        float w=2*size;
        Block(plinth,p,X,w+.32f,.17f,w+.32f);
        Block(frame,p+Y*.17f,X,w+.18f,.084f,w+.18f);
        V foot=p+Y*.254f, rim=foot+height*Y;
        casework.Pipe(foot,rim,size,20);
        for(int i=0;i<=2;i++){
            V joint=foot+Y*((height-.05f)*i*.5f);
            patina.Pipe(joint,joint+Y*.05f,size+.035f,20);
        }
        // Dark throat, four steel supports and a rolled conical rain cap.
        V top=rim+Y*size*.70f;
        for(int i=0;i<20;i++){
            V Edge(int j){
                float a=j*Mathf.PI/10;
                return X*Mathf.Cos(a)+Z*Mathf.Sin(a);
            }
            V a=Edge(i),b=Edge(i+1);
            voids.Quad(rim+size*a,rim+size*b,rim,rim+size*a,Y);
            if(i%5==0)frame.Pipe(rim+size*a*.92f,top+size*a*.92f+Y*size*.20f,.026f,6);
            V e=top+size*1.46f*a, f=top+size*1.46f*b;
            sheet.Quad(e,f,top+Y*size*.58f,e,Y);
            patina.Quad(e,f,f-Y*.052f,e-Y*.052f,a+b);
        }
    }

    // Raised rectangular ducts with separate collars, stand-offs and feet.
    void Duct(V p,V u,float length,float width){
        V n=V.Cross(u,Y);
        Block(sheet,p+.31f*Y,u,length,.58f,width);
        int pieces=Mathf.CeilToInt(length/1.26f);
        for(int i=0;i<=pieces;i++){
            V at=p+(length*(i/(float)pieces-.5f))*u;
            Block(patina,at+.286f*Y,u,.045f,.633f,width+.056f);
            if(i%2!=0 && i!=pieces)continue;
            Block(frame,at+Y*.215f,u,.122f,.076f,width+.25f);
            foreach(float sign in new[]{-.5f,.5f}){
                V leg=at+sign*width*n;
                Block(frame,leg,u,.11f,.218f,.095f);
                Block(voids,leg,u,.35f,.036f,.27f);
            }
        }
    }
    void Roofs(){
        // Rear wing. Leave the stair passage at (-20, 12.8) clear.
        Monitor(new V(-14.35f,Deck,29.4f),Z,7,2.38f,1.13f);
        Duct(new V(-10.31f,Deck,29.09f),Z,6.54f,.96f);
        Duct(new V(-11.98f,Deck,32.02f),X,2.39f,.68f);
        Extract(new V(-10.31f,Deck,25.39f),.52f,1.39f);
        Extract(new V(-19.42f,Deck,31.72f),.47f,1.08f);
        Extract(new V(-19.42f,Deck,29.29f),.38f,.76f);
        // Long north parapet. The strip from z=10.2 to 12.8 is a through route.
        Monitor(new V(23.16f,Deck,15.46f),X,5,1.62f,.936f);
        Duct(new V(15.51f,Deck,15.46f),X,9.58f,.87f);
        Extract(new V(10.24f,Deck,15.46f),.53f,1.48f);
        Extract(new V(30.33f,Deck,15.46f),.44f,1.03f);
        Extract(new V(32.38f,Deck,15.46f),.38f,1.23f);
        Monitor(new V(-10.92f,Deck,7.44f),X,4,1.5f,.84f);
        // Low secondary relief vents follow the curve, clear of the two
        // main stair doors, gallery bridges and the terrace furniture.
        foreach(int side in new[]{-1,1}){
            V Polar(float angle){
                float a=angle*Mathf.Deg2Rad;
                return new V(-15,Deck,5)+new V(side*Mathf.Cos(a),0,-Mathf.Sin(a))*36.3f;
            }
            float angle=side<0?22:31;
            V tangent=new V(Mathf.Sin(angle*Mathf.Deg2Rad),0,side*Mathf.Cos(angle*Mathf.Deg2Rad));
            Monitor(Polar(angle),tangent,side<0?4:3,1.22f,.64f);
            Extract(Polar(side<0?36:14),.367f,.79f);
            Extract(Polar(side<0?39:17),.296f,.62f);
        }
        // Equipment on the existing air plant and stair bulkheads.
        Monitor(new V(5.1f,Cap,15.42f),X,3,1.49f,.69f);
        Extract(new V(-19.74f,Cap,15.7f),.59f,1.49f);
        Extract(new V(-19.74f,Cap,21.6f),.43f,.91f);
        Extract(new V(36.56f,Cap,7.83f),.37f,.77f);
        foreach(float side in new[]{-1f,1f}){
            V p=new V(-15+side*19.68f,Cap,-28.31f);
            V u=new V(.86f,0,.51f*side).normalized;
            Monitor(p,u,2,1.23f,.58f);
        }
    }
    // The openings at x=14 belonged to an old enclosed stair. Remove their
    // jambs before static batching, lighting and navigation collect geometry.
    // These meshes also hold the live stair door at x=36 and deck clutter.
    static void ClearOpenDeck(MeshFilter[] all){
        int trimmed=0;
        foreach(var f in all){
            var source=f.sharedMesh;
            string key=source.name;
            if(key=="Д170|r:01|door" || key=="Д171|r:05|door"){
                f.gameObject.SetActive(false);
                continue;
            }
            if(!(key.StartsWith("37|r:01|",StringComparison.Ordinal) ||
                 key.StartsWith("37|r:05|",StringComparison.Ordinal))) continue;
            if(!key.EndsWith("|cast") && !key.EndsWith("|frame") && !key.EndsWith("|lime"))continue;
            var z=key.StartsWith("37|r:05|",StringComparison.Ordinal)?5f:10.2f;
            var discard=source.vertices.Select(f.transform.TransformPoint)
                .Select(p=>Mathf.Abs(p.x-14)<1.25f && Mathf.Abs(p.z-z)<.2f).ToArray();
            var indices=source.triangles;
            var keep=new System.Collections.Generic.List<int>(indices.Length);
            for(int i=0;i<indices.Length;i+=3){
                if(discard[indices[i]]!=discard[indices[i+1]] || discard[indices[i]]!=discard[indices[i+2]])
                    throw new InvalidOperationException("Roof jamb spans live geometry "+key);
                if(discard[indices[i]]) continue;
                keep.Add(indices[i]);keep.Add(indices[i+1]);keep.Add(indices[i+2]);
            }
            if(keep.Count==indices.Length) continue;
            trimmed++;
            if(keep.Count==0){f.gameObject.SetActive(false);continue;}
            var clean=UnityEngine.Object.Instantiate(source);
            clean.name=key;
            clean.triangles=keep.ToArray();
            f.sharedMesh=PassazhContacts.Save(clean);
            if(f.TryGetComponent<MeshCollider>(out var c) && c.sharedMesh==source)c.sharedMesh=clean;
        }
        Debug.Log("PASSAZH ROOF cleared old door frames from "+trimmed+" batches");
    }

    internal static void Install(GameObject[] roots,Transform yard){
        var all=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.sharedMesh).ToArray();
        ClearOpenDeck(all);
        var iron=all.First(f=>f.sharedMesh.name=="Д196|a:16|door").GetComponent<BallisticCollider>();
        var cast=all.First(f=>f.sharedMesh.name=="s:11|s:11|floor").GetComponent<BallisticCollider>();
        var roof=new PassazhRoof();
        roof.Roofs();
        roof.plinth.Save(yard,cast,true);
        roof.casework.Save(yard,iron,true);
        roof.sheet.Save(yard,iron,true);
        roof.frame.Save(yard,iron,false);
        roof.patina.Save(yard,iron,false);
        roof.voids.Save(yard,iron,false);
        roof.lining.Save(yard,iron,false);
        Debug.Log("PASSAZH ROOF main terrace clear, 7 surfaces");
    }
}

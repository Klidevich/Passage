using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using EFT.Ballistics;
using V=UnityEngine.Vector3;
using Surface=PassazhBoiler.Surface;
using Side=PassazhBoiler.Side;

// The original bottle rack now blocks the cold-room door. Its collider,
// the static door leaf and the hole in the two shells are all baked together.
internal sealed class PassazhBreach
{
    const float X=15f, Z=7.70f, Floor=-2.6f, Span=1f, CutHeight=2.305f;
    static readonly V Up=V.up,Across=V.right,Along=V.forward;
    readonly Surface mortar=new Surface("cement"),brick=new Surface("brick");
    readonly Surface iron=new Surface("cast"),wood=new Surface("wood");
    readonly Surface shards=new Surface("rubble"),powder=new Surface("dust");
    readonly System.Random random=new System.Random(212204);
    float R(float low,float high)=>Mathf.Lerp(low,high,(float)random.NextDouble());
    static V P(float x,float y,float z)=>new V(X+x,Floor+y,Z+z);
    static V D(float x,float y,float z)=>new V(18+x,Floor+y,10.2f+z);

    void Barricade(MeshFilter[] all){
        // Keep the original painted panel, lock and handle exactly in sync.
        // This is a fixed leaf with no Door or interaction trigger.
        MeshFilter Get(string key)=>all.Single(f=>f.sharedMesh.name==key);
        static void Move(MeshFilter f,V origin,V target,float yaw){
            var t=f.transform;
            var turn=Quaternion.Euler(0,yaw,0);
            t.SetPositionAndRotation(target+turn*(t.position-origin),turn*t.rotation);
        }
        var slab=Get("Д024|b:22|mullion");
        if(slab.GetComponentInParent<EFT.Interactive.Door>() || !slab.GetComponent<MeshCollider>())
            throw new InvalidOperationException("Cold room must have a fixed door");
        V from=slab.GetComponent<MeshRenderer>().bounds.center;
        V to=new V(18,from.y,10.2f);
        Move(slab,from,to,-90);
        Move(Get("Д024|b:22|hinge"),from,to,-90);
        // Retain the collision footprint here. The runtime fits the heavy
        // appliances over it and suppresses both source renderers.
        V rack=new V(14.705f,Floor,7.275f),blocked=D(.03f,0,-.685f);
        Move(Get("b:21-03|b:21|part"),rack,blocked,-86);
        Move(Get("b:21-04|b:21|part"),rack,blocked,-86);
        // Close off the old head gap and fit the stop against the inner face.
        wood.Box(D(-.575f,2.104f,-.044f),Across*1.15f,Up*.093f,Along*.086f);
        foreach(float side in new[]{-1f,1f}){
            wood.Box(D(side*.558f-.024f,.018f,-.063f),Across*.048f,Up*2.091f,Along*.03f);
            wood.Box(D(side*.635f-.062f,.024f,-.203f),Across*.124f,Up*2.125f,Along*.050f);
        }
        // Three flitched boards, with a second diagonal on top. Nails are
        // seated in the vertical cleats, not suspended in the middle.
        void Board(float y,float slope,float length,float w,float depth){
            V axis=(Across+slope*Up).normalized,normal=V.Cross(Along,axis);
            V start=D(-.018f,y,depth)-axis*(length*.5f)-normal*(w*.5f);
            wood.Box(start,axis*length,normal*w,Along*.043f);
            foreach(float sign in new[]{-1f,1f}){
                V centre=D(.635f*sign,y+(.635f*sign+.018f)*slope,depth);
                foreach(float d in new[]{-.29f,.29f}){
                    V p=centre+normal*(d*w);
                    iron.Pipe(p+Along*.001f,p-Along*.008f,.0095f,7);
                    iron.Box(p-Along*.01f-Across*.007f-Up*.007f,Across*.014f,Up*.014f,Along*.006f);
                }
            }
        }
        Board(.445f,.086f,1.58f,.138f,-.246f);
        Board(1.13f,-.053f,1.67f,.147f,-.246f);
        Board(1.887f,.073f,1.775f,.163f,-.246f);
        Board(1.084f,.947f,2.025f,.123f,-.289f);
        // Flat straps are caught between the cabinet backs and the boards.
        foreach(float sign in new[]{-1f,1f}){
            float bottom=.437f+.056f*sign;
            V a=D(sign*.672f+.044f,bottom,-.464f-sign*.047f);
            iron.Beam(a,D(.635f*sign,bottom,-.242f),.036f,.013f);
        }
    }

    // Broken stretcher bond. The wall is two 103 mm shells back to back.
    // Replace the middle of the cut with real returns. Spalled plaster,
    // discontinuous brick tails and torn mortar conceal the rectangle.
    void Reveal(){
        const int rows=30;
        const float pitch=CutHeight/rows;
        foreach(float side in new[]{-1f,1f}){
            float edge=side*Span;
            for(int j=0;j<rows;j++){
                float h=j*pitch;
                float shoulder=j<4?(4-j)*.036f:j>24?(j-24)*.049f:0;
                float tip=R(.042f,.142f)+shoulder+(j%2==0?.052f:0);
                float bite=tip-R(.021f,.043f);
                // Interior webs close every bed joint on the actual collision.
                mortar.Box(P(-.102f,h,edge),Across*.204f,Up*pitch,-side*Along*bite);
                foreach(float face in new[]{-1f,1f}){
                    float offset=R(.005f,.017f);
                    float outside=R(.031f,.087f)+.067f*shoulder;
                    float end=tip+R(-.012f,.026f);
                    float x=face*(.103f+offset);
                    float y=h+.004f;
                    V a=P(x,y,edge+side*outside);
                    V b=P(x,y+pitch-.009f,edge+side*(outside+R(-.021f,.035f)));
                    V c=P(x,y+pitch-.009f,edge-side*(end+R(-.028f,.018f)));
                    V d=P(x,y,edge-side*end);
                    V e=P(0,y,edge-side*(end+R(-.017f,.028f)));
                    V f=P(0,y+pitch-.009f,edge-side*(end+R(-.022f,.028f)));
                    V g=P(0,y,edge+side*outside),k=P(0,y+pitch-.009f,edge+side*outside);
                    brick.Quad(a,b,c,d,face*Across);
                    brick.Quad(e,d,c,f,-side*Along);
                    brick.Quad(b,k,f,c,Up);
                    brick.Quad(a,g,e,d,-Up);
                    brick.Quad(g,k,b,a,side*Along);
                    if(j%3!=1){
                        // Narrow broken rim, flush with the still standing wall.
                        V rim=a+side*Along*R(.018f,.086f)-face*Across*offset;
                        mortar.Quad(a,b,b+(rim-a)*R(.35f,.86f),rim,face*Across);
                    }
                }
            }
            // Snapped ties bend along the damaged wall, away from the passage.
            foreach(float y in new[]{.383f,1.144f,1.843f}){
                V start=P(side*.037f,y,side*.987f);
                V elbow=P(side*.051f,y-.01f,side*.768f);
                V end=elbow+new V(R(-.134f,.132f),R(-.146f,.128f),-side*R(.034f,.121f));
                iron.Pipe(start,elbow,.007f,7);
                iron.Pipe(elbow,end,.007f,7);
                iron.Pipe(Vector3.Lerp(elbow,end,.88f),end,.009f,7);
            }
        }
        // Irregular lintel soffit, with two partially exposed reinforcing bars.
        for(int i=0;i<10;i++){
            float z=-Span+.2f*i;
            float depth=(i==0||i==9)?.225f:i==1||i==8?.151f:R(.038f,.143f);
            float top=CutHeight-depth;
            mortar.Box(P(-.103f,top,z),Across*.206f,Up*depth,Along*.2f);
            brick.Box(P(-.114f,top-.026f,z+.003f),Across*.228f,Up*.058f,Along*.193f);
            foreach(int s in new[]{-1,1}){
                V a=P(s*.104f,top+.033f,z),b=a+.2f*Along;
                V c=P(s*.105f,CutHeight+R(.012f,.081f),z+.146f);
                mortar.Quad(a,b,c,a,s*Across);
            }
        }
        foreach(float face in new[]{-1f,1f}){
            V mid=P(.065f*face,2.095f+.033f*face,.197f*face);
            iron.Pipe(P(.047f*face,2.183f,-.833f),mid,.009f,8);
            iron.Pipe(mid,P(.07f*face,2.173f,.839f),.009f,8);
        }
    }

    void Rubble(){
        // Small fragments settle on the floor, with heavier chunks at
        // the feet of the two jambs. No walk colliders on grit and dust.
        foreach(int s in new[]{-1,1})foreach(int face in new[]{-1,1}){
            for(int j=0;j<39;j++){
                float spread=R(0,1);
                V c=P(face*(.151f+spread*spread*.93f),.001f,s*R(.438f,.973f));
                float a=R(0,Mathf.PI),radius=R(.019f,.098f)*(1-.576f*spread);
                V u=new V(Mathf.Cos(a),0,Mathf.Sin(a))*radius;
                V v=V.Cross(u,Up)*R(.32f,.752f);
                V height=Up*(radius*R(.28f,.87f));
                V p=c-u-v,q=c+u-v,r=c+u*.58f+v,t=c-u*.74f+v;
                V peak=c+height;
                Surface m=j%4==0?brick:shards;
                m.Quad(p,q,q+height,peak,-v.normalized);
                m.Quad(q,r,r+height*.31f,q+height,u.normalized);
                m.Quad(r,t,peak,r+height*.31f,v.normalized);
                m.Quad(peak,q+height,r+height*.31f,peak,Up);
                m.Quad(p,t,peak,p,-u.normalized);
            }
            for(int j=0;j<27;j++){
                V a=P(face*R(.086f,1.224f),R(.002f,.008f),s*R(.049f,1.08f));
                V u=Across*R(.026f,.141f),v=Along*R(.012f,.056f);
                powder.Quad(a-v,a-u,a+v,a+u*.57f,Up);
            }
        }
        foreach(float face in new[]{-1f,1f}){
            float sign=face;
            V p=P(face*.324f,.002f,.838f*sign);
            V a=new V(.88f,0,.475f*sign),b=V.Cross(a,Up);
            brick.Box(p-.1f*a-.054f*b,a*.20f,Up*.063f,b*.108f);
            V q=P(face*.491f,.002f,-.79f*sign);
            brick.Box(q-.083f*b-.043f*a,b*.166f,Up*.066f,a*.088f);
        }
    }

    internal static void Build(Scene scene){
        var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshFilter>(true))
            .Where(f=>f.sharedMesh).ToArray();
        MeshFilter Get(string key)=>all.First(f=>f.sharedMesh.name==key);
        var breach=new PassazhBreach();
        breach.Barricade(all);
        var side=new Side(X,Z,Along,Span*2,CutHeight);
        side.openings.Add(Rect.MinMaxRect(-Span,Floor-.023f,Span,Floor+CutHeight));
        var cutters=new List<Side>{side};
        int cuts=0;
        foreach(string room in new[]{"b:21","b:22"})foreach(string part in new[]{"wall","trim"}){
            var f=Get(room+"|"+room+"|"+part);
            int n=PassazhBoiler.Cut(f,cutters,false,null,.204f);
            if(n==0)throw new InvalidOperationException("No masonry cut on "+f.sharedMesh.name);
            cuts+=n;
        }
        breach.Reveal();breach.Rubble();
        var refWall=Get("b:21|b:21|wall");
        var root=new GameObject("b:22 · Breakthrough").transform;
        root.SetParent(refWall.transform.parent.parent.parent,true);
        void Save(Surface s,string material,bool solid=false){
            var sample=Get(material);
            s.Save(root,refWall.GetComponent<BallisticCollider>(),solid);
            var obj=root.Find("Plant_"+s.Name).gameObject;
            obj.name=s.Name;
            obj.AddComponent<MeshRenderer>().sharedMaterial=sample.GetComponent<MeshRenderer>().sharedMaterial;
            var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
            mesh.name="Breach22|b:22|"+s.Name;
            // Keep the architecture and boards on separate ballistic materials.
            if(s==breach.wood){
                var hit=obj.GetComponent<BallisticCollider>();
                hit._typeOfMaterial=MaterialType.WoodThin;
                hit.SurfaceSound=BaseBallistic.ESurfaceSound.Wood;
            }
        }
        Save(breach.mortar,"27|b:21|cement",true);
        Save(breach.brick,"37|b:21|brick");
        Save(breach.iron,"37|b:21|cast");
        Save(breach.wood,"27|b:21|wood",true);
        Save(breach.shards,"b:21|b:21|rubble");
        Save(breach.powder,"27|b:21|dust");
        Debug.Log("PASSAZH BREACH b:21-b:22 cuts="+cuts+" door=024 rack=21-03");
    }

    internal static void Check(){
        V Probe(float x,float z){
            V p=new V(x,Floor+.061f,z);
            if(!NavMesh.SamplePosition(p,out var h,.43f,1))
                throw new InvalidOperationException("No walkable point by breach "+p);
            return h.position;
        }
        void Route(V p,V q,float max){
            var path=new NavMeshPath();
            if(!NavMesh.CalculatePath(p,q,1,path)||path.status!=NavMeshPathStatus.PathComplete ||
               path.corners.Any(v=>v.y>-2.25f))
                throw new InvalidOperationException("No passage at breach "+p+" -> "+q);
            var points=path.corners;
            float length=0;
            for(int i=1;i<points.Length;i++)length+=(points[i]-points[i-1]).magnitude;
            if(length>max)throw new InvalidOperationException("Breach detour "+length+" from "+p+" to "+q);
            Debug.Log("PASSAZH BREACH route "+p+" -> "+q+" length="+length);
        }
        V a=Probe(13.13f,Z),b=Probe(17.92f,Z);
        Route(a,b,5.75f);
        Route(b,a,5.75f);
        Route(Probe(12f,11.44f),Probe(18.06f,4.14f),13.1f);
        if(!NavMesh.Raycast(Probe(18,11.38f),b,out var hit,1))
            throw new InvalidOperationException("D024 still walkable");
        int mask=LayerMask.GetMask("Terrain","LowPolyCollider","DoorLowPolyCollider");
        for(int i=0;i<3;i++){
            // Open from both sides at shin, shoulder and head level.
            float y=i==0?.255f:i==1?1.237f:1.923f;
            foreach(float sign in new[]{-1f,1f})foreach(float z in new[]{-.45f,0,.45f})
                if(Physics.Raycast(P(sign*.64f,y,z),-sign*Across,out var block,1.28f,mask,QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException("Solid remnant "+block.collider.name+" at "+block.point);
            if(!Physics.Raycast(D(0,y,.72f),-Along,out var door,.929f,mask,QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException("D024 missing physical leaf at height "+y);
        }
        Debug.Log("PASSAZH BREACH door=closed nav="+hit.position+" rays=21");
    }
}

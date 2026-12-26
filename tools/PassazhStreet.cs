using System;
using System.Collections.Generic;
using System.Linq;
using EFT.Ballistics;
using UnityEngine;
using V = UnityEngine.Vector3;
using Surface = PassazhBoiler.Surface;

// S:15 terminal, S:13 visitor lot and S:12 square. Each area culls separately.
// Walkable geometry and movement blockers use their own material. Lighting,
// glazing, seam covers and markings never create extra collision surfaces.
internal sealed partial class PassazhStreet
{
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    readonly Surface stone,steel,wood,teal,cream,ochre,oxide,dark,panes,soil;
    PassazhStreet(string key){
        Surface S(string name)=>new Surface("street_"+key+"_"+name);
        stone=S("stone");steel=S("steel");wood=S("wood");teal=S("teal");
        cream=S("cream");ochre=S("ochre");oxide=S("oxide");dark=S("dark");panes=S("glass");soil=S("soil");
    }

    static void Block(Surface s,float x,float y,float z,float w,float h,float d){
        s.Box(new V(x-w*.5f,y,z-d*.5f),X*w,Y*h,Z*d);
    }
    static void Face(Surface s,V p,V u,V v){
        s.Quad(p,p+u,p+u+v,p+v,V.Cross(u,v).normalized);
    }
    static void Bar(Surface s,V a,V b,float size)=>s.Beam(a,b,size,size);
    static V Rad(float angle)=>X*Mathf.Cos(angle)+Z*Mathf.Sin(angle);

    void Seat(float x,float z,float y,float width,int sign=1){
        foreach(int i in new[]{-1,1}){
            float a=x+(width*.5f-.25f)*i;
            Block(stone,a,y,z,.175f,.392f,.432f);
            Bar(steel,new V(a,y+.36f,z-.20f*sign),new V(a,y+.88f,z-.335f*sign),.05f);
        }
        for(int j=0;j<5;j++)Block(wood,x,y+.392f,z+sign*(j-2)*.103f,width,.078f,.087f);
        for(int j=0;j<3;j++)Block(wood,x,y+.538f+j*.124f,z-sign*(.21f+.035f*j),width,.107f,.06f);
        foreach(int i in new[]{-1,1}){
            float a=x+(width*.5f-.25f)*i;
            Bar(dark,new V(a,y+.469f,z+.14f*sign),new V(a,y+.662f,z+.14f*sign),.035f);
            Bar(dark,new V(a,y+.661f,z+.14f*sign),new V(a,y+.661f,z-.23f*sign),.045f);
        }
    }

    // A single pane per opening. Glazing63 draws both faces, so a glass box
    // would tint the interior twice. Window frames stop at the reveal.
    void Terminal(){
        for(int j=0;j<14;j++){
            float x=33.92f+1.28f*j;
            Block(stone,x,0,-58.24f,1.272f,.07f,3.2f);
            Block(steel,x,0,-56.608f,1.27f,.068f,.063f);
        }
        foreach(float x in new[]{39.94f,46.84f}){
            Face(panes,new V(x-2.271f,.22f,-59.521f),X*3.144f,Y*2.343f);
            foreach(float a in new[]{x-2.273f,x+2.446f})
                Face(panes,new V(a,.22f,-59.397f),Z*1.597f,Y*2.348f);
        }
        const float k=35.08f;
        const float front=-57.55f, back=-59.47f;
        Block(wood,k,.07f,-58.51f,2.38f,.06f,1.92f);
        // Rear staff door, closed. The opening is cut out of the back
        // wall and the interior shelves stop at the right jamb.
        Block(steel,k-.4f,.13f,back,1.58f,2.41f,.08f);
        Block(steel,k+1.15f,.13f,back,.08f,2.41f,.08f);
        Block(steel,k+.75f,2.18f,back,.72f,.36f,.08f);
        Block(steel,k+.75f,.13f,back,.712f,2.045f,.055f);
        foreach(float side in new[]{-1f,1f}){
            Block(teal,k+.75f,.23f,back+side*.036f,.635f,1.85f,.016f);
            Block(steel,k+.498f,1.095f,back+side*.068f,.043f,.064f,.052f);
            Block(dark,k+.541f,1.105f,back+side*.106f,.135f,.024f,.024f);
            for(int i=0;i<5;i++)Block(steel,k+.75f,.327f+.054f*i,back+side*.05f,.411f,.018f,.012f);
        }
        Block(steel,k,.13f,front,2.38f,.82f,.08f);
        Block(wood,k,.95f,-57.698f,2.365f,.065f,.726f);
        Block(steel,k,2.325f,front,2.38f,.215f,.08f);
        // Framed front glazing with a recessed central service hatch.
        foreach(int s in new[]{-1,1}){
            float edge=k+s*1.15f;
            Block(steel,edge,.13f,-58.51f,.08f,.82f,1.84f);
            Block(steel,edge,2.325f,-58.51f,.08f,.215f,1.84f);
            Block(steel,edge,1.015f,front,.08f,1.31f,.08f);
            Block(steel,edge,1.015f,back+.08f,.08f,1.31f,.08f);
            Block(steel,edge,1.015f,-58.45f,.08f,1.31f,.046f);
            foreach(float z in new[]{-59.35f,-58.427f})
                Face(panes,new V(edge,1.015f,z),Z*(z< -59?.877f:.837f),Y*1.31f);
            Block(steel,k+.324f*s,1.015f,front,.048f,1.31f,.08f);
            Face(panes,new V(k+(s>0?.348f:-1.11f),1.015f,front),X*.762f,Y*1.31f);
            Block(teal,edge,.945f,-58.735f,.096f,.067f,1.39f);
            for(int j=0;j<12;j++)
                Block(teal,edge+s*.049f,.15f,-59.354f+.153f*j,.018f,.782f,.123f);
            Block(steel,edge,2.47f,-57.331f,.075f,.07f,.355f);
            Bar(dark,new V(edge,2.04f,-57.505f),new V(edge,2.526f,-57.002f),.038f);
        }
        Face(panes,new V(k-.3f,1.284f,front),X*.6f,Y*1.041f);
        Block(steel,k,1.246f,front,.6f,.038f,.072f);
        Block(ochre,k,1.015f,-57.555f,.474f,.008f,.315f);
        // Ribbed apron, drip edge, folded sheet roof and gutter.
        for(int j=0;j<16;j++)
            Block(teal,k-1.11f+j*.148f,.15f,-57.498f,.132f,.782f,.024f);
        Block(dark,k,.13f,-57.482f,2.391f,.088f,.024f);
        Block(steel,k,2.54f,-58.325f,2.68f,.092f,2.706f);
        Block(oxide,k,2.485f,-56.956f,2.706f,.119f,.032f);
        Block(steel,k,2.605f,-56.961f,2.72f,.025f,.054f);
        for(int j=-7;j<=7;j++)
            Block(steel,k+.179f*j,2.632f,-58.325f,.024f,.024f,2.65f);
        // High shelf with files, drawer unit under the counter, back cabinet.
        Block(wood,k-.385f,1.588f,-59.268f,1.435f,.039f,.32f);
        Block(wood,k-.803f,.13f,-57.847f,.543f,.806f,.415f);
        for(int i=0;i<3;i++){
            Block(cream,k-.803f,.169f+i*.239f,-58.065f,.51f,.224f,.021f);
            Block(dark,k-.803f,.31f+i*.239f,-58.088f,.126f,.017f,.025f);
        }
        Block(wood,k-.385f,.13f,-59.221f,1.435f,.727f,.393f);
        Block(wood,k-.385f,.857f,-59.221f,1.44f,.043f,.419f);
        for(int i=0;i<3;i++){
            Block(teal,k-.86f+i*.475f,.171f,-59.016f,.459f,.642f,.017f);
            Block(steel,k-.733f+i*.475f,.706f,-58.993f,.106f,.021f,.029f);
        }
    }

    // Cut the combined source in world space. Keep the renderer and
    // any collision on the same mesh.
    static void Cut(MeshFilter filter,Func<V,bool> exclude,bool moveRail=false){
        var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);
        mesh.name=filter.sharedMesh.name;
        var points=mesh.vertices;
        int removed=0;
        for(int part=0;part<mesh.subMeshCount;part++){
            var source=mesh.GetTriangles(part);
            var keep=new List<int>(source.Length);
            for(int i=0;i<source.Length;i+=3){
                V p=filter.transform.TransformPoint((points[source[i]]+points[source[i+1]]+points[source[i+2]])/3f);
                if(exclude(p)){removed++;continue;}
                keep.Add(source[i]);keep.Add(source[i+1]);keep.Add(source[i+2]);
            }
            mesh.SetTriangles(keep,part);
        }
        if(moveRail){
            // Preserve the clear gaps at crossings while moving the whole
            // south rail (posts included) from mid-pavement to the kerb.
            for(int i=0;i<points.Length;i++){
                V p=filter.transform.TransformPoint(points[i]);
                if(p.x< -72.9f && Mathf.Abs(p.z-37)<.001f){
                    // Terminate the remaining park rails in the corner post.
                    p.z=4.855f;
                    points[i]=filter.transform.InverseTransformPoint(p);
                }
                if(p.x<18.1f && Mathf.Abs(p.z+62)<.06f){
                    p.z-=.76f;
                    points[i]=filter.transform.InverseTransformPoint(p);
                }
            }
            mesh.vertices=points;
            mesh.RecalculateBounds();
        }
        if(removed==0)throw new InvalidOperationException("Unexpected source geometry "+mesh.name);
        filter.sharedMesh=PassazhContacts.Save(mesh);
        foreach(var hit in filter.GetComponents<MeshCollider>())hit.sharedMesh=mesh;
        Debug.Log("PASSAZH STREET "+mesh.name+" triangles removed="+removed);
    }

    // Painted bands run along the street, leaving the gaps in the pedestrian
    // railing directly ahead. The divider stops short on both approaches.
    void SouthRoad(){
        foreach(float x in new[]{WestCross,EastCross}){
            for(int i=0;i<11;i++)
                Face(paint,new V(x-2f,.009f,-74.20f+i),Z*.40f,X*4);
        }
        // The second carriageway lies past the playable kerb. Stagger
        // the east return across the median to miss the stationary car.
        foreach(float x in new[]{-60.5f,14f})
            for(int i=0;i<8;i++)
                Face(paint,new V(x-2f,.009f,-84.70f+i),Z*.40f,X*4);
        for(int i=0;i<21;i++){
            float x=-75+7*i;
            if(x+3>-62.5f && x<-58.5f || x+3>14.25f && x<18.25f)continue;
            Face(paint,new V(x,.009f,-69.08f),Z*.16f,X*3);
        }
    }

    void Parking(){
        // Payment cabin. Entry on the west side, facing the exit lane.
        const float k=13.16f;
        Block(stone,k,0,-57.48f,3.54f,.074f,3.91f);
        Block(steel,k,.074f,-58.72f,2.658f,2.4f,.093f);
        Block(steel,k,.074f,-56.28f,2.658f,.903f,.102f);
        Block(steel,k+1.3f,.074f,-57.5f,.09f,.91f,2.42f);
        Block(steel,k-1.3f,.074f,-58.26f,.09f,2.4f,.87f);
        Block(steel,k-1.3f,.074f,-56.45f,.09f,2.4f,.35f);
        for(int i=0;i<18;i++){
            float x=k-1.261f+i*.1484f;
            Block(i%3==0?dark:teal,x,.092f,-56.213f,.141f,.876f,.037f);
            Block(teal,x,.092f,-58.777f,.14f,2.342f,.032f);
            Block(teal,k+1.35f,.092f,-58.635f+.134f*i,.026f,.87f,.128f);
        }
        foreach(float x in new[]{k-1.29f,k+1.29f}){
            Block(steel,x,.97f,-56.29f,.093f,1.43f,.112f);
            Block(steel,x,.97f,-58.68f,.093f,1.43f,.112f);
        }
        Block(steel,k,2.18f,-56.26f,2.69f,.248f,.12f);
        Block(steel,k+1.29f,2.18f,-57.5f,.113f,.24f,2.45f);
        Block(steel,k-1.29f,2.18f,-57.5f,.113f,.24f,2.45f);
        Block(wood,k,.98f,-56.25f,2.61f,.082f,.57f);
        foreach(int i in new[]{-1,1}){
            Block(steel,k+.612f*i,1.06f,-56.28f,.055f,1.12f,.081f);
            Face(panes,new V(k+.935f*i-.299f,1.062f,-56.28f),X*.598f,Y*1.118f);
        }
        Face(panes,new V(k+1.3f,.984f,-58.617f),Z*2.294f,Y*1.196f);
        Face(panes,new V(k-.59f,1.753f,-56.28f),X*1.18f,Y*.427f);
        Block(steel,k,1.729f,-56.28f,1.21f,.048f,.061f);
        for(int i=0;i<3;i++)Block(dark,k+1.306f,1.008f,-58.06f+.56f*i,.064f,1.2f,.035f);
        Block(steel,k,2.461f,-57.21f,3.63f,.156f,3.65f);
        Block(ochre,k,2.445f,-55.407f,3.708f,.317f,.101f);
        Block(teal,k,2.651f,-55.344f,3.691f,.104f,.045f);
        foreach(float x in new[]{k-1.82f,k+1.82f})Block(ochre,x,2.45f,-57.212f,.086f,.29f,3.66f);
        // Two separate single-lane arms share this island. Cars approaching
        // from the street turn west into the north half of the parking aisle.
        Block(stone,23,0,-59.13f,1.21f,.164f,4.14f);
        foreach(int sign in new[]{-1,1}){
            float z=-59.13f+sign*2.07f;
            for(int j=0;j<4;j++){
                float half=.605f*Mathf.Sqrt(1-Mathf.Pow((j+.5f)*.25f,2));
                Block(stone,23,0,z+sign*(.073f+j*.146f),half*2,.164f,.146f);
                Block(j%2==0?ochre:dark,23,.164f,z+sign*(.073f+j*.146f),half*1.94f,.005f,.135f);
            }
            // Short outer kerb ends well before the swept turns.
            float outer=23+4.81f*sign;
            for(int i=0;i<5;i++){
                Block(stone,outer,0,-61.464f+i*.982f,.303f,.158f,.972f);
                Block(i%2==0?cream:oxide,outer,.158f,-61.464f+i*.982f,.287f,.005f,.968f);
            }
        }
        // End the old row of bays before the turn. The two remaining rows
        // face one another. Keep the crosswalk and cart returns clear.
        for(int i=0;i<=22;i++){
            float x=-47+3*i;
            if(x<12 && (x<-37 || x>-34) && (x<-19 || x>-15))
                Block(cream,x,.007f,-58.04f,.074f,.002f,4.97f);
            if(x<-37 || x>-34)
                if(x<-19 || x>-15)Block(cream,x,.007f,-45.917f,.074f,.002f,4.986f);
        }
        foreach(float x in new[]{11.13f,15.38f}){
            steel.Pipe(new V(x,.003f,-55.39f),new V(x,.92f,-55.39f),.083f);
            for(int j=0;j<4;j++)(j%2==0?ochre:dark).Pipe(new V(x,.12f+j*.2f,-55.39f),new V(x,.311f+j*.2f,-55.39f),.088f);
            Block(dark,x,.915f,-55.39f,.154f,.019f,.154f);
        }
        // Return corrals at opposite ends of the shopping aisle.
        foreach(int side in new[]{-1,1}){
            float x=side<0?-35.55f:5.38f,z=side<0?-46.37f:-57.74f;
            foreach(int s in new[]{-1,1}){
                float a=x+1.144f*s;
                for(int j=-1;j<=1;j++){
                    float b=z+j*1.715f;
                    Block(stone,a,0,b,.197f,.133f,.21f);
                    Block(steel,a,.117f,b,.084f,2.273f,.086f);
                    Block(ochre,a,.13f,b,.091f,.388f,.094f);
                }
                foreach(float h in new[]{.41f,.93f,2.355f})
                    steel.Pipe(new V(a,h,z-1.754f),new V(a,h,z+1.754f),.045f);
                for(int j=-1;j<=1;j++){
                    float b=z+j*1.715f;
                    Bar(teal,new V(a,1.92f,b),new V(a-.42f*s,2.343f,b),.074f);
                }
            }
            Block(steel,x,2.333f,z,2.64f,.115f,4.09f);
            for(int j=0;j<12;j++)Block(teal,x-1.269f+j*.231f,2.44f,z,.059f,.041f,4.06f);
            Block(teal,x,2.216f,z+side*2.013f,2.699f,.312f,.096f);
            Block(ochre,x,2.24f,z+side*2.07f,2.697f,.05f,.023f);
            foreach(float h in new[]{.405f,.931f})
                Block(steel,x,h,z-1.719f*side,2.3f,.09f,.09f);
        }
        // Short, broken crossing bars avoid the adjacent bays and oil spill.
        for(int i=0;i<9;i++){
            float z=-55.351f+i*.826f;
            if(i!=5)Block(cream,-16.8f,.006f,z,1.87f,.002f,.352f);
            else foreach(float j in new[]{-.57f,.56f})Block(cream,-16.8f+j,.006f,z,.62f,.002f,.273f);
        }
        SouthRoad();
        // A wheel stop at the back of each second bay, never across the drive.
        foreach(float x in new[]{-45.5f,-34.5f,-24.5f,-21.5f,-15.5f,-9.5f,-3.5f,5.38f,8.5f}){
            Block(stone,x,0,-60.65f,1.786f,.116f,.172f);
            foreach(float a in new[]{x-.54f,x+.54f})Block(ochre,a,.114f,-60.65f,.29f,.007f,.171f);
        }
    }

    // Faceted stone with a continuous cap and recessed dark joints.
    void Ring(V centre,float bottom,float top,float r,float R,int count,Surface side,Surface cap){
        for(int i=0;i<count;i++){
            V a=Rad(i*Mathf.PI*2/count),b=Rad((i+1)*Mathf.PI*2/count);
            var p=centre+bottom*Y;var q=centre+top*Y;
            side.Quad(p+a*R,p+b*R,q+b*R,q+a*R,a+b);
            if(r>0)side.Quad(p+b*r,p+a*r,q+a*r,q+b*r,-a-b);
            cap.Quad(q+a*r,q+a*R,q+b*R,q+b*r,Y);
            if(r>0){
                var edge=q+a*r+.0015f*Y;
                Face(dark,edge,Vector3.Cross(a,Y)*.012f,a*(R-r));
            }
        }
    }

    // Three courses of limestone around a small bronze overflow bowl.
    // The top of each course ends at the next joint, with no second skin.
    void Fountain(){
        var o=new V(-64.75f,0,-27.81f);
        Ring(o,.041f,.132f,0,1.30f,40,stone,stone);
        Ring(o,.132f,.323f,1.041f,1.257f,40,stone,stone);
        Ring(o,.323f,.354f,1.041f,1.257f,40,teal,teal);
        Ring(o,.354f,.417f,1.041f,1.257f,40,stone,stone);
        Ring(o,.417f,.492f,1.002f,1.31f,40,stone,stone);
        Ring(o,.492f,.507f,1.015f,1.294f,40,stone,stone);
        Ring(o,.132f,.203f,0,.409f,24,stone,stone);
        Ring(o,.203f,.245f,0,.329f,24,teal,teal);
        Ring(o,.245f,.633f,0,.202f,24,stone,stone);
        Ring(o,.633f,.675f,0,.258f,24,teal,teal);

        Ring(o,.763f,.835f,.381f,.458f,32,teal,teal);
        Ring(o,.835f,.852f,.376f,.472f,32,ochre,ochre);
        Ring(o,.763f,.939f,0,.068f,16,steel,teal);
        Ring(o,.939f,.964f,.036f,.085f,16,teal,dark);
        for(int i=0;i<32;i++){
            V a=Rad(i*Mathf.PI/16),b=Rad((i+1)*Mathf.PI/16);
            V low=o+Y*.675f,high=o+Y*.763f;
            teal.Quad(low+a*.353f,low+b*.353f,high+b*.458f,high+a*.458f,a+b-Y);
            teal.Quad(high,high+a*.381f,high+b*.381f,high,Y);
            if(i%4!=0)continue;
            var foot=o+a*.792f+Y*.132f;
            steel.Pipe(foot,foot+Y*.106f,.033f,12);
            teal.Pipe(foot+Y*.098f,foot+Y*.201f-a*.074f,.029f,12);
            var elbow=foot+Y*.201f-a*.074f;
            ochre.Pipe(elbow,elbow+Y*.033f-a*.023f,.036f,12);
            dark.Pipe(elbow+Y*.034f-a*.024f,elbow+Y*.038f-a*.027f,.019f,12);
        }
    }

    // Pave the union of paths on one half-metre grid. Junctions share
    // tiles, the joints are exposed bedding and there is no applied linework.
    // The factory perimeter uses the park's precast finish. One collision
    // surface per run; the small relief on both sides is visual only.
    static void Precast(Transform yard,BallisticCollider concrete){
        void Run(string id,float x0,float z0,float x1,float z1,int bays,bool sharedStart=false){
            var shell=new Surface("precast_"+id+"_stone");
            var face=new Surface("precast_"+id+"_relief");
            var start=new V(x0,0,z0);
            var delta=new V(x1-x0,0,z1-z0);
            var u=delta.normalized;
            var n=V.Cross(u,Y);
            float pitch=delta.magnitude/bays;
            void Panel(float x,float y,float width,float height,float depth){
                shell.Box(start+u*x+Y*y-n*(depth*.5f),u*width,Y*height,n*depth);
            }
            // Leave no seam between shared corner posts and their returns.
            for(int i=sharedStart?1:0;i<=bays;i++){
                Panel(i*pitch-.155f,0,.31f,2.78f,.31f);
                Panel(i*pitch-.175f,2.78f,.35f,.065f,.35f);
            }
            for(int i=0;i<bays;i++){
                float edge=i*pitch+.155f,span=pitch-.31f;
                Panel(edge,0,span,.31f,.29f);
                Panel(edge,.31f,span,2.38f,.152f);
                Panel(edge,2.69f,span,.09f,.24f);
                float tile=Mathf.Min(.45f,(span-.065f)/5);
                for(int sign=-1;sign<=1;sign+=2){
                    V normal=n*sign;
                    V along=u*sign;
                    V centre=start+u*(i+.5f)*pitch+normal*.077f;
                    for(int row=0;row<5;row++)
                    for(int col=0;col<5;col++){
                        V p=centre+along*((col-2.5f)*tile)+Y*(.37f+row*.45f);
                        V a=p+along*(tile-.006f),b=a+Y*.444f,c=p+Y*.444f;
                        V mid=(p+b)*.5f+normal*.057f;
                        face.Quad(p,a,mid,p,normal);
                        face.Quad(a,b,mid,a,normal);
                        face.Quad(b,c,mid,b,normal);
                        face.Quad(c,p,mid,c,normal);
                    }
                }
            }
            shell.Save(yard,concrete,true);
            face.Save(yard,concrete,false);
        }

        // Open ends on both sides of the service road, clear from z=37 to 47.
        // The north face is behind the rear exfil (z=72.5 at its outer edge).
        Run("boiler",-73,47.19f,-73,73,10);
        Run("north1",-73,73,-38.5f,73,13,true);
        Run("north2",-38.5f,73,-4,73,13,true);
        Run("north3",-4,73,30.5f,73,13,true);
        Run("north4",30.5f,73,65,73,13,true);
        Run("workshops",65,73,65,47.60f,10,true);
        Run("cargo",-73,36.35f,-73,5,12);
        Run("square",-73,5,-57.15f,5,6,true);
        Run("tyre",65,36.81f,65,11.5f,10);
        Run("east",65,11.5f,53.65f,11.5f,4,true);
    }

    void Square(){
        var tiles=new HashSet<Vector2Int>();
        void Run(int x0,int x1,int z0,int z1){
            for(int x=x0;x<x1;x++)for(int z=z0;z<z1;z++)tiles.Add(new Vector2Int(x,z));
        }
        // Origin is the centre of the crossing leading to Passage_Square.
        // Keep the walk a single layer, even at junctions. The northern
        // loop serves the round stair, the eastern walk returns to the lot.
        Run(-2,2,-36,77);
        Run(-18,10,-2,2);
        Run(-14,4,13,28);
        Run(-14,-2,-27,-18);
        Run(-10,-2,-33,-27);
        Run(2,22,-36,-32);
        Run(-12,-2,-8,-4);
        Run(-12,-10,-4,-2);
        Run(2,6,-9,-2);
        Run(-14,-2,44,48);
        Run(-14,-10,48,73);
        Run(-16,2,73,78);
        Run(-14,-6,78,81);
        Run(-10,-7,54,62);
        Run(2,14,21,25);
        Run(10,14,-32,21);
        Run(14,17,5,12);
        Run(7,10,-17,-10);
        Run(1,5,-45,-36);
        Run(-1,7,-45,-41);
        Run(-2,1,-37,-36);
        Lawns(tiles);
        Pavements();
        foreach(var tile in tiles.OrderBy(v=>v.y).ThenBy(v=>v.x)){
            float x=-62+.5f*tile.x,z=-38.06f+.5f*tile.y;
            V o=new V(x,0,z);
            Face(dark,o+.032f*Y,Z*.5f,X*.5f);
            bool edge=false;
            foreach(var delta in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right}){
                if(tiles.Contains(tile+delta))continue;
                edge=true;
                var dir=new V(delta.x,0,delta.y);
                var along=V.Cross(dir,Y);
                var p=o+(X+Z+dir-along)*.25f;
                stone.Quad(p,p+along*.5f,p+along*.5f+Y*.041f,p+Y*.041f,dir);
            }
            Face(edge?cream:stone,o+(X+Z)*.0035f+Y*.041f,Z*.493f,X*.493f);
        }
        Fountain();
        // Timber pergola. Only the two benches, the table and pillars bound movement.
        const float k=-66.32f;
        foreach(float x in new[]{k-2.013f,k+2.013f}){
            foreach(float z in new[]{-47.77f,-50.87f}){
                Block(stone,x,.041f,z,.34f,.374f,.34f);
                Block(steel,x,.375f,z,.156f,2.162f,.156f);
                foreach(int dir in new[]{-1,1})
                    wood.Beam(new V(x,1.88f,z),new V(x+.667f*dir,2.47f,z),.083f,.102f);
            }
            Block(wood,x,2.426f,-49.32f,.171f,.158f,4.14f);
        }
        for(int j=0;j<14;j++){
            float z=-51.31f+j*.306f;
            Block(wood,k,2.584f,z,5.248f,.164f,.12f);
            if(j%2==0)Block(teal,k,2.643f,z,5.266f,.044f,.127f);
        }
        Block(steel,k,2.469f,-49.32f,1.477f,.115f,.245f);
        Seat(k,-50.342f,.041f,2.68f);
        Seat(k,-48.298f,.041f,2.68f,-1);
        foreach(int sign in new[]{-1,1})Block(stone,k+.65f*sign,.041f,-49.32f,.207f,.723f,.58f);
        Block(wood,k,.752f,-49.32f,2.018f,.118f,.76f);
    }


    // Multipart scene references need open space between individual pieces.
    internal static void StreetProp(GameObject obj,string mode){
        void Panel(float x,float y,float z,float w,float h,float d){
            var box=obj.AddComponent<BoxCollider>();
            box.center=new V(x,y+h*.5f,z);
            box.size=new V(w,h,d);
        }
        var mat=obj.AddComponent<BallisticCollider>();
        mat._typeOfMaterial=MaterialType.MetalThin;
        mat.SurfaceSound=BaseBallistic.ESurfaceSound.MetalThin;
        switch(mode){
        case "shelter":
            Panel(0,2.542f,0,5.87f,.226f,2.263f);
            Panel(-.048f,.025f,.901f,4.807f,2.547f,.075f);
            foreach(float x in new[]{-2.446f,2.273f})Panel(x,0,.043f,.089f,2.562f,1.77f);
            Panel(.696f,0,.596f,1.763f,.519f,.477f);
            Panel(-1.591f,.584f,.791f,1.089f,1.88f,.16f);
            break;
        case "inbound":
        case "outbound":
            Panel(1.745f,0,-.05f,.39f,1.02f,.56f);
            if(mode=="inbound")Panel(1.744f,.72f,.28f,.22f,3.8f,.099f);
            else Panel(-.035f,.72f,.28f,3.81f,.22f,.099f);
            break;
        case "gantrysign":
            foreach(float x in new[]{-2.933f,2.933f})Panel(x,0,0,.171f,3.51f,1.523f);
            Panel(0,1.166f,.06f,6.014f,3.383f,.108f);
            break;
        default:throw new ArgumentException(mode);
        }
    }

    // Bus_liaz_5256 faces +X with both folding doors at local -Z.
    // The chassis stops before the steps. Do not box in the whole bus.
    internal static void Vehicle(GameObject obj,string mode,V size){
        void Panel(float x,float y,float z,float w,float h,float d){
            var box=obj.AddComponent<BoxCollider>();
            box.center=new V(x,y+h*.5f,z);
            box.size=new V(w,h,d);
        }
        var mat=obj.AddComponent<BallisticCollider>();
        mat._typeOfMaterial=MaterialType.MetalThin;
        mat.SurfaceSound=BaseBallistic.ESurfaceSound.MetalThin;
        if(mode=="parked"){
            bool van=size.y>2.2f;
            Panel(0,.122f,0,size.x-.073f,size.y*.59f-.122f,size.z*.899f);
            Panel(0,size.y*.59f,0,size.x*(van?.81f:.595f),size.y*.396f,size.z*.813f);
            return;
        }
        // Door intervals [-4.6,-3.32] and [3.97,5.31]. Preserve a clear
        // centre aisle and keep the open step wells below the cabin floor.
        Panel(0,.15f,.29f,11.23f,.55f,1.837f);
        foreach(var span in new[]{(-5.59f,-4.59f),(-3.33f,3.98f),(5.295f,5.59f)}){
            float len=span.Item2-span.Item1,mid=(span.Item1+span.Item2)*.5f;
            Panel(mid,.15f,-.923f,len,.55f,.591f);
            Panel(mid,.7f,-1.183f,len,.881f,.083f);
        }
        foreach(float x in new[]{-3.96f,4.633f}){
            Panel(x,.07f,-1.077f,1.336f,.22f,.313f);
            Panel(x,.07f,-.774f,1.336f,.444f,.297f);
            Panel(x,2.526f,-1.173f,1.342f,.286f,.112f);
        }
        Panel(0,.7f,1.158f,11.21f,.874f,.099f);
        Panel(0,2.788f,0,11.219f,.177f,2.34f);
        foreach(float x in new[]{-5.545f,5.54f})Panel(x,.7f,0,.105f,1.97f,2.325f);
        Panel(-5.102f,.7f,0,.841f,1.032f,2.21f);
        Panel(4.68f,.7f,.693f,1.61f,1.21f,.83f);
        Panel(.16f,.7f,-.911f,7.035f,.949f,.512f);
        Panel(-.02f,.7f,.752f,7.51f,.968f,.819f);
    }

    internal static void Install(GameObject[] roots,Transform yard){
        var filters=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.sharedMesh).ToArray();
        BallisticCollider Hit(string key)=>filters.First(f=>f && f.sharedMesh && f.sharedMesh.name==key).GetComponent<BallisticCollider>();
        var metal=Hit("Д196|a:16|door");
        var pavement=Hit("s:13|s:13|floor");
        var old=filters.Where(f=>f.sharedMesh.name.StartsWith("s:15-04|s:15|") ||
            f.sharedMesh.name=="s:29|s:29|line" || f.sharedMesh.name=="s:12|s:12|line" || f.sharedMesh.name=="s:15|s:15|line").ToArray();
        if(old.Length!=5)throw new InvalidOperationException("Unexpected platform count "+old.Length);
        foreach(var f in old)UnityEngine.Object.DestroyImmediate(f.gameObject);
        Cut(filters.Single(f=>f && f.sharedMesh.name=="site-fence|s:00|line"),
            // The western bars have endpoints at -58 and 37. Keep their long
            // faces (centroids <=5.34), drop the posts beyond the park.
            p=>p.z>6.5f || Mathf.Abs(p.z+62)<.06f && (p.x>18.05f && p.x<27.95f || p.x> -61.95f && p.x< -57.05f),moveRail:true);
        // Replace the two isolated crossings on the far carriageway.
        var farPaint=filters.Single(f=>f && f.sharedMesh.name=="46|outer0|paint");
        UnityEngine.Object.DestroyImmediate(farPaint.gameObject);
        Cut(filters.Single(f=>f && f.sharedMesh.name=="s:09|s:09|back08Slab"),
            p=>Mathf.Abs(p.z+81)<.1f && Mathf.Abs(p.y-.009f)<.006f &&
                (p.x> -63 && p.x< -57 || p.x>11 && p.x<17));
        // Retire the outlined southern crossings, their centreline and
        // the legacy stall grid, keeping paint on the other three streets.
        Cut(filters.Single(f=>f && f.sharedMesh.name=="site-roadline|s:00|line"),
            p=>p.z< -63);
        Cut(filters.Single(f=>f && f.sharedMesh.name=="site-fine|s:00|line"),
            p=>p.x> -50.2f && p.x<22.2f && p.z< -43.5f);
        // District46 combines several blocks of raised earth in one mesh.
        // Remove the west verge all the way across the service road, booth
        // and its apron. Keep the independent plant islands behind the sheds.
        Cut(filters.Single(f=>f && f.sharedMesh.name=="46|s:24|grass"),
            p=>p.x< -57 && p.z< -14 || p.x< -65.2f && p.z>37);
        // Earlier revisions drew additional ground and tufts over the booth
        // floor. Their identifiers are specific to this one group of overlays.
        bool OldBooth(string key){
            var v=key.Split('|');
            if(v.Length!=3)return false;
            if(v[1]=="a:15")return v[2]=="soil";
            if(v[1]=="s:08")return v[2]=="soil" || v[2]=="grass" || v[2]=="paint";
            return key=="27|s:25|grass";
        }
        // Retire the old polygonal ground overlays. Their raised triangles
        // cross both the new garden paths and the soil under the flowerbeds.
        foreach(var f in filters.Where(f=>f && (OldBooth(f.sharedMesh.name) || f.sharedMesh.name=="28|s:12|grass" ||
            f.sharedMesh.name=="27|s:12|grass" || f.sharedMesh.name=="28|s:12|paint" ||
            f.sharedMesh.name.StartsWith("s:12-28|s:12|") || f.sharedMesh.name=="s:13|s:13|line")))
            UnityEngine.Object.DestroyImmediate(f.gameObject);
        var stop=new PassazhStreet("stop");stop.Terminal();
        var park=new PassazhStreet("lot");park.Parking();
        var garden=new PassazhStreet("grove");garden.Square();
        Precast(yard,Hit("a:01|a:01|wall"));
        // Clear the new northwest corner. Keep the existing pile contact
        // aligned with V19_s:24_0239 in anchors63.tsv.
        var pile=roots.SelectMany(r=>r.GetComponentsInChildren<BoxCollider>(true))
            .Single(c=>c.name.StartsWith("V19_s:24_0239 ",StringComparison.Ordinal));
        pile.transform.position+=new V(.45f,0,-.21f);
        foreach(var area in new[]{stop,park,garden}){
            area.stone.Save(yard,pavement,true);
            area.steel.Save(yard,metal,true);
            area.wood.Save(yard,metal,true);
            var timber=yard.Find("Plant_"+area.wood.Name).GetComponent<BallisticCollider>();
            timber._typeOfMaterial=MaterialType.WoodThin;
            timber.SurfaceSound=BaseBallistic.ESurfaceSound.Wood;
            foreach(var s in new[]{area.teal,area.cream,area.ochre,area.dark})s.Save(yard,metal,false);
            if(area!=garden)area.oxide.Save(yard,metal,false);
            if(area!=garden)area.panes.Save(yard,metal,false);
        }
        garden.soil.Save(yard,pavement,false);
        garden.walk.Save(yard,pavement,true);
        garden.grit.Save(yard,pavement,false);
        park.paint.Save(yard,pavement,false);
        Debug.Log("PASSAZH STREET stop=9 lot=10 grove=10");
    }
}

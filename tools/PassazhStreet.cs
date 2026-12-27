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

    // Keep the landing under the seats and baggage level. A separately
    // jointed kerb takes the damage from wheels and snow clearing.
    void TerminalPaving(){
        const float rear=-59.84f,seam=-56.706f,lip=-56.57f;
        for(int j=0;j<14;j++){
            float x=33.92f+1.28f*j;
            Block(stone,x,0,(rear+seam)*.5f,1.27f,.07f,seam-rear);
            if(j==2||j==7||j==11){
                // Open joint with a hairline fracture that dies on the slab.
                V a=new V(x-.635f,.0716f,-57.18f-j*.032f);
                V b=a+X*.248f+Z*.107f,c=b+X*.126f-Z*.04f;
                dark.Quad(a,b,b-Z*.009f,a-Z*.016f,Y);
                dark.Quad(b,c,c-Z*.005f,b-Z*.009f,Y);
                dark.Quad(c,c+X*.213f+Z*.105f,c+X*.213f+Z*.103f,c-Z*.005f,Y);
            }
        }
        for(int i=0;i<18;i++){
            float left=33.287f+.995f*i,right=left+.984f;
            float y=i==6||i==14?.061f:.076f;
            float z=lip+(i==10?.014f:0);
            bool broke=i==1||i==5||i==10||i==16;
            float cut=left+.26f+.08f*(i%5);
            // A real, recessed bevel. No coplanar stain over the chipped face.
            void Piece(float a,float b,float bevelA,float bevelB){
                V pa=new V(a,y,seam+.005f),pb=new V(b,y,seam+.005f);
                V ta=new V(a,y,z-bevelA),tb=new V(b,y,z-bevelB);
                V fa=new V(a,y-bevelA,z),fb=new V(b,y-bevelB,z);
                stone.Quad(pa,pb,tb,ta,Y);
                stone.Quad(ta,tb,fb,fa,Y+Z);
                stone.Quad(fa,fb,new V(b,0,z),new V(a,0,z),Z);
            }
            if(broke){
                Piece(left,cut,.009f,.009f);
                Piece(cut,cut+.072f,.009f,.044f);
                Piece(cut+.072f,cut+.184f,.044f,.032f);
                Piece(cut+.184f,cut+.233f,.032f,.009f);
                Piece(cut+.233f,right,.009f,.009f);
            }else Piece(left,right,.009f,.009f);
            foreach(float a in new[]{left,right}){
                V facing=a==left?-X:X,p=new V(a,0,seam+.005f);
                stone.Quad(p,p+y*Y,new V(a,y,z-.009f),new V(a,0,z-.009f),facing);
                stone.Quad(new V(a,0,z-.009f),new V(a,y,z-.009f),
                    new V(a,y-.009f,z),new V(a,0,z),facing);
            }
            // A tarred joint just below the concrete, with grit in the corners.
            if(i<17)Face(dark,new V(right,.041f,seam+.005f),Z*.113f,X*.011f);
            if(i%3==1){
                var p=new V(left+.03f,.002f,z+.003f);
                dark.Quad(p,p+X*.28f,p+X*.219f+Z*.038f,p+Z*.091f,Y);
            }
        }
    }

    // A sheet cap folded over the original fascias. Both drain backwards,
    // with an unpainted repair on the east shelter. Only broad sheets and
    // the timber repair are solid. Small fittings stay in visual batches.
    void TerminalCanopy(float x,bool east){
        const float rear=-59.83f,front=-57.39f,span=2.44f;
        var pitch=Z*span+Y*.078f;
        V basePoint=new V(x-3,2.921f,rear);
        steel.Box(basePoint,6f*X,.026f*Y,pitch);
        for(int i=0;i<=8;i++){
            var a=basePoint+X*(i*.75f);
            if(east&&i==2)cream.Box(a+X*.012f+Y*.026f,.726f*X,.008f*Y,pitch);
            dark.Beam(a+Y*.04f,a+Y*.04f+pitch,.024f,.028f);
        }
        var edge=east?dark:teal;
        Block(edge,x,2.766f,front,6.025f,.249f,.037f);
        Block(dark,x,2.984f,front+.029f,6.034f,.037f,.023f);
        Block(dark,x,2.766f,rear,6.026f,.181f,.038f);
        foreach(int sign in new[]{-1,1}){
            var a=new V(x+sign*3.012f,2.766f,rear);
            dark.Quad(a,a+span*Z,a+pitch+Y*.18f,a+Y*.18f,sign*X);
            dark.Quad(a,a+span*Z,a+span*Z-sign*.098f*X,a-sign*.098f*X,-Y);
        }
        // Rust bleeds down from the screws along the drip edge.
        for(int i=0;i<8;i++){
            float start=x-2.963f+i*.75f;
            var a=new V(start,2.977f,front+.020f);
            float drop=.049f+.019f*((i*3+(east?1:4))%7);
            oxide.Quad(a-X*.022f,a+X*.013f,a+X*.005f-Y*drop,a-X*.004f-Y*(drop*.83f),Z);
            Block(dark,start,2.96f,front+.024f,.021f,.02f,.009f);
        }
        // Gutter, short elbows and stand-off clips, all behind the glazing.
        Block(dark,x,2.819f,rear-.078f,6.03f,.023f,.126f);
        Block(teal,x,2.842f,rear-.132f,6.03f,.086f,.021f);
        float drain=x+(east?2.45f:-2.275f);
        V inlet=new V(drain,2.824f,rear-.079f),wall=new V(drain,2.42f,-59.61f);
        dark.Pipe(inlet,inlet-.127f*Y,.041f,8);
        dark.Pipe(inlet-.127f*Y,wall,.041f,8);
        dark.Pipe(wall,wall-2.12f*Y,.041f,8);
        dark.Pipe(wall-2.12f*Y,wall-2.24f*Y-Z*.166f,.041f,8);
        foreach(float height in new[]{.392f,1.56f,2.26f})
            Block(oxide,drain,height,-59.565f,.097f,.047f,.187f);

        if(east){
            // Short timber repair across the foot of the exposed end pane.
            // Low boards leave the waiting area and sightline above it open.
            float end=x+2.483f;
            foreach(float z in new[]{-59.39f,-57.82f})
                Block(oxide,end,.209f,z,.051f,.629f,.064f);
            for(int j=0;j<3;j++){
                Block(wood,end+.039f,.245f+j*.173f,-58.605f,.027f,.159f,1.73f);
                foreach(float z in new[]{-59.39f,-57.82f})
                    Block(dark,end+.057f,.31f+j*.173f,z,.009f,.021f,.021f);
            }
        }else{
            // A short replacement strip and a galvanised strap, mismatched
            // against the faded paint of the original front valance.
            Block(cream,x+2.33f,2.785f,front+.027f,1.15f,.188f,.011f);
            Block(oxide,x+1.81f,2.777f,front+.038f,.072f,.205f,.014f);
        }
    }

    // A single pane per opening. Glazing63 draws both faces, so a glass box
    // would tint the interior twice. Window frames stop at the reveal.
    void Terminal(){
        TerminalPaving();
        // The former 1.59 x .32 m book rack now carries the terminal's
        // distribution cabinets. The actual cabinets and hits are in yard.tsv.
        Block(stone,63.785f,0,-57.922f,.32f,.108f,1.59f);
        Block(steel,63.785f,1.695f,-57.922f,.32f,.035f,1.59f);
        Block(steel,63.785f,.108f,-57.922f,.22f,1.587f,.021f);
        foreach(float x in new[]{39.94f,46.84f}){
            TerminalCanopy(x,x>43);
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
        // The narrow outlet sits left of the staff door. A darker replacement
        // sheet spans two folds over the desk, with a folded flashing at back.
        Block(dark,k,2.541f,-59.721f,2.69f,.026f,.095f);
        Block(oxide,k,2.567f,-59.764f,2.69f,.069f,.013f);
        Block(teal,k-.716f,2.656f,-58.427f,.389f,.009f,2.45f);
        V outlet=new V(k-.99f,2.545f,-59.712f);
        V elbow=new V(k-.99f,2.31f,-59.61f);
        dark.Pipe(outlet,elbow,.039f,8);
        dark.Pipe(elbow,elbow-Y*2.08f,.039f,8);
        dark.Pipe(elbow-Y*2.08f,elbow-Y*2.177f-Z*.16f,.039f,8);
        foreach(float height in new[]{.435f,1.724f})
            Block(oxide,k-.99f,height,-59.562f,.092f,.046f,.178f);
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
    static void Cut(MeshFilter filter,Func<V,bool> exclude){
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

    void ServiceBarriers(){
        // A welded mesh guard beside the dispatch depot and a pressed
        // double crash rail at the boiler yard share the old bolt spacing.
        void Feet(float x,float z,bool guard){
            foreach(int s in new[]{-1,1}){
                float a=x+.676f*s;
                Block(steel,a,0,z,.221f,.035f,.319f);
                foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
                    V bolt=new V(a+.078f*i,.035f,z+.121f*j);
                    dark.Pipe(bolt,bolt+.034f*Y,.015f,6);
                }
                float w=guard?.061f:.114f;
                Block(steel,a,.035f,z,w,1.66f,w);
                Block(dark,a,1.695f,z,w+.023f,.034f,w+.023f);
                if(!guard){
                    Block(ochre,a,1.403f,z,.122f,.124f,.122f);
                    Block(dark,a,1.537f,z,.122f,.073f,.122f);
                }
            }
        }
        const float depot=-53.983f,rail=-38.188f;
        Feet(depot,36.785f,true);
        foreach(float height in new[]{.158f,.863f,1.612f})
            Block(steel,depot,height,36.785f,1.29f,.047f,.045f);
        for(int i=-8;i<=8;i++)
            Block(dark,depot+.077f*i,.161f,36.81f,.007f,1.494f,.007f);
        for(int i=0;i<13;i++)
            Block(dark,depot,.237f+i*.108f,36.817f,1.308f,.007f,.007f);
        Feet(rail,65.785f,false);
        foreach(float y in new[]{.47f,.99f}){
            // Two rolled crests with a recessed bolting channel.
            float[] folds={0,.018f,.018f,.071f,.071f,.024f,.024f,.071f,.071f,.018f,.018f,0};
            V point(int i)=>new V(rail-.795f,y+i*.03f,65.728f-folds[i]);
            V run=X*1.59f;
            for(int i=1;i<folds.Length;i++){
                V a=point(i-1),b=point(i);
                steel.Quad(a,b,b+run,a+run,-Z);
                V t=Z*.006f;
                steel.Quad(a+t,b+t,b+run+t,a+run+t,Z);
            }
            foreach(float dx in new[]{-.676f,.676f}){
                Block(steel,rail+dx,y+.147f,65.719f,.11f,.038f,.018f);
                dark.Pipe(new V(rail+dx,y+.165f,65.705f),new V(rail+dx,y+.165f,65.683f),.018f,6);
            }
        }
    }

    void StreetReturns(){
        // The narrow end of the tyre service yard. Both original extractor
        // models sit inside this steel enclosure on the east side of the
        // precast fence; their placement dimensions are in yard.tsv.
        const float fan=65.785f,centre=25.292f;
        Block(stone,fan,0,centre,.32f,.183f,1.59f);
        Block(steel,fan-.136f,.183f,centre,.048f,1.494f,1.568f);
        Block(steel,fan,1.677f,centre,.32f,.053f,1.59f);
        foreach(float z in new[]{centre-.768f,centre,centre+.768f})
            Block(steel,fan+.012f,.183f,z,.248f,1.494f,.048f);
        foreach(float z in new[]{centre-.384f,centre+.384f}){
            Block(dark,fan+.011f,.183f,z,.245f,.564f,.717f);
            for(int i=0;i<8;i++)
                Block(teal,fan+.143f,.233f+.061f*i,z,.014f,.039f,.68f);
            Block(steel,fan+.012f,.747f,z,.248f,.028f,.717f);
            Block(steel,fan+.012f,1.461f,z,.248f,.216f,.717f);
            for(int i=-3;i<=3;i++)
                Block(dark,fan+.145f,.767f,z+i*.098f,.011f,.71f,.012f);
        }

        // Two bicycle stands turn parallel to the street, within the
        // former advertising support's .32 x 1.59 m footprint.
        foreach(float z in new[]{-2.986f,-2.194f}){
            V crown=new V(65.786f,.469f,z);
            foreach(int sign in new[]{-1,1}){
                V foot=crown+.296f*sign*Z-Y*.469f;
                Block(steel,foot.x,0,foot.z,.18f,.023f,.156f);
                steel.Pipe(foot+.023f*Y,foot+.469f*Y,.03f,10);
                foreach(float d in new[]{-.067f,.067f})
                    dark.Pipe(foot+X*d+Y*.023f,foot+X*d+Y*.041f,.011f,6);
            }
            V Point(int i){
                float turn=Mathf.PI*i/12;
                return crown+.296f*(Z*Mathf.Cos(turn)+Y*Mathf.Sin(turn));
            }
            for(int i=0;i<12;i++)
                steel.Pipe(Point(i),Point(i+1),.03f,10);
            steel.Pipe(crown-Z*.275f-Y*.133f,crown+Z*.275f-Y*.133f,.018f,8);
        }

        // Window OK039. Keep the guard low, within its original reveal.
        // Its feet sit on the sloped concrete apron, never on the lawn.
        V mid=new V(-52.098f,0,-15.143f),u=Rad(-61.5f*Mathf.Deg2Rad),n=V.Cross(u,Y);
        foreach(int sign in new[]{-1,1}){
            V foot=mid+sign*.689f*u;
            steel.Box(foot-u*.074f-n*.07f+Y*.056f,u*.148f,Y*.043f,n*.14f);
            steel.Pipe(foot+Y*.099f,foot+Y*.941f,.032f,10);
            dark.Pipe(foot+Y*.102f,foot+Y*.169f,.048f,10);
        }
        foreach(float h in new[]{.268f,.911f})
            steel.Pipe(mid-.693f*u+Y*h,mid+.693f*u+Y*h,.027f);
        for(int i=-4;i<=4;i++){
            V point=mid+i*.139f*u;
            steel.Pipe(point+Y*.283f,point+Y*.891f,.011f,6);
        }
    }

    void SalvagedPanels(){
        // The original booking is a 2.08 x .76 m stack turned 38 degrees.
        // Separating battens carry five dismantled panels with folded edges.
        V mid=new V(.39f,0,22.88f),u=Rad(38*Mathf.Deg2Rad),v=V.Cross(u,Y);
        void Part(Surface s,float x,float y,float z,float w,float h,float d){
            s.Box(mid+u*(x-w*.5f)+Y*y+v*(z-d*.5f),u*w,Y*h,v*d);
        }
        for(int j=0;j<5;j++){
            float y=.122f*j;
            foreach(float dx in new[]{-.701f,.701f})
                Part(wood,dx,y,0,.097f,.046f,.746f);
            Part(steel,0,y+.046f,0,2.073f,.064f,.74f);
            foreach(int s in new[]{-1,1}){
                Part(j==2?dark:teal,0,y+.051f,.373f*s,2.068f,.047f,.006f);
                Part(steel,0,y+.11f,.342f*s,2.068f,.012f,.056f);
            }
            foreach(float x in new[]{-.735f,0,.735f})
                Part(steel,x,y+.11f,0,.079f,.012f,.626f);
        }
        foreach(float x in new[]{-.667f,.667f}){
            foreach(float z in new[]{-.378f,.378f})
                Part(dark,x,.021f,z,.033f,.599f,.004f);
            Part(dark,x,.614f,0,.033f,.006f,.756f);
        }
        // The fallen casement never had collision. Use only visible
        // batches so the crossing under the east gallery stays traversable.
        mid=new V(-4.96f,0,-9.58f);u=Rad(-18*Mathf.Deg2Rad);v=V.Cross(u,Y);
        foreach(int sign in new[]{-1,1}){
            Part(dark,sign*.608f,0,0,.084f,.078f,1.85f);
            Part(dark,0,0,sign*.883f,1.132f,.078f,.084f);
            Part(teal,sign*.587f,.078f,0,.029f,.023f,1.787f);
            Part(teal,0,.078f,sign*.857f,1.142f,.023f,.029f);
            Part(dark,-.632f,.09f,.64f*sign,.033f,.028f,.144f);
        }
        Part(teal,0,.018f,.27f,1.13f,.043f,.044f);
        Part(dark,.608f,.08f,-.19f,.069f,.036f,.152f);
        Part(dark,.554f,.116f,-.19f,.157f,.014f,.034f);
    }

    void PayBoothTrim(float x){
        // Five standing-seam sheets fall towards the service side. A
        // capped drip edge and open rear gutter replace the painted box.
        const float rear=-59.035f,front=-55.385f;
        V Fall(float at)=>new V(at,2.636f,rear);
        V slope=new V(0,.086f,front-rear);
        for(int i=0;i<5;i++){
            V a=Fall(x-1.815f+i*.726f);
            V b=a+X*.726f;
            steel.Quad(a,a+slope,b+slope,b,Y);
            if(i!=0)dark.Beam(a+Y*.011f,a+slope+Y*.011f,.023f,.027f);
        }
        foreach(int sign in new[]{-1,1}){
            V a=Fall(x+sign*1.815f),b=a+slope;
            V c=new V(b.x,2.461f,b.z),d=new V(a.x,2.461f,a.z);
            teal.Quad(a,b,c,d,sign*X);
            V lip=X*(sign*.004f);
            teal.Quad(a-lip,b-lip,c-lip,d-lip,-sign*X);
            dark.Beam(a,b,.058f,.044f);
            // Side brackets transfer the overhang to the top of the posts.
            float edge=x+sign*1.31f;
            Bar(steel,new V(edge,2.045f,-56.24f),new V(edge,2.438f,-55.65f),.044f);
            Block(dark,edge,2.422f,-55.95f,.074f,.039f,.79f);
        }
        Block(teal,x,2.446f,-55.368f,3.664f,.277f,.038f);
        Block(dark,x,2.714f,-55.363f,3.702f,.035f,.09f);
        Block(dark,x,2.618f,-59.028f,3.62f,.018f,.024f);
        Block(steel,x,2.516f,-59.085f,3.659f,.019f,.098f);
        Block(dark,x,2.535f,-59.127f,3.659f,.109f,.014f);
        float drain=x+1.198f;
        V pipe=new V(drain,2.256f,-58.854f);
        dark.Pipe(new V(drain,2.52f,-59.077f),pipe,.043f,10);
        dark.Pipe(pipe,pipe-Y*2.013f,.043f,10);
        dark.Pipe(pipe-Y*2.013f,pipe-Y*2.126f-Z*.127f,.043f,10);
        foreach(float height in new[]{.511f,1.936f}){
            Block(dark,drain,height,-58.807f,.119f,.032f,.037f);
            steel.Pipe(new V(drain,height,-58.854f),new V(drain,height+.032f,-58.854f),.051f,10);
        }
        // Angled ventilation louvres, cable conduit and a junction box on
        // the blind wall. Keep the west doorway and service hatch clear.
        Block(dark,x-.745f,1.673f,-58.807f,.612f,.344f,.024f);
        for(int j=0;j<7;j++){
            V edge=new V(x-1.031f,1.721f+.044f*j,-58.82f);
            V run=X*.572f,kick=new V(0,-.029f,-.041f);
            steel.Quad(edge,edge+run,edge+run+kick,edge+kick,Y-Z);
        }
        Block(steel,x+.52f,1.35f,-58.84f,.261f,.407f,.091f);
        Block(dark,x+.52f,1.368f,-58.889f,.224f,.37f,.01f);
        foreach(float dx in new[]{.475f,.568f})
            dark.Pipe(new V(x+dx,1.755f,-58.816f),new V(x+dx,2.46f,-58.816f),.014f);
        foreach(float h in new[]{.199f,.791f,1.924f})
            steel.Pipe(new V(x-1.302f,h,-57.814f),new V(x-1.302f,h+.092f,-57.814f),.016f,8);
    }

    void TrolleyRoof(float x,float z,int side){
        // Corrugated sheet, not a row of bars floating on a roof slab.
        // The fall is reversed at the second corral. All braces are above
        // the open mouth so the carts can still be wheeled in and out.
        V low=new V(x-1.32f,2.407f,z-side*2.013f);
        V slope=new V(0,.069f,side*4.026f);
        const float pitch=.165f;
        for(int i=0;i<16;i++){
            V Point(float u,float h)=>low+X*(pitch*(i+u))+Y*h;
            V a=Point(0,0),b=Point(.49f,0),c=Point(.625f,.023f),d=Point(.865f,.023f),e=Point(1,0);
            void Fold(V p,V q){
                V down=Y*.004f;
                steel.Quad(p,p+slope,q+slope,q,Y);
                steel.Quad(p-down,p+slope-down,q+slope-down,q-down,-Y);
            }
            Fold(a,b);Fold(b,c);Fold(c,d);Fold(d,e);
        }
        for(int j=-1;j<=1;j++){
            float station=z+j*1.715f;
            float lip=2.403f+.069f*(.5f+j*side*1.715f/4.026f);
            Block(steel,x,2.34f,station,2.586f,lip-2.34f,.074f);
        }
        foreach(int sign in new[]{-1,1}){
            V a=low+X*(sign<0?0:2.64f)-Y*.015f;
            teal.Beam(a,a+slope,.052f,.097f);
            float front=z+sign*side*2.028f;
            Block(teal,x,2.339f,front,2.693f,sign<0?.102f:.168f,.031f);
            Block(dark,x,2.317f,front,2.694f,.022f,.066f);
            foreach(float dx in new[]{-1.144f,1.144f}){
                steel.Pipe(new V(x+dx,2.379f,front-.022f),new V(x+dx,2.379f,front+.022f),.015f,6);
            }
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
        // Leave the eastern end of the sill short of the full-height pay
        // machine. The paperwork and the cup retain their original support.
        Block(wood,k-.39f,.98f,-56.25f,1.83f,.082f,.57f);
        Block(wood,k+.915f,.98f,-56.339f,.78f,.082f,.392f);
        foreach(int i in new[]{-1,1}){
            Block(steel,k+.612f*i,1.06f,-56.28f,.055f,1.12f,.081f);
            Face(panes,new V(k+.935f*i-.299f,1.062f,-56.28f),X*.598f,Y*1.118f);
        }
        Face(panes,new V(k+1.3f,.984f,-58.617f),Z*2.294f,Y*1.196f);
        Face(panes,new V(k-.59f,1.753f,-56.28f),X*1.18f,Y*.427f);
        Block(steel,k,1.729f,-56.28f,1.21f,.048f,.061f);
        for(int i=0;i<3;i++)Block(dark,k+1.306f,1.008f,-58.06f+.56f*i,.064f,1.2f,.035f);
        Block(steel,k,2.461f,-57.21f,3.63f,.156f,3.65f);
        PayBoothTrim(k);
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
            TrolleyRoof(x,z,side);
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
        // s:19-10 cut through the court edging 2.07 m off the east
        // gallery axis. s:27-17 stood in the cargo driveway at z=37.78.
        // Neither needs a second object in the same position.
        foreach(string id in new[]{"s:15-06","s:10-14","s:25-04","s:19-10","s:28-02"}){
            string prefix=id+"|"+id.Substring(0,4)+"|";
            var bookcase=filters.Where(f=>f && f.sharedMesh.name.StartsWith(prefix,StringComparison.Ordinal)).ToArray();
            if(bookcase.Length!=3)throw new InvalidOperationException("Unexpected shelf geometry "+id);
            foreach(var f in bookcase)UnityEngine.Object.DestroyImmediate(f.gameObject);
        }
        foreach(string key in new[]{"s:11-13|s:11|part","s:23-08|s:23|part",
            "s:28-01|s:28|part","s:27-17|s:27|part","s:29-12|s:29|part","s:31-21|s:31|part"})
            UnityEngine.Object.DestroyImmediate(filters.Single(f=>f && f.sharedMesh.name==key).gameObject);
        // The beds and bitumen walks meet at grade. Legacy outline stripes
        // and raised flat dirt decals cut across both materials in the garden.
        foreach(var f in filters.Where(f=>f && System.Text.RegularExpressions.Regex.IsMatch(
            f.sharedMesh.name,@"^s:(1[89]|2[0-3])\|s:\1\|(line|stain|tarnish|burn)$")))
            UnityEngine.Object.DestroyImmediate(f.gameObject);
        // Retire the entire old rail, including its mesh collider. The
        // factory's precast walls and the southern sheet runs replace it.
        UnityEngine.Object.DestroyImmediate(filters.Single(f=>f && f.sharedMesh.name=="site-fence|s:00|line").gameObject);
        // Replace the two isolated crossings on the far carriageway.
        var farPaint=filters.Single(f=>f && f.sharedMesh.name=="46|outer0|paint");
        UnityEngine.Object.DestroyImmediate(farPaint.gameObject);
        Cut(filters.Single(f=>f && f.sharedMesh.name=="s:09|s:09|back08Slab"),
            p=>Mathf.Abs(p.z+81)<.1f && Mathf.Abs(p.y-.009f)<.006f &&
                (p.x> -63 && p.x< -57 || p.x>11 && p.x<17));
        // s:09 uses its own mesh for the 17 dashes along z=42. The worn
        // replacement belongs to the asphalt so it breaks over repairs.
        foreach(var f in filters.Where(f=>f && f.sharedMesh.name=="site-dashline|s:00|line"))
            UnityEngine.Object.DestroyImmediate(f.gameObject);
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
        park.ServiceRoad();
        park.ServiceBarriers();
        park.StreetReturns();
        park.SalvagedPanels();
        var garden=new PassazhStreet("grove");garden.Square();garden.Court();
        Precast(yard,Hit("a:01|a:01|wall"));
        Perimeter(yard,Hit("a:01|a:01|wall"),metal);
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

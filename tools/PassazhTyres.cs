using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;
using Side = PassazhBoiler.Side;
using Surface = PassazhBoiler.Surface;

// Existing garage shell and two adjoining staff / stock rooms. Metric coordinates.
// The equipment uses the same scene-space material batches as the building.
internal sealed class PassazhTyres
{
    static readonly V X=V.right, Y=V.up, Z=V.forward;
    readonly Surface steel=new Surface("tyre_steel");
    readonly Surface zinc=new Surface("tyre_zinc");
    readonly Surface blue=new Surface("tyre_blue");
    readonly Surface red=new Surface("tyre_red");
    readonly Surface rubber=new Surface("tyre_rubber");
    readonly Surface trim=new Surface("tyre_joint");
    readonly Surface brick=new Surface("tyre_brick");
    readonly Surface glass=new Surface("tyre_glass");
    readonly Side face=new Side(63,36,V.left,20,4.05f);
    readonly Side east=new Side(63,23,V.forward,13,4.05f);
    readonly Side south=new Side(43,23,V.right,20,4.05f);
    readonly Side west=new Side(43,36,V.back,13,4.05f);
    const float Tau=2*Mathf.PI;

    static void Block(Surface m,V c,float w,float h,float d){
        m.Box(c-new V(w,h,d)*.5f,X*w,Y*h,Z*d);
    }
    // Closed discs for machine tables, bearing bosses, dials and fasteners.
    static void Drum(Surface m,V a,V b,float r,int count=20){
        V n=(b-a).normalized;
        V x=V.Cross(n,Mathf.Abs(n.y)>.94f?X:Y).normalized;
        V y=V.Cross(n,x);
        V At(int i)=>r*(Mathf.Cos(i*Tau/count)*x+Mathf.Sin(i*Tau/count)*y);
        m.Pipe(a,b,r,count);
        for(int i=0;i<count;i++){
            var p=At(i);var q=At(i+1);
            m.Quad(a,a+p,a+q,a,-n);
            m.Quad(b,b+p,b+q,b,n);
        }
    }
    static void Cable(Surface m,V a,V b,V c,float r,int segments=14){
        V last=a;
        for(int i=1;i<=segments;i++){
            float t=(float)i/segments;
            V p=a*((1-t)*(1-t))+b*(2*t*(1-t))+c*t*t;
            m.Pipe(last,p,r,8);last=p;
        }
    }

    void Light(Side wall,float mid,float width,float sill,int count,bool grille){
        float lo=mid-width/2,hi=mid+width/2;
        const float top=3.36f;
        wall.openings.Add(Rect.MinMaxRect(lo,sill,hi,top));
        wall.Block(trim,lo-.11f,hi+.11f,top-.02f,top+.128f,-.116f,.063f);
        wall.Block(trim,lo-.08f,hi+.08f,sill-.07f,sill+.04f,-.164f,.115f);
        wall.Block(zinc,lo-.092f,hi+.092f,sill+.03f,sill+.061f,.016f,.169f);
        foreach(float u in new[]{lo,hi})wall.Block(steel,u-.051f,u+.051f,sill+.036f,top,-.111f,.041f);
        foreach(float y in new[]{sill+.093f,top-.064f,top-.469f})
            wall.Block(steel,lo+.045f,hi-.045f,y-.036f,y+.036f,-.078f,.027f);
        for(int i=1;i<count;i++){
            float u=lo+i*width/count;
            wall.Block(steel,u-.028f,u+.028f,sill+.1f,top-.062f,-.07f,.021f);
        }
        glass.Quad(wall.At(lo,sill+.096f,-.038f),wall.At(hi,sill+.096f,-.038f),
            wall.At(hi,top-.065f,-.038f),wall.At(lo,top-.065f,-.038f),wall.n);
        if(!grille)return;
        foreach(float y in new[]{sill+.28f,top-.24f}){
            wall.Block(blue,lo-.095f,hi+.095f,y-.021f,y+.021f,.086f,.11f);
            foreach(float u in new[]{lo,hi})wall.Block(steel,u-.05f,u+.05f,y-.045f,y+.045f,.032f,.09f);
        }
        for(int i=0;i<count*4;i++){
            float u=lo+(i+.5f)*width/(count*4);
            wall.Block(steel,u-.008f,u+.008f,sill+.146f,top-.13f,.106f,.122f);
        }
    }

    void Front(){
        Light(face,2.1f,2.44f,1.92f,4,true);
        Light(face,12.23f,2.24f,1.68f,3,true);
        Light(face,16.92f,3.38f,1.31f,5,true);
        Light(west,3.02f,2.71f,1.71f,4,true);
        Light(west,9.92f,3.14f,2.46f,5,false);
        Light(south,3,3.46f,2.46f,5,false);
        Light(south,9.57f,4.3f,2.19f,6,false);
        Light(south,16.3f,4.2f,2.38f,6,false);
        foreach(float u in new[]{2.31f,6.53f,10.72f})Light(east,u,2.84f,2.38f,4,false);
        foreach(var wall in new[]{face,south,east,west}){
            void Plinth(float a,float b){
                wall.Block(trim,a,b,.008f,.42f,.001f,.076f);
                wall.Block(steel,a,b,.416f,.459f,.062f,.102f);
            }
            if(wall==face){Plinth(0,4.413f);Plinth(9.587f,20);}
            else Plinth(0,wall.width);
            wall.Block(blue,-.057f,wall.width+.057f,3.89f,4.058f,.025f,.096f);
            wall.Block(zinc,-.09f,wall.width+.09f,4.052f,4.088f,-.084f,.12f);
            foreach(float u in new[]{.158f,wall.width-.158f}){
                wall.Block(brick,u-.22f,u+.22f,.44f,3.905f,-.01f,.095f);
                wall.Block(trim,u-.235f,u+.235f,3.714f,3.86f,-.005f,.13f);
            }
        }
        // Keep the 5 m doorway and the swept volume of both existing leaves clear.
        for(int i=0;i<2;i++){
            float lo=i==0?.408f:9.94f,hi=i==0?4.06f:19.59f;
            face.Block(blue,lo,hi,.457f,1.159f,.012f,.056f);
            for(float u=lo+.034f;u<hi-.05f;u+=.151f)
                face.Block(blue,u,u+.039f,.46f,1.154f,.054f,.077f);
            face.Block(zinc,lo,hi,1.15f,1.191f,-.008f,.09f);
            face.Block(steel,lo,hi,1.126f,1.155f,.078f,.092f);
        }
        foreach(float x in new[]{53.23f,58.77f}){
            Block(brick,new V(x,1.958f,36.071f),.418f,3.083f,.14f);
            Block(steel,new V(x,3.35f,36.16f),.164f,.83f,.066f);
            foreach(float y in new[]{3.03f,3.61f})
                Drum(zinc,new V(x,y,36.19f),new V(x,y,36.22f),.032f,6);
        }
        // Galvanised sloping canopy, folded fascia and angle-iron brackets.
        V fall=new V(0,-.224f,2.43f);
        V start=new V(52.62f,3.786f,36.018f);
        zinc.Box(start,X*6.76f,Y*.032f,fall);
        for(int i=0;i<42;i++)zinc.Box(start+X*(.023f+i*.162f)+Y*.03f,X*.049f,Y*.034f,fall);
        Block(blue,new V(56,3.53f,38.46f),6.82f,.165f,.055f);
        foreach(float x in new[]{53.23f,58.77f}){
            V a=new V(x,3.735f,36.16f);
            steel.Beam(a,a+fall*.94f,.103f,.103f);
            steel.Beam(a-Y*.72f,a+fall*.69f,.06f,.06f);
            steel.Beam(a+fall*.38f,a+fall*.38f-Y*.276f,.04f,.04f);
            for(int side=-1;side<=1;side+=2)
                steel.Beam(a+X*(side*.048f),a+X*(side*.048f)+fall*.915f,.014f,.12f);
        }
        foreach(float u in new[]{.08f,.51f,.924f})
            Block(steel,start+X*3.38f+fall*u-Y*.04f,6.74f,.088f,.061f);
        foreach(float x in new[]{55.56f,56.44f})
            Block(steel,new V(x,3.545f,37.257f),.033f,.187f,.033f);
        foreach(float x in new[]{52.57f,59.34f}){
            // Short stub axles and bolted retainers for actual stock wheels.
            var p=new V(x,2.27f,36);
            Drum(steel,p,p+Z*.31f,.043f);
            Drum(zinc,p+Z*.28f,p+Z*.308f,.095f);
            Drum(steel,p+Z*.305f,p+Z*.349f,.042f,6);
        }
        foreach(float x in new[]{43.59f,62.43f}){
            var v=new V(x,.366f,36.156f);
            zinc.Pipe(v,v+Y*3.487f,.064f);
            zinc.Pipe(v,v-.167f*Y+.24f*Z,.065f);
            foreach(float j in new[]{.16f,1.5f,2.81f,3.39f}){
                zinc.Pipe(v+Y*j,v+Y*(j+.054f),.076f);
                Block(steel,v+Y*j-Z*.071f,.1f,.036f,.194f);
            }
            Block(zinc,v+Y*3.47f,.23f,.22f,.183f);
        }
    }

    // Period tyre changer based on the 1.18 x 0.77 x 1.60 m Sh-514.
    void Changer(V p){
        V P(float x,float y,float z)=>p+new V(x,y,z);
        Block(steel,P(.024f,.043f,0),.737f,.084f,.716f);
        Block(red,P(0,.35f,0),.65f,.565f,.601f);
        Block(steel,P(0,.636f,0),.681f,.049f,.635f);
        Block(steel,P(-.034f,.388f,.307f),.482f,.336f,.02f);
        Block(red,P(-.034f,.388f,.325f),.451f,.301f,.02f);
        for(int i=0;i<6;i++)Block(steel,P(-.066f,.305f+i*.031f,.34f),.244f,.012f,.02f);
        for(int i=-1;i<=1;i++){
            float x=i*.158f;
            steel.Beam(P(x,.12f,.29f),P(x,.084f,.445f),.041f,.029f);
            Block(rubber,P(x,.094f,.43f),.095f,.028f,.097f);
            for(int j=-1;j<2;j++)Block(zinc,P(x,.108f,.43f+j*.023f),.083f,.004f,.007f);
        }
        // Drive, circular platen and four radial bead clamps.
        Drum(steel,P(0,.65f,.048f),P(0,.71f,.048f),.138f);
        Drum(zinc,P(0,.706f,.048f),P(0,.75f,.048f),.249f,36);
        Drum(steel,P(0,.74f,.048f),P(0,.981f,.048f),.026f);
        Drum(zinc,P(0,.946f,.048f),P(0,.987f,.048f),.057f,6);
        for(int i=0;i<4;i++){
            V d=Quaternion.AngleAxis(i*90+45,Y)*X;
            steel.Beam(P(0,.732f,.048f)+.109f*d,P(0,.732f,.048f)+.324f*d,.057f,.038f);
            zinc.Beam(P(0,.714f,.048f)+.314f*d,P(0,.788f,.048f)+.314f*d,.044f,.042f);
        }
        Block(red,P(-.144f,1.061f,-.322f),.136f,1.07f,.127f);
        steel.Beam(P(-.144f,1.47f,-.322f),P(.236f,1.47f,.116f),.095f,.111f);
        Block(red,P(.236f,1.47f,.116f),.136f,.157f,.135f);
        Drum(zinc,P(.236f,1.004f,.116f),P(.236f,1.608f,.116f),.03f);
        Drum(steel,P(.236f,1.32f,.116f),P(.236f,1.4f,.116f),.052f);
        steel.Beam(P(.19f,.99f,.062f),P(.254f,1.023f,.145f),.054f,.038f);
        steel.Beam(P(-.144f,1.47f,-.322f),P(-.46f,1.284f,-.184f),.027f,.025f);
        Drum(rubber,P(-.424f,1.306f,-.2f),P(-.539f,1.237f,-.15f),.026f);
        // Side bead breaker and cylinder, stowed.
        Block(rubber,P(.344f,.322f,.104f),.046f,.307f,.254f);
        Drum(steel,P(.32f,.342f,-.206f),P(.541f,.342f,-.206f),.071f);
        red.Beam(P(.531f,.34f,-.206f),P(.517f,.34f,.228f),.07f,.088f);
        Block(zinc,P(.456f,.337f,.157f),.032f,.181f,.203f);
        steel.Beam(P(.515f,.31f,.222f),P(.554f,.9f,.233f),.022f,.028f);
        Drum(rubber,P(.552f,.823f,.232f),P(.566f,.969f,.235f),.024f);
        Cable(rubber,P(-.167f,1.342f,-.34f),P(-.72f,.499f,-.31f),P(-.29f,.22f,-.21f),.014f);
    }

    void Balancer(V p){
        V P(float x,float y,float z)=>p+new V(x,y,z);
        Block(steel,P(0,.043f,0),.816f,.082f,.625f);
        Block(blue,P(0,.479f,0),.762f,.806f,.596f);
        Block(steel,P(0,.894f,0),.827f,.078f,.648f);
        Block(zinc,P(-.03f,.484f,.303f),.563f,.492f,.022f);
        Block(blue,P(-.03f,.484f,.317f),.528f,.461f,.021f);
        for(int i=0;i<8;i++)Block(steel,P(-.118f,.42f+.029f*i,.334f),.233f,.011f,.023f);
        // Cast weight organiser and analogue instrument panel.
        for(int i=0;i<6;i++){
            Block(rubber,P(-.313f+.124f*i,.935f,.104f),.109f,.006f,.251f);
            for(int j=0;j<3;j++)
                Block(zinc,P(-.318f+.124f*i+.017f*Mathf.Cos(j+i),.945f,.045f+j*.059f),.036f+.007f*i,.018f,.022f);
        }
        Block(blue,P(0,1.063f,-.225f),.803f,.31f,.191f);
        Block(steel,P(0,1.079f,-.123f),.752f,.23f,.025f);
        foreach(float x in new[]{-.243f,-.051f}){
            Drum(zinc,P(x,1.08f,-.117f),P(x,1.08f,-.098f),.088f);
            Drum(trim,P(x,1.08f,-.098f),P(x,1.08f,-.094f),.073f);
            for(int i=0;i<11;i++){
                V dir=Quaternion.AngleAxis(i*14-70,Z)*Y;
                steel.Beam(P(x,1.075f,-.091f)+dir*.052f,P(x,1.075f,-.091f)+dir*.066f,.004f,.004f);
            }
            red.Beam(P(x,1.049f,-.09f),P(x-.041f,1.115f,-.09f),.006f,.006f);
        }
        for(int i=0;i<3;i++){
            float x=.12f+i*.086f;
            Drum(zinc,P(x,1.068f,-.117f),P(x,1.068f,-.085f),.033f);
            Drum(i==2?red:rubber,P(x,1.068f,-.088f),P(x,1.068f,-.058f),.024f);
        }
        // A stock E34 wheel is centred on the horizontal spindle.
        Drum(steel,P(.357f,.661f,0),P(.562f,.661f,0),.08f);
        Drum(zinc,P(.411f,.661f,0),P(.932f,.661f,0),.026f);
        Drum(steel,P(.731f,.661f,0),P(.787f,.661f,0),.087f);
        Drum(zinc,P(.762f,.661f,0),P(.841f,.661f,0),.052f,6);
        steel.Beam(P(.8f,.55f,-.105f),P(.8f,.772f,.105f),.022f,.022f);
        V Arc(int i,float x,float r){
            float a=(i-10)*.15f;
            return P(x,.661f+r*Mathf.Cos(a),r*Mathf.Sin(a));
        }
        for(int i=0;i<20;i++){
            V n=(Arc(i,0,1)-P(0,.661f,0)).normalized;
            foreach(float r in new[]{.383f,.4f})
                blue.Quad(Arc(i,.446f,r),Arc(i,.826f,r),Arc(i+1,.826f,r),Arc(i+1,.446f,r),r>.39f?n:-n);
            foreach(float x in new[]{.446f,.826f})
                steel.Quad(Arc(i,x,.4f),Arc(i,x,.36f),Arc(i+1,x,.36f),Arc(i+1,x,.4f),x>.5f?X:-X);
        }
        foreach(int i in new[]{0,20})steel.Beam(Arc(i,.44f,.38f),Arc(i,.834f,.38f),.04f,.039f);
        steel.Beam(P(.294f,.649f,-.246f),P(.484f,.7f,-.381f),.074f,.071f);
    }

    void Service(){
        Changer(new V(53.08f,0,24.53f));
        Balancer(new V(56.47f,0,24.42f));
        // Bench vulcaniser, screw handle and hot shoe; the far half of the
        // bench remains available for a loose tube and hand tools.
        V P(float x,float y,float z)=>new V(50.606f+x,.82f+y,23.76f+z);
        Block(steel,P(0,.026f,0),.35f,.052f,.39f);
        Block(red,P(0,.265f,-.132f),.094f,.461f,.109f);
        Block(red,P(0,.496f,.021f),.109f,.077f,.389f);
        Drum(zinc,P(0,.202f,.12f),P(0,.65f,.12f),.021f);
        Drum(steel,P(0,.181f,.12f),P(0,.248f,.12f),.098f);
        Drum(red,P(0,.054f,.12f),P(0,.103f,.12f),.1f);
        Drum(steel,P(-.171f,.627f,.12f),P(.171f,.627f,.12f),.013f);
        Cable(rubber,P(.06f,.217f,.12f),P(.234f,.33f,-.21f),P(0,.386f,-.18f),.011f);
        // Receiver and motor saddle for the catalogue pump, with a hard line
        // along the back of the bay and a flexible drop to the changer.
        V r=new V(49.688f,.349f,30.454f);
        Drum(blue,r-Z*.822f,r+Z*.822f,.261f,32);
        foreach(float side in new[]{-1f,1f}){
            Block(steel,r+Z*(side*.537f)-Y*.225f,.489f,.248f,.076f);
            Drum(steel,r+Z*(side*.787f),r+Z*(side*.816f),.272f,32);
        }
        Block(steel,r+Y*.264f,.673f,.061f,1.605f);
        steel.Pipe(r+Z*.819f,r+Z*1.047f,.033f);
        var elbow=r+Z*1.043f;
        steel.Pipe(elbow,elbow+Y*1.5f,.031f);
        V end=new V(49.243f,1.835f,23.208f);
        blue.Pipe(elbow+Y*1.486f,end+Z*8.289f,.021f);
        blue.Pipe(end,end+Z*8.31f,.021f);
        blue.Pipe(end,end+X*8.783f,.021f);
        for(int i=0;i<9;i++){
            Block(steel,end+X*(i+.33f)-Z*.045f,.034f,.07f,.136f);
            Block(steel,end+Z*(i+.17f)-X*.073f,.166f,.076f,.037f);
        }
        red.Pipe(end+X*3.4f,end+X*3.4f+Z*.175f,.032f);
        Cable(rubber,end+X*3.4f+Z*.175f,new V(52.103f,.385f,23.44f),new V(52.86f,.42f,24.28f),.016f);
        var reel=new V(49.2f,1.423f,28.164f);
        Drum(steel,reel-X*.112f,reel+X*.187f,.032f);
        for(int i=0;i<5;i++){
            V Loop(float a)=>reel+X*(a*.0051f)+Z*(.166f*Mathf.Sin(a))+Y*(.37f*Mathf.Cos(a)-.334f);
            for(int j=0;j<20;j++){
                float a=Tau*(i+j*.05f);
                rubber.Pipe(Loop(a),Loop(a+Tau*.05f),.015f,8);
            }
        }
        Cable(rubber,reel+Y*.035f,end+Z*4.85f+X*.15f,end+Z*4.85f,.016f);
        Cable(rubber,reel+X*.16f+Y*.035f,reel+Z*.423f,reel+Z*.36f-Y*.923f,.016f);
        // Two rails carry each upright wheel. Wall ties stop the upper row
        // from falling back through the metal siding.
        foreach(float x in new[]{49.784f,50.832f,51.88f}){
            Block(steel,new V(x,.749f,36.534f),.046f,1.5f,.052f);
            Block(steel,new V(x,.749f,36.99f),.046f,1.5f,.052f);
            Block(steel,new V(x,1.45f,36.52f),.043f,.044f,.985f);
            foreach(float y in new[]{.091f,.832f})
                Block(steel,new V(x,y,36.762f),.046f,.041f,.509f);
        }
        foreach(float y in new[]{.076f,.817f})
            foreach(float z in new[]{36.534f,36.99f})
                Block(blue,new V(50.832f,y,z),2.156f,.06f,.045f);
    }

    void Build(GameObject[] roots,Transform yard){
        Front();
        var sides=new List<Side>{face,east,south,west};
        var filters=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
            .Where(f=>f.sharedMesh).ToArray();
        var wall=filters.First(f=>f.sharedMesh.name=="a:18|a:18|wall").GetComponent<BallisticCollider>();
        var metal=filters.First(f=>f.sharedMesh.name=="Д200|a:18|door").GetComponent<BallisticCollider>();
        var rooms=new HashSet<string>{"a:18","a:19","a:20"};
        var cutRooms=new HashSet<string>();
        int cuts=0,paint=0;
        foreach(var f in filters){
            var key=f.sharedMesh.name.Split('|');
            if(key.Length!=3)continue;
            if(key[2]=="line" && (key[0].StartsWith("s:")||key[0]=="site-roadline"||key[0]=="site-fine")){
                var box=f.GetComponent<Renderer>();
                if(!box||box.bounds.Intersects(new Bounds(new V(53,0,29.5f),new V(20,.09f,13))))
                    paint+=PassazhBoiler.Cut(f,sides,false,Rect.MinMaxRect(43,23,63,36));
                continue;
            }
            if(key[0]!=key[1]||!rooms.Contains(key[0]))continue;
            if(key[2]!="wall" && key[2]!="skin" && key[2]!="chipped")continue;
            int n=PassazhBoiler.Cut(f,sides,false);
            if(key[2]=="wall" && n>0)cutRooms.Add(key[0]);
            cuts+=n;
        }
        if(!rooms.SetEquals(cutRooms))throw new InvalidOperationException("Uncut tyre shop wall");
        Service();
        trim.Save(yard,wall,true);
        brick.Save(yard,wall,true);
        steel.Save(yard,metal,true);
        red.Save(yard,metal,true);
        blue.Save(yard,metal,true);
        zinc.Save(yard,metal,false);
        rubber.Save(yard,metal,false);
        glass.Save(yard,wall,false);
        var contact=yard.Find("Plant_tyre_glass").gameObject;
        var hit=contact.AddComponent<BallisticCollider>();
        hit._typeOfMaterial=MaterialType.Glass;
        hit.SurfaceSound=wall.SurfaceSound;
        foreach(var side in sides)foreach(var window in side.openings){
            var pane=contact.AddComponent<BoxCollider>();
            pane.center=side.At(window.center.x,window.center.y,-.038f);
            pane.size=side.u.x!=0?new V(window.width,window.height,.012f):new V(.012f,window.height,window.width);
        }
        Debug.Log($"PASSAZH TYRES cuts={cuts} windows={sides.Sum(w=>w.openings.Count)} paint={paint}");
    }
    internal static void Install(GameObject[] roots,Transform yard)=>new PassazhTyres().Build(roots,yard);
}

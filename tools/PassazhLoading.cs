using System;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;
using Surface = PassazhBoiler.Surface;

// s:11 between the receiving bay, the north service road and the tyre shop.
// Cross-dock for trucks at road level, with two independent ways onto the deck.
internal sealed class PassazhLoading
{
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    const float West=21.85f,East=35.55f,Back=30.84f,Front=35.28f,Floor=1.15f;
    const float Toe=21.99f,Top=Toe+10*Floor,Outer=28.55f;
    readonly Surface concrete=new Surface("dock_concrete");
    readonly Surface steel=new Surface("dock_steel");
    readonly Surface blue=new Surface("dock_blue");
    readonly Surface zinc=new Surface("dock_zinc");
    readonly Surface ochre=new Surface("dock_ochre");
    readonly Surface tyre=new Surface("dock_rubber");
    readonly Surface trim=new Surface("dock_trim");
    readonly Surface paint=new Surface("dock_paint");

    static void Box(Surface m,V c,float w,float h,float d)
        =>m.Box(c-new V(w,h,d)*.5f,w*X,h*Y,d*Z);

    // Embedded anchors leave the walkable slab planar.
    void Railing(V a,V b,int spans){
        var direction=(b-a).normalized;
        for(int i=0;i<=spans;i++){
            var p=V.Lerp(a,b,i/(float)spans);
            Box(steel,p+Y*.502f,.051f,1.022f,.051f);
            Box(trim,p+Y*.017f,.132f,.034f,.132f);
        }
        foreach(float h in new[]{.51f,1.01f})
            blue.Pipe(a+h*Y-.021f*direction,b+h*Y+.021f*direction,h>.6f?.034f:.021f,12);
    }

    void Platform(){
        float width=East-West,depth=Front-Back;
        concrete.Box(new V(West,0,Back),X*width,Y*Floor,Z*depth);
        // Full-thickness wedge, not a hollow slab with a gap at the bottom.
        var a=new V(Toe,0,Outer);
        var b=new V(Top,Floor,Outer);
        var rise=Y*Floor;
        var along=Z*(Back-Outer);
        concrete.Quad(a,b,b+along,a+along,Y);
        concrete.Quad(a,b,b-rise,a,-Z);
        concrete.Quad(a+along,b+along-rise,b+along,a+along,Z);
        concrete.Quad(a,a+along,b+along-rise,b-rise,-Y);
        concrete.Box(b-rise,X*(East-Top),rise,along);
        Railing(a+.24f*(X+.1f*Y)+Z*.109f,b+Z*.109f,7);
        Railing(b+Z*.109f,new V(East-.119f,Floor,Outer+.109f),1);
        Railing(new V(East-.119f,Floor,Outer+.262f),new V(East-.119f,Floor,Front-.465f),4);
        Railing(new V(West+.131f,Floor,Back+.159f),new V(West+.131f,Floor,32.176f),1);
        Railing(new V(West+.131f,Floor,34.104f),new V(West+.131f,Floor,Front-.192f),1);
        // Back edge of the deck beside the ramp. Leave the top landing clear.
        Railing(new V(West+.333f,Floor,Back+.177f),new V(Top-.212f,Floor,Back+.177f),7);
        const int steps=7;
        const float run=.323f,edge=32.29f;
        float start=West-run*(steps-1);
        for(int i=0;i<steps-1;i++){
            float y=Floor*(i+1)/steps,x=start+run*i;
            concrete.Box(new V(x,0,edge),X*run,Y*y,Z*1.704f);
            Box(trim,new V(x-.005f,y-.027f,edge+.852f),.024f,.052f,1.707f);
        }
        foreach(float z in new[]{edge+.064f,edge+1.64f})
            Railing(new V(start+.053f,Floor/steps,z),new V(West+.045f,Floor,z),2);
        // Recessed cast panels, steel nosing, black dock buffers and fixings.
        for(int j=0;j<8;j++){
            float x=West+(j+.5f)*width/8;
            Box(concrete,new V(x,.544f,Front+.023f),width/8-.024f,1.01f,.056f);
            Box(steel,new V(x,Floor-.066f,Front+.053f),width/8-.008f,.132f,.138f);
            foreach(float dx in new[]{-.549f,.549f}){
                var p=new V(x+dx,.955f,Front+.136f);
                steel.Pipe(p-.012f*Z,p+.104f*Z,.032f,10);
                Box(tyre,p,.279f,.356f,.168f);
                Box(trim,p+.086f*Z,.064f,.061f,.021f);
            }
            for(int i=0;i<3;i++)
                Box(paint,new V(x+(i-1)*.233f,Floor-.07f,Front+.124f),.139f,.096f,.007f);
        }
        for(int i=0;i<5;i++){
            float x=23.18f+i*2.675f;
            Box(paint,new V(x,1.155f,34.979f),2.395f,.006f,.046f);
        }
        // Seal joints between precast slabs. Stop at the ends of the nosing.
        for(int i=1;i<8;i++){
            float x=West+i*width/8;
            Box(trim,new V(x,Floor+.001f,33.036f),.012f,.004f,4.372f);
        }
        Box(trim,new V(28.7f,Floor+.001f,33.115f),width-.04f,.003f,.012f);
        for(int i=1;i<6;i++){
            float riseAt=Floor*i/6;
            Box(trim,new V(Toe+riseAt*10,riseAt+.002f,29.69f),.013f,.004f,2.218f);
        }
        // Stripes on the apron leave room for the service road and truck tyres.
        foreach(float x in new[]{21.75f,25.283f,29.784f,35.594f}){
            Box(paint,new V(x,.009f,36.98f),.107f,.005f,1.919f);
            Box(paint,new V(x,.009f,36.008f),.593f,.005f,.099f);
        }
    }

    // Riveted posts with a replaceable contrasting shoe and collision guards.
    void Column(float x,float z){
        var foot=new V(x,Floor,z);
        Box(concrete,foot+Y*.126f,.366f,.252f,.366f);
        Box(steel,foot+Y*.269f,.382f,.045f,.385f);
        Box(blue,new V(x,2.964f,z),.152f,3.126f,.152f);
        for(int j=0;j<2;j++){
            Box(ochre,foot+Y*(.403f+j*.296f),.173f,.128f,.173f);
            foreach(int i in new[]{-1,1}){
                V pin=foot+new V(i*.142f,.28f,(j==0?-1:1)*.142f);
                Box(trim,pin+.022f*Y,.037f,.047f,.037f);
            }
        }
        Box(steel,new V(x,4.478f,z),.221f,.056f,.282f);
    }

    static float RoofY(float z)=>5.974f-.234f*Mathf.Abs(z-32.51f);
    void Canopy(){
        const float ridge=32.51f;
        float[] grid={22.132f,25.314f,29.766f,35.177f};
        for(int i=0;i<grid.Length;i++){
            float x=grid[i];
            Column(x,31.052f);Column(x,35.046f);
            Box(blue,new V(x,4.562f,ridge),.134f,.146f,8.828f);
            foreach(int sign in new[]{-1,1}){
                var a=new V(x,RoofY(ridge),ridge);
                var b=new V(x,RoofY(ridge+sign*4.4f),ridge+sign*4.4f);
                blue.Beam(a,b,.129f,.105f);
                for(int j=0;j<4;j++){
                    var top=V.Lerp(a,b,(j+.5f)/4);
                    var lo=new V(x,4.566f,ridge+sign*1.1f*j);
                    steel.Beam(lo,top,.061f,.065f);
                    steel.Beam(lo+Z*(sign*1.1f),top,.061f,.065f);
                }
                steel.Beam(b,b+Y*(4.559f-b.y),.063f,.075f);
            }
            var lower=new V(x,3.761f,31.052f);
            blue.Beam(lower,new V(x,4.556f,30.028f),.088f,.101f);
            blue.Beam(new V(x,3.761f,35.046f),new V(x,4.556f,36.214f),.088f,.101f);
            if(i==0)continue;
            foreach(float z in new[]{31.052f,35.046f}){
                blue.Beam(new V(grid[i-1],3.738f,z),new V(grid[i-1]+.775f,4.445f,z),.069f,.075f);
                blue.Beam(new V(x,3.738f,z),new V(x-.775f,4.445f,z),.069f,.075f);
            }
        }
        foreach(float z in new[]{31.052f,35.046f,33.414f,29.757f})
            Box(steel,new V(28.665f,4.428f,z),14.277f,.123f,.113f);
        // Standing seams and underside purlins follow the pitch of both slopes.
        foreach(int sign in new[]{-1,1}){
            V eave=new V(21.436f,6.141f,ridge);
            V slope=(sign*Z-.234f*Y)*4.547f;
            zinc.Box(eave,14.407f*X,.041f*Y,slope);
            for(int i=0;i<5;i++){
                var p=eave+slope*((i+.41f)/5f)-Y*.051f;
                Box(steel,p+X*7.206f,14.422f,.114f,.081f);
            }
            for(int j=0;j<=32;j++)
                trim.Box(eave+X*(.017f+.448f*j)+.033f*Y,.031f*X,.051f*Y,slope);
            foreach(float x in new[]{21.436f,35.799f})
                blue.Box(new V(x,6.032f,ridge),X*.051f,Y*.15f,slope);
            Box(blue,eave+slope+X*7.201f-Y*.042f,14.492f,.196f,.078f);
            Box(trim,eave+slope+X*7.201f+Y*.05f,14.519f,.037f,.104f);
        }
        Box(zinc,new V(28.636f,6.192f,ridge),14.496f,.084f,.185f);
        // Suspend the lamp housings from the transverse ties.
        foreach(var p in new[]{new V(23.865f,4,33.414f),new V(28.689f,4,33.414f),
                               new V(33.589f,4,33.414f),new V(28.689f,4,29.757f)})
            foreach(float dx in new[]{-.47f,.47f})
                Box(steel,p+dx*X+Y*.259f,.032f,.275f,.032f);
    }

    // Suspended chain block on a rolled I-beam over the truck edge.
    void Hoist(){
        const float z=35.988f;
        Box(ochre,new V(28.665f,4.282f,z),14.282f,.291f,.055f);
        foreach(float y in new[]{4.454f,4.126f})
            Box(ochre,new V(28.665f,y,z),14.3f,.048f,.237f);
        foreach(float x in new[]{21.663f,35.656f}){
            Box(steel,new V(x,4.315f,z),.082f,.328f,.326f);
            Box(tyre,new V(x,4.188f,z),.153f,.119f,.354f);
        }
        V pivot=new V(27.251f,3.737f,z);
        foreach(int s in new[]{-1,1}){
            var plate=pivot+Z*(s*.169f);
            Box(steel,plate+Y*.341f,.491f,.426f,.054f);
            foreach(int n in new[]{-1,1}){
                var hub=plate+X*(n*.155f)+Y*.492f;
                steel.Pipe(hub-.125f*s*Z,hub,.078f);
                Box(trim,hub+.037f*s*Z,.054f,.054f,.045f);
            }
            Box(ochre,plate+Y*.119f,.253f,.241f,.069f);
        }
        Box(steel,pivot,.314f,.282f,.435f);
        Box(ochre,pivot,.366f,.305f,.35f);
        foreach(int s in new[]{-1,1}){
            var p=pivot+.055f*s*X;
            steel.Pipe(p,p-Y*1.323f,.016f,8);
            for(int j=0;j<21;j++){
                var q=p-Y*(.202f+.053f*j);
                Box(trim,q,j%2==0?.049f:.014f,.02f,j%2==0?.014f:.049f);
            }
        }
        V hook=pivot-Y*1.336f;
        Box(ochre,hook,.201f,.181f,.122f);
        Box(steel,hook-Y*.122f,.062f,.135f,.069f);
        var last=hook-Y*.158f;
        for(int i=1;i<=13;i++){
            float a=4.57f*i/13;
            var point=hook+new V(-.09f*Mathf.Sin(a),-.248f+.09f*Mathf.Cos(a),0);
            steel.Pipe(last,point,.024f-.007f*i/13f,10);
            last=point;
        }
    }

    // Receiving gate Д074 is at grade. No columns in its vehicle approach.
    void Receiving(){
        var v=new V(-5.325f,4.602f,18.132f);
        V slope=Z*3.764f-Y*.34f;
        zinc.Box(v,X*5.758f,Y*.049f,slope);
        for(int i=0;i<32;i++)
            trim.Box(v+(.053f+.18f*i)*X+Y*.039f,X*.045f,.051f*Y,slope);
        foreach(float x in new[]{-5.032f,.143f}){
            V mount=new V(x,4.541f,18.123f);
            Box(steel,mount-Y*.743f,.177f,1.598f,.163f);
            blue.Beam(mount,mount+slope,.149f,.144f);
            blue.Beam(mount-Y*1.433f,mount+slope*.87f,.095f,.095f);
            blue.Beam(mount-Y*.926f+slope*.321f,mount+slope*.321f,.063f,.064f);
            for(int j=0;j<5;j++){
                var foot=new V(x,j*.158f+.079f,18.936f);
                Box(j%2==0?steel:ochre,foot,.185f,.158f,.185f);
            }
            Box(concrete,new V(x,.098f,18.936f),.288f,.196f,.288f);
        }
        for(int i=0;i<5;i++)
            Box(blue,v+X*2.881f+slope*(i/4f)-Y*.051f,5.795f,.108f,.072f);
        var beam=new V(-2.446f,4.198f,20.324f);
        Box(steel,beam,5.369f,.094f,.093f);
        foreach(int s in new[]{-1,1}){
            Box(steel,beam+X*(s*.456f)-Y*.11f,.029f,.191f,.029f);
            Box(steel,beam+X*(s*2.59f)+Y*.106f,.071f,.218f,.069f);
        }
    }

    // Body, counterweight, tyres, mast and individual tines. Empty space
    // above the blades must not block players or intercept a shot.
    internal static void Loader(GameObject obj){
        void Shape(float x,float y,float z,float w,float h,float d){
            var c=obj.AddComponent<BoxCollider>();
            c.center=new V(x,y,z);
            c.size=new V(w,h,d);
        }
        Shape(-.646f,.788f,0,3.465f,.87f,1.738f);
        Shape(-1.856f,1.398f,0,1.308f,.438f,1.526f);
        Shape(-.196f,1.75f,0,.919f,1.098f,1.335f);
        Shape(-.131f,2.341f,0,1.339f,.092f,1.462f);
        Shape(1.335f,.831f,0,.191f,.854f,1.115f);
        foreach(int sign in new[]{-1,1}){
            Shape(.896f,1.756f,.366f*sign,.279f,2.967f,.155f);
            Shape(.894f,.564f,.727f*sign,1.098f,1.117f,.853f);
            Shape(-1.486f,.461f,.744f*sign,.904f,.922f,.358f);
            // Tines rise 19 cm per metre in the parked pose.
            var fork=new GameObject("Loader tine"){layer=obj.layer};
            fork.transform.SetParent(obj.transform,false);
            fork.transform.localPosition=new V(1.967f,.511f,.312f*sign);
            fork.transform.localRotation=Quaternion.AngleAxis(10.73f,V.forward);
            fork.AddComponent<BoxCollider>().size=new V(1.215f,.048f,.126f);
            var material=fork.AddComponent<BallisticCollider>();
            material._typeOfMaterial=MaterialType.MetalThin;
            material.SurfaceSound=BaseBallistic.ESurfaceSound.MetalThin;
        }
    }

    internal static void Install(GameObject[] roots,Transform yard){
        var filters=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
            .Where(f=>f.sharedMesh).ToArray();
        var metal=filters.First(f=>f.sharedMesh.name=="Д196|a:16|door").GetComponent<BallisticCollider>();
        var floor=filters.First(f=>f.sharedMesh.name=="s:11|s:11|floor").GetComponent<BallisticCollider>();
        // Each old box owns a render mesh and a collider on the same child.
        // Match all six ids exactly. The west truck and its loose cargo stay.
        for(int id=2;id<=7;id++){
            var old=filters.Single(f=>f && f.sharedMesh.name==$"s:11-{id:D2}|s:11|part");
            if(!old.GetComponent<Collider>())throw new InvalidOperationException("Missing apron contact "+id);
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var dock=new PassazhLoading();
        dock.Platform();
        dock.Canopy();
        dock.Hoist();
        dock.Receiving();
        dock.concrete.Save(yard,floor,true);
        dock.steel.Save(yard,metal,true);
        dock.blue.Save(yard,metal,true);
        dock.zinc.Save(yard,metal,true);
        dock.ochre.Save(yard,metal,true);
        dock.tyre.Save(yard,metal,true);
        dock.trim.Save(yard,metal,false);
        dock.paint.Save(yard,metal,false);
        Debug.Log($"PASSAZH LOADING retired=6 deck={Floor} run={Top-Toe} depth={Front-Back}");
    }
}

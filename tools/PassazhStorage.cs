using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;
using Side = PassazhBoiler.Side;
using Surface = PassazhBoiler.Surface;

// Returnable packaging and waste paper. Left to right: dispatch, receiving hatch,
// and the caretaker's room. Preserve the through route between the two doors.
internal sealed class PassazhStorage
{
    readonly Surface stone=new Surface("store_concrete");
    readonly Surface brick=new Surface("store_brick");
    readonly Surface blue=new Surface("store_blue");
    readonly Surface iron=new Surface("store_iron");
    readonly Surface zinc=new Surface("store_zinc");
    readonly Surface rust=new Surface("store_rust");
    readonly Surface pine=new Surface("store_board");
    readonly Surface kraft=new Surface("store_kraft");
    readonly Surface paper=new Surface("store_paper");
    readonly Surface pane=new Surface("store_pane");
    readonly Side face=new Side(-32,55,V.right,23,4.05f);
    readonly Side rear=new Side(-9,66,V.left,23,4.05f);
    readonly Side east=new Side(-9,55,V.forward,11,4.05f);
    readonly Side west=new Side(-32,66,V.back,11,4.05f);
    readonly Rect hatch=Rect.MinMaxRect(10.98f,1.016f,13.75f,2.453f);
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    const float Tau=2*Mathf.PI;

    static void Block(Surface m,V c,float w,float h,float d)
        =>m.Box(c-new V(w,h,d)*.5f,w*X,h*Y,d*Z);


    // Paired upper lights, with steel holding bars on the low office sash.
    void Lights(Side s,float u,float width,int cells,float sill=2.58f,float top=3.536f){
        float a=u-width/2,b=u+width/2;
        s.openings.Add(Rect.MinMaxRect(a,sill,b,top));
        s.Block(stone,a-.13f,b+.13f,top-.018f,top+.118f,-.101f,.081f);
        s.Block(stone,a-.109f,b+.109f,sill-.067f,sill+.022f,-.157f,.123f);
        s.Block(zinc,a-.104f,b+.104f,sill+.023f,sill+.046f,.022f,.163f);
        s.Block(zinc,a-.104f,b+.104f,sill-.029f,sill+.038f,.151f,.174f);
        foreach(float side in new[]{a,b})s.Block(iron,side-.027f,side+.027f,sill,top,-.114f,.058f);
        for(int i=0;i<=cells;i++){
            float p=Mathf.Lerp(a+.051f,b-.051f,(float)i/cells);
            s.Block(blue,p-.028f,p+.028f,sill+.043f,top,-.091f,.035f);
        }
        foreach(float y in new[]{sill+.064f,top-.052f,top-.39f})
            s.Block(blue,a+.025f,b-.025f,y-.029f,y+.029f,-.094f,.04f);
        pane.Quad(s.At(a,sill+.048f,-.028f),s.At(b,sill+.048f,-.028f),
            s.At(b,top-.02f,-.028f),s.At(a,top-.02f,-.028f),s.n);
        if(sill<2f){
            foreach(float y in new[]{sill+.26f,top-.26f})
                s.Block(iron,a-.094f,b+.094f,y-.016f,y+.016f,.052f,.113f);
            for(float x=a+.125f;x<b-.071f;x+=.157f)
                s.Block(iron,x-.009f,x+.009f,sill+.097f,top-.11f,.103f,.121f);
        }
    }

    void Pier(Side s,float u){
        s.Block(brick,u-.218f,u+.218f,.401f,3.8f,.004f,.139f);
        s.Block(stone,u-.243f,u+.243f,.022f,.433f,.044f,.19f);
        s.Block(stone,u-.242f,u+.242f,3.67f,3.84f,.012f,.167f);
    }
    void Base(Side s,float a,float b){
        s.Block(stone,a,b,.012f,.363f,.008f,.084f);
        s.Block(blue,a,b,.361f,.417f,.066f,.094f);
    }

    void Elevations(){
        face.openings.Add(hatch);
        Lights(face,2.566f,3.29f,6,2.129f,3.01f);
        Lights(face,17.207f,1.276f,2,1.141f,2.612f);
        Lights(face,21.188f,2.059f,3,1.14f,2.61f);
        foreach(var s in new[]{west,east}){
            Lights(s,2.883f,4.09f,6);
            Lights(s,8.107f,4.101f,6);
            Pier(s,5.495f);
            Base(s,0,s.width);
        }
        Lights(rear,3.311f,4.564f,7,2.342f);
        foreach(float u in new[]{9.691f,15.051f,20.272f})Lights(rear,u,3.79f,6);
        foreach(float u in new[]{6.89f,12.338f,17.765f})Pier(rear,u);
        Base(rear,0,23);
        Base(face,0,4.946f);Base(face,9.054f,18.271f);Base(face,19.732f,23);
        foreach(float u in new[]{4.574f,9.436f,15.967f})Pier(face,u);
        foreach(var side in new[]{face,rear,east,west}){
            Pier(side,.147f);Pier(side,side.width-.147f);
            side.Block(stone,-.111f,side.width+.111f,3.779f,3.993f,.015f,.132f);
            side.Block(blue,-.141f,side.width+.141f,3.931f,4.054f,.123f,.183f);
            side.Block(zinc,-.183f,side.width+.183f,4.047f,4.093f,-.138f,.216f);
        }
        face.Block(stone,4.736f,9.264f,3.243f,3.62f,.005f,.135f);
        foreach(float u in new[]{4.894f,9.106f})
            face.Block(iron,u-.048f,u+.048f,.025f,3.349f,.078f,.179f);
        // Low porch over the personnel door.
        var slope=new V(0,-.135f,-1.272f);
        zinc.Box(new V(-14.073f,2.882f,54.926f),X*2.15f,.049f*Y,slope);
        Block(blue,new V(-13,2.747f,53.637f),2.189f,.137f,.062f);
        foreach(float x in new[]{-13.865f,-12.135f}){
            var v=new V(x,2.85f,54.948f);
            Block(iron,v-Y*.233f,.072f,.516f,.119f);
            iron.Beam(v,v+slope,.067f,.061f);
            iron.Beam(v-Y*.461f,v+slope*.702f,.049f,.045f);
        }
        foreach(float x in new[]{-13.29f,-12.71f})
            Block(iron,new V(x,2.683f,54.353f),.032f,.275f,.03f);
    }

    void LoadingBay(){
        // Folding sheet metal roof carried on cantilever brackets. No posts in
        // the swept area of either gate, so a cart can turn across the apron.
        V r=new V(0,-.294f,-2.962f);
        V a=new V(-31.991f,3.8f,54.964f);
        zinc.Box(a,X*16.196f,.034f*Y,r);
        for(int i=0;i<96;i++){
            V q=a+X*(.037f+.169f*i)+Y*.032f;
            zinc.Box(q,.058f*X,.041f*Y,r);
        }
        foreach(float t in new[]{.078f,.50f,.957f})
            iron.Beam(a+r*t-Y*.051f,a+16.187f*X+r*t-Y*.051f,.071f,.102f);
        foreach(float x in new[]{-31.851f,-27.425f,-22.566f,-19.8f,-16.035f}){
            V pivot=new V(x,3.666f,54.884f);
            V tip=pivot+.969f*r;
            var foot=pivot-Y*(x==-19.8f?.657f:1.021f);
            Block(iron,(pivot+foot)/2,.136f,pivot.y-foot.y+.177f,.138f);
            iron.Beam(pivot,tip,.084f,.09f);
            blue.Beam(foot,tip,.08f,.088f);
            V prev=foot;
            for(int i=1;i<=6;i++){
                V next=V.Lerp(i%2==1?pivot:foot,tip,i*.139f);
                iron.Beam(prev,next,.044f,.054f);
                prev=next;
            }
        }
        Block(blue,new V(-23.91f,3.482f,51.984f),16.304f,.186f,.076f);
        Block(zinc,new V(-23.91f,3.391f,51.917f),16.308f,.041f,.189f);
        Block(zinc,new V(-23.91f,3.44f,51.828f),16.308f,.11f,.031f);
        foreach(float x in new[]{-31.786f,-16.288f}){
            V q=new V(x,3.39f,51.92f);
            V elbow=new V(x,2.597f,54.694f);
            zinc.Pipe(q,elbow,.069f);
            zinc.Pipe(elbow+.035f*Y,elbow-2.345f*Y,.071f);
            zinc.Pipe(elbow-2.303f*Y,elbow-2.468f*Y-.273f*Z,.073f);
            Block(blue,q,.264f,.195f,.235f);
            foreach(float y in new[]{.375f,1.44f,2.46f}){
                V bracket=new V(x,y,54.694f);
                iron.Pipe(bracket,bracket+Y*.048f,.084f);
                Block(iron,bracket+Z*.155f,.048f,.042f,.262f);
            }
        }
        foreach(float x in new[]{-29.56f,-25f,-18.095f}){
            foreach(float k in new[]{-.404f,.404f})
                Block(iron,new V(x+k,3.494f,53.562f),.029f,.163f,.029f);
        }
    }

    void Intake(){
        // Open, unglazed receiving hatch. The top leaf is hinged on the outside.
        float a=hatch.xMin,b=hatch.xMax;
        face.Block(stone,a-.166f,b+.166f,2.424f,2.625f,-.132f,.131f);
        foreach(float u in new[]{a,b})face.Block(blue,u-.064f,u+.064f,.965f,2.483f,-.168f,.144f);
        face.Block(blue,a-.105f,b+.105f,.909f,1.05f,-.486f,.469f);
        face.Block(zinc,a-.13f,b+.13f,1.046f,1.084f,-.509f,.495f);
        foreach(float u in new[]{a+.102f,b-.102f}){
            var v=face.At(u,.941f,.09f);
            iron.Beam(v-Y*.363f,v-Z*.338f,.036f,.043f);
            iron.Beam(v-Y*.363f+.201f*Z,v+Z*.54f,.036f,.043f);
            Block(iron,v-Y*.159f+Z*.01f,.041f,.47f,.25f);
        }
        V top=face.At(a-.084f,2.455f,.165f),lift=new V(0,-.259f,-1.412f);
        blue.Box(top,(b-a+.168f)*X,.054f*Y,lift);
        for(int i=0;i<15;i++)blue.Box(top+.045f*Y+X*(.07f+i*.197f),.08f*X,.044f*Y,lift);
        foreach(float d in new[]{.067f,.88f})
            iron.Beam(top+d*lift-.022f*Y,top+X*2.928f+d*lift-.022f*Y,.066f,.047f);
        foreach(float u in new[]{a+.055f,b-.055f}){
            var v=face.At(u,2.436f,.173f);
            iron.Beam(v-.708f*Y,v+.88f*lift,.046f,.059f);
            zinc.Pipe(v-X*.126f,v+X*.126f,.045f);
        }
        // Tally desk and a knee rail behind the counter.
        foreach(float u in new[]{a+.132f,b-.132f}){
            face.Block(blue,u-.026f,u+.026f,.008f,.987f,-.455f,-.403f);
            face.Block(iron,u-.093f,u+.093f,0,.033f,-.497f,-.368f);
        }
        face.Block(iron,a+.129f,b-.129f,.247f,.285f,-.445f,-.407f);
    }

    // Irregular laminae with folded edges and four steel packing bands.
    // The local stock pallet supplies the exact support height and footprint.
    void Bale(Transform root,V at,float height,int seed){
        var rng=new System.Random(seed);
        float J(float scale)=>((float)rng.NextDouble()-.5f)*scale;
        float w=.547f,d=.354f;
        int layers=26;
        for(int i=0;i<layers;i++){
            var mat=(i+seed)%7<2?paper:kraft;
            float y=height*i/layers,thick=height/layers;
            float left=-w+J(.047f),right=w+J(.047f);
            float near=-d+J(.043f),far=d+J(.043f);
            mat.Box(at+new V(left,y,near),X*(right-left),Y*(thick+.0006f),Z*(far-near));
            for(int j=0;j<4;j++){
                float sx=left+(right-left)*.25f*j;
                float z=near-.009f+J(.012f);
                V a=at+new V(sx,y+.002f,near),b=at+new V(sx+.272f,y+.002f,near);
                var bend=at+new V(sx+.134f,y+thick*.5f,z);
                mat.Quad(a,bend,bend+Y*thick*.75f,a+Y*thick*.7f,-Z);
                mat.Quad(bend,b,b+Y*thick*.57f,bend+Y*thick*.75f,-Z);
            }
            if(i%3==1){
                var q=at+new V(left+.021f,y+.007f,near+.175f+J(.22f));
                V curl=q-X*(.046f+J(.063f))-Y*.028f;
                mat.Quad(q,curl,curl+.17f*Z,q+.19f*Z,Y);
                mat.Quad(q,q+.19f*Z,curl+.17f*Z,curl,-Y);
            }
        }
        foreach(float x in new[]{-.448f,-.161f,.123f,.444f}){
            V a=at+X*x;
            foreach(float z in new[]{-.379f,.379f})
                Block(iron,a+.5f*height*Y+z*Z,.017f,height+.007f,.007f);
            Block(iron,a+Y*(height+.004f),.017f,.008f,.765f);
            Block(zinc,a+Y*(height+.011f)+Z*.162f,.029f,.013f,.052f);
        }
        var contact=new GameObject("Compressed board "+seed){layer=LayerMask.NameToLayer("Terrain")};
        contact.transform.SetParent(root,false);
        contact.transform.localPosition=at+Y*(height*.5f);
        contact.AddComponent<BoxCollider>().size=new V(2*w,height,2*d);
        var hit=contact.AddComponent<BallisticCollider>();
        hit._typeOfMaterial=MaterialType.WoodThin;
        hit.SurfaceSound=BaseBallistic.ESurfaceSound.Wood;
    }

    void Packing(Transform root,string path){
        int count=0;
        // These pallet markers are shared by the client and the geometry builder.
        foreach(string line in System.IO.File.ReadLines(path)){
            if(line.Length==0 || line[0]=='#')continue;
            var col=line.Split('\t');
            if(!col[3].StartsWith("Storage_Bale",StringComparison.Ordinal))continue;
            float F(int n)=>float.Parse(col[n],System.Globalization.CultureInfo.InvariantCulture);
            if(col[2]!="Pallete_wood_02"||F(8)!=0)throw new InvalidOperationException("Bad bale pallet");
            V p=new V(F(5),F(6)+F(11),F(7));
            int tiers=col[3].EndsWith("_2",StringComparison.Ordinal)?2:1;
            for(int i=0;i<tiers;i++){
                float height=.694f+.026f*(count%4);
                Bale(root,p,height,68+count++);
                p+=Y*(height+.013f);
            }
        }
        if(count==0)throw new InvalidOperationException("Missing storage pallets");
        Debug.Log($"PASSAZH STORAGE bales={count}");
    }
    void SortTable(V p){
        foreach(float x in new[]{-1.304f,1.304f}){
            foreach(float z in new[]{-.357f,.357f}){
                V foot=p+new V(x,0,z);
                Block(iron,foot+Y*.018f,.099f,.036f,.105f);
                Block(blue,foot+Y*.422f,.051f,.843f,.048f);
                iron.Beam(foot+Y*.466f,foot+Y*.81f-X*(.25f*x),.027f,.036f);
            }
            Block(blue,p+new V(x,.193f,0),.052f,.055f,.724f);
        }
        foreach(float z in new[]{-.359f,.359f}){
            Block(blue,p+new V(0,.808f,z),2.742f,.079f,.062f);
            Block(iron,p+new V(0,.18f,z),2.571f,.054f,.045f);
        }
        for(int i=0;i<6;i++)Block(pine,p+new V(0,.871f,-.371f+.148f*i),2.841f,.051f,.144f);
        for(int i=0;i<4;i++)Block(pine,p+new V(0,.239f,-.227f+.151f*i),2.654f,.042f,.148f);
        foreach(float x in new[]{-1.404f,1.404f}){
            Block(iron,p+new V(x,.878f,0),.043f,.043f,.904f);
            for(int j=0;j<3;j++)
                Block(zinc,p+new V(x,.902f,(j-1)*.321f),.015f,.009f,.018f);
        }
    }

    static void Tube(Surface m,V p,V q,float r,int n=16){
        m.Pipe(p,q,r,n);
        var dir=(q-p).normalized;
        var a=V.Cross(dir,Mathf.Abs(dir.y)>.9f?X:Y).normalized;
        var b=V.Cross(dir,a);
        V At(int i)=>r*(Mathf.Sin(Tau*i/n)*a+Mathf.Cos(Tau*i/n)*b);
        for(int i=0;i<n;i++){
            V s=At(i),t=At(i+1);
            m.Quad(p,p+s,p+t,p,-dir);
            m.Quad(q,q+s,q+t,q,dir);
        }
    }

    static void Line(Surface m,V start,V control,V end,float radius){
        V prev=start;
        for(int i=1;i<=16;i++){
            float u=i/16f;
            V next=V.Lerp(V.Lerp(start,control,u),V.Lerp(control,end,u),u);
            m.Pipe(prev,next,radius,8);
            prev=next;
        }
    }

    // Vertical waste-paper press. The feed opening faces the dispatch aisle.
    // The existing pump skid behind the machine supplies both cylinder ports.
    void Press(){
        var o=new V(-25.15f,0,62.67f);
        void Plate(Surface m,float x,float y,float z,float w,float h,float d)
            =>Block(m,o+new V(x,y,z),w,h,d);
        void Rod(Surface m,float x,float y,float z,float length,float r)
            =>Tube(m,o+new V(x,y,z),o+new V(x,y+length,z),r);
        Plate(iron,0,.074f,0,1.714f,.148f,1.208f);
        Plate(blue,0,.178f,0,1.548f,.064f,1.134f);
        Plate(iron,0,1.296f,.524f,1.483f,2.29f,.062f);
        Plate(blue,0,2.551f,0,1.65f,.224f,1.089f);
        Plate(iron,0,2.438f,0,1.675f,.044f,1.114f);
        Plate(iron,0,2.69f,0,1.678f,.064f,1.116f);
        foreach(int s in new[]{-1,1}){
            float x=.729f*s;
            Plate(blue,x,1.298f,0,.065f,2.315f,1.08f);
            for(int i=-1;i<=1;i++){
                Plate(iron,x+s*.065f,1.293f,i*.47f,.085f,2.304f,.077f);
                Plate(blue,x+s*.114f,1.293f,i*.47f,.023f,2.303f,.124f);
                Rod(zinc,x+s*.073f,2.719f,i*.47f,.029f,.029f);
            }
            Rod(zinc,.526f*s,1.806f,0,.652f,.041f);
            Rod(iron,.526f*s,1.799f,0,.109f,.074f);
            Plate(blue,s*.473f,2.539f,-.574f,.067f,.171f,.062f);
            Plate(blue,s*.555f,1.716f,0,.094f,.073f,.941f);
        }
        // Hinged bale door with a stiffening frame, latch and pivot barrels.
        Plate(blue,0,.611f,-.511f,1.386f,.81f,.07f);
        foreach(float y in new[]{.297f,.625f,.93f}){
            Plate(iron,0,y,-.57f,1.376f,.066f,.067f);
            Plate(blue,0,y,-.61f,1.38f,.096f,.02f);
            Plate(iron,-.713f,y,-.565f,.226f,.068f,.058f);
            Rod(rust,-.73f,y-.081f,-.605f,.162f,.039f);
        }
        Plate(iron,.69f,.605f,-.578f,.097f,.814f,.086f);
        Tube(zinc,o+new V(.676f,.633f,-.588f),o+new V(.676f,.633f,-.694f),.058f);
        Tube(rust,o+new V(.676f,.633f,-.674f),o+new V(.198f,.555f,-.674f),.024f);
        Tube(iron,o+new V(.307f,.573f,-.674f),o+new V(.162f,.549f,-.674f),.036f);
        Plate(iron,0,1.004f,-.554f,1.363f,.036f,.152f);
        // Paper stack visible in the throat; solid core stops incoming rounds.
        Plate(iron,0,.63f,.011f,1.335f,.86f,.91f);
        for(int i=0;i<11;i++)
            Plate(i%4==0?paper:kraft,.023f*Mathf.Sin(3.2f*i),1.061f+i*.014f,.012f*Mathf.Cos(i),1.305f,.014f,.935f-.018f*(i%3));
        Plate(iron,0,1.652f,0,1.357f,.057f,.953f);
        Plate(blue,0,1.745f,0,1.338f,.132f,.91f);
        Plate(iron,0,1.82f,0,1.357f,.026f,.956f);
        Rod(iron,0,1.831f,0,.102f,.22f);
        Rod(zinc,0,1.93f,0,.488f,.103f);
        Rod(iron,0,2.319f,0,.146f,.18f);
        Rod(blue,0,2.721f,0,.627f,.184f);
        Rod(iron,0,2.719f,0,.086f,.26f);
        Rod(iron,0,3.319f,0,.079f,.214f);
        for(int i=0;i<6;i++)Rod(zinc,.221f*Mathf.Cos(Tau*i/6),2.804f,.221f*Mathf.Sin(Tau*i/6),.04f,.021f);
        for(int i=0;i<2;i++){
            V port=o+new V(0,2.883f+.321f*i,.163f);
            V bend=o+new V(.415f+.116f*i,2.773f,1.076f);
            Tube(zinc,port,port+.127f*Z,.044f);
            Line(iron,port+.111f*Z,port+1.01f*Z,bend,.026f);
            Line(iron,bend,o+new V(.724f+i*.113f,2.228f,1.26f),o+new V(.481f+.05f*i,.744f,1.795f),.026f);
        }
        Plate(iron,.811f,1.562f,-.577f,.273f,.522f,.146f);
        Plate(zinc,.813f,1.562f,-.662f,.25f,.499f,.033f);
        for(int i=-1;i<=1;i++){
            V at=o+new V(.811f,1.559f+i*.139f,-.669f);
            Tube(iron,at,at-.039f*Z,.056f);
            Tube(i<0?rust:blue,at-.036f*Z,at-.071f*Z,.04f);
        }
    }

    void Structure(){
        Press();
        // Steel ceiling joists and utility runs. The feed follows the press wall.
        foreach(float z in new[]{56.864f,60.147f,63.422f}){
            Block(iron,new V(-24,3.994f,z),15.908f,.082f,.245f);
            Block(rust,new V(-24,3.871f,z),15.924f,.178f,.051f);
            Block(iron,new V(-24,3.768f,z),15.908f,.046f,.187f);
            foreach(float x in new[]{-31.839f,-16.161f})
                Block(iron,new V(x,3.682f,z),.14f,.144f,.291f);
        }
        foreach(float x in new[]{-27.25f,-22.82f}){
            zinc.Pipe(new V(x,3.662f,55.087f),new V(x,3.662f,65.966f),.024f);
            foreach(float z in new[]{56.864f,60.147f,63.422f})
                Block(blue,new V(x,3.707f,z),.07f,.146f,.049f);
        }
        // Divided pigeonholes for the caretaker's supplies.
        V o=new V(-9.43f,0,63.814f);
        foreach(float z in new[]{-1.11f,0,1.11f}){
            foreach(float x in new[]{-.217f,.218f}){
                Block(blue,o+new V(x,1.002f,z),.034f,2.004f,.047f);
                Block(iron,o+new V(x,.014f,z),.081f,.028f,.096f);
            }
            foreach(float y in new[]{.175f,.722f,1.283f,1.862f})
                Block(blue,o+new V(0,y-.042f,z),.452f,.042f,.037f);
        }
        foreach(float y in new[]{.175f,.722f,1.283f,1.862f}){
            Block(pine,o+new V(0,y,0),.434f,.045f,2.269f);
            Block(iron,o+new V(-.221f,y-.011f,0),.019f,.035f,2.238f);
        }
        foreach(float z in new[]{-1.08f,1.08f})
            iron.Beam(o+new V(.22f,.231f,z),o+new V(.22f,1.82f,-z),.034f,.028f);
        // Two channel rails protect the loading jambs from pallet trucks.
        foreach(float x in new[]{-27.239f,-22.761f}){
            Block(iron,new V(x,.065f,55.243f),.271f,.13f,.287f);
            Block(rust,new V(x,.485f,55.227f),.157f,.719f,.162f);
            Block(zinc,new V(x,.844f,55.227f),.178f,.027f,.18f);
        }
    }

    void Build(GameObject[] roots,Transform yard,string path){
        Elevations();
        LoadingBay();
        Intake();
        var sides=new List<Side>{face,east,rear,west};
        var filters=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
            .Where(f=>f.sharedMesh).ToArray();
        var wall=filters.First(f=>f.sharedMesh.name=="a:16|a:16|wall").GetComponent<BallisticCollider>();
        var metal=filters.First(f=>f.sharedMesh.name=="Д196|a:16|door").GetComponent<BallisticCollider>();
        var rooms=new HashSet<string>{"a:16","a:17"};
        var cutRooms=new HashSet<string>();
        int cuts=0,paint=0;
        foreach(var f in filters){
            var key=f.sharedMesh.name.Split('|');
            if(key.Length!=3)continue;
            if(key[2]=="line" && (key[0].StartsWith("s:")||key[0]=="site-roadline"||key[0]=="site-fine")){
                var box=f.GetComponent<Renderer>();
                if(!box||box.bounds.Intersects(new Bounds(new V(-20.5f,0,60.5f),new V(23,.09f,11))))
                    paint+=PassazhBoiler.Cut(f,sides,false,Rect.MinMaxRect(-32,55,-9,66));
                continue;
            }
            if(key[0]!=key[1]||!rooms.Contains(key[0]))continue;
            if(key[2]!="wall" && key[2]!="skin" && key[2]!="chipped")continue;
            int n=PassazhBoiler.Cut(f,sides,false);
            if(key[2]=="wall" && n>0)cutRooms.Add(key[0]);
            cuts+=n;
        }
        if(!rooms.SetEquals(cutRooms))throw new InvalidOperationException("Uncut storage wall");
        SortTable(new V(-19.649f,0,58.322f));
        Packing(yard,path);
        Structure();
        stone.Save(yard,wall,true);
        brick.Save(yard,wall,true);
        iron.Save(yard,metal,true);
        rust.Save(yard,metal,true);
        blue.Save(yard,metal,true);
        zinc.Save(yard,metal,false);
        pine.Save(yard,metal,true);
        kraft.Save(yard,wall,false);
        paper.Save(yard,wall,false);
        pane.Save(yard,wall,false);
        var contact=yard.Find("Plant_store_pane").gameObject;
        var hit=contact.AddComponent<BallisticCollider>();
        hit._typeOfMaterial=MaterialType.Glass;
        hit.SurfaceSound=wall.SurfaceSound;
        foreach(var side in sides)foreach(var window in side.openings){
            if(side==face && window==hatch)continue;
            var collider=contact.AddComponent<BoxCollider>();
            collider.center=side.At(window.center.x,window.center.y,-.028f);
            collider.size=side.u.x!=0?new V(window.width,window.height,.012f):new V(.012f,window.height,window.width);
        }
        Debug.Log($"PASSAZH STORAGE cuts={cuts} windows={sides.Sum(w=>w.openings.Count)-1} hatches=1 paint={paint}");
    }
    internal static void Install(GameObject[] roots,Transform yard,string path)=>new PassazhStorage().Build(roots,yard,path);
}

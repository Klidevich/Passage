using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;
using Side = PassazhBoiler.Side;
using Surface = PassazhBoiler.Surface;

// The two vehicle bays and the two rooms between them share one 28 x 15 m shell.
// Keep the original three external entrances and all internal doors.
internal sealed class PassazhWorkshops
{
    readonly Surface brick=new Surface("shop_brick");
    readonly Surface stone=new Surface("shop_stone");
    readonly Surface frame=new Surface("shop_green");
    readonly Surface iron=new Surface("shop_iron");
    readonly Surface zinc=new Surface("shop_zinc");
    readonly Surface red=new Surface("shop_red");
    readonly Surface hose=new Surface("shop_hose");
    readonly Surface pane=new Surface("shop_pane");
    readonly Side street=new Side(36,51,V.right,28,4.05f);
    readonly Side west=new Side(36,66,V.back,15,4.05f);
    readonly Side back=new Side(64,66,V.left,28,4.05f);
    readonly Side east=new Side(64,51,V.forward,15,4.05f);
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    const float Tau=2*Mathf.PI;

    static void Block(Surface m,V c,float w,float h,float d)
        =>m.Box(c-new V(w,h,d)*.5f,w*X,h*Y,d*Z);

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

    // One opening is cut through the wall, plaster, and its collision mesh.
    // The central office has a low sill; welded industrial lights clear the benches.
    void Window(Side wall,float mid,float width,int columns,float sill=2.14f,bool office=false){
        float a=mid-width/2,b=mid+width/2,head=office?2.89f:3.47f;
        wall.openings.Add(Rect.MinMaxRect(a,sill,b,head));
        void Strip(Surface m,float l,float r,float y,float h,float d,float e)
            => wall.Block(m,l,r,y,h,d,e);
        Strip(stone,a-.1f,b+.1f,head-.021f,head+.13f,-.12f,.119f);
        Strip(stone,a-.082f,b+.082f,sill-.067f,sill+.022f,-.17f,.144f);
        Strip(zinc,a-.081f,b+.081f,sill+.02f,sill+.046f,.024f,.192f);
        Strip(zinc,a-.081f,b+.081f,sill-.009f,sill+.028f,.185f,.204f);
        foreach(float u in new[]{a,b})Strip(iron,u-.032f,u+.032f,sill+.022f,head,-.12f,.085f);
        foreach(float u in new[]{a+.049f,b-.049f})Strip(frame,u-.038f,u+.038f,sill+.025f,head,-.097f,.064f);
        foreach(float y in new[]{sill+.084f,head-.067f,head-(office?.454f:.48f*(head-sill))})
            Strip(frame,a+.072f,b-.072f,y-.035f,y+.035f,-.082f,.063f);
        for(int i=1;i<columns;i++){
            float u=a+i*width/columns;
            Strip(frame,u-.024f,u+.024f,sill+.102f,head-.065f,-.07f,.059f);
            Strip(iron,u-.01f,u+.01f,sill+.131f,head-.109f,.057f,.072f);
        }
        pane.Quad(wall.At(a,sill+.075f,-.025f),wall.At(b,sill+.075f,-.025f),
            wall.At(b,head-.062f,-.025f),wall.At(a,head-.062f,-.025f),wall.n);
        if(office){
            foreach(float y in new[]{sill+.326f,head-.304f}){
                Strip(iron,a-.075f,b+.075f,y-.019f,y+.019f,.088f,.112f);
                foreach(float u in new[]{a,b})Strip(iron,u-.048f,u+.048f,y-.045f,y+.045f,.058f,.107f);
            }
            for(int i=1;i<columns*4;i++){
                float u=a+i*width/(columns*4);
                Strip(iron,u-.009f,u+.009f,sill+.15f,head-.127f,.108f,.127f);
            }
        }
    }

    // Running-bond outer leaf with real returns around the recessed steel sashes.
    // Each run terminates at the edge of a gate or the entrance vestibule.
    void Masonry(Side w,float start,float end){
        w.Block(stone,start,end,.006f,.412f,.002f,.123f);
        w.Block(iron,start,end,.395f,.45f,.114f,.151f);
        float at=start;
        void Lay(float x,float to,float y,float h){
            if(to-x>.001f)w.Block(brick,x,to,y,h,.006f,.076f);
        }
        foreach(var window in w.openings.Where(r=>r.xMin>=start&&r.xMax<=end).OrderBy(r=>r.xMin)){
            Lay(at,window.xMin,.412f,3.825f);
            Lay(window.xMin,window.xMax,.412f,window.yMin);
            Lay(window.xMin,window.xMax,window.yMax,3.825f);
            at=window.xMax;
        }
        Lay(at,end,.412f,3.825f);
    }

    void Pier(Side w,float u){
        w.Block(brick,u-.197f,u+.197f,.348f,3.814f,.069f,.19f);
        w.Block(stone,u-.231f,u+.231f,.012f,.387f,.117f,.225f);
        w.Block(stone,u-.238f,u+.238f,3.674f,3.86f,.061f,.228f);
    }

    void Lintel(float x,float width){
        float u=x-36,half=width*.5f;
        street.Block(stone,u-half-.129f,u+half+.129f,3.255f,3.827f,.004f,.103f);
        street.Block(iron,u-half-.189f,u+half+.189f,3.245f,3.304f,.102f,.147f);
        foreach(float k in new[]{u-half+.024f,u+half-.024f})
            street.Block(iron,k-.033f,k+.033f,.013f,3.25f,.118f,.167f);
        // Shallow drip hood. Stays above the moving leaf at every angle.
        V r=new V(.0f,-.094f,-.878f);
        V a=new V(x-half-.187f,3.71f,50.89f);
        zinc.Box(a,X*(width+.374f),Y*.035f,r);
        Block(frame,new V(x,3.589f,50.009f),width+.401f,.133f,.055f);
        for(int i=0;i<=6;i++){
            V p=a+X*(.075f+i*(width+.219f)/6)-Y*.027f;
            iron.Beam(p,p+r,.045f,.056f);
            if(i%2==0)iron.Beam(p-Y*.22f,p+r*.68f,.033f,.033f);
        }
        foreach(float off in new[]{-.448f,.448f})
            Block(iron,new V(x+off,3.57f,50.5f),.029f,.17f,.029f);
    }

    void Entrance(){
        Window(street,10.614f,1.928f,3,1.151f,true);
        Window(street,14.386f,1.932f,3,1.151f,true);
        Window(street,17.269f,1.546f,3,1.86f);
        Window(street,26.404f,1.797f,3,2.079f);
        foreach(float u in new[]{2.72f,7.53f,12.28f}){
            Window(west,u,3.74f,6,2.465f);
            Window(east,u,3.74f,6,2.401f);
        }
        Window(back,3.132f,4.2f,6,2.385f);
        Window(back,8.805f,4.546f,7,2.482f);
        Window(back,15.37f,5.63f,8,2.484f);
        Window(back,21.514f,3.492f,5,2.415f);
        Window(back,25.565f,3.196f,5,2.317f);
        Masonry(street,0,1.938f);Masonry(street,7.062f,9.034f);
        Masonry(street,15.967f,18.938f);Masonry(street,25.062f,28);
        foreach(var side in new[]{east,back,west})Masonry(side,0,side.width);
        foreach(var side in new[]{street,east,back,west}){
            Pier(side,.131f);Pier(side,side.width-.131f);
            side.Block(stone,-.094f,side.width+.094f,3.817f,3.963f,.002f,.145f);
            side.Block(iron,-.125f,side.width+.125f,3.946f,4.059f,.07f,.193f);
            side.Block(zinc,-.153f,side.width+.153f,4.053f,4.09f,-.098f,.207f);
        }
        foreach(float u in new[]{1.668f,7.352f,8.828f,16.172f,18.661f,25.334f})Pier(street,u);
        foreach(float u in new[]{5.131f,9.901f}){Pier(west,u);Pier(east,u);}
        foreach(float u in new[]{5.916f,12f,19f,23.61f})Pier(back,u);
        Lintel(40.5f,5.12f);
        Lintel(58,6.12f);
        foreach(float u in new[]{9f,13.269f}){
            street.Block(frame,u,u+2.735f,.025f,.676f,.014f,.056f);
            street.Block(zinc,u,u+2.735f,.662f,.713f,.046f,.079f);
        }
        // Low service entrance, with a folded canopy on two diagonal stays.
        var slope=new V(0,-.116f,-1.167f);
        var top=new V(47.482f,2.718f,50.981f);
        zinc.Box(top,X*2.036f,Y*.049f,slope);
        Block(frame,new V(48.5f,2.563f,49.8f),2.083f,.183f,.061f);
        for(int i=0;i<=13;i++)zinc.Box(top+X*(.019f+.151f*i)+Y*.042f,X*.047f,Y*.038f,slope);
        foreach(float x in new[]{47.697f,49.303f}){
            var v=new V(x,2.67f,50.943f);
            iron.Beam(v,v+slope*.97f,.069f,.064f);
            iron.Beam(v-Y*.419f,v+slope*.753f,.052f,.052f);
            Block(iron,v-Y*.213f,.061f,.475f,.14f);
        }
        foreach(float x in new[]{48.17f,48.83f})
            Block(iron,new V(x,2.543f,50.354f),.031f,.209f,.032f);
        // A pair of utility feeds linked by a sagging cable.
        Line(hose,new V(43.322f,3.604f,50.825f),new V(48.3f,2.741f,50.587f),new V(54.697f,3.595f,50.82f),.018f);
        foreach(float x in new[]{36.626f,43.782f,54.311f,63.55f}){
            V a=new V(x,.354f,50.791f);
            zinc.Pipe(a,a+Y*3.437f,.069f);
            zinc.Pipe(a,a-Y*.186f-Z*.22f,.07f);
            Block(zinc,a+Y*3.462f,.257f,.217f,.203f);
            foreach(float y in new[]{.33f,1.936f,3.31f}){
                V b=a+Y*y;
                frame.Pipe(b,b+Y*.052f,.084f);
                Block(iron,b+Z*.069f,.076f,.035f,.156f);
            }
        }
    }

    // The welding extraction duct crosses the solid pier between the high lights.
    void Extraction(){
        V knee=new V(64.557f,3.257f,60.9f);
        V head=knee+Y*2.761f;
        zinc.Pipe(knee-Y*.315f,head,.204f,24);
        Tube(iron,knee-Y*.37f,knee-Y*.301f,.219f,24);
        zinc.Pipe(new V(60.43f,3.257f,60.9f),knee,.161f,24);
        foreach(float x in new[]{60.501f,61.98f,63.731f,64.239f}){
            var p=new V(x,3.257f,60.9f);
            iron.Pipe(p-X*.031f,p+X*.031f,.184f,24);
            if(x<64)Block(iron,p+Y*.464f,.032f,.671f,.036f);
        }
        foreach(float y in new[]{3.652f,4.474f,5.697f}){
            var p=new V(64.557f,y,60.9f);
            iron.Pipe(p,p+Y*.076f,.225f,24);
        }
        foreach(float z in new[]{60.62f,61.18f}){
            iron.Beam(new V(64.1f,2.251f,z),new V(64.77f,2.903f,z),.054f,.056f);
            Block(iron,new V(64.432f,2.911f,z),.814f,.053f,.056f);
            iron.Beam(new V(64.483f,4.485f,60.9f),new V(63.612f,4.049f,z),.044f,.044f);
            Block(iron,new V(64.447f,3.688f,z),.685f,.05f,.042f);
        }
        Block(iron,new V(64.557f,2.94f,60.9f),.543f,.043f,.575f);
        for(int i=0;i<24;i++){
            V Rim(int a)=>head+X*(.362f*Mathf.Cos(Tau*a/24))+Z*(.362f*Mathf.Sin(Tau*a/24))+Y*.114f;
            V tip=head+Y*.287f;
            zinc.Quad(tip,Rim(i),Rim(i+1),tip,Y);
            if(i%8==0)iron.Beam(head+.2f*(Rim(i)-head).normalized,Rim(i)*.57f+tip*.43f,.021f,.02f);
        }
        V joint=new V(60.44f,3.257f,60.9f);
        V arm=new V(60.44f,3.257f,57.22f);
        V neck=arm-new V(.529f,.971f,.266f);
        foreach(V pt in new[]{joint,arm}){
            Tube(iron,pt-.196f*Y,pt+.182f*Y,.199f,20);
            Block(iron,pt+.47f*Y,.041f,.675f,.041f);
        }
        zinc.Pipe(joint,arm,.15f);
        for(int j=1;j<=4;j++){
            var p=arm+Z*(j*.718f);
            iron.Pipe(p,p+Z*.038f,.166f);
        }
        hose.Pipe(arm,neck,.123f);
        V d=(neck-arm).normalized;
        for(int i=1;i<=16;i++){
            V p=V.Lerp(arm,neck,i/17f);
            zinc.Pipe(p,p+d*.019f,.129f);
        }
        for(int i=0;i<24;i++){
            V A(int n)=>new V(Mathf.Cos(Tau*n/24),0,Mathf.Sin(Tau*n/24));
            V B(int n)=>neck+.327f*A(n)-Y*.271f;
            frame.Quad(neck+.128f*A(i),neck+.128f*A(i+1),B(i+1),B(i),A(i));
            iron.Beam(B(i),B(i+1),.027f,.026f);
        }
    }

    void OilDrain(){
        V origin=new V(43.531f,0,56.594f);
        V P(float x,float y,float z)=>origin+new V(x,y,z);
        foreach(float x in new[]{-.195f,.195f})foreach(float z in new[]{-.161f,.161f}){
            Tube(hose,P(x-.024f,.054f,z),P(x+.024f,.054f,z),.054f,12);
            Tube(zinc,P(x-.03f,.054f,z),P(x+.03f,.054f,z),.025f,10);
            Block(iron,P(x,.115f,z),.046f,.059f,.031f);
        }
        Block(iron,P(0,.15f,0),.467f,.051f,.427f);
        Tube(red,P(0,.169f,0),P(0,.692f,0),.203f,28);
        foreach(float y in new[]{.198f,.315f,.571f,.662f})
            red.Pipe(P(0,y,0),P(0,y+.024f,0),.214f,28);
        Tube(iron,P(0,.685f,0),P(0,.787f,0),.059f);
        Tube(zinc,P(0,.774f,0),P(0,1.144f,0),.027f);
        for(int i=0;i<24;i++){
            V A(int n,float r,float y)=>P(r*Mathf.Cos(n*Tau/24),y,r*Mathf.Sin(n*Tau/24));
            V b=A(i,.271f,1.275f),c=A(i+1,.271f,1.275f);
            red.Quad(A(i,.036f,1.109f),A(i+1,.036f,1.109f),c,b,-Y);
            iron.Quad(b,c,c+Y*.041f,b+Y*.041f,(b+c)*.5f-P(0,1.275f,0));
            hose.Quad(A(i,.036f,1.116f),A(i+1,.036f,1.116f),c,b,Y);
        }
        foreach(float z in new[]{-.178f,.178f})
            iron.Beam(P(.109f,.259f,z),P(.236f,.862f,z),.025f,.025f);
        Tube(hose,P(.236f,.862f,-.21f),P(.236f,.862f,.21f),.023f);
        Line(hose,P(.193f,.274f,0),P(.498f,.347f,.104f),P(.203f,.868f,.094f),.014f);
    }

    // Framed bench across the end of the body bay, hand tools with individual hooks.
    void Bench(){
        var o=new V(59.18f,0,65.404f);
        Block(frame,o+Y*.81f,2.76f,.076f,.829f);
        Block(zinc,o+Y*.864f,2.79f,.036f,.854f);
        Block(iron,o+Y*.208f,2.64f,.055f,.724f);
        foreach(float x in new[]{-1.304f,1.304f}){
            foreach(float z in new[]{-.346f,.346f}){
                Block(frame,o+new V(x,.401f,z),.071f,.806f,.064f);
                Block(iron,o+new V(x,.032f,z),.112f,.063f,.104f);
            }
            Block(iron,o+new V(x,1.449f,.385f),.053f,1.217f,.061f);
        }
        Block(frame,o+new V(0,1.538f,.391f),2.602f,.859f,.062f);
        foreach(float y in new[]{1.154f,1.952f})Block(iron,o+new V(0,y,.352f),2.597f,.034f,.028f);
        for(int i=0;i<8;i++){
            float r=.023f+.0035f*i;
            V a=o+new V(-1.12f+.135f*i,1.79f,.273f);
            V b=a-Y*(.18f+i*.042f);
            iron.Pipe(a-Y*r*.4f,a-Y*r*.4f+Z*.112f,.009f,10);
            zinc.Pipe(a-Z*.009f,a+Z*.009f,r);
            zinc.Beam(a-Y*r,b,.017f,r*.606f);
            foreach(float s in new[]{-1f,1f})
                zinc.Beam(b,b+X*(s*r*.78f)-Y*r,.015f,.018f);
        }
        for(int i=0;i<6;i++){
            V a=o+new V(.179f+.168f*i,1.823f,.291f);
            Tube(i<3?red:hose,a-Y*.149f,a,.031f);
            Tube(zinc,a-Y*.369f,a-Y*.14f,.009f);
        }
        Block(iron,o+new V(.597f,1.67f,.294f),1.142f,.028f,.14f);
        foreach(float x in new[]{-1.251f,1.251f})Block(iron,o+new V(x,2.053f,.147f),.047f,.052f,.523f);
        Block(frame,o+new V(0,2.062f,.136f),2.579f,.042f,.513f);
    }

    void FitOut(){
        OilDrain();
        Bench();
        Extraction();
        // Suspend the existing travelling hoist rail from the slab.
        foreach(float x in new[]{45.364f,47.418f,49.552f,51.631f}){
            Block(iron,new V(x,3.993f,61.31f),.2f,.094f,.396f);
            Block(iron,new V(x,4.024f,61.31f),.315f,.048f,.508f);
        }
        // Floor level skids and a bolt-down frame for the detached panel.
        foreach(float z in new[]{56.069f,56.976f}){
            V foot=new V(61.038f,.023f,z);
            iron.Beam(foot-.43f*X,foot+.43f*X,.057f,.044f);
            foreach(float side in new[]{-.352f,.352f})
                frame.Beam(foot+X*side,foot-X*side*.424f+.859f*Y,.041f,.042f);
        }
        foreach(float x in new[]{60.891f,61.185f})
            Block(hose,new V(x,.881f,56.526f),.046f,.065f,1.164f);
        // Wall-mounted service pipes and looped air line run above the low sockets.
        foreach(float y in new[]{1.97f,2.068f}){
            V a=new V(44.78f,y,51.287f);
            frame.Pipe(a,a+Z*10.48f,.026f);
            for(int i=0;i<7;i++)Block(iron,a+Z*(.26f+1.65f*i)+X*.052f,.142f,.089f,.033f);
        }
        var reel=new V(44.677f,1.666f,55.25f);
        Tube(iron,reel-.112f*X,reel+.22f*X,.031f);
        for(int i=0;i<68;i++){
            V L(float t)=>reel-X*(.004f*t)+Z*(.193f*Mathf.Sin(t))+Y*(.403f*Mathf.Cos(t)-.37f);
            hose.Pipe(L(i*Tau/17),L((i+1)*Tau/17),.016f,8);
        }
        Line(red,reel+.037f*Y,reel+.363f*Z,reel+.31f*Z-Y*1.022f,.016f);
        Line(hose,reel+.04f*Y,reel+.617f*Y-.434f*Z,new V(44.78f,1.97f,54.86f),.014f);
        // Recessed service counter between the reception window and visitors' seats.
        var p=new V(46.807f,0,56.126f);
        Block(frame,p+Y*.513f,.604f,1.025f,2.439f);
        Block(iron,p+Y*.079f,.636f,.155f,2.46f);
        Block(stone,p+Y*1.045f,.747f,.063f,2.497f);
        for(int i=0;i<18;i++)Block(frame,p+new V(.311f,.57f,-1.136f+i*.133f),.032f,.808f,.036f);
    }
    void Build(GameObject[] roots,Transform yard){
        Entrance();
        var sides=new List<Side>{street,east,back,west};
        var filters=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
            .Where(f=>f.sharedMesh).ToArray();
        var wall=filters.First(f=>f.sharedMesh.name=="a:11|a:11|wall").GetComponent<BallisticCollider>();
        var metal=filters.First(f=>f.sharedMesh.name=="Д191|a:11|door").GetComponent<BallisticCollider>();
        var rooms=new HashSet<string>{"a:11","a:12","a:13","a:14"};
        var cutRooms=new HashSet<string>();
        int cuts=0,paint=0;
        foreach(var f in filters){
            var key=f.sharedMesh.name.Split('|');
            if(key.Length!=3)continue;
            if(key[2]=="line" && (key[0].StartsWith("s:")||key[0]=="site-roadline"||key[0]=="site-fine")){
                var box=f.GetComponent<Renderer>();
                if(!box||box.bounds.Intersects(new Bounds(new V(50,0,58.5f),new V(28,.09f,15))))
                    paint+=PassazhBoiler.Cut(f,sides,false,Rect.MinMaxRect(36,51,64,66));
                continue;
            }
            if(key[0]!=key[1]||!rooms.Contains(key[0]))continue;
            if(key[2]!="wall" && key[2]!="skin" && key[2]!="chipped")continue;
            int n=PassazhBoiler.Cut(f,sides,false);
            if(key[2]=="wall" && n>0)cutRooms.Add(key[0]);
            cuts+=n;
        }
        if(!rooms.SetEquals(cutRooms))throw new InvalidOperationException("Uncut workshop wall");
        FitOut();
        stone.Save(yard,wall,true);
        brick.Save(yard,wall,true);
        iron.Save(yard,metal,true);
        red.Save(yard,metal,true);
        frame.Save(yard,metal,true);
        zinc.Save(yard,metal,false);
        hose.Save(yard,metal,false);
        pane.Save(yard,wall,false);
        var contact=yard.Find("Plant_shop_pane").gameObject;
        var hit=contact.AddComponent<BallisticCollider>();
        hit._typeOfMaterial=MaterialType.Glass;
        hit.SurfaceSound=wall.SurfaceSound;
        foreach(var side in sides)foreach(var window in side.openings){
            var collider=contact.AddComponent<BoxCollider>();
            collider.center=side.At(window.center.x,window.center.y,-.025f);
            collider.size=side.u.x!=0?new V(window.width,window.height,.012f):new V(.012f,window.height,window.width);
        }
        Debug.Log($"PASSAZH WORKSHOPS cuts={cuts} windows={sides.Sum(w=>w.openings.Count)} paint={paint}");
    }
    internal static void Install(GameObject[] roots,Transform yard)=>new PassazhWorkshops().Build(roots,yard);
}

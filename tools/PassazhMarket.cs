using System;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;
using Surface = PassazhBoiler.Surface;

// S:14. Distances from the front post line are positive into the public aisle.
// Surfaces are batched by finish, with world-space UVs shared across the rows.
internal sealed class PassazhMarket
{
    const float Bay=4.10f,Depth=3.56f;
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    readonly Surface frame=new Surface("market_frame");
    readonly Surface detail=new Surface("market_fixings");
    readonly Surface zinc=new Surface("market_zinc");
    readonly Surface green=new Surface("market_green");
    readonly Surface red=new Surface("market_red");
    readonly Surface ivory=new Surface("market_ivory");
    readonly Surface blue=new Surface("market_blue");
    readonly Surface wire=new Surface("market_wire");
    readonly Surface canvas=new Surface("market_canvas");
    readonly Surface stripe=new Surface("market_stripe");

    static void Block(Surface finish,V c,float w,float h,float d)
        =>finish.Box(c-new V(w,h,d)*.5f,w*X,h*Y,d*Z);

    // Pressed sheet. Shallow raised seams follow the fall towards the rear.
    void Sheet(Surface finish,V corner,V across,V along,V normal,int seams){
        finish.Box(corner,across,normal*.027f,along);
        for(int i=0;i<seams;i++){
            V p=corner+normal*.033f+across*((i+.5f)/seams);
            detail.Beam(p,p+along,.021f,.017f);
        }
    }

    void Row(float left,float face,int direction,int count,Surface colour,int closed,int lamps){
        V outwards=Z*direction;
        V P(float x,float y,float d)=>new V(left+x,y,face+direction*d);
        float width=Bay*count;
        float Roof(float d)=>2.87f+.097f*d;
        for(int i=0;i<=count;i++){
            float x=i*Bay;
            foreach(float d in new[]{0f,-Depth}){
                float top=Roof(d)-.078f;
                Block(colour,P(x,top/2,d),.087f,top,.087f);
                Block(frame,P(x,.034f,d),.228f,.068f,.228f);
                Block(detail,P(x,.326f,d),.114f,.55f,.114f);
                Block(ivory,P(x,.64f,d),.093f,.076f,.093f);
                for(int s=-1;s<=1;s+=2){
                    if(i+s>=0&&i+s<=count)
                        frame.Beam(P(x,top-.5f,d),P(x+s*.59f,top-.049f,d),.046f,.054f);
                    detail.Pipe(P(x+s*.084f,.064f,d+.081f),P(x+s*.084f,.093f,d+.081f),.016f,6);
                }
            }
            frame.Beam(P(x,Roof(-3.82f)-.058f,-3.82f),P(x,Roof(.91f)-.058f,.91f),.078f,.105f);
            frame.Beam(P(x,2.18f,0),P(x,2.87f,.799f),.044f,.054f);
            frame.Beam(P(x,1.98f,-Depth),P(x,2.51f,-2.889f),.044f,.054f);
        }
        foreach(float d in new[]{.89f,0f,-1.75f,-Depth,-3.8f})
            Block(d==.89f?colour:frame,P(width/2,Roof(d)-.058f,d),width+.38f,d==.89f?.177f:.103f,.082f);
        // Folded gutter at the low edge, hung from the end of each rafter.
        // Keep all light-gauge fittings in the non-colliding fixings batch.
        float lip=Roof(-3.82f);
        Block(detail,P(width*.5f,lip-.124f,-3.93f),width+.38f,.017f,.174f);
        Block(detail,P(width*.5f,lip-.066f,-4.01f),width+.38f,.112f,.014f);
        foreach(float end in new[]{-.183f,width+.183f}){
            Block(detail,P(end,lip-.066f,-3.93f),.014f,.112f,.158f);
            detail.Beam(P(end,lip+.022f,-3.82f),P(end,Roof(.93f)+.022f,.93f),.044f,.058f);
        }
        for(int j=0;j<=count;j++)
            detail.Beam(P(j*Bay,lip-.08f,-3.60f),P(j*Bay,lip-.161f,-3.984f),.042f,.025f);
        float outlet=direction>0?width:0;
        var neck=P(outlet,lip-.121f,-3.93f);
        var elbow=P(outlet,lip-.398f,-Depth-.102f);
        detail.Pipe(neck,elbow,.054f,10);
        detail.Pipe(elbow,P(outlet,.23f,-Depth-.102f),.05f,10);
        foreach(float h in new[]{.36f,1.96f})
            Block(detail,P(outlet,h,-Depth-.092f),.134f,.032f,.145f);
        // Visible cable loops between the hooks along the counter side.
        for(int i=0;i<count;i++){
            float u=i*Bay,mid=u+Bay*.5f;
            float lo=i==0?-.188f:u,hi=i==count-1?width+.188f:u+Bay;
            for(int j=0;j<4;j++){
                var a=P(Mathf.Lerp(lo,hi,j*.25f),Roof(-3.82f),-3.82f);
                var b=a+X*((hi-lo)*.25f);
                // Individual replacement sheets break up the original run.
                int repair=(int)left+count+direction;
                var finish=(4*i+j+repair)%7==0?colour:zinc;
                Sheet(finish,a,b-a,P(0,Roof(.93f),.93f)-P(0,Roof(-3.82f),-3.82f),Y,5);
            }
            // Keep the rear of one stand open for the vendor's shortcut.
            if(i!=1 || count==2){
                Sheet(i==0?colour:green,P(u+.04f,.092f,-Depth),X*(Bay-.08f),Y*2.319f,outwards,20);
                foreach(float h in new[]{.183f,1.082f,2.31f})
                    Block(frame,P(mid,h,-Depth+.051f),Bay,.053f,.049f);
            }else{
                frame.Beam(P(u,2.382f,-Depth),P(u+.79f,1.736f,-Depth),.042f,.05f);
            }
            // A strip lamp is suspended on a steel strap above the stock.
            if((lamps & (1<<i))!=0){
                foreach(float offset in new[]{-.429f,.429f})
                    detail.Pipe(P(mid+offset,2.54f,0),P(mid+offset,2.788f,0),.014f,8);
                Block(detail,P(mid,2.554f,0),1.27f,.034f,.133f);
            }
            V last=P(u,2.672f,-.044f);
            for(int j=1;j<=10;j++){
                float t=j*.1f;
                var point=P(u+t*Bay,2.672f-.174f*Mathf.Sin(t*Mathf.PI),-.044f);
                wire.Pipe(last,point,.011f,5);
                last=point;
            }
            if(i==closed){
                // Padlocked double doors and full-depth partitions.
                for(int side=0;side<2;side++){
                    float edge=u+side*Bay,sign=1-2*side;
                    Sheet(colour,P(edge,.07f,-Depth),outwards*Depth,Y*2.307f,X*sign,17);
                    float start=edge+.055f*sign;
                    Sheet(colour,P(start,.052f,-.011f),sign*X*1.987f,Y*2.436f,outwards,10);
                    foreach(float y in new[]{.113f,1.136f,2.416f})
                        Block(frame,P(edge+sign*1.047f,y,.056f),2.004f,.064f,.048f);
                    foreach(float y in new[]{.336f,2.113f})
                        detail.Pipe(P(edge+.054f*sign,y,.046f),P(edge+.054f*sign,y+.187f,.046f),.035f,9);
                    Block(frame,P(mid-sign*.038f,1.258f,.043f),.062f,2.411f,.068f);
                }
                Block(detail,P(mid,1.135f,.105f),.393f,.062f,.048f);
                Block(red,P(mid+.063f,1.068f,.152f),.084f,.113f,.059f);
            }else{
                // Short coloured drip edge with a chipped enamel band.
                Block(colour,P(mid,2.725f,.884f),Bay-.025f,.238f,.048f);
                Block(ivory,P(mid,2.628f,.915f),Bay-.031f,.033f,.021f);
                for(int k=0;k<8;k++)
                    Block(detail,P(u+.26f+.51f*k,2.76f,.915f),.026f,.027f,.021f);
            }
        }
        // Open ends above hip height keep sightlines between the pitches.
        foreach(float edge in new[]{0f,width}){
            if((edge==0&&closed==0)||(edge==width&&closed==count-1))continue;
            Sheet(colour,P(edge,.096f,-Depth+.04f),outwards*(Depth-.08f),Y*.792f,edge==0?-X:X,16);
            Block(frame,P(edge,.921f,-Depth/2),.093f,.068f,Depth);
            frame.Beam(P(edge,.945f,-Depth),P(edge,1.834f,-Depth+.74f),.043f,.044f);
        }
    }
    // Two tiers with a rear stop and retaining lip. Centres and shelf
    // elevations also locate the stock E34 wheels and salvaged doors.
    void Rack(float x,float z,float width,float depth,params float[] tops){
        float high=tops.Length==1?1.32f:tops.Last()+.683f;
        foreach(float side in new[]{-1f,1f}){
            float edge=x+side*(width*.5f-.023f);
            foreach(float d in new[]{-1f,1f})
                Block(frame,new V(edge,high*.5f,z+.5f*d*(depth-.046f)),.046f,high,.046f);
            Block(frame,new V(edge,.032f,z),.136f,.064f,depth+.106f);
            Block(blue,new V(edge,high-.114f,z),.049f,.052f,depth);
        }
        foreach(float y in tops){
            Block(zinc,new V(x,y-.032f,z),width,.064f,depth);
            Block(red,new V(x,y+.031f,z-depth*.5f),width,.062f,.034f);
            Block(frame,new V(x,y+.078f,z+depth*.5f),width,.156f,.04f);
        }
        Block(frame,new V(x,high-.097f,z+depth*.5f),width,.074f,.048f);
    }

    // Two temporary pitches have a canvas fly, sewn hem and thin tube frame.
    // The hem hangs clear of the aisle. Fabric doesn't stop rounds.
    void Tent(float x,float z,float width,float depth) {
        var origin=new V(x,0,z);
        V P(float u,float h,float d)=>origin+new V(u,h,d);
        float w=width*.5f,d=depth*.5f;
        const float eave=2.27f,ridge=2.93f;
        foreach(float side in new[]{-1f,1f}){
            float s=side*w,edge=side*d;
            foreach(float end in new[]{-d,d}){
                frame.Pipe(P(s,0,end),P(s,eave,end),.027f,10);
                Block(green,P(s,.096f,end),.137f,.192f,.137f);
                frame.Beam(P(s,eave-.36f,end),P(s-side*.41f,eave,end),.034f,.037f);
                frame.Beam(P(s,eave,end),P(s,ridge,0),.049f,.052f);
            }
            frame.Beam(P(-w,eave,edge),P(w,eave,edge),.047f,.045f);
            frame.Beam(P(s,eave,-d),P(s,eave,d),.047f,.045f);
            // Alternating panel widths, slack between ridge and eave.
            V Face(float u,float v)=>P(u*(w+.086f),Mathf.Lerp(ridge,eave,v)+.042f
                -.113f*Mathf.Sin(v*Mathf.PI)*(1-u*u)+.014f*Mathf.Cos(9*u*Mathf.PI)*v
                +.012f*Mathf.Cos(12*u*Mathf.PI)-.031f*v*Mathf.Sin(3*u+x+side),
                (edge+.092f*side)*v);
            for(int i=0;i<36;i++){
                float a=i/18f-1,b=(i+1)/18f-1;
                var panel=(i/3)%2==0?canvas:stripe;
                void Both(Surface cloth,V p,V q,V r,V t,V n){
                    cloth.Quad(p,q,r,t,n);
                    cloth.Quad(p,q,r,t,-n);
                }
                for(int j=0;j<6;j++){
                    float v=j/6f,t=(j+1)/6f;
                    // A sewn-in repair replaces two cells of the older fly.
                    bool repair=width>4.4f && side<0 && (i==15 || i==16) && j==4;
                    Both(repair?canvas:panel,Face(a,v),Face(b,v),Face(b,t),Face(a,t),Y);
                }
                V Hem(float u)=>Face(u,1)-Y*(.174f+.028f*Mathf.Cos(u*12*Mathf.PI));
                Both(panel,Face(a,1),Face(b,1),Hem(b),Hem(a),Z*side);
            }
        }
        frame.Beam(P(-w,ridge,0),P(w,ridge,0),.059f,.059f);
        foreach(float dx in new[]{-.45f,.45f})
            detail.Pipe(P(dx,2.503f,0),P(dx,ridge,0),.011f,7);
    }

    // Both yards share these paint batches with the surrounding streets.
    // Retire parking ticks only when the whole triangle is in the same yard.
    static void ClearBays(MeshFilter f){
        var mesh=f.sharedMesh;
        var points=mesh.vertices;
        int Yard(int k){
            var v=f.transform.TransformPoint(points[k]);
            if(v.x>29.9f && v.x<64.15f && v.z>-37.1f && v.z<-6.9f)return 14;
            if(v.x>-66.1f && v.x<-31.9f && v.z>12.9f && v.z<37.1f)return 10;
            return 0;
        }
        Mesh copy=null;
        for(int s=0;s<mesh.subMeshCount;s++){
            var indices=mesh.GetTriangles(s);
            int n=0;
            for(int j=0;j<indices.Length;j+=3){
                int yard=Yard(indices[j]);
                if(yard!=0 && Yard(indices[j+1])==yard && Yard(indices[j+2])==yard)continue;
                for(int i=0;i<3;i++)indices[n++]=indices[j+i];
            }
            if(n==indices.Length)continue;
            if(!copy)copy=UnityEngine.Object.Instantiate(mesh);
            copy.SetTriangles(indices,0,n,s,false);
        }
        if(copy){
            copy.name=mesh.name;
            f.sharedMesh=PassazhContacts.Save(copy);
        }
    }

    // Narrow drawbar and exposed wheels. The empty space alongside the hitch
    // and above the bed must remain clear of the main body collision.
    internal static void Trailer(GameObject obj){
        void Box(V centre,V size){
            var contact=obj.AddComponent<BoxCollider>();
            contact.center=centre;
            contact.size=size;
        }
        Box(new V(-.45f,.681f,0),new V(2.016f,.643f,1.28f));
        Box(new V(1.039f,.457f,0),new V(1.013f,.113f,.147f));
        foreach(float z in new[]{-.746f,.746f})
            Box(new V(-.45f,.294f,z),new V(.589f,.588f,.203f));
    }

    internal static void Install(GameObject[] roots,Transform yard){
        var filters=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
            .Where(f=>f.sharedMesh).ToArray();
        var metal=filters.First(f=>f.sharedMesh.name=="Д196|a:16|door").GetComponent<BallisticCollider>();
        var parking=filters.Single(f=>f.sharedMesh.name=="s:14|s:14|line");
        foreach(var f in filters)
            if(f.sharedMesh.name=="site-fine|s:00|line" || f.sharedMesh.name=="site-roadline|s:00|line")
                ClearBays(f);
        // The two replacement cars retain the original pivots and headings.
        // Fit their paired body and cabin contacts to the new envelopes.
        var contacts=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
            .Where(t=>t.name=="Contact s:14-02 stripped" || t.name=="Contact s:14-03 stripped").ToArray();
        if(contacts.Length!=2)throw new InvalidOperationException("Missing market vehicles");
        foreach(var car in contacts){
            var size=car.name.Contains("14-02")?new V(4.096f,1.477f,1.991f):new V(4.145f,1.443f,1.853f);
            car.localScale=new V(size.x/4.396f,size.y/1.52f,size.z/1.991f);
        }
        // PassazhContacts installs each umbrella's post collision on 'top'.
        // Retire that node with its renderer before baking the new walk mesh.
        var covers=filters.Where(f=>f.sharedMesh.name.StartsWith("s:14-",StringComparison.Ordinal)
            && f.sharedMesh.name.EndsWith("|s:14|top",StringComparison.Ordinal)).ToDictionary(f=>f.sharedMesh.name);
        if(covers.Count!=16)throw new InvalidOperationException("Bad market canopy count "+covers.Count);
        for(int i=4;i<=19;i++){
            var old=covers[$"s:14-{i:D2}|s:14|top"];
            if(!old.GetComponent<MeshCollider>())throw new InvalidOperationException("Missing canopy collider "+i);
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        UnityEngine.Object.DestroyImmediate(parking.gameObject);
        var shop=new PassazhMarket();
        shop.Row(31.55f,-14.15f,-1,3,shop.green,-1,6);
        shop.Row(49.8f,-13.69f,-1,3,shop.blue,-1,5);
        shop.Row(31.7f,-28.9f,1,3,shop.red,0,6);
        shop.Row(49.6f,-29.17f,1,2,shop.green,-1,1);
        shop.Rack(37.7f,-11.2f,3.43f,.76f,.19f,.989f);
        shop.Rack(55.95f,-10.67f,3.59f,.61f,.166f);
        shop.Rack(60.05f,-10.67f,3.53f,.62f,.166f);
        // Divider curtain and two hangers under the blue row's cross member.
        shop.frame.Beam(new V(58f,2.38f,-12.34f),new V(58f,2.38f,-11.18f),.048f,.047f);
        foreach(float z in new[]{-12.18f,-11.34f}){
            shop.detail.Beam(new V(58f,2.38f,z),new V(58f,2.67f,z),.023f,.023f);
            shop.detail.Beam(new V(58f,2.38f,z),new V(58.13f,2.346f,z),.023f,.023f);
        }
        shop.Tent(42.08f,-23.66f,4.52f,2.83f);
        shop.Tent(54.05f,-23.57f,4.26f,2.95f);
        shop.frame.Save(yard,metal,true);
        shop.zinc.Save(yard,metal,true);
        shop.green.Save(yard,metal,true);
        shop.red.Save(yard,metal,true);
        shop.blue.Save(yard,metal,true);
        shop.detail.Save(yard,metal,false);
        shop.ivory.Save(yard,metal,false);
        shop.wire.Save(yard,metal,false);
        shop.canvas.Save(yard,metal,false);
        shop.stripe.Save(yard,metal,false);
        Debug.Log("PASSAZH MARKET retired="+covers.Count+" rows=4 bays=11 racks=3");
    }
}

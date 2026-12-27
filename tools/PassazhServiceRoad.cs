using UnityEngine;
using V = UnityEngine.Vector3;

internal sealed partial class PassazhStreet
{
    // s:09. Local drainage runs stop at the swept approaches to the gates.
    // Keep the s:17 junction, yard throats and the three lay-bys at grade.
    void ServiceRoad(){
        void Run(int side,int x0,int x1,int drain){
            V outwards=side*Z;
            float z=42+side*3.82f;
            float H(float x)=>Mathf.SmoothStep(.008f,.076f,Mathf.Min(x-x0,x1-x)/2);
            V Edge(float x)=>new V(x,H(x),z);
            V Back(float x)=>Edge(x)+outwards*.225f-Y*.004f;
            for(int i=x0;i<x1;i++){
                KerbSpan(Edge(i),Edge(i+1),outwards,outwards,Back(i),Back(i+1),
                    true,i==x0?-1:i==x1-1?1:0);
                // Precast gutter with shallow V and transverse joint. The
                // drain frame takes the place of one whole channel segment.
                if(i==drain){
                    CatchBasin(i+.5f,z-side*.188f);
                    continue;
                }
                float fade=Mathf.Min(H(i),H(i+1))/.076f;
                V a=new V(i+.004f,.007f,z)-outwards*.005f;
                V b=a-outwards*.142f-Y*.003f;
                V c=b-outwards*.219f+Y*(.003f+.006f*fade);
                V dx=X*.992f;
                stone.Quad(a,b,b+dx,a+dx,Y);
                stone.Quad(b,c,c+dx,b+dx,Y);
                stone.Quad(c,c-Y*c.y,c+dx-Y*c.y,c+dx,-outwards);
            }
        }
        // North: boiler gate at -59, recycling at -25, laundry and workshops.
        // The gaps at -39, -19 and 14 retain the parked van clearances.
        Run(1,-72,-65,-68);
        Run(1,-54,-44,-51);
        Run(1,-35,-30,-33);
        Run(1,-10,5,1);
        Run(1,19,34,28);
        Run(1,46,51,48);
        // South: cargo and loading apron accesses, factory door and tyre bay.
        Run(-1,-69,-60,-65);
        Run(-1,-49,-39,-44);
        Run(-1,-28,-19,-25);
        Run(-1,-11,-5,-9);
        Run(-1,5,17,12);
        Run(-1,30,47,37);
        InspectionCover(-53.7f,40.31f,.29f);
        InspectionCover(-8.1f,40.31f,1.02f);
        InspectionCover(34.85f,40.31f,-.41f);
        WestCheckpoint();
    }

    // Permanently part-open cantilever gate. The limit at x=-75 remains
    // Boundary 3. No moving part, track or additional wall across the road.
    // The leading edge and its receiver leave 4.9 m clear about z=42.
    void WestCheckpoint(){
        const float x=-72.68f, nose=44.45f, end=51.25f, tail=53.75f;
        // The small weigh hut s:27-16 predates the precast fence. Return the
        // fixed screen behind its open west side, leaving its other end free.
        Block(steel,-73.48f,0,36.35f,.65f,2.38f,.085f);
        Block(steel,-73.85f,0,37.34f,.09f,2.38f,2.065f);
        Block(steel,-73.315f,0,38.33f,.98f,2.38f,.085f);
        Block(steel,x,0,38.88f,.09f,2.38f,.8f);
        foreach(float z in new[]{38.33f,39.414f}){
            float side=z<39 ? .30f : .268f;
            Block(stone,x,0,z,side,.182f,side);
            Block(steel,x,.182f,z,.193f,2.396f,.193f);
            Block(dark,x,2.578f,z,.216f,.032f,.216f);
        }
        foreach(float h in new[]{.274f,1.18f,2.272f}){
            Block(dark,x+.069f,h,38.863f,.048f,.074f,.871f);
            Block(dark,-73.305f,h,38.397f,1.023f,.074f,.049f);
        }
        // Catch jaws, stop pad and painted ends on the receiving post.
        foreach(float h in new[]{.188f,2.302f}){
            Block(dark,x,h,39.53f,.161f,.123f,.038f);
            foreach(int s in new[]{-1,1})
                Block(oxide,x+.085f*s,h,39.53f,.014f,.123f,.040f);
        }

        // A rigid lower guide with an open triangular counterbalance. Both
        // roller trucks still lie under the rail at the closed limit (-4.9 m).
        Block(stone,x,0,47.51f,.30f,.112f,2.65f);
        foreach(float z in new[]{46.53f,48.47f}){
            Block(steel,x,.112f,z,.252f,.063f,.388f);
            foreach(int i in new[]{-1,1}){
                V p=new V(x,.222f,z+i*.094f);
                dark.Pipe(p-X*.068f,p+X*.068f,.047f,12);
                Block(dark,x,.175f,p.z,.086f,.056f,.062f);
                foreach(int side in new[]{-1,1}){
                    V pin=new V(x+side*.096f,.175f,z+i*.147f);
                    dark.Pipe(pin,pin+Y*.006f,.021f,10);
                    steel.Pipe(pin+Y*.006f,pin+Y*.025f,.014f,6);
                }
            }
        }
        Block(steel,x,.269f,(nose+tail)*.5f,.113f,.124f,tail-nose);
        Block(steel,x,2.342f,(nose+end)*.5f,.104f,.105f,end-nose);
        Bar(steel,new V(x,2.339f,end-.026f),new V(x,.382f,tail-.06f),.087f);
        Bar(dark,new V(x,1.32f,52.44f),new V(x,.398f,52.44f),.051f);
        const float pitch=(end-nose-.10f)/4;
        for(int i=0;i<=4;i++){
            float z=nose+.05f+i*pitch;
            Block(steel,x,.393f,z,.106f,1.949f,.10f);
            if(i==4)break;
            // Folded steel skin, nearly flush on the west face. Side rails,
            // diagonal gussets and bolt heads are exposed towards the yard.
            float a=z+.05f,b=z+pitch-.05f;
            Block(steel,x-.032f,.393f,(a+b)*.5f,.024f,1.949f,b-a);
            for(int j=0;j<10;j++){
                float ridge=a+(j+.50f)*(b-a)*.10f;
                Block(dark,x-.012f,.395f,ridge,.016f,1.945f,.028f);
            }
            Block(dark,x+.027f,1.228f,(a+b)*.5f,.062f,.068f,b-a);
            float low=i%2==0?a:b,high=i%2==0?b:a;
            Bar(dark,new V(x+.04f,.41f,low),new V(x+.04f,1.216f,high),.043f);
            foreach(float h in new[]{.518f,1.903f,2.207f})
                dark.Pipe(new V(x+.053f,h,z),new V(x+.066f,h,z),.014f,6);
        }
        foreach(float h in new[]{.82f,1.08f,1.34f}){
            Block(oxide,x+.058f,h,nose+.052f,.01f,.131f,.101f);
            Block(cream,x,h,nose-.002f,.103f,.131f,.004f);
        }
        // Guide post, gear rack and a bolted drive cover. No loose pedestal
        // projects into the pedestrian path between the hut and the road.
        Block(steel,-73,0,46.32f,.166f,2.602f,.166f);
        Block(steel,-73,0,46.719f,.072f,2.398f,.632f);
        // Twin guides grip the upper channel from either side. The crossarm
        // stays clear of the moving beam, with both axles bolted through it.
        Block(steel,-72.737f,2.488f,46.32f,.36f,.078f,.155f);
        foreach(int s in new[]{-1,1}){
            V axis=new V(x+s*.082f,2.335f,46.32f);
            cream.Pipe(axis,axis+Y*.115f,.028f,12);
            dark.Pipe(axis+Y*.115f,axis+Y*.154f,.016f,8);
            dark.Pipe(axis+Y*.231f,axis+Y*.251f,.019f,6);
        }
        Ring(new V(-73,2.602f,46.32f),0,.063f,0,.079f,12,dark,dark);
        Ring(new V(-73,2.665f,46.32f),0,.114f,0,.063f,12,ochre,ochre);
        Block(dark,x+.067f,.316f,(nose+tail)*.5f,.021f,.034f,tail-nose);
        Block(stone,-72.29f,0,46.67f,.362f,.165f,.49f);
        Block(steel,-72.29f,.165f,46.67f,.294f,.335f,.416f);
        Block(dark,-72.29f,.50f,46.67f,.312f,.038f,.431f);
        steel.Pipe(new V(-72.44f,.314f,46.67f),new V(-72.601f,.314f,46.67f),.047f,12);
        for(int i=0;i<5;i++)Block(dark,-72.139f,.24f+i*.028f,46.67f,.009f,.01f,.162f);

        // Stagger the two blocks clear of the two drains, step and door D194.
        RoadBlock(-71.32f,44.985f);
        RoadBlock(-68.64f,39.008f);
        void Post(float px,float pz){
            V p=new V(px,0,pz);
            Block(steel,px,0,pz,.233f,.042f,.233f);
            Ring(p,.042f,.168f,0,.089f,12,dark,dark);
            Ring(p,.168f,.861f,0,.069f,12,steel,dark);
            foreach(float h in new[]{.545f,.698f})
                ochre.Pipe(p+h*Y,p+(h+.077f)*Y,.071f,12);
        }
        Post(-72.19f,39.12f);
        Post(-70.48f,39.08f);
        Post(-67.02f,39.06f);
        Post(-64.27f,38.975f);
        Post(-70,44.98f);
        Post(-67.93f,44.98f);
        Post(-65.37f,44.93f);
        // Staggered stack of returnable pallets beside the weigh hut. Three
        // rows of blocks and runners leave actual openings for a fork.
        for(int i=0;i<5;i++){
            V u=Rad(.028f+i%2*.054f-i%3*.065f),v=V.Cross(u,Y);
            V p=new V(-70.37f+(i%2)*.027f,.144f*i,37.16f+.033f*(i%3));
            void Plank(float dx,float y,float dz,float w,float h,float d){
                wood.Box(p+u*(dx-w*.5f)+Y*y+v*(dz-d*.5f),u*w,Y*h,v*d);
            }
            foreach(int k in new[]{-1,0,1}){
                Plank(0,0,k*.342f,1.2f,.022f,k==0?.145f:.11f);
                Plank(k*.523f,.10f,0,.146f,.022f,.8f);
                foreach(int j in new[]{-1,0,1})
                    Plank(k*.523f,.022f,j*.342f,.143f,.078f,j==0?.145f:.11f);
            }
            for(int k=-2;k<=2;k++)
                Plank(0,.122f,k*.164f,1.2f,.022f,k%2==0?.144f:.10f);
        }
    }

    void RoadBlock(float x,float z){
        // Cast traffic separator with battered sides, shouldered foot,
        // chamfered head and two exposed lifting eyes.
        V mid=new V(x,0,z);
        float[] width={.315f,.315f,.152f,.111f,.078f};
        float[] height={0,.129f,.353f,.765f,.796f};
        V Edge(int i,int side)=>mid+Y*height[i]+Z*(side*width[i]);
        V run=X*1.024f;
        foreach(int s in new[]{-1,1}){
            for(int i=0;i<4;i++){
                V a=Edge(i,s),b=Edge(i+1,s);
                stone.Quad(a-run,b-run,b+run,a+run,Z*s);
                V d=run*s;
                stone.Quad(Edge(i,-1)+d,Edge(i,1)+d,Edge(i+1,1)+d,Edge(i+1,-1)+d,X*s);
            }
            V eye=mid+X*(.656f*s)+Y*.796f;
            V A(int i)=>eye+.053f*(X*Mathf.Cos(i*Mathf.PI/8)+Y*Mathf.Sin(i*Mathf.PI/8));
            for(int i=0;i<8;i++)dark.Pipe(A(i),A(i+1),.008f,6);
        }
        Face(stone,Edge(4,-1)-run,Z*.156f,run*2);
    }

    void CatchBasin(float x,float z){
        // Open slots over a recessed dark bed. Rails and rungs meet edge to
        // edge so the iron has its own silhouette in grazing light.
        Face(dark,new V(x-.496f,.006f,z-.181f),Z*.362f,X*.992f);
        foreach(int sign in new[]{-1,1}){
            Block(steel,x,.006f,z+sign*.161f,.992f,.013f,.04f);
            Block(steel,x+sign*.476f,.006f,z,.04f,.013f,.282f);
        }
        for(int i=-7;i<=7;i++)
            Block(steel,x+i*.059f,.006f,z,.029f,.011f,.282f);
    }

    void InspectionCover(float x,float z,float yaw){
        V p=new V(x,.003f,z);
        // Separate casting, dark seating groove and rolled outer flange.
        Ring(p,0,.011f,.353f,.405f,28,steel,steel);
        Ring(p,0,.005f,.341f,.353f,28,dark,dark);
        Ring(p,0,.009f,0,.341f,28,dark,dark);
        Ring(p,.009f,.013f,.275f,.293f,28,steel,steel);
        V u=Rad(yaw),v=V.Cross(u,Y);
        for(int row=-3;row<=3;row++){
            float half=Mathf.Sqrt(.248f*.248f-row*row*.065f*.065f);
            V start=p+Y*.009f+v*(row*.065f-.009f)-u*half;
            steel.Box(start,u*(2*half),Y*.004f,v*.018f);
        }
    }
}

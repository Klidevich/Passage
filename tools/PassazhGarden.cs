using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using Surface = PassazhBoiler.Surface;

// West Square shares its ground plan with the two round stairs and the
// parking forecourt. All dimensions below are world metres (Y up).
internal sealed partial class PassazhStreet
{
    readonly Surface walk=new Surface("street_grove_walk");
    readonly Surface grit=new Surface("street_grove_grit");
    readonly Surface paint=new Surface("street_lot_paint");
    const float West=-72.79f, South=-60.56f, North=4.44f;
    const float WestCross=-60.5f, EastCross=16.25f;

    // Outside edges of the circular wall and towers, measured at ground level.
    static float Arc(float x,float z,float r,float at){
        float d=at-z;
        return Mathf.Abs(d)<r ? x-Mathf.Sqrt(r*r-d*d) : 100f;
    }
    static float Wall(float z){
        float main=Arc(-15,5,42,z);
        return Mathf.Min(main,Mathf.Min(Arc(-56.687f,-.119f,3.55f,z),
                                       Arc(-36.632f,-31.001f,3.55f,z)));
    }
    static float RoundReturn(float d,float radius){
        d=Mathf.Clamp(radius-d,0,radius);
        return radius-Mathf.Sqrt(radius*radius-d*d);
    }
    static float Left(float z)=>West+RoundReturn(z-South,1.98f);
    static float Right(float z){
        if(z< -42.57f)return -51.25f-RoundReturn(z-South,1.65f);
        if(z< -31.06f)return -42.72f;
        if(z< -26.06f)return Mathf.SmoothStep(-42.72f,-46.08f,(z+31.06f)/5f);
        // Parallel to the facade, rolling into the landing at door 076.
        float main=Arc(-15,5,43.94f,z);
        if(z< -6.06f)return main;
        if(z< -2.56f)return Mathf.SmoothStep(Arc(-15,5,43.94f,-6.06f),-61f,(z+6.06f)/3.5f);
        if(z<1.44f)return -61f;
        return Mathf.SmoothStep(-61f,-58.63f,(z-1.44f)/3f);
    }

    // Only the perimeter crosses tile columns. Collapse the outside corners
    // onto the actual arc instead of rounding the boundary to a whole tile.
    void Lawns(HashSet<Vector2Int> tiles){
        bool Paved(int i,int j)=>tiles.Contains(new Vector2Int(i,j));
        V Ground(int i,int j,float z,float left,float right,bool corner){
            float column=-62+.5f*i;
            if(j==-4 && column>=-45)column-=.22f;
            float x=Mathf.Clamp(column,left,corner?-45.22f:right);
            float margin=Mathf.Min(Mathf.Min(x-left,right-x),Mathf.Min(z-South,North-z));
            if(x>=-51.25f && z>=-42.561f)margin=Mathf.Min(margin,z+42.56f);
            if(Paved(i,j)||Paved(i-1,j)||Paved(i,j-1)||Paved(i-1,j-1))margin=0;
            float h=.018f+Mathf.Clamp01(margin*1.65f)*(.016f+.027f*Mathf.PerlinNoise(x*.81f,z*.72f));
            return new V(x,h,z);
        }
        for(int j=-45;j<85;j++){
            float z=-38.06f+.5f*j,z1=z+.5f;
            float a=Left(z),b=Left(z1),c=Right(z),d=Right(z1);
            // The broad south-facing edge at the parking boundary is a
            // separate return, with a footpath between the beds and asphalt.
            if(j==-10)d=-51.25f;
            bool corner=j>=-9 && j< -4;
            for(int i=-22;i<39;i++){
                if(Paved(i,j))continue;
                V p=Ground(i,j,z,a,c,corner),q=Ground(i+1,j,z,a,c,corner);
                V r=Ground(i+1,j+1,z1,b,d,corner),s=Ground(i,j+1,z1,b,d,corner);
                if(p.x==q.x && r.x==s.x)continue;
                if(p.x==q.x)soil.Quad(p,s,r,p,Y);
                else if(r.x==s.x)soil.Quad(p,r,q,p,Y);
                else soil.Quad(p,s,r,q,Y);
            }
            // Flush transition from paving to the raised soil. The west
            // rail stands in its own narrow strip of exposed aggregate.
            Strip(grit,z,z1,-73,-73,a,b,.059f,.018f);
            if(j< -9)Strip(grit,z,z1,c,d,-51,-51,.018f,.012f);
            else if(!corner)BuildingEdge(z,z1,c,d);
        }
        ParkingReturn();
        Strip(grit,North,4.84f,West,West,-58.63f,-58.63f,.018f,.015f);
    }

    static void Strip(Surface s,float z,float z1,float a,float b,float c,float d,float low,float high){
        s.Quad(new V(a,low,z),new V(b,low,z1),new V(d,high,z1),new V(c,high,z),Y);
    }

    // At the parking corner a horizontal offset would shear the edging
    // almost to zero. Sweep both sides concentrically and fan the path to
    // its actual boundaries, including the 44 cm strip along the asphalt.
    void ParkingReturn(){
        const float cx=-45.22f,cz=-40.06f,r=2.5f;
        V Centre(V n)=>new V(cx,.047f,cz)+n*r;
        V Toe(float x)=>new V(x,.012f,-43);
        V start=new V(-51,.018f,-42.56f);
        for(int i=1;i<=6;i++){
            float x=Mathf.Lerp(-51,cx,i/6f);
            V end=new V(x,.047f,-42.56f);
            KerbSpan(start,end,-Z,-Z,Toe(start.x),Toe(x),true,i==1?-1:0);
            start=end;
        }
        // The circular sector replaces exactly five half-metre rows of
        // lawn. Carry their elevation and soil grain into the curved piece.
        V Soil(V n,int i){
            V p=new V(cx,0,cz)+n*(.5f*i);
            p.y=.018f+Mathf.Clamp01((r-.5f*i)*1.65f)*(.016f+.027f*Mathf.PerlinNoise(p.x*.81f,p.z*.72f));
            return p;
        }
        V normal=-Z,back=Toe(cx);
        float turn=Mathf.Atan2(-40.06f-cx,cz+43);
        for(int i=1;i<=9;i++){
            float angle=i<=6?turn*i/6:Mathf.Lerp(turn,Mathf.PI*.5f,(i-6)/3f);
            V next=i==9?X:X*Mathf.Sin(angle)-Z*Mathf.Cos(angle);
            V end=i<=6?Toe(Mathf.Lerp(cx,-40.06f,i/6f)):
                new V(-40.06f,.012f,Mathf.Lerp(-43,cz,(i-6)/3f));
            KerbSpan(Centre(normal),Centre(next),normal,next,back,end,true);
            V c=Soil(normal,0);
            soil.Quad(c,Soil(next,1),Soil(normal,1),c,Y);
            for(int j=1;j<5;j++)
                soil.Quad(Soil(normal,j),Soil(next,j),Soil(next,j+1),Soil(normal,j+1),Y);
            normal=next;back=end;
        }
    }

    void BuildingEdge(float z,float z1,float x,float x1){
        // A narrow mineral margin, drainage kerb and a sloped concrete apron.
        // Leave the threshold level. Subdivide only the inner arc of the
        // apron where the tower springs away from the long wall.
        float Rise(float h)=>Mathf.SmoothStep(0,1,Mathf.Max(-1.56f-h,h-.94f)/.65f);
        float Lip(float h)=>Mathf.Lerp(.032f,.047f,Rise(h));
        V Span(float h){
            float dx=Right(h+.25f)-Right(h-.25f);
            return X*Mathf.Sqrt(1+dx*dx*4);
        }
        V left=new V(x,Lip(z),z),right=new V(x1,Lip(z1),z1);
        V u0=Span(z),u1=Span(z1);
        KerbSpan(left,right,u0,u1,V.zero,V.zero,pave:false);
        V l=left+u0*.15f,r=right+u1*.15f;
        V Edge(float h){
            float height=Mathf.Lerp(.012f,.080f,Rise(h)*Mathf.SmoothStep(0,1,(h+40.06f)/3));
            return new V(Mathf.Min(Wall(h)+.016f,-40.06f),height,h);
        }
        V Rim(V edge){
            float drop=Mathf.Lerp(-.01f,.012f,Rise(edge.z));
            float end=Mathf.SmoothStep(0,1,(edge.z+40.06f)/3);
            return edge-X*.19f-Y*Mathf.Lerp(-.035f*.19f/2.51f,drop,end);
        }
        int n=(Mathf.Abs(z+.12f)<4.5f || Mathf.Abs(z+31)<4.5f)?8:2;
        for(int k=0;k<n;k++){
            float u=(float)k/n,v=(float)(k+1)/n;
            V a=V.Lerp(l,r,u),b=V.Lerp(l,r,v),c=Edge(a.z),d=Edge(b.z);
            walk.Quad(a,b,Rim(d),Rim(c),Y);
            cream.Quad(Rim(c),Rim(d),d,c,Y);
            if(c.x>=-40.06f||d.x>=-40.06f)
                stone.Quad(c,d,d-Y*d.y,c-Y*c.y,X);
        }
    }

    // a and b are the street edge at pavement height, n and m point inland.
    // A continuous foot carries metre stones. The 12 mm joint is recessed
    // into the arrises, leaving no gaps in the collision mesh.
    void KerbSpan(V a,V b,V n,V m,V rearA,V rearB,bool skirt=false,int cap=0,bool pave=true){
        V Ground(V p)=>new V(p.x,0,p.z);
        V[] Profile(V p,V inward,float groove){
            float scale=Mathf.Clamp01(p.y/.059f);
            V crown=p+Y*(.009f*scale-groove);
            return new[]{
                Ground(p),p-Y*(.015f*scale)+inward*groove,
                crown+inward*(.024f+groove),crown+inward*.141f,p+inward*.15f
            };
        }
        float u=.006f/V.Distance(a,b);
        V[] first=Profile(a,n,.004f),last=Profile(b,m,.004f);
        V[] left=Profile(V.Lerp(a,b,u),V.Lerp(n,m,u),0);
        V[] right=Profile(V.Lerp(b,a,u),V.Lerp(m,n,u),0);
        V outside=-(n+m).normalized;
        void Link(V[] p,V[] q){
            stone.Quad(p[0],p[1],q[1],q[0],outside);
            stone.Quad(p[1],p[2],q[2],q[1],Y+outside);
            stone.Quad(p[2],p[3],q[3],q[2],Y);
            stone.Quad(p[3],p[4],q[4],q[3],Y-outside);
        }
        Link(first,left);Link(left,right);Link(right,last);
        if(!pave)return;
        if(rearA==rearB)walk.Quad(rearA,last[4],first[4],rearA,Y);
        else walk.Quad(first[4],rearA,rearB,last[4],Y);
        if(skirt)stone.Quad(rearA,rearB,Ground(rearB),Ground(rearA),-outside);
        if(cap!=0){
            V[] edge=cap<0?first:last;
            V back=cap<0?rearA:rearB;
            V dir=(b-a).normalized*cap;
            for(int j=1;j<4;j++)
                stone.Quad(j==1?edge[0]:Ground(edge[j]),edge[j],edge[j+1],Ground(edge[j+1]),dir);
            stone.Quad(Ground(edge[4]),edge[4],back,Ground(back),dir);
        }
    }

    void Pavements(){
        const float top=.059f, low=.009f;
        // Split runs at changes of grade so no stone bridges a dropped kerb.
        void Run(float[] stops,System.Action<float,float> span){
            for(int k=1;k<stops.Length;k++){
                float a=stops[k-1],b=stops[k];
                int count=Mathf.Max(1,Mathf.RoundToInt(b-a));
                for(int i=1;i<=count;i++)
                    span(Mathf.Lerp(a,b,(i-1f)/count),i==count?b:Mathf.Lerp(a,b,(float)i/count));
            }
        }
        // End at the service road and at the mouth of the bus lane.
        void Side(float x,V inward,float end){
            float Edge(float z)=>Mathf.SmoothStep(low,top,(end-z)/1.5f);
            float back=x+inward.x*2;
            Run(x<0 ? new[]{-61f,South,North,end-1.5f,end-.75f,end}
                    : new[]{-61f,end-1.5f,end-.75f,end},(a,b)=>{
                KerbSpan(new V(x,Edge(a),a),new V(x,Edge(b),b),inward,inward,
                    new V(back,Edge(a),a),new V(back,Edge(b),b),
                    x>0 || a>=North,b==end?1:0);
            });
        }
        Side(-75,X,37);
        Side(66,-X,-56.5f);
        // Two-metre returns. The inner edge collapses to a single fan centre.
        void Turn(float x,V start,V finish){
            V c=new V(x,top,-61),n=start;
            for(int j=1;j<=6;j++){
                float angle=j*Mathf.PI/12f;
                V m=j==6?finish:start*Mathf.Cos(angle)+finish*Mathf.Sin(angle);
                KerbSpan(c-n*2,c-m*2,n,m,c,c);
                n=m;
            }
        }
        Turn(-73,X,Z);
        Turn(64,Z,-X);
        // Match the park path, soil and aggregate strip on their shared edge.
        V Back(float x){
            if(x>=-51)return new V(x,.012f,Mathf.Max(-61,South-(x+51)));
            float h=.018f;
            if(x<Left(South))h=Mathf.Lerp(top,h,Mathf.InverseLerp(-73,Left(South),x));
            if(x>Right(South))h=Mathf.Lerp(h,.012f,Mathf.InverseLerp(Right(South),-51,x));
            if(Mathf.Abs(x-WestCross)<2)h=.032f;
            return new V(x,h,South);
        }
        V Front(float x){
            float dist=Mathf.Min(Mathf.Abs(x-WestCross),Mathf.Abs(x-EastCross));
            return new V(x,Mathf.SmoothStep(low,top,dist-2),-63);
        }
        // Keep both crossing widths flush. The eastern one meets the open
        // driveway between the two outer barrier islands at 18 and 28.
        Run(new[]{-73f,Left(South),WestCross-3,WestCross-2.5f,WestCross-2,
            WestCross+2,WestCross+2.5f,WestCross+3,Right(South),-51f,-50.56f,
            EastCross-3,EastCross-2.5f,EastCross-2,18f},(a,b)=>{
            KerbSpan(Front(a),Front(b),Z,Z,Back(a),Back(b),a>=-51,b==18?1:0);
        });
        // Follow the rear of the actual shelter slabs, not their canopy.
        // The bus and boarding kerb are on the opposite (north) face.
        V StopBack(float x){
            float t=Mathf.SmoothStep(0,1,Mathf.Min(x-31.285f,53.195f-x)/2);
            float h=Mathf.Lerp(low,.07f,t);
            if(x>62)h=Mathf.SmoothStep(low,top,(x-62)/2);
            return new V(x,h,Mathf.Lerp(-61,-59.84f,t));
        }
        V StopFront(float x)=>new V(x,Mathf.SmoothStep(low,top,(x-28)/1.5f),-63);
        Run(new[]{28f,28.75f,29.5f,31.285f,33.285f,51.195f,53.195f,62f,64f},(a,b)=>{
            KerbSpan(StopFront(a),StopFront(b),Z,Z,StopBack(a),StopBack(b),
                a<33.285f || b>51.195f,a==28?-1:0);
        });
    }
}

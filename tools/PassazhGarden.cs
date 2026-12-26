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
        if(z< -31.06f)return -42.72f-RoundReturn(z+42.56f,2.38f);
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
        V Ground(int i,int j,float z,float left,float right){
            float x=Mathf.Clamp(-62+.5f*i,left,right);
            float margin=Mathf.Min(Mathf.Min(x-left,right-x),Mathf.Min(z-South,North-z));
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
            for(int i=-22;i<39;i++){
                if(Paved(i,j))continue;
                V p=Ground(i,j,z,a,c),q=Ground(i+1,j,z,a,c);
                V r=Ground(i+1,j+1,z1,b,d),s=Ground(i,j+1,z1,b,d);
                if(p.x==q.x && r.x==s.x)continue;
                if(p.x==q.x)soil.Quad(p,s,r,p,Y);
                else if(r.x==s.x)soil.Quad(p,r,q,p,Y);
                else soil.Quad(p,s,r,q,Y);
            }
            // Flush transition from paving to the raised soil. The west
            // rail stands in its own narrow strip of exposed aggregate.
            Strip(grit,z,z1,-73,-73,a,b,.059f,.018f);
            if(j< -9)Strip(grit,z,z1,c,d,-51,-51,.018f,.012f);
            else BuildingEdge(z,z1,c,d);
        }
        Strip(grit,-43,-42.56f,-51,-51,-45.1f,-45.1f,.013f,.013f);
        Strip(grit,North,4.84f,West,West,-58.63f,-58.63f,.018f,.015f);
    }

    static void Strip(Surface s,float z,float z1,float a,float b,float c,float d,float low,float high){
        s.Quad(new V(a,low,z),new V(b,low,z1),new V(d,high,z1),new V(c,high,z),Y);
    }

    void BuildingEdge(float z,float z1,float x,float x1){
        // A narrow mineral margin, drainage kerb and a sloped concrete apron.
        // Leave the threshold level. Subdivide only the inner arc of the
        // apron where the tower springs away from the long wall.
        bool landing=z>=-1.57f && z<.93f;
        float bed=landing?.032f:.018f;
        float width=landing?.076f:.32f;
        float lip=landing?.032f:.057f;
        Strip(grit,z,z1,x,x1,x+width,x1+width,bed,lip);
        Strip(stone,z,z1,x+width,x1+width,x+width+.092f,x1+width+.092f,lip,lip);
        int n=(Mathf.Abs(z+.12f)<4.5f || Mathf.Abs(z+31)<4.5f)?8:2;
        for(int k=0;k<n;k++){
            float u=(float)k/n,v=(float)(k+1)/n;
            float p=Mathf.Lerp(z,z1,u),q=Mathf.Lerp(z,z1,v);
            float a=Mathf.Lerp(x,x1,u)+width+.092f,b=Mathf.Lerp(x,x1,v)+width+.092f;
            float Edge(float at)=>Mathf.Min(Wall(at)+.016f,-40.06f);
            float c=Edge(p),d=Edge(q);
            float e=Mathf.Max(a,c-.19f),f=Mathf.Max(b,d-.19f);
            float top=landing?.022f:.068f;
            Strip(walk,p,q,a,b,e,f,lip-.004f,top);
            Strip(cream,p,q,e,f,c,d,top,landing?.012f:.08f);
        }
    }

    // The pavement runs on the street side of the west rail, then turns
    // in front of the garden and lot. Flush ramps span the full zebra width.
    void Pavements(){
        const float side=-74.88f, top=.059f;
        for(float z=South;z<37;z+=1f){
            float q=Mathf.Min(37,z+1);
            Strip(walk,z,q,side,side,-73,-73,top,top);
            Block(stone,-74.94f,0,(z+q)*.5f,.12f,.079f,q-z-.006f);
        }
        float Height(float x){
            float dist=Mathf.Min(Mathf.Abs(x-WestCross),Mathf.Abs(x-EastCross));
            return Mathf.Lerp(.009f,top,Mathf.SmoothStep(0,1,(dist-1.98f)/.78f));
        }
        for(int i=0;i<372;i++){
            float x=-75+i*.25f,q=x+.25f;
            float a=Height(x),b=Height(q);
            V u=new V(x,a,-62.87f),v=new V(q,b,-62.87f);
            V p=new V(x,.041f,South),r=new V(q,.041f,South);
            if(x< -73)p.y=top;
            if(q<= -73)r.y=top;
            if(x== -51.25f){r.y=.013f;r.z=-61f;}
            if(x>=-51){p.y=.013f;r.y=.013f;p.z=r.z=-61f;}
            walk.Quad(u,p,r,v,Y);
            V left=u-Z*.13f,right=v-Z*.13f;
            stone.Quad(left,u,v,right,Y);
            stone.Quad(left-Y*a,left,right,right-Y*b,-Z);
        }
        // Rail return around the south-west corner, clear of the street.
        foreach(float z in new[]{-60.38f,-62.76f})Block(steel,-73,0,z,.09f,1.21f,.09f);
        foreach(float y in new[]{.38f,.76f,1.14f}){
            Block(steel,-73,y,-59.19f,.06f,.055f,2.38f);
            Block(steel,-72.5f,y,-62.76f,1,.055f,.06f);
        }
    }
}

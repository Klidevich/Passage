using UnityEngine;
using V = UnityEngine.Vector3;

// Factory rest garden. Dimensions follow the three existing elevated gallery
// axes and their paired supports, not an axis-aligned street grid.
internal sealed partial class PassazhStreet
{
    static readonly V Hub=new V(-15,0,5);
    static readonly V[] Beds={
        new V(-27.8f,0,-3.8f), new V(-13.64f,0,-8.46f), new V(4.34f,0,-4.69f)
    };
    // Each axis follows an existing covered walk. The furniture is in
    // anchors63, grouped at the centres below. No separate pavement slabs.
    readonly struct Bay {
        public readonly V axis,normal;
        public readonly float radius,depth,reach,width,swerve;
        public Bay(float degrees,float side,float radius,float depth,float reach,float width,float swerve){
            float angle=degrees*Mathf.Deg2Rad;
            axis=new V(Mathf.Cos(angle),0,Mathf.Sin(angle));
            normal=V.Cross(axis,V.up)*side;
            this.radius=radius; this.depth=depth; this.reach=reach;
            this.width=width; this.swerve=swerve;
        }
        // Grass density mask only. The floor shader softens the transition into an
        // oval where people pull out a stool and walk around the table.
        public void Span(float across,out float left,out float right){
            float t=(across-depth)/reach;
            float half=width*Mathf.Sqrt(Mathf.Clamp01(1-t*t));
            float approach=Mathf.SmoothStep(1,0,2f*(t+1f));
            float centre=radius+swerve*approach;
            float span=Mathf.Max(half,.42f*approach);
            float fuzz=Mathf.Min(.155f,span*.52f);
            left=centre-span+fuzz*Mathf.Sin(13.71f*across+radius);
            right=centre+span+fuzz*Mathf.Sin(9.62f*across-depth);
        }
    }
    static readonly Bay[] CourtWalks={
        new Bay(-173, 1,16.9f,3.50f,1.19f,1.94f, .43f), // gardener
        new Bay(-121, 1,18.3f,4.75f,1.61f,1.53f,-.89f), // chess
        new Bay( -59,-1,21.3f,3.55f,1.19f,1.86f, .70f)  // shift break
    };
    const float WalkEdge=1.86f;
    internal static float CourtTrim(V p,float radius){
        p.y=0;
        float fringe=Mathf.SmoothStep(0,1,(radius-23.4f)/2.5f);
        foreach(var bed in Beds){
            float dist=(p-bed).magnitude;
            if(dist<1.17f)return 0;
            fringe=Mathf.Max(fringe,Mathf.SmoothStep(1,0,(dist-1.17f)/.87f));
        }
        V rel=p-Hub;
        float tread=1;
        foreach(var bay in CourtWalks){
            float along=V.Dot(bay.axis,rel),across=V.Dot(bay.normal,rel);
            if(along<0)continue;
            if(Mathf.Abs(across)<WalkEdge+.13f)return 0;
            float end=bay.depth+bay.reach;
            if(across>0 && across<end+.25f){
                bay.Span(Mathf.Min(end,across),out float left,out float right);
                float dist=Mathf.Max(across-end,Mathf.Max(left-along,along-right));
                tread=Mathf.Min(tread,Mathf.SmoothStep(0,1,(dist+.46f)/1.07f));
            }
        }
        if((p-new V(-1.41f,0,-1.31f)).sqrMagnitude<2.56f)return 0;
        // A clipped centre and discontinuous longer tufts next to the beds.
        float clumps=Mathf.SmoothStep(0,1,(Mathf.PerlinNoise(p.x*.62f+83,p.z*.62f+29)-.42f)*4);
        return tread*(.244f+.115f*clumps+.197f*fringe*clumps);
    }

    void Court(){
        foreach(var bed in Beds){
            Ring(bed,0,.142f,.976f,1.107f,32,stone,stone);
            Ring(bed,.142f,.176f,.956f,1.12f,32,cream,cream);
            Ring(bed,0,.095f,0,.977f,32,soil,soil);
        }
    }
}

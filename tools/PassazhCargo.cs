using System;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;
using Surface = PassazhBoiler.Surface;

// S:10. Full-size intermodal units, a forklift apron and the dispatch scales.
internal sealed class PassazhCargo
{
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    readonly Surface red=new Surface("cargo_red"), green=new Surface("cargo_green"),
        blue=new Surface("cargo_blue"), zinc=new Surface("cargo_zinc"),
        iron=new Surface("cargo_iron"), fittings=new Surface("cargo_fittings"),
        yellow=new Surface("cargo_yellow"), locks=new Surface("cargo_locks");

    // Form the flutes in the sheet itself. Each rib has two slopes, a crown
    // and a valley, with no second coplanar panel or double wall behind it.
    static void Press(Surface s,V p,V u,V normal,float width,float height,int folds){
        float pitch=width/folds;
        for(int i=0;i<folds;i++){
            V a=p+i*pitch*u;
            V b=a+u*(pitch*.24f);
            V c=b+u*(pitch*.14f)+normal*.034f;
            V d=c+u*(pitch*.28f);
            V e=d+u*(pitch*.14f)-normal*.034f;
            void Flat(V start,V end){
                s.Quad(start,end,end+Y*height,start+Y*height,normal);
                start-=normal*.004f;end-=normal*.004f;
                s.Quad(start,end,end+Y*height,start+Y*height,-normal);
            }
            Flat(a,b);Flat(b,c);Flat(c,d);Flat(d,e);Flat(e,a+u*pitch);
        }
    }

    const float Twenty=6.058f, Forty=12.192f, Width=2.438f, Height=2.591f, Deck=.145f;

    // Eight-sided die used for the door pressings and corner socket mouths.
    static V[] Outline(V p,V u,V v,float width,float height,float cut){
        V x=u*(width*.5f),y=v*(height*.5f);
        return new[]{
            p-x-y+cut*u,p+x-y-cut*u,p+x-y+cut*v,p+x+y-cut*v,
            p+x+y-cut*u,p-x+y+cut*u,p-x+y-cut*v,p-x-y+cut*v
        };
    }
    static void Cap(Surface skin,V[] edge,V face){
        skin.Quad(edge[0],edge[1],edge[2],edge[7],face);
        skin.Quad(edge[7],edge[2],edge[3],edge[6],face);
        skin.Quad(edge[6],edge[3],edge[4],edge[5],face);
    }
    // The existing sheet closes the back. Splayed sides and clipped ends
    // give a sloping highlight instead of a separate rectangular bar.
    static void Swage(Surface skin,V p,V u,V v,V normal,float width,float height,float depth,float slope){
        var foot=Outline(p,u,v,width,height,slope);
        var top=Outline(p+normal*depth,u,v,width-2*slope,height-2*slope,slope*.63f);
        for(int i=0;i<8;i++){
            int j=(i+1)%8;
            skin.Quad(foot[i],foot[j],top[j],top[i],normal);
        }
        Cap(skin,top,normal);
    }
    // Cast-steel corners have three open faces for the twistlock and hooks.
    // All socket geometry is in the existing non-colliding hardware batch.
    void Casting(V centre,V outSide,V outEnd,V up){
        void Face(V u,V v,V normal,float w,float h,float depth,float holeW,float holeH){
            V x=u*(w*.5f),y=v*(h*.5f),p=centre+normal*(depth*.5f);
            var rim=new[]{p-x-y,p+x-y,p+x-y*.44f,p+x+y*.44f,
                          p+x+y,p-x+y,p-x+y*.44f,p-x-y*.44f};
            var mouth=Outline(p,u,v,holeW,holeH,.014f);
            var inner=Outline(p-normal*.024f,u,v,holeW-.007f,holeH-.007f,.012f);
            for(int i=0;i<8;i++){
                int j=(i+1)%8;
                locks.Quad(rim[i],rim[j],mouth[j],mouth[i],normal);
                fittings.Quad(mouth[i],mouth[j],inner[j],inner[i],p-mouth[i]);
            }
            Cap(fittings,inner,normal);
            V back=centre-normal*(depth*.5f);
            fittings.Quad(back-x-y,back+x-y,back+x+y,back-x+y,-normal);
        }
        Face(outEnd,up,outSide,.166f,.116f,.128f,.087f,.052f);
        Face(outSide,up,outEnd,.128f,.116f,.166f,.064f,.055f);
        Face(outSide,outEnd,up,.128f,.166f,.116f,.059f,.105f);
    }
    void Bolt(V basePoint,V across,V up,V normal,float radius){
        V p=basePoint+normal*.008f;
        V x=across*radius,y=up*(radius*.8660254f);
        V[] edge={p-x,p-x*.5f-y,p+x*.5f-y,p+x,p+x*.5f+y,p-x*.5f+y};
        for(int i=0;i<6;i++){
            V a=edge[i],b=edge[(i+1)%6];
            locks.Quad(a,b,b-normal*.01f,a-normal*.01f,a-p);
        }
        locks.Quad(edge[0],edge[1],edge[2],edge[3],normal);
        locks.Quad(edge[0],edge[3],edge[4],edge[5],normal);
    }

    // ISO 1CC / 1AA. Datum is ground at the footprint centre, +Z is the
    // door end. Only the length, rib count and fork pockets change with size.
    void Container(float x,float z,float yaw,Surface paint,float length,bool open=false){
        var rotation=Quaternion.Euler(0,yaw,0);
        V u=rotation*X,n=rotation*Z;
        const float w=Width/2;
        float half=length/2;
        bool large=length==Forty;
        V P(float a,float b,float c)=>new V(x,b,z)+a*u+c*n;
        void Frame(Surface s,float a,float b,float c,float width,float height,float depth){
            s.Box(P(a-width*.5f,b,c-depth*.5f),u*width,Y*height,n*depth);
        }
        // Underframe, floor, top sheet and transverse pressed ribs.
        Frame(iron,0,.026f,0,Width-.085f,Deck-.026f,length-.11f);
        Frame(paint,0,Height-.061f,0,Width-.045f,.03f,length-.082f);
        int ribs=large?40:20;
        for(int i=0;i<ribs;i++){
            float at=(length-.4f)*((i+.5f)/ribs-.5f);
            Swage(paint,P(0,Height-.031f,at),u,n,Y,Width-.27f,.117f,.023f,.024f);
        }
        if(open){
            for(int k=-3;k<=3;k++)
                Frame(iron,k*.332f,Deck,.003f,.329f,.008f,length-.153f);
        }
        // Long walls with a pressed sheet between the rails, corner posts,
        // upper ventilation hoods and corner castings recessed at each end.
        foreach(int s in new[]{-1,1}){
            float side=s*(w-.027f),end=s*(half-.051f);
            Frame(paint,side,.019f,0,.054f,Deck-.019f,length-.332f);
            Frame(paint,side,Height-.092f,0,.054f,.085f,length-.332f);
            Press(paint,P(s*(w-.045f),Deck,-half+.119f),n,u*s,length-.238f,Height-Deck-.092f,large?43:21);
            Frame(paint,0,.012f,end,Width-.256f,Deck-.012f,.102f);
            Frame(paint,0,Height-.103f,end,Width-.256f,.095f,.102f);

            foreach(int k in new[]{-1,1}){
                float a=s*(w-.064f),c=k*(half-.083f);
                Frame(paint,a,.116f,c,.128f,Height-.232f,.166f);
                Casting(P(a,.058f,c),u*s,n*k,-Y);
                Casting(P(a,Height-.058f,c),u*s,n*k,Y);
                float vent=k*(half-.434f);
                Frame(paint,s*(w-.025f),2.182f,vent,.05f,.184f,.217f);
                for(int j=0;j<5;j++)
                    Frame(iron,s*(w-.003f),2.204f+.031f*j,vent,.009f,.012f,.164f);
                if(!large){
                    float fork=k*1.025f;
                    Frame(iron,s*(w-.002f),.029f,fork,.007f,.085f,.346f);
                    Frame(fittings,s*(w-.003f),.114f,fork,.01f,.018f,.382f);
                }
            }
        }
        // End wall with deeper horizontal stiffeners.
        Frame(paint,0,Deck,-half+.065f,Width-.218f,Height-.103f-Deck,.031f);
        for(int j=0;j<11;j++)
            Swage(paint,P(0,.259f+.211f*j,-half+.0495f),u,Y,-n,Width-.256f,.116f,.043f,.025f);

        foreach(int sign in new[]{-1,1}){
            // Put the axis ahead of the post so the hinge barrels stay
            // exposed and the two edges of the seal clear the jamb.
            V pinBase=P(sign*(w-.116f),0,half+.023f);
            var swing=Quaternion.AngleAxis(open?sign*(sign<0?137:115):0,Y);
            V hinge=pinBase+swing*(P(sign*(w-.099f),0,half-.032f)-pinBase);
            V right=swing*u, outward=swing*n, across=-sign*right;
            V D(float a,float b,float c)=>hinge+a*across+b*Y+c*outward;
            const float leaf=w-.102f;
            void Bar(Surface s,float a,float b,float c,float width,float h,float depth){
                s.Box(D(a,b,c)-.5f*(width*right+depth*outward),right*width,Y*h,outward*depth);
            }
            // Perimeter seal, recessed door, horizontal stiffeners on both faces.
            Bar(iron,leaf*.5f,Deck,-.073f,leaf,2.343f,.029f);
            Bar(paint,leaf*.5f,.172f,-.049f,leaf-.042f,2.283f,.028f);
            foreach(float a in new[]{.056f,leaf-.056f})
                Bar(paint,a,.17f,-.041f,.076f,2.29f,.062f);
            foreach(float h in new[]{.176f,2.386f})
                Bar(paint,leaf*.5f,h,-.04f,leaf-.188f,.064f,.061f);
            Bar(fittings,leaf-.013f,.177f,-.033f,.014f,2.277f,.055f);
            for(int i=0;i<5;i++){
                float h=.39f+i*.453f;
                Swage(paint,D(leaf/2,h,-.035f),across,Y,outward,leaf-.20f,.255f,.026f,.039f);
                if(open)Swage(paint,D(leaf/2,h,-.0875f),across,Y,-outward,leaf-.144f,.23f,.024f,.035f);
            }
            // Strapped hinges, hinge barrels and paired hex head bolts.
            foreach(float b in new[]{.225f,.858f,1.581f,2.258f}){
                V pin=pinBase+b*Y;
                Frame(fittings,sign*(w-.071f),b-.048f,half+.008f,.087f,.096f,.022f);
                fittings.Pipe(pin-.061f*Y,pin+.061f*Y,.027f,10);
                locks.Pipe(pin-.033f*Y,pin+.033f*Y,.031f,10);
                fittings.Beam(pin,D(.056f,b,.001f),.024f,.056f);
                Bar(fittings,.106f,b-.031f,-.002f,.15f,.062f,.025f);
                foreach(float a in new[]{.056f,.143f})
                    Bolt(D(a,b,.0105f),across,Y,outward,.012f);
                if(open){
                    Bar(fittings,.078f,b-.028f,-.099f,.079f,.056f,.025f);
                    Bolt(D(.078f,b,-.1115f),across,Y,-outward,.013f);
                }
            }
            // Locking rods turn with their leaf. Keep the receiver blocks on
            // the frame even when the handles have been lifted out of the rests.
            foreach(float a in new[]{.226f,.94f}){
                float dir=a<.5f?1f:-1f;
                fittings.Pipe(D(a,.102f,.012f),D(a,2.512f,.012f),.0165f,12);
                foreach(float b in new[]{.116f,2.506f}){
                    Frame(fittings,sign*(w-.099f-a),b-.032f,half-.006f,.121f,.054f,.047f);
                    Bar(locks,a+.019f*dir,b-.017f,.012f,.094f,.034f,.046f);
                }
                foreach(float b in new[]{.206f,.61f,1.335f,2.005f,2.412f}){
                    Bar(fittings,a,b-.028f,-.022f,.123f,.056f,.036f);
                    locks.Pipe(D(a,b-.026f,.012f),D(a,b+.026f,.012f),.026f,10);
                    foreach(float side in new[]{-1f,1f})
                        Bolt(D(a+side*.045f,b,-.004f),across,Y,outward,.009f);
                }
                float h=dir>0?.952f:1.034f;
                float lift=open?(dir>0?.082f:.047f):0;
                float mid=a+.22f*dir;
                Bar(locks,a,h-.027f,.021f,.054f,.054f,.057f);
                fittings.Beam(D(a,h,.037f),D(a+.313f*dir,h+lift,.037f),.024f,.032f);
                Bar(fittings,mid,h-.071f,-.009f,.089f,.123f,.059f);
                Bar(locks,mid,h-.038f,.032f,.069f,.025f,.061f);
                Bar(yellow,mid,h-.013f,.054f,.036f,open?.019f:.051f,.015f);
                Bolt(D(a,h,.0495f),across,Y,outward,.015f);
            }
        }
    }

    static void Block(Surface s,float x,float y,float z,float w,float h,float d){
        s.Box(new V(x-w/2,y,z-d/2),X*w,Y*h,Z*d);
    }
    // Weigh station open on three sides with a sloped roof and a gutter.
    void Dispatch(){
        const float x=-38.18f,z=35.36f;
        foreach(float a in new[]{x-2.85f,x+2.85f}){
            foreach(int side in new[]{-1,1}){
                float b=z+side*1.423f;
                Block(iron,a,0,b,.119f,2.935f-side*.107f,.119f);
                Block(iron,a,.003f,b,.306f,.044f,.306f);
                Block(yellow,a,.24f,b,.127f,.428f,.127f);
                iron.Beam(new V(a,2.333f,b),new V(a,2.88f-side*.061f,b-side*.581f),.067f,.06f);
            }
            iron.Beam(new V(a,3.076f,z-1.84f),new V(a,2.80f,z+1.84f),.132f,.108f);
        }
        foreach(int side in new[]{-1,0,1})
            Block(green,x,2.785f-side*.107f,z+side*1.423f,5.90f,.1f,.143f);
        V slope=Z-Y*.075f;
        zinc.Box(new V(x-3.1f,3.141f,z-1.96f),X*6.2f,Y*.04f,slope*3.92f);
        for(int i=0;i<34;i++)
            zinc.Box(new V(x-3.073f+i*.184f,3.18f,z-1.96f),X*.039f,Y*.031f,slope*3.92f);
        foreach(int s in new[]{-1,1}){
            Block(green,x,2.917f-s*.143f,z+s*1.943f,6.235f,.122f,.068f);
            Block(iron,x+s*1.61f,2.729f,z,1.355f,.075f,.219f);
        }
        iron.Pipe(new V(x-3.13f,2.812f,z+2),new V(x+3.13f,2.812f,z+2),.079f);
        iron.Pipe(new V(x+2.85f,2.812f,z+2),new V(x+2.85f,.12f,z+2),.056f);
        foreach(float h in new[]{.312f,2.354f})
            fittings.Beam(new V(x+2.85f,h,z+1.423f),new V(x+2.85f,h,z+2),.038f,.032f);
        // Shallow wind break behind the dispatch desk, clear of the scales.
        Press(green,new V(x-.677f,.19f,z+1.42f),X,Z,3.47f,2.38f,19);
        Block(iron,x-.687f,0,z+1.42f,.07f,2.7f,.08f);
        foreach(float h in new[]{.12f,2.57f})
            Block(green,x+1.06f,h,z+1.42f,3.49f,.07f,.115f);
    }

    internal static void Install(GameObject[] roots,Transform yard){
        var filters=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
            .Where(f=>f.sharedMesh).ToArray();
        var metal=filters.First(f=>f.sharedMesh.name=="Д196|a:16|door").GetComponent<BallisticCollider>();
        var parking=filters.Single(f=>f.sharedMesh.name=="s:10|s:10|line");
        UnityEngine.Object.DestroyImmediate(parking.gameObject);
        for(int id=2;id<=10;id++){
            var old=filters.Single(f=>f && f.sharedMesh.name==$"s:10-{id:D2}|s:10|part");
            if(!old.GetComponent<Collider>())throw new InvalidOperationException("Missing cargo contact "+id);
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var c=new PassazhCargo();
        c.Container(-62.36f,26.72f,180,c.green,Forty);
        c.Container(-57.36f,32.42f,180,c.blue,Twenty,true);
        c.Container(-56.47f,21.68f,90,c.blue,Twenty);
        c.Container(-46.28f,24.93f,-90,c.red,Twenty,true);
        c.Dispatch();
        foreach(var s in new[]{c.red,c.green,c.blue,c.zinc,c.iron})s.Save(yard,metal,true);
        foreach(var s in new[]{c.fittings,c.yellow,c.locks})s.Save(yard,metal,false);
        Debug.Log("PASSAZH CARGO retired=9 20ft=3 40ft=1 open=2");
    }
}

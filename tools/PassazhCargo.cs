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
        yellow=new Surface("cargo_yellow"), stencil=new Surface("cargo_stencil");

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

    // Painted size/type codes stay on the door as the leaf rotates.
    void Stencil(V p,V right,V outward,bool large){
        const float unit=.018f;
        int[][] rows={
            large?new[]{2,6,10,18,31,2,2}:new[]{14,17,1,2,4,8,31},
            new[]{14,17,1,2,4,8,31}, new[]{14,17,16,23,17,17,14}, new[]{4,12,4,4,4,4,14}
        };
        for(int i=0;i<rows.Length;i++)for(int j=0;j<7;j++){
            int bits=rows[i][j];
            for(int col=0;col<5;col++){
                if((bits&(16>>col))==0)continue;
                int start=col;
                while(col<4 && (bits&(8>>col))!=0)col++;
                V a=p+unit*((i*6+start)*right-j*Y), b=a+(col-start+1)*unit*right;
                stencil.Quad(a,b,b-Y*unit,a-Y*unit,outward);
            }
        }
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
            Frame(paint,0,Height-.031f,at,Width-.27f,.023f,.117f);
        }
        if(open){
            for(int k=-3;k<=3;k++)
                Frame(iron,k*.332f,Deck,.003f,.329f,.008f,length-.153f);
        }
        // Long walls with a pressed sheet between the rails, corner posts,
        // upper ventilation hoods and corner castings recessed at each end.
        foreach(int s in new[]{-1,1}){
            float side=s*(w-.027f),end=s*(half-.051f);
            Frame(paint,side,.019f,0,.054f,Deck-.019f,length-.32f);
            Frame(paint,side,Height-.092f,0,.054f,.085f,length-.32f);
            Press(paint,P(s*(w-.045f),Deck,-half+.119f),n,u*s,length-.238f,Height-Deck-.092f,large?43:21);
            Frame(paint,0,.012f,end,Width-.24f,Deck-.012f,.102f);
            Frame(paint,0,Height-.103f,end,Width-.24f,.095f,.102f);

            foreach(int k in new[]{-1,1}){
                float a=s*(w-.064f),c=k*(half-.083f);
                Frame(paint,a,.116f,c,.12f,Height-.232f,.158f);
                foreach(float h in new[]{0,Height-.116f}){
                    Frame(fittings,a,h,c,.128f,.116f,.166f);
                    Frame(iron,s*(w-.001f),h+.032f,c,.004f,.05f,.094f);
                    Frame(iron,a,h+.032f,k*(half-.001f),.055f,.05f,.004f);
                }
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
            Frame(paint,0,.201f+.211f*j,-half+.03f,Width-.256f,.116f,.047f);

        foreach(int sign in new[]{-1,1}){
            V hinge=P(sign*(w-.099f),0,half-.032f);
            var swing=Quaternion.AngleAxis(open?sign*(sign<0?137:115):0,Y);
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
            for(int i=0;i<5;i++){
                float h=.263f+i*.453f;
                Bar(paint,leaf/2,h,-.024f,leaf-.189f,.255f,.027f);
                if(open)Bar(paint,leaf/2,h,-.097f,leaf-.135f,.23f,.028f);
            }
            foreach(float b in new[]{.225f,.858f,1.581f,2.258f}){
                V pin=hinge+b*Y;
                fittings.Pipe(pin-.061f*Y,pin+.061f*Y,.027f,10);
                Bar(fittings,.084f,b-.028f,-.002f,.191f,.058f,.025f);
                for(int k=0;k<3;k++)
                    Bar(iron,.046f+k*.047f,b-.011f,.013f,.02f,.021f,.01f);
            }
            foreach(float a in new[]{.226f,.94f}){
                fittings.Pipe(D(a,.102f,.005f),D(a,2.512f,.005f),.0165f,12);
                foreach(float b in new[]{.13f,.61f,1.335f,2.005f,2.42f})
                    Bar(fittings,a,b,-.002f,.067f,.058f,.064f);
                float mid=a<.5f?a+.15f:a-.15f;
                Bar(fittings,mid,.958f,.014f,.306f,.035f,.023f);
                Bar(iron,mid,.927f,-.005f,.06f,.098f,.045f);
                Bar(yellow,mid,.952f,.022f,.041f,.048f,.017f);
            }
            if(sign>0){
                Stencil(D(.359f,2.279f,-.008f),across,outward,large);
                Bar(yellow,.55f,1.658f,-.008f,.196f,.132f,.009f);
                Bar(iron,.55f,1.709f,-.002f,.158f,.031f,.005f);
            }else{
                Bar(fittings,.556f,.281f,-.006f,.271f,.202f,.013f);
                for(int j=0;j<5;j++)
                    Bar(iron,.556f,.311f+.031f*j,.002f,.224f,.009f,.004f);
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
        foreach(var s in new[]{c.fittings,c.yellow,c.stencil})s.Save(yard,metal,false);
        Debug.Log("PASSAZH CARGO retired=9 20ft=3 40ft=1 open=2");
    }
}

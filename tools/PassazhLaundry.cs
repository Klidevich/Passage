using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using EFT.Ballistics;
using V = UnityEngine.Vector3;
using Side = PassazhBoiler.Side;
using Surface = PassazhBoiler.Surface;

// Rooms a:05..10 share the 23 x 15 m shell. Local u follows each elevation,
// d is positive outside. Keep the lintel clear of the original slab at 4.05 m.
internal sealed class PassazhLaundry
{
    readonly Surface cast = new Surface("wash_concrete");
    readonly Surface grout = new Surface("wash_joint");
    readonly Surface sash = new Surface("wash_frames");
    readonly Surface pipe = new Surface("wash_steel");
    readonly Surface teal = new Surface("wash_teal");
    readonly Surface ivory = new Surface("wash_cream");
    readonly Surface glass = new Surface("wash_glass");
    readonly Side street = new Side(5,51,V.right,23,4.2f);
    readonly Side west = new Side(5,66,V.back,15,4.2f);
    readonly Side north = new Side(28,66,V.left,23,4.2f);
    readonly Side east = new Side(28,51,V.forward,15,4.2f);
    int panes;

    // Deep returns cover both wall layers. The smaller transoms are separate
    // lights with a water bar between the upper and lower leaves.
    void Window(Side wall,float mid,float width,float sill,int count){
        const float top=3.56f, bar=2.974f;
        float a=mid-width/2, b=mid+width/2;
        wall.openings.Add(Rect.MinMaxRect(a,sill,b,top));
        void Part(Surface m,float l,float r,float y,float h,float d,float e)
            => wall.Block(m,l,r,y,h,d,e);
        Part(cast,a-.115f,b+.115f,top-.014f,top+.132f,-.124f,.058f);
        Part(cast,a-.08f,b+.08f,sill-.09f,sill+.022f,-.181f,.172f);
        Part(sash,a-.076f,b+.076f,sill+.022f,sill+.044f,.017f,.194f);
        Part(sash,a-.076f,b+.076f,sill-.009f,sill+.022f,.175f,.194f);
        foreach(float u in new[]{a,b-.05f}){
            Part(cast,u-.029f,u+.079f,sill+.022f,top-.014f,-.12f,.023f);
            Part(sash,u-.016f,u+.066f,sill+.043f,top-.015f,.022f,.056f);
        }
        float bottom=sill+.046f;
        Part(sash,a+.04f,b-.04f,bottom,bottom+.071f,-.085f,.046f);
        Part(sash,a+.04f,b-.04f,top-.082f,top-.014f,-.085f,.046f);
        Part(sash,a+.04f,b-.04f,bar-.048f,bar+.041f,-.08f,.051f);
        Part(pipe,a+.04f,b-.04f,bar-.043f,bar-.026f,.05f,.07f);
        float pitch=(width-.1f)/count;
        for(int i=1;i<count;i++){
            float u=a+.05f+i*pitch;
            Part(sash,u-.029f,u+.029f,bottom+.06f,top-.07f,-.058f,.044f);
            Part(sash,u-.015f,u+.015f,bottom+.073f,bar-.046f,.043f,.058f);
        }
        for(int i=0;i<count;i++){
            float l=a+.05f+i*pitch,r=l+pitch;
            void Pane(float lo,float hi){
                glass.Quad(wall.At(l,lo,-.006f),wall.At(r,lo,-.006f),
                    wall.At(r,hi,-.006f),wall.At(l,hi,-.006f),wall.n);
                panes++;
            }
            Pane(bottom+.061f,bar);
            Pane(bar,top-.074f);
            if(i%2==0){
                float x=r-.071f,y=bottom+.41f;
                Part(pipe,x-.013f,x+.013f,y-.046f,y+.046f,-.087f,-.053f);
                Part(pipe,x-.076f,x+.012f,y-.013f,y+.013f,-.104f,-.086f);
            }
        }
    }

    void Canopy(float x,float half,float depth){
        float a=x-half,b=x+half;
        street.Block(cast,a,b,2.652f,2.764f,-.05f,depth);
        street.Block(pipe,a-.012f,b+.012f,2.764f,2.795f,-.02f,depth+.019f);
        street.Block(teal,a-.018f,b+.018f,2.609f,2.778f,depth-.008f,depth+.043f);
        street.Block(ivory,a-.02f,b+.02f,2.604f,2.625f,depth-.018f,depth+.051f);
        foreach(float s in new[]{a+.13f,b-.13f}){
            street.Block(pipe,s-.066f,s+.066f,2.115f,2.65f,.004f,.059f);
            street.Block(pipe,s-.041f,s+.041f,2.585f,2.654f,.051f,depth-.034f);
            pipe.Beam(street.At(s,2.161f,.05f),street.At(s,2.61f,depth-.157f),.055f,.053f);
        }
    }

    // Ceramic facing on the plinth and a two-colour wave band below the coping.
    // Tile faces share one batch per finish, no per-tile colliders.
    void Frontage(Side w,params float[] intervals){
        w.Block(cast,0,w.width,3.728f,4.032f,-.016f,.091f);
        w.Block(pipe,0,w.width,3.72f,3.743f,.04f,.108f);
        const float pitch=.10f;
        for(int j=0;j<3;j++)
            for(int i=0;i<Mathf.RoundToInt(w.width/pitch);i++){
                int k=i%12;
                int band=k<3?2:k<6?1:k<9?0:1;
                float u=i*pitch,y=3.735f+j*pitch;
                var tile=j==band?ivory:teal;
                tile.Quad(w.At(u,y,.096f),w.At(u+.097f,y,.096f),
                    w.At(u+.097f,y+.097f,.096f),w.At(u,y+.097f,.096f),w.n);
            }
        for(int n=0;n<intervals.Length;n+=2){
            float a=intervals[n],b=intervals[n+1];
            w.Block(grout,a,b,.002f,.518f,-.014f,.029f);
            w.Block(cast,a,b,.518f,.565f,-.004f,.065f);
            int cols=Mathf.CeilToInt((b-a)/.304f);
            for(int j=0;j<2;j++)for(int i=0;i<cols;i++){
                float l=Mathf.Lerp(a,b,(float)i/cols),r=Mathf.Lerp(a,b,(i+1f)/cols);
                float y=.012f+j*.252f;
                teal.Quad(w.At(l,y,.033f),w.At(r-.006f,y,.033f),
                    w.At(r-.006f,y+.246f,.033f),w.At(l,y+.246f,.033f),w.n);
            }
        }
    }

    void Rainwater(Side w,float s){
        V P(float y,float d=.149f)=>w.At(s,y,d);
        pipe.Pipe(P(.31f),P(4.036f),.065f);
        pipe.Pipe(P(.32f),P(.171f,.34f),.065f);
        pipe.Pipe(P(4.036f),P(4.21f,.043f),.065f);
        foreach(float y in new[]{.65f,1.98f,3.459f}){
            sash.Pipe(P(y-.025f),P(y+.025f),.08f);
            pipe.Beam(P(y,0),P(y),.038f,.04f);
        }
    }

    void WashServices(){
        // Two feeds with individual shutoffs and risers, below the window sills.
        foreach(float y in new[]{1.137f,1.339f}){
            float d=y<1.2f?5.241f:5.333f;
            float end=y<1.2f?55.33f:55.46f;
            pipe.Pipe(new V(d,y,51.118f),new V(d,y,end),.032f);
            pipe.Pipe(new V(d,y,end),new V(d,.014f,end),.032f);
            sash.Pipe(new V(d,.008f,end),new V(d,.082f,end),.052f);
            pipe.Pipe(new V(d,y,51.21f),new V(7.818f,y,51.21f),.032f);
            foreach(float z in new[]{52.61f,53.645f,54.68f}){
                float p=z+(y<1.2f?.098f:-.098f);
                sash.Pipe(new V(d,y,p-.043f),new V(d,y,p+.043f),.046f);
                pipe.Pipe(new V(d,y,p),new V(d,.89f,p),.017f,10);
            }
            foreach(float x in new[]{5.75f,7.455f}){
                float p=x+(y<1.2f?.081f:-.081f);
                sash.Pipe(new V(p-.041f,y,51.21f),new V(p+.041f,y,51.21f),.044f);
                pipe.Pipe(new V(p,y,51.21f),new V(p,.903f,51.21f),.017f,10);
            }
        }
        foreach(float z in new[]{52.1f,53.1f,54.2f,55.23f}){
            pipe.Beam(new V(5.09f,1.09f,z),new V(5.4f,1.09f,z),.027f,.035f);
            pipe.Beam(new V(5.09f,1.3f,z),new V(5.4f,1.3f,z),.027f,.035f);
        }
        // The exhaust over the wet bay runs up to the existing rooftop vent.
        var main=new V(6.25f,3.54f,57.55f);
        sash.Pipe(new V(main.x,main.y,51.63f),main,.199f,20);
        sash.Pipe(main-V.up*.08f,main+V.up*.64f,.225f,20);
        foreach(float z in new[]{51.69f,53.5f,55.45f,57.36f}){
            V At(float v)=>new V(6.25f,3.54f,z+v);
            pipe.Pipe(At(-.031f),At(.031f),.217f);
            pipe.Pipe(At(0),At(0)+V.up*.52f,.014f,8);
        }
        for(int j=0;j<20;j++){
            V Rim(int i)=>new V(6.25f+.2f*Mathf.Cos(i*Mathf.PI/10),3.54f+.2f*Mathf.Sin(i*Mathf.PI/10),51.63f);
            V c=new V(6.25f,3.54f,51.63f);
            grout.Quad(c,Rim(j),Rim(j+1),c,V.back);
        }
        foreach(float z in new[]{52.43f,54.679f,56.67f}){
            V p=new V(6.25f,3.54f,z);
            sash.Pipe(p,p-V.up*.325f,.139f);
            pipe.Pipe(p-V.up*.33f,p-V.up*.28f,.163f);
            for(int i=-3;i<=3;i++){
                float half=Mathf.Sqrt(.15f*.15f-i*i*.04f*.04f);
                pipe.Beam(p+new V(-half,-.326f,i*.04f),p+new V(half,-.326f,i*.04f),.019f,.012f);
            }
        }
    }

    void Showers(){
        // Back-to-wall fittings sit below the high windows. Keep the floor
        // and drains clear under the enamel screens.
        foreach(float x in new[]{23.495f,24.885f,26.275f}){
            var leg=new V(x,0,64.586f);
            pipe.Pipe(leg,leg+V.up*1.94f,.028f);
            pipe.Pipe(leg,leg+V.up*.056f,.059f);
            var lower=leg+V.up*.216f;
            sash.Box(lower-V.right*.018f,V.right*.036f,V.up*1.682f,V.forward*1.31f);
            foreach(float y in new[]{.208f,1.913f}){
                var edge=leg+V.up*y;
                pipe.Beam(edge,edge+V.forward*1.324f,.047f,.042f);
            }
        }
        foreach(float y in new[]{.718f,.806f})
            pipe.Pipe(new V(23.19f,y,65.849f),new V(27.904f,y,65.849f),.021f,12);
        foreach(float x in new[]{24.19f,25.58f,26.97f}){
            foreach(float dx in new[]{-.065f,.065f}){
                var p=new V(x+dx,dx<0?.718f:.806f,65.849f);
                pipe.Pipe(p,new V(p.x,.974f,p.z),.016f,12);
            }
        }
    }

    void Build(GameObject[] roots,Transform yard){
        // The clerestories in the changing and shower rooms clear the lockers.
        Window(street,2.52f,3.32f,1.58f,5);
        Window(street,9.43f,3.41f,1.34f,5);
        Window(street,14.51f,2.68f,2.22f,4);
        Window(street,17.92f,1.25f,1.364f,2);
        Window(street,22.07f,1.19f,1.364f,2);
        foreach(float u in new[]{1.94f,5.21f,9.19f,12.76f})
            Window(west,u,2.49f,1.67f,4);
        foreach(float u in new[]{2f,5.42f,9.25f,12.89f})
            Window(east,u,2.4f,u<8?1.82f:2.41f,4);
        Window(north,3f,3.52f,2.41f,5);
        Window(north,9.52f,3.6f,1.85f,5);
        Window(north,15.77f,3.6f,1.56f,5);
        Window(north,20.36f,3.6f,1.56f,5);
        var sides=new List<Side>{street,west,north,east};
        var filters=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
            .Where(f=>f.sharedMesh).ToArray();
        var reference=filters.First(f=>f.sharedMesh.name=="a:08|a:08|wall").GetComponent<BallisticCollider>();
        var metal=filters.First(f=>f.sharedMesh.name=="Д186|a:08|door").GetComponent<BallisticCollider>();
        var rooms=new HashSet<string>{"a:05","a:06","a:07","a:08","a:09","a:10"};
        var missing=new HashSet<string>(rooms);
        int cuts=0, lines=0;
        foreach(var f in filters){
            var key=f.sharedMesh.name.Split('|');
            // The yard paint was laid across the full block at +3/+9 mm.
            // Clip only the portion inside the laundry, retaining the street markings.
            if(key.Length==3 && key[2]=="line" && (key[0]=="s:26" ||
               key[0]=="site-roadline" || key[0]=="site-fine")){
                lines+=PassazhBoiler.Cut(f,sides,false,Rect.MinMaxRect(5,51,28,66));
                continue;
            }
            if(key.Length!=3 || !rooms.Contains(key[0]) || key[0]!=key[1])continue;
            if(key[2]!="wall" && key[2]!="skin" && key[2]!="chipped")continue;
            int n=PassazhBoiler.Cut(f,sides,false);
            if(key[2]=="wall" && n>0)missing.Remove(key[0]);
            cuts+=n;
        }
        if(missing.Count!=0)throw new InvalidOperationException("Uncut laundry wall "+string.Join(",",missing));
        Frontage(street,0,5.041f,6.959f,19.04f,20.96f,23);
        Frontage(west,0,15);
        Frontage(east,0,15);
        Frontage(north,0,23);
        Canopy(6,1.42f,1.18f);
        Canopy(20,1.368f,1.451f);
        Rainwater(street,.42f);
        Rainwater(street,12.101f);
        Rainwater(north,.55f);
        Rainwater(north,12.94f);
        // Return the roof fascia around both front corners.
        foreach(var w in sides){
            w.Block(cast,0,w.width,4.031f,4.142f,.001f,.077f);
            w.Block(pipe,0,w.width,4.136f,4.167f,.072f,.104f);
        }
        WashServices();
        Showers();
        cast.Save(yard,reference,true);
        grout.Save(yard,reference,false);
        sash.Save(yard,metal,true);
        pipe.Save(yard,metal,true);
        teal.Save(yard,metal,false);
        ivory.Save(yard,metal,false);
        glass.Save(yard,reference,false);
        // Fixed sashes are closed from both sides, with the same bounds as the glazing.
        var contact=yard.Find("Plant_wash_glass").gameObject;
        var hit=contact.AddComponent<BallisticCollider>();
        hit._typeOfMaterial=MaterialType.Glass;
        hit.SurfaceSound=reference.SurfaceSound;
        foreach(var side in sides)foreach(var window in side.openings){
            var pane=contact.AddComponent<BoxCollider>();
            pane.center=side.At(window.center.x,window.center.y,-.006f);
            pane.size=side.u.x!=0?new V(window.width,window.height,.012f):new V(.012f,window.height,window.width);
        }
        Debug.Log($"PASSAZH LAUNDRY cuts={cuts} windows={sides.Sum(w=>w.openings.Count)} panes={panes} paint={lines}");
    }

    internal static void Install(GameObject[] roots,Transform yard)=>new PassazhLaundry().Build(roots,yard);
}

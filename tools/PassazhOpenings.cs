using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using EFT.Ballistics;
using EFT.Interactive;
using UnityEngine;
using V=UnityEngine.Vector3;

// Work in world metres. Do not assume that a door is axis-aligned, centred
// on its pivots, on a level floor, or closed in the imported scene.
internal sealed class PassazhOpenings
{
    static readonly V Up=V.up;
    static readonly Color Zinc=new Color(.91f,.93f,.89f),Iron=new Color(.43f,.43f,.40f),
        Mortar=new Color(.93f,.90f,.83f),Rubber=new Color(.22f,.21f,.206f),
        Oxide=new Color(.63f,.41f,.31f),Enamel=new Color(.37f,.59f,.565f),
        Bronze=new Color(.84f,.68f,.44f),Pine=new Color(.83f,.65f,.50f);

    // Flat shaded rolled sections. Use the existing map material, including
    // vertex tint, world-scale texels and the same weather as the wall.
    sealed class Batch {
        readonly List<V> points=new List<V>();
        readonly List<Color> colors=new List<Color>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> indices=new List<int>();
        public int Count=>points.Count;
        public void Face(Color color,V p,V u,V v,V normal){
            if(V.Dot(V.Cross(u,v),normal)<0){p+=v;v=-v;}
            int i=Count;
            points.Add(p);points.Add(p+u);points.Add(p+u+v);points.Add(p+v);
            for(int j=0;j<4;j++)colors.Add(color);
            var q=new Vector2(p.x+p.z,p.y)*.45f;
            var du=Vector2.right*(u.magnitude*.45f);
            var dv=Vector2.up*(v.magnitude*.45f);
            uv.Add(q);uv.Add(q+du);uv.Add(q+du+dv);uv.Add(q+dv);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        public void Block(Color color,V centre,V u,V v,V w){
            var p=centre-.5f*(u+v+w);
            Face(color,p,u,v,-w);Face(color,p+w,u,v,w);
            Face(color,p,v,w,-u);Face(color,p+u,v,w,u);
            Face(color,p,w,u,-v);Face(color,p+v,w,u,v);
        }
        public void Rod(Color tint,V a,V b,float radius,int sides=8){
            V n=(b-a).normalized;
            V x=V.Cross(n,Mathf.Abs(n.y)>.9f?V.right:Up).normalized*radius;
            V y=V.Cross(n,x),prev=x;
            for(int i=1;i<=sides;i++){
                float angle=2*Mathf.PI*i/sides;
                V next=Mathf.Cos(angle)*x+Mathf.Sin(angle)*y;
                Face(tint,a+prev,next-prev,b-a,prev+next);
                prev=next;
            }
            // Flat hexagonal/square fastener ends are recessed into their
            // washers. Close both ends so the cylinders read in silhouette.
            foreach(bool end in new[]{false,true}){
                int first=Count;
                for(int i=0;i<sides;i++){
                    float a0=2*Mathf.PI*i/sides*(end?1:-1);
                    V radial=Mathf.Cos(a0)*x+Mathf.Sin(a0)*y;
                    points.Add((end?b:a)+radial);colors.Add(tint);
                    uv.Add(new Vector2(Mathf.Sin(a0),Mathf.Cos(a0))*radius);
                    if(i>=2){indices.Add(first);indices.Add(first+i-1);indices.Add(first+i);}
                }
            }
        }
        public void Bind(string name,Transform parent,Material mat){
            if(Count==0)return;
            var tr=new GameObject(name){layer=LayerMask.NameToLayer("Terrain")}.transform;
            tr.SetParent(parent,false);
            var matrix=tr.worldToLocalMatrix;
            for(int i=0;i<Count;i++)points[i]=matrix.MultiplyPoint3x4(points[i]);
            var mesh=new Mesh{name=name};
            if(Count>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh=PassazhContacts.Save(mesh);
            tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
    }

    // Find the narrow dimension of each actual mesh. The cast jambs on
    // the arcs of the main hall have different tessellation on both sides.
    sealed class Section {
        public readonly V o,u,n;
        public readonly float half,h,d;
        public readonly Batch batch;
        public Section(Batch batch,V bottom,V along,float width,float height,float depth){
            this.batch=batch;o=bottom;u=along;n=V.Cross(u,Up);half=width*.5f;h=height;d=depth*.5f;
        }
        public V P(float x,float y,float z)=>o+u*x+Up*y+n*z;
        public void B(Color c,float x,float y,float z,float w,float h,float depth){
            batch.Block(c,P(x,y,z),u*w,Up*h,n*depth);
        }
        public static Section Fit(MeshFilter f,Batch batch){
            var vertices=f.sharedMesh.vertices;
            var m=f.transform.localToWorldMatrix;
            V offset=V.zero;
            for(int i=0;i<vertices.Length;i++){
                vertices[i]=m.MultiplyPoint3x4(vertices[i]);offset+=vertices[i];
            }
            offset/=vertices.Length;
            float xx=0,zz=0,xz=0;
            for(int i=0;i<vertices.Length;i++){
                V a=vertices[i]-offset;
                vertices[i]=a;xx+=a.x*a.x;zz+=a.z*a.z;xz+=a.x*a.z;
            }
            float angle=.5f*Mathf.Atan2(2*xz,xx-zz);
            V Axis(float a)=>new V(Mathf.Cos(a),0,Mathf.Sin(a));
            Vector2 Extent(V axis){
                float min=float.MaxValue,max=float.MinValue;
                foreach(var v in vertices){float x=V.Dot(axis,v);min=Mathf.Min(x,min);max=Mathf.Max(x,max);}
                return new Vector2(min,max);
            }
            float Width(float a){
                var ext=Extent(V.Cross(Axis(a),Up));return ext.y-ext.x;
            }
            float l=angle-.12f,r=angle+.12f;
            for(int i=0;i<22;i++){
                float a=l+(r-l)/3,b=r-(r-l)/3;
                if(Width(a)>Width(b))l=a;else r=b;
            }
            V dir=Axis((l+r)*.5f),outward=V.Cross(dir,Up);
            var x1=Extent(dir);var z1=Extent(outward);var y1=Extent(Up);
            V c=offset+.5f*((x1.x+x1.y)*dir+(z1.x+z1.y)*outward)+y1.x*Up;
            return new Section(batch,c,dir,x1.y-x1.x,y1.y-y1.x,z1.y-z1.x);
        }
    }

    readonly Dictionary<Vector3Int,Batch> cells=new Dictionary<Vector3Int,Batch>();
    readonly Batch glazing=new Batch();
    readonly Dictionary<int,List<Door>> moving=new Dictionary<int,List<Door>>();
    readonly HashSet<int> fitted=new HashSet<int>();
    Transform yard;
    Material finish;
    int fixedCount,liveCount,entrances,shutters;
    Batch Cell(V p){
        var k=new Vector3Int(Mathf.FloorToInt(p.x/14),Mathf.FloorToInt((p.y+.6f)/4),Mathf.FloorToInt(p.z/14));
        if(!cells.TryGetValue(k,out Batch cell)){cell=new Batch();cells.Add(k,cell);}
        return cell;
    }

    static readonly Dictionary<int,V> entrancesAt=new Dictionary<int,V>{
        {48,V.forward},{49,V.left},{76,V.left},{78,V.back},{80,V.back},
        {83,V.forward},{84,V.forward},{85,V.left}
    };
    static int Outside(int id,Section a){
        if(entrancesAt.TryGetValue(id,out V facing))return V.Dot(a.n,facing)>0?1:-1;
        if(id==57||id==99||id==174)return V.Dot(a.n,new V(1,0,-1))>0?1:-1;
        if(id==100||id==173)return V.Dot(a.n,new V(-1,0,-1))>0?1:-1;
        if(id==74||id==200)return a.n.z>0?1:-1;
        if(id==75||id>=175)return a.n.z<0?1:-1;
        return 1;
    }

    void Casing(Section a,int id,bool external,bool industrial,bool passing){
        float width=a.half,head=a.h-.039f;
        int outside=Outside(id,a);
        bool tall=head>2.8f;
        Color profile=industrial?(id%4==0?Enamel:Iron):id%3==0?Pine:Mortar;
        float face=a.d+.002f;
        foreach(int s in new[]{-1,1}){
            float z=s*face;
            bool exposed=external&&s==outside;
            foreach(int k in new[]{-1,1}){
                // Shadow rebate, return strip, and an independent foot.
                a.B(Rubber,k*(width-.018f),head*.5f,z-.016f*s,.049f,head,.042f);
                a.B(profile,k*(width-.046f),head*.5f,z+.011f*s,.067f,head,.021f);
                a.B(Zinc,k*(width-.075f),head*.5f,z+.021f*s,.009f,head,.008f);
                float boot=tall?.48f:industrial?.285f:.144f;
                a.B(exposed?Oxide:Iron,k*(width-.05f),boot*.5f,z+.029f*s,.103f,boot,.012f);
                if(exposed||industrial){
                    foreach(float y in new[]{.065f,boot-.046f}){
                        var bolt=a.P(k*(width-.05f),y,z+.034f*s);
                        a.batch.Rod(Zinc,bolt,bolt+a.n*s*.008f,.009f,6);
                    }
                }
            }
            a.B(profile,0,head-.018f,z+.007f*s,width*2+.008f,.042f,.027f);
            a.B(Iron,0,head-.045f,z+.012f*s,width*2-.156f,.012f,.02f);
            if(exposed){
                // Concrete lintel, bent flashing, projecting drip and fixings.
                float hood=tall?.243f:industrial?.19f:.132f;
                a.B(Mortar,0,head+.135f,s*(face-.07f),2*width+.335f,.184f,.182f);
                a.B(profile,0,head+.06f,s*(face+hood*.5f),width*2+.226f,.025f,hood);
                a.B(Iron,0,head+.037f,s*(face+hood),width*2+.235f,.037f,.014f);
                for(int side=-1;side<=1;side+=2)
                    a.B(Oxide,side*(width+.063f),head+.035f,s*(face+.036f),.048f,.045f,.084f);
            }
        }
        // Flush metal plate with anti-slip ribs. Keep the centre of the
        // original sill and all original collision clearances intact.
        if(!tall){
            float lip=width-.113f;
            a.B(industrial?Iron:Bronze,0,.017f,0,2*lip,.007f,.199f);
            for(int j=-1;j<=1;j++)a.B(Zinc,0,.021f,j*.048f,2*lip,.003f,.006f);
        }
        if(passing){
            // Open cased passages have no latches or blind hinge plates.
            foreach(int side in new[]{-1,1})
                a.B(profile,side*(width-.106f),head*.49f,0,.012f,head*.98f,.214f);
        }
    }

    // The SDK pair of collision boxes remains authoritative. Never put
    // a physics surface, a trigger, or a duplicate handle over a moving door.
    void DressLeaf(Door door,int id,bool utility){
        var batch=new Batch();
        var panel=door.transform.Find("HighPoly").GetComponent<BoxCollider>();
        Transform tr=panel.transform;
        var width=tr.TransformVector(V.right*panel.size.x);
        var height=tr.TransformVector(Up*panel.size.y);
        var depth=tr.TransformVector(V.forward*panel.size.z);
        if(width.magnitude<depth.magnitude){var tmp=width;width=depth;depth=tmp;}
        V centre=tr.TransformPoint(panel.center)-height*.5f;
        V along=width.normalized;
        if(V.Dot(centre-door.transform.position,along)<0)along=-along;
        var a=new Section(batch,centre,along,width.magnitude,height.magnitude,depth.magnitude);
        if(a.h<1.6f||a.half<.26f||a.d>.13f)throw new InvalidOperationException("Bad leaf "+door.name+" "+panel.size);
        if(id<=174) {
            var handle=door.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f=>f.sharedMesh&&f.sharedMesh.name.EndsWith("|hinge"));
            if(handle&&handle.TryGetComponent<MeshRenderer>(out var rr)){
                // Place the backing plate on the actual lock, including
                // mirrored leaves and double doors spawned already open.
                V p=rr.bounds.center-a.o;
                float px=V.Dot(p,a.u),py=p.y;
                if(Mathf.Abs(px)<a.half-.02f)foreach(float s in new[]{-1f,1f}){
                    Color metal=utility?Zinc:Bronze;
                    a.B(metal,px,py-.024f,s*.047f,.115f,.254f,.011f);
                    a.B(Iron,px,py-.108f,s*.053f,.02f,.033f,.006f);
                    foreach(float y in new[]{py+.086f,py-.135f}){
                        var bolt=a.P(px,y,s*.052f);
                        batch.Rod(Iron,bolt,bolt+s*a.n*.005f,.005f,6);
                    }
                }
            }
        }
        Panel(a,id,utility,id>174);
        batch.Bind("Hardware "+door.name,door.transform,finish);
        liveCount++;
    }

    static void Panel(Section a,int id,bool utility,bool yardModel){
        float w=a.half,h=a.h;
        float skin=yardModel?a.d+.003f:Mathf.Max(.0425f,a.d);
        if(h>2.8f){
            // Wide swinging gates already have corrugations. Fit a locking
            // rod, carrier lugs, keeper and impact channel to the free edge.
            float bolt=w-.137f;
            int k=id==200?-1:1;
            float z=k*(skin+.036f);
            a.batch.Rod(Iron,a.P(bolt,.082f,z),a.P(bolt,h-.084f,z),.018f);
            foreach(float y in new[]{.245f,.954f,1.311f,h-.28f}){
                a.B(Oxide,bolt,y,k*skin,.136f,.09f,.022f);
                a.B(Zinc,bolt,y,z,.057f,.044f,.058f);
            }
            a.B(Iron,bolt-.162f,1.123f,z,.343f,.032f,.037f);
            a.B(Rubber,bolt-.303f,1.123f,z,.117f,.049f,.052f);
            foreach(int s in new[]{-1,1})
                a.B(Iron,0,.137f,s*skin,w*2-.037f,.177f,.015f);
            return;
        }
        foreach(int s in new[]{-1,1}){
            float z=s*skin;
            if(utility||id%3!=0){
                float boot=utility?.24f:.148f;
                a.B(utility?Iron:Bronze,0,boot*.5f+.026f,z,w*2-.055f,boot,.012f);
                if(utility){
                    a.B(Zinc,0,boot+.025f,z+s*.007f,w*2-.058f,.013f,.009f);
                    foreach(float px in new[]{-w+.052f,w-.052f}){
                        V head=a.P(px,boot,z+s*.006f);
                        a.batch.Rod(Zinc,head,head+s*.005f*a.n,.007f,6);
                    }
                }
            }
            if(!yardModel&&!utility){
                // Distinct two-panel shop and office leaves. Raised rails
                // sit within the existing stiles; knobs stay reachable.
                float inset=w-.132f;
                int count=id%2==0?2:3;
                float pitch=(h-.366f)/count;
                for(int j=0;j<count;j++){
                    float y=.235f+pitch*(j+.5f);
                    foreach(int edge in new[]{-1,1}){
                        a.B(Pine,inset*edge,y,z,.019f,pitch-.067f,.009f);
                        a.B(Pine,0,y+edge*(pitch-.086f)*.5f,z,inset*2-.019f,.019f,.009f);
                    }
                }
            }
        }
        // Knuckles lie on the hinge line, out of the interaction ray.
        foreach(float y in new[]{.198f,h-.247f}){
            a.batch.Rod(Iron,a.P(-w,y-.079f,0),a.P(-w,y+.079f,0),.021f);
            a.batch.Rod(Zinc,a.P(-w,y-.014f,0),a.P(-w,y+.014f,0),.024f);
        }
    }

    static void LorryBay(Section a,int id){
        int s=Outside(id,a);
        float w=a.half,y=a.h-.039f,z=a.d+.04f;
        foreach(float sign in new[]{-1f,1f}){
            float x=sign*(w+.022f);
            a.B(Iron,x,y*.5f,s*z,.105f,y,.074f);
            a.B(Oxide,x,.233f,s*(z+.05f),.131f,.434f,.026f);
            foreach(float b in new[]{.324f,1.45f,y-.328f}){
                a.B(Iron,x,b,s*(z+.027f),.177f,.176f,.063f);
                V shaft=a.P(x-sign*.058f,b-.119f,s*(z+.059f));
                a.batch.Rod(Zinc,shaft,shaft+Up*.238f,.031f);
                foreach(float h in new[]{b-.046f,b+.046f}){
                    V p=a.P(x+sign*.043f,h,s*(z+.058f));
                    a.batch.Rod(Zinc,p,p+s*a.n*.024f,.014f,6);
                }
            }
        }
        if(id==74){
            // Full raised shutter over the receiving throat. Its slats stay
            // above the opening; no beam crosses the route under the lintel.
            a.B(Iron,0,y+.275f,s*.249f,w*2+.23f,.428f,.397f);
            a.B(Zinc,0,y+.493f,s*.269f,w*2+.278f,.041f,.457f);
            for(int j=0;j<4;j++)a.B(Enamel,0,y+.121f+.081f*j,s*.453f,w*2+.072f,.075f,.024f);
            foreach(float sign in new[]{-1f,1f}){
                float x=(w+.095f)*sign;
                a.B(Oxide,x,y+.271f,s*.426f,.144f,.395f,.134f);
                V p=a.P(x,y+.272f,s*.488f);
                a.batch.Rod(Iron,p,p+s*a.n*.043f,.058f);
            }
        }
    }

    // Main entries have paired outward-opening steel doors retained against
    // floor stops. The collision belongs to the metal and glass separately.
    GameObject Body(Section a,string name,bool glass){
        var go=new GameObject(name){layer=LayerMask.NameToLayer("Terrain")};
        go.transform.SetParent(yard,false);
        go.transform.SetPositionAndRotation(a.o,Quaternion.LookRotation(a.n,Up));
        var b=go.AddComponent<BallisticCollider>();
        b._typeOfMaterial=glass?MaterialType.Glass:MaterialType.MetalThin;
        b.SurfaceSound=BaseBallistic.ESurfaceSound.MetalThin;
        return go;
    }
    void Entrance(Section frame,int id){
        int facing=Outside(id,frame);
        V outwards=facing*frame.n;
        float width=frame.half-.119f;
        bool factory=id==48||id==49;
        bool tower=id==76||id==78||id==80;
        Color paint=factory?Enamel:tower?new Color(.49f,.435f,.375f):new Color(.55f,.665f,.604f);
        foreach(int sign in new[]{-1,1}){
            float angle=(factory?(sign==1?47:35):tower?(sign==1?54:69):(sign==1?42:66))*Mathf.Deg2Rad;
            V along=Mathf.Cos(angle)*sign*frame.u+Mathf.Sin(angle)*outwards;
            V pivot=frame.P(sign*(width+.004f),.034f,facing*(frame.d+.056f));
            var a=new Section(frame.batch,pivot+along*(width*.5f),along,width,2.087f,.054f);
            float w=a.half,h=a.h;
            string label="Д"+id.ToString("000")+"."+sign;
            var metal=Body(a,label+" steel",false);
            void Bar(float x,float y,float sx,float sy){
                a.B(paint,x,y,0,sx,sy,.054f);
                var c=metal.AddComponent<BoxCollider>();c.center=new V(x,y,0);c.size=new V(sx,sy,.054f);
            }
            float apron=factory?.797f:tower?.352f:.465f;
            float clear=width-.144f;
            Bar(-w+.036f,h*.5f,.072f,h);
            Bar(w-.036f,h*.5f,.072f,h);
            Bar(0,h-.039f,clear,.078f);
            Bar(0,apron*.5f,clear,apron);
            Bar(0,1.005f,clear,.077f);
            int reverse=V.Dot(outwards,a.n)>0?1:-1;
            var glass=Body(a,label+" glazing",true);
            void Pane(float lo,float hi){
                float sy=hi-lo;
                V g=a.P(-clear*.5f,lo,0);
                glazing.Face(Color.white,g,clear*a.u,Up*sy,a.n);
                glazing.Face(Color.white,g,clear*a.u,Up*sy,-a.n);
                var c=glass.AddComponent<BoxCollider>();
                c.center=new V(0,(lo+hi)*.5f,0);c.size=new V(clear,sy,.008f);
                foreach(int j in new[]{-1,1}){
                    a.B(Rubber,j*(w-.078f),(hi+lo)*.5f,0,.012f,sy,.036f);
                    a.B(Rubber,0,j<0?lo+.006f:hi-.006f,0,clear-.024f,.012f,.036f);
                }
            }
            Pane(apron,.9665f);Pane(1.0435f,h-.078f);
            foreach(int s in new[]{-1,1}){
                a.B(Iron,0,apron*.5f,.029f*s,clear-.034f,apron-.055f,.009f);
                a.B(paint,0,apron*.5f,.035f*s,clear-.067f,apron-.085f,.006f);
                a.B(Zinc,0,.096f,.041f*s,clear-.055f,.122f,.007f);
                if(factory)for(int j=0;j<4;j++)
                    a.B(paint,0,.31f+.064f*j,.041f*s,clear*.63f,.033f,.009f);
                float x=w-.045f;
                a.B(Iron,x,1.008f,s*.031f,.062f,.406f,.012f);
                foreach(float y in new[]{.86f,1.15f}){
                    V p=a.P(x,y,s*.035f);
                    a.batch.Rod(Bronze,p,p+a.n*(s*.067f),.017f);
                }
                a.batch.Rod(factory?Zinc:Bronze,a.P(x,.85f,.102f*s),a.P(x,1.16f,.102f*s),.016f);
                a.B(Rubber,x*1.01f,.751f,s*.03f,.022f,.036f,.009f);
            }
            foreach(float y in new[]{.202f,1.137f,1.89f}){
                frame.B(Iron,sign*(width+.037f),y+.034f,facing*(frame.d+.031f),.091f,.098f,.064f);
                a.batch.Rod(Iron,pivot+Up*(y-.084f),pivot+Up*(y+.084f),.022f);
                a.batch.Rod(Zinc,pivot+Up*(y-.009f),pivot+Up*(y+.009f),.024f);
            }
            V foot=a.P(w-.103f,-.034f,.069f*reverse);
            a.batch.Rod(Iron,foot,foot+Up*.089f,.042f);
            a.batch.Rod(Rubber,foot+Up*.089f,foot+Up*.118f,.045f);
        }
        entrances++;
    }

    void Frame(MeshFilter f,int id,MeshFilter fixedLeaf){
        if(!fitted.Add(id))throw new InvalidOperationException("Duplicate opening "+id);
        var batch=Cell(f.GetComponent<MeshRenderer>().bounds.center);
        var a=Section.Fit(f,batch);
        if(a.h<2.1f||a.h>3.3f||a.d>.24f||a.half<.38f)
            throw new InvalidOperationException("Bad opening "+id+" "+a.o+" "+a.h+" "+a.d+" "+a.half);
        bool hasLeaf=moving.TryGetValue(id,out var leaves);
        bool pair=entrancesAt.ContainsKey(id);
        bool outer=pair||id==57||id==74||id==75||id==99||id==100||id==173||id==174||id==194||(id>=175&&hasLeaf);
        bool industrial=id<=42||id>=169||id==48||id==49||id==57||id==74||id==75||id==99||
            (id>=45&&id<=59)||(id>=107&&id<=117)||a.h>3;
        bool through=!hasLeaf&&!fixedLeaf&&!outer;
        Casing(a,id,outer,industrial,through);
        if(pair)Entrance(a,id);
        if(outer&&a.h>3&&id!=57&&id!=99){LorryBay(a,id);shutters++;}
        if(fixedLeaf){
            var panel=Section.Fit(fixedLeaf,batch);
            V jamb=a.o+Mathf.Sign(V.Dot(panel.o-a.o,a.u))*(a.half-.108f)*a.u;
            if(V.Dot(panel.u,id==24?V.right:panel.o-jamb)<0)panel=new Section(batch,panel.o,-panel.u,panel.half*2,panel.h,panel.d*2);
            Panel(panel,id,true,false);fixedCount++;
        }
        if(hasLeaf)foreach(var door in leaves)DressLeaf(door,id,industrial);
    }

    public static void Install(GameObject[] roots,Transform yard){
        var job=new PassazhOpenings{yard=yard};
        var all=roots.SelectMany(root=>root.GetComponentsInChildren<MeshFilter>(true))
            .Where(f=>f.sharedMesh&&f.sharedMesh.name.StartsWith("Д",StringComparison.Ordinal)).ToArray();
        var frames=all.Where(f=>f.sharedMesh.name.EndsWith("|door")).ToArray();
        int Number(MeshFilter f)=>int.Parse(f.sharedMesh.name.Substring(1,3));
        var fixedLeaves=all.Where(f=>f.sharedMesh.name.EndsWith("|mullion")).ToDictionary(Number);
        job.finish=frames.First(x=>Number(x)==48).GetComponent<MeshRenderer>().sharedMaterial;
        var glass=roots.SelectMany(root=>root.GetComponentsInChildren<MeshFilter>(true))
            .First(f=>f.sharedMesh&&f.sharedMesh.name.EndsWith("|stairglass")).GetComponent<MeshRenderer>().sharedMaterial;
        foreach(var d in roots.SelectMany(r=>r.GetComponentsInChildren<Door>(true)).Concat(yard.GetComponentsInChildren<Door>(true))){
            var match=Regex.Match(d.name,@"^(?:PZ|Passage Д|YardLeaf_)(\d+)");
            if(!match.Success)continue;
            int id=int.Parse(match.Groups[1].Value);
            if(!job.moving.TryGetValue(id,out var list)){list=new List<Door>();job.moving.Add(id,list);}
            list.Add(d);
        }
        foreach(var f in frames){
            int id=Number(f);
            // The former rooftop sheds have no walls. ClearOpenDeck retires
            // the old openings before we fit any trim or leaf hardware.
            if(id==170||id==171){
                if(f.gameObject.activeSelf)throw new InvalidOperationException("Live rooftop frame "+id);
                continue;
            }
            fixedLeaves.TryGetValue(id,out var leaf);
            job.Frame(f,id,leaf);
        }
        if(job.fitted.Count!=198||job.liveCount!=130||job.entrances!=8||job.fixedCount!=53||job.shutters!=6)
            throw new InvalidOperationException($"Opening census {job.fitted.Count} / {job.liveCount} / {job.entrances} / {job.fixedCount} / {job.shutters}");
        foreach(var kv in job.cells)kv.Value.Bind("Joinery "+kv.Key,yard,job.finish);
        job.glazing.Bind("Entrance panes",yard,glass);
        Debug.Log($"PASSAZH OPENINGS frames={job.fitted.Count} operating={job.liveCount} retained={job.fixedCount} pairs={job.entrances} industrial={job.shutters} batches={job.cells.Count}");
    }
}

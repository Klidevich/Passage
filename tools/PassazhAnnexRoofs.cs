using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using EFT.Ballistics;
using Surface = PassazhBoiler.Surface;
using V = UnityEngine.Vector3;

// Keep the concrete lids and their indoor faces. Roof membranes and flashings
// sit outside the shell. Only the raised roofs and major housings are solid.
internal static class PassazhAnnexRoofs
{
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    const float Deck=4.21f, High=6.52f;
    sealed class Works
    {
        readonly Surface felt=new Surface("annex_felt");
        readonly Surface tar=new Surface("annex_tar");
        readonly Surface iron=new Surface("annex_iron");
        readonly Surface sheet=new Surface("annex_sheet");
        readonly Surface zinc=new Surface("annex_zinc");
        readonly Surface oxide=new Surface("annex_oxide");
        readonly Surface paint=new Surface("annex_paint");

        static void Block(Surface face,V c,float w,float h,float d){
            face.Box(c-new V(w,h,d)*.5f,X*w,Y*h,Z*d);
        }

        // Surface.Quad omits the second triangle when its last point is
        // repeated. Wind the triangle first to keep its first face valid.
        static void Triangle(Surface face,V a,V b,V c,V normal){
            if(V.Dot(V.Cross(b-a,c-a),normal)<0)face.Quad(a,c,b,a,normal);
            else face.Quad(a,b,c,a,normal);
        }

        // Bitumen rolls. Keep seams clear of the flue opening by splitting
        // just the area of deck occupied by the original square apron.
        void Mat(float a,float b,float z0,float z1,float y,int seed){
            int count=Mathf.CeilToInt((b-a)/1.01f);
            float step=(b-a)/count;
            for(int i=0;i<count;i++){
                float x=a+i*step;
                void Strip(float l,float r){
                    V o=new V(x,y+.017f,l), u=step*X,v=Z*(r-l);
                    felt.Quad(o,o+v,o+v+u,o+u,Y);
                    if(i>0)tar.Box(o+.002f*Y,.037f*X,.008f*Y,v);
                    float overlap=l+1.2f+((seed+13*i)%17)*.37f;
                    if(overlap<r-.15f)tar.Box(o+Y*.003f+X*.04f+(overlap-l)*Z,u-X*.04f,.007f*Y,Z*.045f);
                    if((i+seed)%7==1 && r-l>6){
                        var t=o+X*.051f+Z*(.56f+(i*19+seed)%8*.45f);
                        tar.Box(t+Y*.016f,X*(step-.105f),Y*.012f,Z*1.35f);
                    }
                }
                if(y==High && x+step>-58.83f && x<-55.17f){
                    // Clip the narrow shoulders too; do not span the chimney.
                    Strip(z0,60.77f);
                    Strip(64.43f,z1);
                    void Shoulder(float left,float right){
                        V o=new V(left,y+.017f,60.77f),u=(right-left)*X,v=Z*3.66f;
                        felt.Quad(o,o+v,o+v+u,o+u,Y);
                    }
                    if(x< -58.83f)Shoulder(x,-58.83f);
                    if(x+step> -55.17f)Shoulder(-55.17f,x+step);
                }else Strip(z0,z1);
            }
        }

        void Parapet(float a,float b,float z0,float z1,float rise){
            Mat(a,b,z0,z1,Deck,(int)a);
            float h=Deck+rise;
            foreach(float x in new[]{a,b}){
                Block(iron,new V(x,Deck+rise*.5f,(z0+z1)*.5f),.146f,rise,z1-z0+.16f);
                Block(zinc,new V(x,h+.022f,(z0+z1)*.5f),.248f,.044f,z1-z0+.218f);
            }
            foreach(float z in new[]{z0,z1}){
                Block(iron,new V((a+b)*.5f,Deck+rise*.5f,z),b-a-.146f,rise,.162f);
                Block(zinc,new V((a+b)*.5f,h+.022f,z),b-a-.248f,.044f,.218f);
            }
        }

        // Low-pitch standing ribs, joined end to end along the fall. Each
        // strip is a single skin with folded edges, not a row of solid rods.
        void Pitch(float left,float right,float eave,float ridge,float low,float high,Surface finish){
            float sign=Mathf.Sign(ridge-eave);
            V start=new V(left,low,eave),slope=new V(0,high-low,ridge-eave);
            V up=V.Cross(slope,X).normalized*sign;
            int n=Mathf.CeilToInt((right-left)/.29f);
            float step=(right-left)/n;
            for(int i=0;i<n;i++){
                var a=start+X*(step*i);
                var b=a+X*(step*.68f);
                var c=b+X*(step*.08f)+Y*.042f;
                var d=c+X*(step*.16f);
                var e=start+X*(step*(i+1));
                var field=(i/4%8==4?sheet:finish);
                field.Quad(a,b,b+slope,a+slope,up);
                field.Quad(b,c,c+slope,b+slope,up);
                field.Quad(c,d,d+slope,c+slope,up);
                field.Quad(d,e,e+slope,d+slope,up);
                if((i*5)%11==2){
                    V t=a+.022f*X+.006f*Y;
                    // Tapered oxide streak along the bottom of the trough.
                    Triangle(oxide,t,t+.078f*X,t+slope*(.058f+.04f*(i%6)),up);
                }
            }
            foreach(float x in new[]{left,right}){
                V a=new V(x,low,eave);
                V p=new V(x,Deck-.02f,ridge);
                iron.Quad(new V(x,Deck-.02f,eave),a,a+slope,p,x==left?-X:X);
                zinc.Beam(a+Y*.015f,a+slope+Y*.015f,.074f,.131f);
            }
            var back=start+X*(right-left);
            iron.Quad(new V(left,Deck-.02f,eave),start,back,new V(right,Deck-.02f,eave),-Z*sign);
            zinc.Beam(start,back,.074f,.148f);
        }

        void Gutter(float a,float b,float z,float y,float side){
            V foot=new V(a,y,z+side*.071f),span=X*(b-a);
            iron.Box(foot-Z*.083f,span,Y*.027f,Z*.166f);
            foreach(float d in new[]{-.086f,.086f})zinc.Box(foot+Z*d,span,Y*.118f,Z*.011f);
            for(float x=.63f;x<b-a;x+=1.36f)
                oxide.Beam(foot+X*x-Y*.012f-Z*(side*.33f),foot+X*x-Y*.012f+Z*(side*.107f),.046f,.036f);
        }

        // Sheet-metal weather hood with an open louvred belt. The roof under
        // this passive exhaust is kept closed, preserving the indoor volumes.
        void Lantern(float x,float z,float deck,float width,float depth,float rise){
            V c=new V(x,deck,z);
            Block(tar,c+Y*.053f,width+.58f,.068f,depth+.53f);
            Block(iron,c+Y*.171f,width+.17f,.183f,depth+.18f);
            Block(iron,c+Y*(.257f+rise*.5f),width,rise,depth);
            foreach(float side in new[]{-1f,1f}){
                var edge=c+Z*(side*(depth*.5f+.026f));
                var cap=c+X*(side*(width*.5f+.025f));
                int blades=Mathf.CeilToInt(rise/.15f);
                for(int i=0;i<blades;i++){
                    var dy=Y*(.262f+rise*(i+.33f)/blades);
                    var lean=Y*.084f-Z*(side*.084f);
                    var o=edge+dy-X*(width*.5f)+Z*(side*.08f);
                    zinc.Quad(o,o+width*X,o+width*X+lean,o+lean,Z*side);
                    Block(tar,cap+dy,.094f,.055f,depth);
                }
                foreach(float d in new[]{-1f,1f})
                    Block(oxide,edge+X*(d*(width*.5f+.018f))+Y*(.25f+rise*.5f),.092f,rise+.155f,.172f);
                int bays=Mathf.CeilToInt(width/1.26f);
                for(int i=1;i<bays;i++)Block(iron,edge+X*(width*(i/(float)bays-.5f))+Y*(.25f+rise*.5f),.074f,rise+.124f,.185f);
                V start=c+Y*(.24f+rise)+Z*(side*(depth*.5f+.24f))-X*(width*.5f+.24f);
                var slope=Y*.20f-Z*(side*(depth*.5f+.24f));
                sheet.Box(start,X*(width+.48f),Y*.056f,slope);
                for(int i=0;i<=bays;i++){
                    var a=start+Y*.065f+X*(.05f+(width+.38f)*i/bays);
                    zinc.Beam(a,a+slope,.022f,.023f);
                }
            }
            Block(zinc,c+Y*(rise+.488f),width+.51f,.065f,.115f);
        }

        // Vent shaft, skirt and removable rain cone connected by four stays.
        void Vent(float x,float z,float deck,float radius,float height){
            V c=new V(x,deck,z),p=c+Y*height;
            Block(tar,c+Y*.067f,radius*3.2f,.115f,radius*3.2f);
            Block(iron,c+Y*.214f,radius*2.35f,.2f,radius*2.35f);
            sheet.Pipe(c+Y*.29f,p,radius);
            for(int i=0;i<2;i++){
                var a=i==0?c+Y*.373f:p-.076f*Y;
                oxide.Pipe(a,a+Y*.063f,radius+.023f);
            }
            for(int i=0;i<4;i++){
                var s=p+(i%2==0?Z:X)*(i<2?radius:-radius);
                iron.Beam(s-Y*.14f,s+Y*.294f,.042f,.042f);
            }
            V cone=p+Y*.21f;
            V Point(int i)=>cone+radius*1.51f*(X*Mathf.Cos(i*Mathf.PI/8)+Z*Mathf.Sin(i*Mathf.PI/8));
            for(int i=0;i<16;i++){
                var a=Point(i);var b=Point(i+1);
                Triangle(zinc,a,b,cone+Y*(radius*.84f),Y);
                iron.Quad(a,b,b-Y*.042f,a-Y*.042f,a-cone);
                Triangle(tar,p,p+(a-cone)/1.51f,p+(b-cone)/1.51f,Y);
            }
        }

        void Boiler(){
            Mat(-64.89f,-53.11f,50.11f,65.89f,High,3);
            Mat(-52.9f,-41.11f,50.11f,65.89f,Deck,11);
            Lantern(-59,54.46f,High,6.83f,1.94f,1.01f);
            Vent(-62.71f,61.93f,High,.43f,1.29f);
            Vent(-44.1f,54.6f,Deck,.25f,.89f);
            Vent(-45.15f,54.6f,Deck,.25f,1.04f);
            // Galvanised service ladder from the low wing to the higher
            // boiler house parapet. No ladder dropping to the street.
            foreach(float z in new[]{58.6f,59.22f}){
                iron.Pipe(new V(-52.59f,Deck,z),new V(-52.59f,7.53f,z),.035f,8);
                iron.Pipe(new V(-52.59f,7.53f,z),new V(-53.45f,7.53f,z),.035f,8);
                iron.Pipe(new V(-53.45f,7.53f,z),new V(-53.45f,High,z),.035f,8);
                foreach(float h in new[]{4.64f,6.14f})oxide.Beam(new V(-53,h,z),new V(-52.59f,h,z),.05f,.04f);
            }
            for(int i=1;i<=8;i++)zinc.Pipe(new V(-52.59f,Deck+i*.296f,58.6f),new V(-52.59f,Deck+i*.296f,59.22f),.021f,8);
            for(int i=0;i<7;i++)Block(iron,new V(-51.27f+i*.73f,Deck+.073f,58.91f),.672f,.065f,1.127f);
        }

        // Exhaust trunk above washing and ironing. The existing tall stack
        // at (6.25, 57.55) retains its own riser and a separate flashing.
        void Laundry(){
            Parapet(5,28,51,66,.23f);
            Block(tar,new V(6.25f,Deck+.091f,57.55f),1.69f,.139f,1.46f);
            Block(iron,new V(6.25f,Deck+.223f,57.55f),1.39f,.154f,1.21f);
            const float top=5.13f, z=56.21f;
            foreach(float x in new[]{9.48f,13.07f,16.58f,19.94f}){
                Block(tar,new V(x,Deck+.086f,z),.41f,.137f,1.39f);
                foreach(float d in new[]{-.53f,.53f})
                    Block(oxide,new V(x,4.52f,z+d),.089f,.39f,.077f);
                Block(iron,new V(x,4.743f,z),.14f,.094f,1.21f);
            }
            Block(zinc,new V(14.68f,top,z),12.28f,.68f,.89f);
            for(int i=0;i<=10;i++)Block(iron,new V(8.612f+i*1.21f,top,z),.044f,.731f,.956f);
            foreach(float x in new[]{8.985f,15.872f,20.375f}){
                Block(tar,new V(x,Deck+.115f,z),1.27f,.182f,1.33f);
                Block(sheet,new V(x,4.595f,z),.88f,.407f,.868f);
            }
            // Turn north into the return fan housing on the dry side.
            Block(sheet,new V(20.37f,top,58.43f),.89f,.68f,3.555f);
            foreach(float at in new[]{56.72f,57.91f,59.19f})Block(iron,new V(20.37f,top,at),.942f,.752f,.048f);
            Block(tar,new V(20.37f,Deck+.103f,61.56f),2.95f,.177f,3.53f);
            Block(paint,new V(20.37f,5.064f,61.56f),2.44f,1.38f,3.07f);
            Block(iron,new V(20.37f,5.791f,61.56f),2.64f,.098f,3.21f);
            for(int i=0;i<8;i++)Block(zinc,new V(21.607f,4.727f+i*.11f,61.57f),.082f,.048f,2.117f);
            Vent(20.4f,61.61f,5.84f,.586f,.91f);
            Vent(25.71f,61.2f,Deck,.264f,.931f);
            Lantern(11.45f,62.12f,Deck,4.28f,1.13f,.61f);
        }

        void Sheds(){
            // Simple pitched replacement over the recycling hall. The old
            // projecting canopy below the eaves stays independent.
            Pitch(-32.27f,-8.73f,54.72f,60.5f,4.395f,5.79f,paint);
            Pitch(-32.27f,-8.73f,66.28f,60.5f,4.395f,5.79f,paint);
            Block(zinc,new V(-20.5f,5.814f,60.5f),23.67f,.102f,.362f);
            foreach(float sign in new[]{-1f,1f})
                Gutter(-32.29f,-8.71f,60.5f+sign*5.78f,4.211f,sign);
            foreach(float x in new[]{-32.29f,-8.71f}){
                Block(iron,new V(x,4.893f,60.5f),.113f,.63f,1.235f);
                for(int i=0;i<5;i++)Block(zinc,new V(x,4.671f+i*.108f,60.5f),.166f,.041f,1.16f);
            }

            // Gatehouse and tyre shop have single slopes draining away from
            // the vehicle doors. Edge flashings close the uphill faces.
            void Lean(float a,float b,float z0,float z1,float high,Surface finish){
                Pitch(a,b,z0,z1,4.34f,high,finish);
                Block(iron,new V((a+b)*.5f,(Deck+high)*.5f,z1+.046f*Mathf.Sign(z0-z1)),b-a-.025f,high-Deck+.032f,.092f);
                Block(zinc,new V((a+b)*.5f,high+.022f,z1),b-a+.056f,.091f,.213f);
                Gutter(a,b,z0,4.163f,Mathf.Sign(z0-z1));
            }
            Lean(-71.32f,-66.68f,53.27f,46.6f,4.981f,paint);
            Lean(42.79f,63.21f,22.69f,36.29f,5.43f,sheet);
            foreach(float x in new[]{47.39f,59.25f}){
                Block(iron,new V(x,5.20f,32.14f),1.21f,.31f,1.29f);
                Vent(x,32.14f,5.35f,.348f,.826f);
            }
        }

        void Garages(){
            Parapet(36,64,51,66,.264f);
            // Align with the existing four rainwater heads on the facade.
            foreach(float x in new[]{36.626f,43.782f,54.311f,63.55f}){
                Block(zinc,new V(x,4.174f,50.811f),.18f,.59f,.147f);
                Block(iron,new V(x,4.4f,50.847f),.265f,.152f,.257f);
            }
            Lantern(40.61f,58.71f,Deck,5.71f,2.81f,.94f);
            Lantern(57.59f,58.71f,Deck,7.66f,2.81f,.94f);
            Vent(48.85f,53.57f,Deck,.239f,1.014f);
            Vent(55.14f,63.8f,Deck,.376f,1.246f);
            // A re-felted strip and a pair of flanged cleanouts.
            Block(tar,new V(50.02f,Deck+.073f,60.38f),1.012f,.026f,9.43f);
            foreach(float z in new[]{57.67f,63.61f}){
                Block(iron,new V(50,Deck+.164f,z),.802f,.167f,.73f);
                Block(sheet,new V(50,Deck+.265f,z),.867f,.074f,.812f);
            }
        }

        public void Build(Transform yard,BallisticCollider metal){
            Boiler();
            Laundry();
            Sheds();
            Garages();
            foreach(var s in new[]{felt,tar,iron,sheet,zinc,oxide,paint})
                s.Save(yard,metal,s==sheet||s==paint||s==iron);
        }
    }

    public static void Install(Scene scene,Transform yard){
        var metal=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
            .First(f=>f.sharedMesh&&f.sharedMesh.name=="Д196|a:16|door").GetComponent<BallisticCollider>();
        new Works().Build(yard,metal);
        Debug.Log("PASSAZH ANNEX roofs=6 surfaces=7 boiler storage wash workshops tyre gatehouse");
    }
}

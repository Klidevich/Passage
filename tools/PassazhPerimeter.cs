using EFT.Ballistics;
using UnityEngine;
using V = UnityEngine.Vector3;
using Surface = PassazhBoiler.Surface;

internal sealed partial class PassazhStreet
{
    // Corrugated screens facing the park and the main road. The masonry
    // compound north of West Square has its own wall and end pier.
    static void Perimeter(Transform yard,BallisticCollider concrete,BallisticCollider metal){
        var plinth=new Surface("perimeter_sill");
        var posts=new Surface("perimeter_frame");
        var west=new Surface("perimeter_west");
        var south=new Surface("perimeter_south");
        var patch=new Surface("perimeter_patch");
        const float baseY=.305f,head=2.58f,halfPost=.06f;

        void Run(V start,V end,Surface stock,int seed,bool shared=false){
            V delta=end-start,along=delta.normalized,inside=V.Cross(along,Y);
            int count=Mathf.RoundToInt(delta.magnitude/2.63f);
            float pitch=delta.magnitude/count;
            void Box(Surface s,float x,float y,float off,float width,float height,float depth){
                V origin=start+along*x+Y*y+inside*(off-depth*.5f);
                s.Box(origin,along*width,Y*height,inside*depth);
            }
            // Capped square steel posts stand on the wider foundation
            // blocks. There is only one post at either right-angle return.
            for(int i=shared?1:0;i<=count;i++){
                float x=pitch*i;
                Box(plinth,x-.093f,0,0,.186f,baseY,.186f);
                Box(posts,x-halfPost,baseY,0,.12f,head-baseY+.091f,.12f);
                Box(posts,x-.071f,head+.091f,0,.142f,.028f,.142f);
            }
            for(int i=0;i<count;i++){
                float x=pitch*i;
                float edge=x+.095f,span=pitch-.19f;
                V foot=start+along*edge;
                // Cast panels, 2 mm joints and two bevels at the top.
                V[] rim={
                    foot-inside*.093f,foot-inside*.093f+Y*.283f,
                    foot-inside*.073f+Y*baseY,foot+inside*.073f+Y*baseY,
                    foot+inside*.093f+Y*.283f,foot+inside*.093f
                };
                V length=along*span;
                for(int j=0;j<5;j++){
                    V a=rim[j],b=rim[j+1];
                    plinth.Quad(a,b,b+length,a+length,(j>1?inside:-inside)+(j==0||j==4?V.zero:Y));
                }
                foreach(int side in new[]{-1,1}){
                    V shift=side>0?length:V.zero;
                    plinth.Quad(rim[0]+shift,rim[1]+shift,rim[4]+shift,rim[5]+shift,along*side);
                    plinth.Quad(rim[1]+shift,rim[2]+shift,rim[3]+shift,rim[4]+shift,along*side);
                }
                float a0=x+halfPost,w=pitch-2*halfPost;
                // A folded coping protects the exposed sheet ends. Two
                // horizontal rails and their brackets face the enclosed yard.
                Box(posts,a0,head,0,w,.064f,.113f);
                foreach(int side in new[]{-1,1})
                    Box(posts,a0,head-.034f,side*.052f,w,.034f,.009f);
                foreach(float h in new[]{.637f,2.104f}){
                    Box(posts,a0,h,.042f,w,.061f,.042f);
                    foreach(float p in new[]{a0+.015f,a0+w-.078f})
                        Box(posts,p,h-.014f,.069f,.063f,.09f,.012f);
                }
                // The two visible sides are also the actual ballistic and
                // movement faces. Keep a little thickness between the skins.
                int folds=Mathf.RoundToInt(w/.137f);
                float rib=w/folds;
                int repair=(i*13+seed)%17;
                for(int j=0;j<folds;j++){
                    Surface sheet=repair==2 || repair==9 && j<7 ? patch : stock;
                    V Point(float u,float d)=>start+along*(a0+rib*(j+u))+inside*d+Y*baseY;
                    V left=Point(0,-.015f),rise=Point(.43f,-.015f);
                    V crest=Point(.59f,.018f),fall=Point(.84f,.018f),right=Point(1,-.015f);
                    void Fold(V a,V b){
                        V lip=Y*(head-baseY);
                        sheet.Quad(a,b,b+lip,a+lip,-inside);
                        V skin=inside*.003f;
                        sheet.Quad(a+skin,b+skin,b+skin+lip,a+skin+lip,inside);
                    }
                    Fold(left,rise);Fold(rise,crest);Fold(crest,fall);Fold(fall,right);
                }
            }
        }

        // The west extraction extends only to x=-71. Keep the two zebra
        // openings and the complete 18..28 m vehicle approach unobstructed.
        // At z=-62.02 the bins and crossing poles stay on the street side.
        const float road=-62.02f;
        var sw=new V(-73,0,road);
        var se=new V(65,0,road);
        Run(new V(-73,0,4.752f),sw,west,5);
        Run(sw,new V(-63.47f,0,road),south,4,true);
        Run(new V(-57.55f,0,road),new V(13.71f,0,road),south,7);
        Run(new V(28.32f,0,road),se,south,3);
        Run(se,new V(65,0,-56.61f),south,8,true);
        plinth.Save(yard,concrete,true);
        posts.Save(yard,metal,true);
        foreach(var sheet in new[]{west,south,patch}){
            sheet.Save(yard,metal,true);
            var contact=yard.Find("Plant_"+sheet.Name).GetComponent<BallisticCollider>();
            contact._typeOfMaterial=MaterialType.MetalThin;
            contact.SurfaceSound=BaseBallistic.ESurfaceSound.MetalThin;
        }
        Debug.Log("PASSAZH PERIMETER sheet runs=5 concrete toe, two zebra openings and parking entrance");
    }
}

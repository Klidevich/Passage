using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Surface=PassazhBoiler.Surface;

// Keep clusters separate for frustum culling. All fittings are decorative,
// using the existing yard finishes and wall colliders behind them.
internal sealed class PassazhUtilities
{
    static readonly V Up=V.up;
    static readonly V Centre=new V(-15,0,5);
    readonly Transform root;
    readonly Dictionary<string,Surface> skins=new Dictionary<string,Surface>();

    PassazhUtilities(Transform parent,string label){
        root=new GameObject(label).transform;
        root.SetParent(parent,false);
    }
    Surface Skin(string key){
        if(!skins.TryGetValue(key,out var s))skins.Add(key,s=new Surface(key));
        return s;
    }
    void Save(){foreach(var s in skins.Values)s.Save(root,null,false);}
    static V Normal(float deg){
        float a=deg*Mathf.Deg2Rad;
        return new V(Mathf.Cos(a),0,-Mathf.Sin(a));
    }
    void Plate(string key,V c,V n,float w,float h,float depth){
        V x=V.Cross(Up,n)*w,y=Up*h,z=n*depth;
        Skin(key).Box(c-(x+y+z)*.5f,x,y,z);
    }
    // Both sides of a bend share one mitred ellipse so a low camera
    // cannot see daylight through the outside corner of an elbow.
    static void Spout(Surface pipe,V n,params V[] route){
        V side=V.Cross(Up,n);
        V Point(int i,int j){
            V here=route[i];
            V before=i>0?(here-route[i-1]).normalized:Up;
            V after=i+1<route.Length?(route[i+1]-here).normalized:before;
            if(i==0)before=after;
            V bisector=(before+after).normalized;
            V radial=V.Cross(side,bisector)/V.Dot(before,bisector);
            float t=j*Mathf.PI/8;
            return here+.074f*(side*Mathf.Cos(t)+radial*Mathf.Sin(t));
        }
        for(int i=1;i<route.Length;i++)
            for(int j=0;j<16;j++){
                V a=Point(i-1,j),b=Point(i-1,j+1);
                pipe.Quad(a,b,Point(i,j+1),Point(i,j),((a+b)*.5f-route[i-1]).normalized);
            }
    }
    void Drain(V wall,V n,float gutter=0,float offset=0){
        bool tall=gutter==0;
        float standoff=tall?.19f:.221f;
        V foot=wall+n*standoff;
        V P(float h)=>foot+Up*h;
        var pipe=Skin("roof_flashing");
        var iron=Skin("shop_iron");
        V mouth=P(.17f)+n*.24f, bend=P(.41f);
        iron.Pipe(mouth,mouth+(bend-mouth)*.32f,.069f);
        iron.Pipe(bend+Up*.04f,bend+Up*.075f,.081f);
        if(tall){
            // Parapet scupper, collector box and stepped rolled lip.
            Spout(pipe,n,mouth,bend,P(8.51f));
            Plate("shop_iron",wall+Up*8.62f+n*.05f,n,.45f,.40f,.11f);
            Plate("roof_flashing",P(8.60f),n,.36f,.25f,.31f);
            Plate("shop_iron",P(8.725f),n,.39f,.033f,.34f);
            Plate("roof_frame",P(8.47f),n,.24f,.045f,.22f);
        }else{
            V socket=wall+n*offset+Up*gutter;
            Spout(pipe,n,mouth,bend,P(gutter-.31f),socket-Up*.10f,socket);
            iron.Pipe(socket-Up*.06f,socket,.082f);
        }
        foreach(float h in new[]{.65f,2.52f,3.75f,5.75f,7.99f}){
            if(!tall&&h>gutter-.38f)break;
            Plate("shop_iron",wall+n*.015f+Up*h,n,.108f,.136f,.04f);
            iron.Pipe(wall+Up*h,P(h),.022f,8);
            iron.Pipe(P(h-.024f),P(h+.024f),.082f);
            Plate("shop_iron",P(h)+n*.081f,n,.028f,.05f,.034f);
            pipe.Pipe(P(h+.075f),P(h+.115f),.078f);
        }
    }
    void Bundle(float start,float end){
        int count=Mathf.CeilToInt((end-start)/1.9f);
        for(int i=0;i<=count;i++){
            float a=Mathf.Lerp(start,end,(float)i/count);
            V n=Normal(a),basePoint=Centre+n*42+Up*3.43f;
            if(i==0||i==count){
                Plate("roof_frame",basePoint+n*.062f,n,.26f,.24f,.134f);
                Plate("shop_iron",basePoint+n*.133f,n,.278f,.258f,.02f);
            }else{
                Plate("roof_frame",basePoint+n*.032f,n,.034f,.19f,.075f);
                Plate("shop_iron",basePoint+n*.076f,n,.034f,.156f,.029f);
            }
            if(i==count)break;
            for(int j=-1;j<=1;j++){
                V from=basePoint+n*.066f+Up*(j*.041f);
                for(int s=1;s<=4;s++){
                    float t=s*.25f;
                    V to=Centre+Normal(Mathf.Lerp(start,end,(i+t)/count))*42.066f+
                         Up*(3.43f+j*.041f-(.028f-.008f*j)*4*t*(1-t));
                    Skin("shop_hose").Pipe(from,to,j==0?.015f:.011f,7);
                    from=to;
                }
            }
        }
    }
    void Grille(float x){
        // Laundry south windows. Clear the stone sill and leave fanlight open.
        V c=new V(x,2.19f,50.866f);
        var iron=Skin("shop_iron");
        for(int i=-4;i<=4;i++){
            V p=c+V.right*(i*.145f);
            iron.Pipe(p-Up*.71f,p+Up*.71f,.010f,8);
        }
        foreach(float sign in new[]{-1f,1f}){
            V rail=c+Up*(sign*.69f);
            Plate("shop_iron",rail,V.back,1.43f,.045f,.032f);
            foreach(float side in new[]{-1f,1f}){
                V lug=rail+V.right*(side*.69f);
                Plate("roof_frame",lug+V.forward*.070f,V.back,.041f,.043f,.15f);
                Plate("shop_iron",lug+V.forward*.12f,V.back,.092f,.135f,.04f);
            }
        }
    }
    public static void Install(Transform parent){
        void Wing(string name,float[] angles,float a=0,float b=0){
            var group=new PassazhUtilities(parent,name);
            foreach(float angle in angles){
                V n=Normal(angle);
                group.Drain(Centre+42*n,n);
            }
            if(b>a)group.Bundle(a,b);
            group.Save();
        }
        Wing("East parapet",new[]{6f,21f,41f},7.5f,20.35f);
        Wing("South parapet",new[]{98.7f,131.2f});
        Wing("West parapet",new[]{156f,166f},154.25f,165.35f);
        var store=new PassazhUtilities(parent,"Warehouse north outlets");
        foreach(float x in new[]{-31.57f,-9.41f})store.Drain(new V(x,0,66),V.forward,4.211f,.351f);
        store.Save();
        var tyre=new PassazhUtilities(parent,"Tyre shop rear outlets");
        foreach(float x in new[]{43.56f,62.43f})tyre.Drain(new V(x,0,23),V.back,4.163f,.381f);
        tyre.Save();
        var laundry=new PassazhUtilities(parent,"Laundry grilles");
        laundry.Grille(22.92f);
        laundry.Grille(27.07f);
        laundry.Save();
    }
}

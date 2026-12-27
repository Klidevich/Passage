using System;
using System.Collections.Generic;
using System.Linq;
using EFT.Ballistics;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;
using Surface = PassazhBoiler.Surface;

// The 0.19 supplemental rigs are siblings of the map root, not meshes
// replaced by the scene links. Keep the actual tables, tools and stock.
internal sealed class PassazhEquipment
{
    const string Steel="shop_iron", Nickel="shop_zinc", Black="shop_hose", Green="shop_green",
                 Red="shop_red", Ivory="market_ivory", Blue="tyre_blue", Trim="market_fixings";
    readonly Dictionary<string,Surface> skins=new Dictionary<string,Surface>();
    readonly Transform root;
    readonly V origin,x,z;
    static readonly V Y=V.up;
    PassazhEquipment(Transform parent,string name,V centre,V normal){
        root=new GameObject(name).transform;
        root.SetParent(parent,false);
        origin=centre;z=normal;x=V.Cross(Y,z);
    }
    V P(float u,float h,float d)=>origin+u*x+h*Y+d*z;
    Surface Skin(string key){
        if(!skins.TryGetValue(key,out var surface))skins.Add(key,surface=new Surface(key));
        return surface;
    }
    void Box(string key,float u,float h,float d,float w,float height,float depth,bool solid=false){
        var centre=P(u,h,d);
        Skin(key).Box(centre-(w*x+height*Y+depth*z)*.5f,w*x,height*Y,depth*z);
        if(!solid)return;
        var obj=new GameObject("Equipment contact"){layer=LayerMask.NameToLayer("Terrain")};
        obj.transform.SetParent(root,false);
        obj.transform.SetPositionAndRotation(centre,Quaternion.LookRotation(z));
        obj.AddComponent<BoxCollider>().size=new V(w,height,depth);
        var hit=obj.AddComponent<BallisticCollider>();
        hit._typeOfMaterial=MaterialType.MetalThin;
        hit.SurfaceSound=BaseBallistic.ESurfaceSound.MetalThin;
    }
    void Bar(string key,V a,V b,float w,float h)=>Skin(key).Beam(a,b,w,h);
    void Rod(string key,V a,V b,float r,int n=12){
        var m=Skin(key);
        m.Pipe(a,b,r,n);
        var normal=(b-a).normalized;
        var side=V.Cross(normal,Mathf.Abs(normal.y)>.95f?V.right:Y).normalized;
        var end=V.Cross(normal,side);
        V At(int i)=>r*(Mathf.Sin(Mathf.PI*2*i/n)*side+Mathf.Cos(Mathf.PI*2*i/n)*end);
        for(int i=1;i<n-1;i++){
            m.Quad(a+At(0),a+At(i),a+At(i+1),a+At(0),-normal);
            m.Quad(b+At(0),b+At(i),b+At(i+1),b+At(0),normal);
        }
    }
    void Save(){foreach(var m in skins.Values)m.Save(root,null,false);}

    // Two different window bays. The original side entrances remain open.
    void Booth(float w,float d,bool kiosk){
        string coat=kiosk?Blue:Green;
        float a=w*.5f,b=d*.5f;
        Box(Steel,0,.065f,-b,w,.13f,.073f);
        Box(coat,0,1.08f,-b,w,2.16f,.042f,true);
        Box(coat,0,.5f,b,w,1,.05f,true);
        Box(coat,0,2.032f,b,w,.25f,.052f,true);
        Box(Nickel,0,1.025f,b+.043f,w+.084f,.05f,.24f,true);
        Box(Trim,0,.987f,b+.143f,w+.06f,.034f,.028f);
        for(int i=0;i<2;i++){
            float s=i==0?-1:1;
            foreach(float f in new[]{b,-b}){
                Box(Steel,s*a,1.1f,f,.064f,2.2f,.068f,true);
                Box(Nickel,s*a,.12f,f,.083f,.24f,.081f);
            }
            Box(Trim,s*a,2.1f,0,.072f,.156f,d);
            Bar(Steel,P(s*a,1.806f,-b),P(s*a,2.077f,-b+.29f),.04f,.04f);
            Box(Steel,s*.308f*w,1.477f,b,.031f,.864f,.036f);
            Bar(Trim,P(s*.35f*w,.817f,b+.015f),P(s*.35f*w,.999f,b+.159f),.024f,.024f);
        }
        // Folded ribbed cladding with rivets in two courses.
        int panels=Mathf.CeilToInt(w/.158f);
        for(int i=1;i<panels;i++){
            float u=w*i/panels-a;
            Box(coat,u,.509f,b+.029f,.026f,.95f,.016f);
            Box(coat,u,1.091f,-b-.025f,.026f,2.096f,.018f);
            foreach(float y in new[]{.114f,.911f})
                Rod(Nickel,P(u,y,b+.035f),P(u,y,b+.044f),.009f,6);
        }
        Box(Steel,0,.049f,b+.026f,w,.092f,.035f);
        Box(Trim,0,2.195f,0,w+.206f,.074f,d+.259f,true);
        for(int i=0;i<=panels;i++)
            Box(Nickel,w*i/panels-a,2.243f,0,.032f,.024f,d+.25f);
        Box(coat,0,2.2f,b+.135f,w+.231f,.13f,.036f);
        Box(Nickel,0,2.133f,b+.158f,w+.244f,.014f,.039f);
        foreach(float f in new[]{-.5f,.5f})Box(Steel,0,2.132f,d*f,w,.057f,.069f);
        if(kiosk){
            // A bent grille over just one pane, no solid pane across the opening.
            for(int i=0;i<4;i++)Rod(Trim,P(-a+.072f+i*.054f,1.051f,b),P(-a+.072f+i*.054f,1.912f,b),.007f,8);
        }else{
            Box(Steel,0,1.796f,b,w,.041f,.039f);
        }
        Save();
    }

    void Drill(){
        Box(Green,0,.032f,.065f,.285f,.064f,.384f,true);
        Rod(Trim,P(0,.063f,-.044f),P(0,.72f,-.044f),.045f);
        Rod(Green,P(0,.137f,-.044f),P(0,.214f,-.044f),.064f);
        Box(Steel,0,.204f,.107f,.249f,.028f,.271f);
        for(int i=-2;i<=2;i++)Box(Black,.036f*i,.219f,.105f,.012f,.003f,.187f);
        Box(Green,0,.624f,.031f,.192f,.151f,.345f,true);
        Box(Trim,0,.718f,.026f,.224f,.05f,.407f);
        Rod(Steel,P(0,.462f,-.167f),P(0,.681f,-.167f),.079f,16);
        Rod(Nickel,P(0,.405f,.149f),P(0,.552f,.149f),.033f);
        Rod(Black,P(0,.351f,.149f),P(0,.418f,.149f),.043f);
        Rod(Nickel,P(0,.273f,.149f),P(0,.352f,.149f),.006f);
        for(int i=0;i<3;i++){
            float a=2.0944f*i+.61f;
            V p=P(.15f,.602f,.107f),tip=p+.156f*(Mathf.Cos(a)*Y+Mathf.Sin(a)*z);
            Rod(Nickel,p,tip,.008f,8);Rod(Black,tip,tip+.041f*x,.022f);
        }
        Rod(Trim,P(.09f,.602f,.107f),P(.165f,.602f,.107f),.034f);
        Box(Red,-.049f,.625f,.209f,.037f,.043f,.015f);
        Save();
    }

    void Roller(bool printer){
        string paint=printer?Ivory:Green;
        float half=printer?.53f:.57f;
        foreach(float s in new[]{-1f,1f}){
            Box(Steel,s*half,.02f,0,.097f,.04f,.39f);
            Box(paint,s*half,.176f,0,.087f,.304f,.292f,true);
            for(int i=0;i<3;i++)Box(Black,s*half,.233f+i*.024f,.149f,.054f,.009f,.009f);
        }
        float r=printer?.029f:.069f;
        for(int i=0;i<2;i++){
            float h=.123f+i*(r*2+.004f);
            Rod(i==0?Black:Nickel,P(-half,h,.071f),P(half,h,.071f),r,20);
            Rod(Trim,P(half+.037f,h,.071f),P(half+.066f,h,.071f),.029f);
        }
        Box(Trim,0,.223f,-.106f,half*2,.124f,.076f,true);
        Box(paint,0,.329f,0,half*2+.11f,.058f,.3f,true);
        if(printer){
            Box(Blue,0,.281f,.114f,half*2-.074f,.048f,.051f);
            Box(Black,.418f,.361f,.056f,.15f,.012f,.123f);
            Box(Green,.418f,.369f,.051f,.115f,.006f,.074f);
            Bar(Ivory,P(-.077f,.153f,.098f),P(-.077f,.046f,.314f),.67f,.004f);
        }else{
            Box(Red,.492f,.37f,.032f,.056f,.027f,.069f);
            Bar(Ivory,P(.03f,.195f,.09f),P(.03f,.045f,.32f),.56f,.018f);
            for(int i=0;i<4;i++)Box(Trim,-.31f+i*.173f,.364f,0,.019f,.013f,.219f);
        }
        Save();
    }

    void Press(){
        foreach(float side in new[]{-1f,1f}){
            float u=.33f*side;
            Box(Steel,u,.041f,0,.112f,.082f,.584f,true);
            Box(Green,u,.838f,0,.071f,1.661f,.108f,true);
            foreach(float d in new[]{-.055f,.055f})Box(Green,u,.838f,d,.105f,1.66f,.014f);
            for(int i=0;i<9;i++)
                Rod(Black,P(u,.365f+.083f*i,.059f),P(u,.365f+.083f*i,.063f),.014f);
            Bar(Trim,P(u,.388f,0),P(u,.073f,.269f),.026f,.036f);
            Rod(Nickel,P(u,.589f,-.161f),P(u,.589f,.16f),.025f);
        }
        Box(Steel,0,.664f,0,.773f,.104f,.284f,true);
        Box(Nickel,0,.732f,0,.428f,.031f,.271f);
        Box(Green,0,1.645f,0,.801f,.145f,.288f,true);
        Rod(Black,P(0,1.361f,0),P(0,1.588f,0),.109f,18);
        Rod(Nickel,P(0,1.065f,0),P(0,1.365f,0),.057f,18);
        Box(Steel,0,1.051f,0,.422f,.072f,.288f,true);
        Box(Red,.225f,1.65f,.15f,.155f,.044f,.017f);
        Rod(Trim,P(-.236f,1.65f,.139f),P(-.236f,1.65f,.186f),.055f);
        Rod(Ivory,P(-.236f,1.65f,.186f),P(-.236f,1.65f,.19f),.043f);
        Bar(Black,P(-.236f,1.65f,.191f),P(-.253f,1.677f,.191f),.004f,.003f);
        Save();
    }

    void Rack(bool lift){
        float half=lift?.643f:.54f;
        foreach(float s in new[]{-1f,1f}){
            float u=s*half;
            Box(Steel,u,.055f,0,.108f,.11f,.737f,true);
            if(lift){
                Box(Red,u,1.112f,0,.144f,2.214f,.119f,true);
                Box(Steel,u,1.162f,.063f,.086f,2.085f,.024f);
                Rod(Nickel,P(u,.195f,.099f),P(u,2.168f,.099f),.021f);
                Box(Trim,u,.318f,.073f,.18f,.232f,.144f);
                Bar(Steel,P(u,.231f,.13f),P(u*.529f,.154f,.319f),.078f,.081f);
                Rod(Black,P(u*.529f,.167f,.319f),P(u*.529f,.23f,.319f),.072f);
                Box(Steel,u,2.221f,0,.194f,.048f,.158f);
            }else{
                foreach(float d in new[]{-.296f,.296f}){
                    Bar(Steel,P(u,.096f,d),P(u,1.325f,0),.053f,.055f);
                    Box(Trim,u,.134f,d,.085f,.059f,.126f);
                }
            }
        }
        if(lift){
            Box(Black,-half,1.287f,.139f,.095f,.206f,.062f);
            foreach(float h in new[]{1.236f,1.331f})Rod(h>1.3f?Red:Green,P(-half,h,.169f),P(-half,h,.188f),.022f);
            Rod(Black,P(-half,2.153f,0),P(half,2.153f,0),.019f);
        }else{
            Box(Steel,0,1.323f,0,1.172f,.059f,.061f,true);
            foreach(float d in new[]{-.257f,.257f})Box(Trim,0,.099f,d,1.389f,.046f,.064f);
            // Lean several salvaged sheets against the two trestles.
            foreach(float d in new[]{.331f,.35f,.37f})
                Bar(d<.34f?Ivory:Trim,P(0,.141f,d),P(0,1.221f,d-.264f),1.1f,.013f);
            Bar(Steel,P(-half,.194f,-.26f),P(half,1.22f,-.021f),.031f,.036f);
        }
        Save();
    }

    void Balancer(){
        Box(Green,0,.079f,0,.491f,.158f,.29f,true);
        Box(Steel,0,.245f,-.064f,.288f,.205f,.104f,true);
        Box(Black,0,.376f,-.064f,.424f,.256f,.073f,true);
        Box(Trim,0,.397f,-.021f,.372f,.151f,.018f);
        Box(Black,0,.397f,-.011f,.34f,.129f,.006f);
        for(int i=0;i<5;i++)Rod(i==4?Red:Nickel,P(.143f-i*.045f,.292f,-.032f),P(.143f-i*.045f,.292f,-.016f),.011f);
        Rod(Steel,P(-.12f,.081f,.14f),P(-.12f,.081f,.186f),.068f);
        Rod(Nickel,P(-.12f,.081f,.18f),P(-.12f,.081f,.286f),.023f);
        Save();
    }

    // Keep the glass, reflection finish and collision. The two inset panes
    // provide the exact plane normal even on the curved gallery walls.
    static void Mirrors(Transform parent,GameObject map){
        var frames=new Surface(Steel);
        var clips=new Surface(Nickel);
        var ids=new HashSet<string>{"b:37-01","1:02-04","1:17-06","2:02-04","2:04-05",
            "2:24-03","2:34-03","2:35-01","2:40-02"};
        foreach(var f in map.GetComponentsInChildren<MeshFilter>()){
            var m=f.sharedMesh;
            if(!m || m.vertexCount!=108 || !m.name.EndsWith("|part",StringComparison.Ordinal)
                || !ids.Contains(m.name.Split('|')[0]) || !f.GetComponent<MeshRenderer>().enabled)continue;
            var points=m.vertices;
            V Mid(int start){
                V sum=V.zero;
                for(int j=start;j<start+36;j++)sum+=f.transform.TransformPoint(points[j]);
                return sum/36;
            }
            V a=Mid(36),b=Mid(72),centre=(a+b)*.5f,normal=(a-b).normalized;
            if(Mathf.Abs(normal.y)>.01f)continue;
            V side=V.Cross(Y,normal);
            foreach(float s in new[]{-1f,1f}){
                V e=centre+side*(s*.393f);
                frames.Box(e-Y*.221f-side*.016f-normal*.042f,side*.032f,Y*.442f,normal*.084f);
                V h=centre+Y*(s*.208f);
                frames.Box(h-side*.38f-Y*.012f-normal*.042f,side*.76f,Y*.024f,normal*.084f);
                foreach(float d in new[]{-.044f,.044f})
                    foreach(float u in new[]{-.331f,.331f})
                        clips.Box(h+side*u+normal*d-Y*.027f,side*.023f,Y*.054f,normal*.005f);
            }
        }
        var trim=new GameObject("Mirror fittings").transform;
        trim.SetParent(parent,false);
        frames.Save(trim,null,false);
        clips.Save(trim,null,false);
    }

    internal static void Install(Scene scene){
        var roots=scene.GetRootGameObjects();
        var yard=roots.Single(o=>o.name=="Passazh service yard").transform;
        var legacy=roots.Select(o=>o.transform.Find("Оборудование · рамы и опоры")).Single(t=>t);
        var parent=new GameObject("Site equipment").transform;
        parent.SetParent(yard,false);
        PassazhEquipment Station(string key,float x,float y,float z,V normal){
            var old=legacy.Cast<Transform>().Single(t=>t.name.StartsWith(key+" ",StringComparison.Ordinal));
            // All original parts including roller cylinders and their contacts
            // belong to this group. The scene-linked props live elsewhere.
            UnityEngine.Object.DestroyImmediate(old.gameObject);
            return new PassazhEquipment(parent,key,new V(x,y,z),normal);
        }
        Station("b:18-03",42.29f,-1.75f,13.296f,V.forward).Drill();
        Station("b:24-01",32.465f,-2.6f,5.975f,V.right).Rack(false);
        Station("2:22-01",17.461f,5.03f,5.975f,V.right).Roller(true);
        Station("a:05-01",5.5f,.7568f,65.125f,V.right).Roller(false);
        Station("a:11-01",36.535f,0,61.5f,V.right).Rack(true);
        Station("a:16-02",-31.465f,0,64.179f,V.right).Press();
        Station("a:18-02",62.465f,.72f,25.308f,V.left).Balancer();
        Station("s:27-16",-72.375f,0,37.31f,V.back).Booth(2.38f,1.166f,false);
        Station("s:32-02",65.465f,0,-47.962f,V.left).Booth(1.48f,.856f,true);
        Debug.Log("PASSAZH EQUIPMENT stations="+parent.childCount);
        Mirrors(parent,roots.Single(o=>o.name=="Passazh"));
        PassazhUtilities.Install(parent);
    }
}

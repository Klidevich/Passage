using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Pt=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  sealed class GrateGeometry {
   readonly List<Pt> pts=new List<Pt>();
   readonly List<Vector2> uv=new List<Vector2>();
   readonly List<Color> rgb=new List<Color>();
   readonly List<int>[] tris={new List<int>(),new List<int>(),new List<int>()};
   public void Quad(int mat,Pt p,Pt u,Pt v,Pt dir,Color c,bool wall=false){
    if(Pt.Dot(Pt.Cross(u,v),dir)<0){p+=v;v=-v;}
    int k=pts.Count;
    pts.Add(p);pts.Add(p+u);pts.Add(p+u+v);pts.Add(p+v);
    Vector2 a=new Vector2(p.x+p.z,p.y),b=Vector2.right*u.magnitude,d=Vector2.up*v.magnitude;
    if(wall){
     // Keep the original world-aligned tiling on both sides of a cut.
     for(int j=k;j<k+4;j++){
      var z=pts[j];
      uv.Add(new Vector2(Mathf.Abs(dir.x)>.7f?z.z:z.x,z.y));
     }
    }else{uv.Add(a);uv.Add(a+b);uv.Add(a+b+d);uv.Add(a+d);}
    for(int j=0;j<4;j++)rgb.Add(c);
    tris[mat].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
   }
   public void Box(int m,Pt centre,Pt a,Pt b,Pt d,Color c){
    Pt p=centre-.5f*(a+b+d);
    Quad(m,p,a,b,-d,c);Quad(m,p+d,a,b,d,c);
    Quad(m,p,a,d,-b,c);Quad(m,p+b,a,d,b,c);
    Quad(m,p,b,d,-a,c);Quad(m,p+a,b,d,a,c);
   }
   public void MeshData(Mesh m,int count){
    m.SetVertices(pts);m.SetUVs(0,uv);m.SetColors(rgb);m.subMeshCount=count;
    for(int i=0;i<count;i++)m.SetTriangles(tris[i],i);
    m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
   }
  }

  // The top row of the old shelf was baked into two shared room meshes.
  // Cut just the glass and label triangles at the old location, leaving the
  // rest of those batches and all collision meshes intact.
  void DressServiceMouths(MeshFilter[] all){
   int bottles=0,removed=0;
   foreach(var f in all){
    var m=f.sharedMesh;
    if(!m||!m.isReadable||m.subMeshCount!=1)continue;
    string key=m.name;
    bool glass=key=="13_green_0_0_-1"||key=="13_paper_0_0_-1";
    bool pump=key.StartsWith("27|b:07|",StringComparison.Ordinal)||key.StartsWith("37|b:07|",StringComparison.Ordinal);
    bool wash=key.StartsWith("37|b:35|",StringComparison.Ordinal);
    bool store=key=="37|b:37|board"||key=="37|b:37|frame";
    if(!glass&&!pump&&!wash&&!store)continue;
    var r=f.GetComponent<MeshRenderer>();
    if(!r||r.isPartOfStaticBatch||!r.enabled)continue;
    var t=f.transform;
    Pt[] v=m.vertices;
    // These are tiny wall fittings, separate from the pump and shower
    // equipment moved in the editor. The original arrays also contain the
    // frames in other corners. Remove just the disconnected triangles.
    bool ornament=key.EndsWith("|pipe")||key.EndsWith("|zinc")||key.EndsWith("|cast")
     ||key.EndsWith("|rubber")||key.EndsWith("|frame")||key.EndsWith("|iron")||key.EndsWith("|paper");
    if(!glass&&!store&&!ornament)continue;
    bool Discard(Pt p){
     if(glass)return Mathf.Abs(p.x-14.705f)<=.056f&&p.y>=-.965f&&p.y<=-.681f&&p.z>=7.028f&&p.z<=7.802f;
     if(pump)return p.x> -7.24f&&p.x< -7.09f&&p.z>32.25f&&p.z<32.86f;
     if(wash)return p.x> -18.29f&&p.x< -18.14f&&p.z> -24.23f&&p.z< -23.96f;
     return p.x> -9.97f&&p.x< -9.71f&&p.z> -23.98f&&p.z< -23.09f;
    }
    int[] index=m.triangles;
    int used=0;
    for(int i=0;i<index.Length;i+=3){
     if(Discard(t.TransformPoint(v[index[i]]))&&Discard(t.TransformPoint(v[index[i+1]]))
        &&Discard(t.TransformPoint(v[index[i+2]])))continue;
     index[used++]=index[i];index[used++]=index[i+1];index[used++]=index[i+2];
    }
    if(used==index.Length)continue;
    if(glass)bottles+=(index.Length-used)/3;
    else removed+=(index.Length-used)/3;
    if(used==0){r.enabled=false;continue;}
    Array.Resize(ref index,used);
    var cut=Temp(UnityEngine.Object.Instantiate(m));cut.name=key;cut.triangles=index;f.sharedMesh=cut;
   }
   PassageClimate.Log.LogInfo("PASSAZH SERVICE MOUTHS removed bottle triangles="+bottles+" trimmed triangles="+removed);
  }

  // Doors are locked service recesses. Keep the original continuous wall
  // collider at the plane of the grille. No collision or trigger in the aisle.
  void ServiceGrates(Transform root){
   var filters=root.GetComponentsInChildren<MeshFilter>(true);
   DressServiceMouths(filters);
   Material FindFinish(string key){
    var f=filters.FirstOrDefault(q=>q.sharedMesh&&q.sharedMesh.name==key);
    return f?f.GetComponent<MeshRenderer>().sharedMaterial:null;
   }
   Material stone=FindFinish("37|b:21|brick"),iron=FindFinish("37|b:21|cast"),joint=FindFinish("27|b:21|cement");
   int count=0;
   foreach(int number in new[]{41,42,43,44,45,46}){
    string id="b:"+number,meshId=id+"|"+id+"|wall";
    var source=filters.FirstOrDefault(q=>q.sharedMesh&&q.sharedMesh.name==meshId);
    if(!source||!source.sharedMesh.isReadable)continue;
    var backing=source.GetComponent<MeshRenderer>().sharedMaterial;
    var src=source.sharedMesh.vertices;
    // PassazhTunnels.Mouth writes two jambs and one lintel at both ends,
    // before the pairs of long panels. Keep those six boxes intact.
    const int collarVertices=2*3*6*4;
    int faces=(src.Length-collarVertices)/4;
    if(src.Length%4!=0||faces!=(number==44?6:number==46?4:8)){
     PassageClimate.Log.LogWarning("Unexpected tunnel wall layout "+id+" vertices="+src.Length);
     continue;
    }
    var shell=new GrateGeometry();
    for(int k=0;k<collarVertices;k+=4){
     var u=src[k+1]-src[k];var v=src[k+3]-src[k];
     shell.Quad(0,src[k],u,v,Pt.Cross(u,v),Color.white,true);
    }
    var g=new GrateGeometry();
    var rng=new System.Random(21488+number);
    float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
    int planned=0;
    for(int face=0;face<faces;face++){
     int k=collarVertices+face*4;
     Pt a=src[k],b=src[k+1],top=src[k+3];
     if(b.y>a.y+1){Pt t=top;top=b;b=t;}
     Pt u=(b-a).normalized,Y=Pt.up;
     Pt n=(face%2==0?1:-1)*Pt.Cross(u,Y);
     float length=(b-a).magnitude,high=top.y-a.y,last=0;
     void Wall(float l,float r,float y0,float y1){
      if(r>l&&y1>y0)shell.Quad(0,a+l*u+Y*y0,u*(r-l),Y*(y1-y0),n,Color.white,true);
     }
     void Niche(int index,float fraction,float width,int style){
      if(face!=index)return;
      bool side=style>=3;
      float c=length*fraction,w=width*.5f;
      if(c-w<last+.28f||c+w>length-.28f)return;
      float sill=side?(style==3?.76f:.454f):.122f;
      float h=side?(style==3?1.053f:1.381f):1.98f;
      float lintel=sill+h,depth=R(.325f,.52f);
      Wall(last,c-w,0,high);Wall(c-w,c+w,0,sill);Wall(c-w,c+w,lintel,high);
      last=c+w;
      Pt At(float x,float y,float z)=>a+u*(c+x)+Y*y+n*z;
      Color steel=new Color(.39f,.342f,.298f),rust=new Color(.65f,.402f,.248f);
      Color shadow=new Color(.259f,.251f,.225f),zinc=new Color(.80f,.76f,.633f);
      void Box(int m,float x,float y,float z,float dx,float dy,float dz,Color tint){
       g.Box(m,At(x,y,z),u*dx,Y*dy,n*dz,tint);
      }
      void Rod(Pt start,Pt end,float radius,Color shade){
       Pt axis=(end-start).normalized;
       Pt cross=Pt.Cross(axis,Mathf.Abs(Pt.Dot(axis,n))>.87f?u:n).normalized*radius;
       Pt tangent=Pt.Cross(axis,cross),v=cross;
       for(int j=1;j<=7;j++){
        float theta=j*(Mathf.PI*2/7);
        Pt next=cross*Mathf.Cos(theta)+tangent*Mathf.Sin(theta);
        g.Quad(1,start+v,next-v,end-start,next+v,shade);v=next;
       }
      }
      // A real recess with return walls, visible maintenance pipes and
      // staggered courses of old brick behind the lock.
      Box(2,0,sill+h*.5f,-depth-.014f,width,h,.028f,shadow);
      foreach(int s in new[]{-1,1}){
       Box(2,s*(w+.014f),sill+h*.5f,-depth*.5f,.03f,h,depth,new Color(.62f,.60f,.53f));
       Box(2,0,s<0?sill-.009f:lintel+.009f,-depth*.5f,width,.02f,depth,new Color(.62f,.60f,.53f));
      }
      for(int row=0;row<Mathf.FloorToInt(h/.083f);row++){
       for(float x=-w-(row%2)*.128f;x<w;x+=.259f){
        float l=Mathf.Max(-w,x),r=Mathf.Min(w,x+.25f);
        if(r-l<.012f)continue;
        float age=R(.38f,.76f);
        Box(0,(l+r)*.5f,sill+.0415f+.083f*row,-depth+.006f,r-l,.074f,R(.014f,.028f),new Color(age,age*.86f,age*.71f));
       }
      }
      int lines=side?3:2;
      for(int j=0;j<lines;j++){
       float dz=-depth+.111f;
       Pt p=side?At(-w,sill+.31f+.22f*j,dz):At(-w*.54f+.161f*j,sill,dz);
       Pt axis=side?u:Y;
       float run=side?width:h;
       Rod(p,p+axis*run,.041f,steel);
       foreach(float t in new[]{.22f,.77f})
        Rod(p+axis*(run*t-.036f),p+axis*(run*t+.036f),.055f,rust);
      }
      // Broken brick piers and small mortar fillets. Even the proudest
      // course projects less than 10 cm beyond the existing skirting.
      foreach(int s in new[]{-1,1}){
       float edge=side?.159f:.231f;
       float start=side?sill-.104f:.115f,end=lintel+.082f;
       Box(2,s*(w+edge*.49f),(start+end)*.5f,.021f,edge,end-start,.043f,new Color(.71f,.67f,.59f));
       for(float y=start+.04f;y<end-.008f;y+=.079f){
        bool chip=R(0,1)<.23f;
        float dx=edge+R(-.024f,.046f),dz=R(.067f,.107f);
        float age=R(.63f,1.10f);
        Color tint=new Color(age,age*.913f,age*.795f);
        if(chip)dx-=.044f;
        float px=s*(w+dx*.5f-.008f);
        Box(0,px,y,dz*.5f,dx,.071f,dz,tint);
        if(chip){
         Pt skew=(u*s+Y*.211f).normalized;
         g.Box(0,At(px+s*dx*.5f,y-.007f,dz*.34f),skew*.063f,(Y-u*s*.211f)*.037f,n*dz*.54f,tint*.88f);
        }
       }
       Box(1,s*(w-.027f),sill+h*.5f,.009f,.056f,h,.061f,steel);
       Box(1,s*(w-.063f),sill+h*.5f,.011f,.023f,h-.09f,.033f,rust);
       Box(1,0,s<0?sill+.034f:lintel-.034f,.009f,width-.112f,.068f,.061f,steel);
       if(!side)for(int j=0;j<8;j++){
        float dx=R(.022f,.086f);
        Box(j%3==0?0:2,s*(w+R(-.065f,.204f)),.011f,R(.083f,.185f),dx,R(.018f,.033f),dx*.71f,zinc);
       }
      }

      // Welded bars, vent shutters, an uneven transom and the lock stile.
      int cols=style==1?7:style==4?10:style==0?4:6;
      int rows=side?4:style==0?6:style==1?5:7;
      if(number==43&&index==4){
       // Only the grille nearest room 40. Its sill is centred at
       // sill-.009 and 20 mm thick. Stop short of the back masonry.
       float pitch=(width-.139f)/cols,run=depth-.094f;
       var dust=new ScuffMask(236,80,16083);
       for(int j=2;j<dust.height-2;j++)for(int i=2;i<dust.width-2;i++){
        float s=(i+.5f)*cols/dust.width,t=(j+.5f)/dust.height;
        float opening=Mathf.Sin(Mathf.PI*s);
        float load=opening*opening*Mathf.Min(1,5*t)*Mathf.Pow(1-t,1.35f);
        if(dust.Range(0,1)>load*.82f)continue;
        dust.pixels[j*dust.width+i]=new Color32(131,117,99,(byte)dust.Range(65,154));
       }
       var residue=Mask132(dust,"Вытяжка · под решёткой 43",.22f);
       PrintOn(source.transform,residue.name,new Island(residue),pitch*cols,run,n,
        x=>At(x,sill+.003f,-depth+.064f));
       PassageClimate.Log.LogInfo("Passazh vent 1608 pitch="+pitch+" run="+run);
      }
      for(int j=1;j<cols;j++){
       float x=(width-.139f)*(j/(float)cols-.5f);
       Rod(At(x,sill+.062f,.003f),At(x,lintel-.062f,.003f),style==4?.007f:.011f,j%4==1?rust:steel);
      }
      for(int j=1;j<rows;j++){
       float y=sill+.06f+(h-.12f)*j/rows;
       Box(1,0,y,.019f,width-.146f,j==rows-1?.041f:.017f,.017f,steel);
      }
      if(style==3){
       for(int j=0;j<8;j++){
        float y=sill+.134f+.111f*j;
        g.Box(1,At(0,y,-.079f),u*(width-.122f),Y*.014f,(n+Y*.45f)*.109f,steel);
       }
      }
      if(style==1||style==4){
       Box(1,0,sill+h*.5f,.024f,.046f,h-.108f,.041f,steel);
       Box(1,0,sill+.157f,.024f,width-.121f,.195f,.028f,rust);
      }
      if(!side){
       float mark=style==0?w-.089f:-w+.089f;
       float catchX=style==1?.065f:mark;
       Box(1,catchX,1.036f,.039f,.139f,.197f,.043f,rust);
       Box(1,catchX,1.031f,.064f,.11f,.144f,.017f,steel);
       Box(1,catchX,1.024f,.075f,.013f,.034f,.009f,shadow);
       foreach(float delta in new[]{-.055f,.054f}){
        Pt p=At(catchX-.034f,1.036f+delta,.072f);
        Rod(p,p+n*.032f,.009f,zinc);
       }
       Rod(At(catchX-.034f,.978f,.104f),At(catchX-.034f,1.098f,.104f),.011f,zinc);
       foreach(float y in new[]{.318f,1.731f}){
        float pivot=Mathf.Sign(-mark)*(w-.049f);
        Rod(At(pivot,y-.069f,.043f),At(pivot,y+.069f,.043f),.019f,rust);
        Box(1,pivot*.89f,y,.034f,.164f,.048f,.015f,steel);
       }
       Box(1,0,lintel+.021f,.043f,width+.116f,.067f,.077f,rust);
       if(style==2){
        Box(1,0,lintel-.165f,.039f,width-.118f,.212f,.016f,steel);
        for(int j=0;j<5;j++)Box(1,0,lintel-.098f-.031f*j,.048f,width-.276f,.018f,.012f,shadow);
       }
      }
      planned++;
     }
     // Index pairs follow PassazhTunnels: even panel on the -right wall,
     // odd on +right. Keep both end collars, pipe runs and prop bays clear.
     switch(number){
      case 41:Niche(1,.54f,1.19f,0);Niche(4,.59f,1.52f,3);break;
      case 42:Niche(0,.54f,.97f,2);Niche(5,.43f,1.31f,1);break;
      case 43:Niche(1,.43f,1.41f,4);Niche(4,.58f,1.06f,0);break;
      case 44:Niche(2,.52f,1.08f,2);break;
      case 45:Niche(0,.58f,1.57f,1);Niche(5,.43f,.99f,3);Niche(6,.52f,1.12f,0);break;
      case 46:
       Niche(0,.094f,1.28f,4);
       Niche(0,.552f,1.24f,0);
       Niche(1,.353f,1.54f,1);
       Niche(1,.884f,1.23f,3);
       Niche(2,.264f,1.16f,2);
       Niche(3,.717f,.92f,3);
       break;
     }
     Wall(last,length,0,high);
    }
    if(planned==0)continue;
    var m=Temp(new Mesh{name=meshId});
    shell.MeshData(m,1);
    var bars=Temp(new Mesh{name="Решётки "+id});
    g.MeshData(bars,3);
    var obj=Node(id+" · Технические отсеки",source.transform);
    obj.layer=source.gameObject.layer;
    obj.AddComponent<MeshFilter>().sharedMesh=bars;
    obj.AddComponent<MeshRenderer>().sharedMaterials=new[]{stone?stone:backing,iron?iron:backing,joint?joint:backing};
    source.sharedMesh=m;
    count+=planned;
   }
   PassageClimate.Log.LogInfo("PASSAZH SERVICE NICHES "+count+"/16");
  }
 }
}

using System.Collections.Generic;
using UnityEngine;
using WireV=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // One opaque batch per sight line. Only the ceiling and the floor support
  // these loose runs, so they do not carve the bots' passage or block a door.
  void ServiceWiring(Transform root){
   var group=Node("Подвальные коммуникации",root).transform;
   var surface=Temp(new Material(Lookup("Passage/Local09")){name="Силовая резина и окалина"});
   surface.DisableKeyword("PASSAGE_RIGID102");
   surface.SetFloat("_Wet",.195f);
   const int Black=0, Grey=1, Khaki=2, Steel=3, Rust=4;
   var colours=new[]{new Color(.029f,.026f,.022f),new Color(.068f,.081f,.083f),
    new Color(.163f,.103f,.042f),new Color(.184f,.163f,.137f),
    new Color(.241f,.095f,.028f),new Color(.36f,.225f,.072f)};
   var atlas=Temp(new Texture2D(128,192,TextureFormat.RGBA32,true,true));
   var pixels=new Color[128*192];
   for(int y=0;y<192;y++)for(int x=0;x<128;x++){
    int strip=y/32;
    float grain=Mathf.PerlinNoise(x*.69f,y*.71f);
    float patina=Mathf.PerlinNoise(x*.094f,y*.18f);
    var paint=colours[strip];
    if(strip==Steel||strip==Rust)
     paint=Color.Lerp(colours[Steel],colours[Rust],Mathf.SmoothStep(0,1,
      (patina+.33f*grain-(strip==Rust?.4f:.64f))*2.7f));
    paint*=.35f+.68f*grain+.51f*patina;
    paint.a=1;
    pixels[y*128+x]=paint;
   }
   atlas.SetPixels(pixels);atlas.Apply(true,true);surface.mainTexture=atlas;
   var vertices=new List<WireV>();var normals=new List<WireV>();
   var uv=new List<Vector2>();var ix=new List<int>();
   WireV forward=WireV.right,side=WireV.forward,origin=WireV.zero;
   float roof=-.16f;
   void Place(float x,float z,float dx,float dz,float ceiling=-.188f){
    origin=new WireV(x,0,z);forward=new WireV(dx,0,dz).normalized;
    side=WireV.Cross(forward,WireV.up);roof=ceiling;
   }
   WireV At(float s,float w,float y)=>origin+forward*s+side*w+WireV.up*y;
   void Flush(string section){
    var host=Node(section,group);
    var mesh=Temp(new Mesh{name=section});
    mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
    mesh.SetTriangles(ix,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
    host.AddComponent<MeshFilter>().sharedMesh=mesh;
    host.AddComponent<MeshRenderer>().sharedMaterial=surface;
    vertices.Clear();normals.Clear();uv.Clear();ix.Clear();
   }

   // Transport the section along the curve without twisting at vertical
   // tangents. End faces are closed on cut cables and compression collars.
   void Tube(List<WireV> path,float radius,int mat,int count=9,bool closed=false,float tip=1f){
    int first=vertices.Count,last=path.Count-1;
    WireV u=WireV.zero;float metres=0;
    for(int j=0;j<=last;j++){
     var a=path[j==0?(closed?last-1:0):j-1];
     var b=path[j==last?(closed?1:last):j+1];
     WireV d=(b-a).normalized;
     if(j==0)u=Mathf.Abs(d.y)<.8f?WireV.up:WireV.right;
     else metres+=WireV.Distance(path[j],path[j-1]);
     u=(u-d*WireV.Dot(d,u)).normalized;
     WireV v=WireV.Cross(d,u);
     float r=radius*Mathf.Lerp(1,tip,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.57f,1f,j/(float)last)));
     for(int k=0;k<count;k++){
      float angle=k*(Mathf.PI*2/count);
      WireV n=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
      vertices.Add(path[j]+r*n);normals.Add(n);
      uv.Add(new Vector2(metres*2.75f,(mat+.50f+.32f*Mathf.Cos(angle))/6f));
      if(j==last)continue;
      int m=first+j*count+k,h=first+j*count+(k+1)%count;
      ix.Add(m);ix.Add(h);ix.Add(h+count);ix.Add(m);ix.Add(h+count);ix.Add(m+count);
     }
    }
    if(!closed)for(int k=1;k<count-1;k++){
     int end=first+last*count;
     ix.Add(first);ix.Add(first+k+1);ix.Add(first+k);
     ix.Add(end);ix.Add(end+k);ix.Add(end+k+1);
    }
   }
   void Rod(WireV a,WireV b,float radius,int mat)=>Tube(new List<WireV>{a,b},radius,mat,12);
   List<WireV> Curve(params WireV[] p){
    var pts=new List<WireV>();
    for(int i=0;i<p.Length-1;i++){
     WireV a=p[Mathf.Max(0,i-1)],b=p[i],c=p[i+1],d=p[Mathf.Min(p.Length-1,i+2)];
     int n=Mathf.Max(6,Mathf.CeilToInt(WireV.Distance(b,c)*13));
     for(int j=0;j<n;j++){
      float t=j/(float)n;
      pts.Add(b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a))));
     }
    }
    pts.Add(p[p.Length-1]);return pts;
   }
   void Plug(WireV start,WireV away,float r){
    var d=away.normalized;
    Rod(start,start+.067f*d,r*1.35f,Black);
    Rod(start+.058f*d,start+.146f*d,r*1.77f,Grey);
    Rod(start+.125f*d,start+.141f*d,r*1.91f,Khaki);
    for(int k=0;k<3;k++){
     WireV p=start+d*(.014f+.013f*k);
     Rod(p,p+d*.006f,1.52f*r,Black);
    }
   }
   void Floor(int mat,float r,params float[] controls){
    var knot=new WireV[controls.Length/2];
    for(int i=0;i<knot.Length;i++)
     knot[i]=At(controls[i*2],controls[i*2+1],BasementFloor+r+.002f);
    var run=Curve(knot);
    int end=run.Count-1;
    // At a self-crossing the returning length rides over the earlier run.
    for(int i=0;i<=end;i++){
     float lift=0;
     for(int j=0;j<i-10;j++){
      float d=(run[i]-run[j]).magnitude;
      if(d<.17f)lift=Mathf.Max(lift,(2*r+.003f)*(1-Mathf.SmoothStep(0,1,d/.17f)));
     }
     if(i<5||i>end-5)lift=Mathf.Max(lift,r*.91f*(1-Mathf.Min(i,end-i)/5f));
     run[i]+=lift*WireV.up;
    }
    Tube(run,r,mat);
    Plug(run[0],run[0]-run[1],r);Plug(run[end],run[end]-run[end-1],r);
   }
   void Span(float s,float w,float length,float drop,int mat,float r){
    WireV a=At(s,w,roof-.043f),b=At(s+length,w,roof-.043f);
    foreach(var pin in new[]{a,b}){
     Rod(pin+WireV.up*.052f,pin-WireV.up*.016f,.020f,Steel);
     Rod(pin-.044f*forward,pin+.044f*forward,r+.008f,Rust);
    }
    var line=new List<WireV>();
    float end=(float)System.Math.Cosh(1.7);
    for(int k=0;k<=40;k++){
     float t=k/40f;
     float slack=(end-(float)System.Math.Cosh(3.4f*t-1.7f))/(end-1);
     line.Add(WireV.Lerp(a,b,t)-WireV.up*(drop*slack)+side*(.041f*Mathf.Sin(Mathf.PI*2*t)*slack));
    }
    Tube(line,r,mat);
   }
   void Chain(float s,float w,int links,float yaw){
    var hanger=At(s,w,roof-.12f);
    Rod(hanger+WireV.up*.134f,hanger,.032f,Steel);
    Rod(hanger+.10f*WireV.up,hanger+.123f*WireV.up,.069f,Rust);
    Rod(hanger+.024f*WireV.up,hanger-.008f*WireV.up,.042f,Rust);
    WireV axis=Quaternion.AngleAxis(yaw,WireV.up)*forward;
    WireV p=hanger-.036f*WireV.up;
    for(int j=0;j<=links;j++){
     WireV plane=Quaternion.AngleAxis(90*(j%2)+3*Mathf.Sin(j),WireV.up)*axis;
     var link=new List<WireV>();
     for(int i=0;i<=16;i++){
      float t=Mathf.PI*i/8f;
      link.Add(p+WireV.up*(.039f*Mathf.Cos(t))+plane*(.021f*Mathf.Sin(t)));
     }
     Tube(link,.0065f,j%3==1?Steel:Rust,7,true);
     p-=WireV.up*.065f;
    }
    Rod(p+.033f*WireV.up,p-.018f*WireV.up,.018f,Steel);
    Rod(p+.009f*WireV.up,p-.022f*WireV.up,.023f,Rust);
    WireV H(float x,float h)=>p+x*axis-h*WireV.up;
    Tube(Curve(p,H(-.029f,.052f),H(-.055f,.093f),H(-.045f,.141f),
       H(-.006f,.163f),H(.041f,.148f),H(.057f,.104f),H(.044f,.078f)),.018f,Rust,12,false,.18f);
   }

   Place(0,11.50f,1,0,-.16f);
   Span(2.38f,.51f,3.8f,.28f,Black,.014f);
   Span(5.14f,.44f,1.04f,.46f,Grey,.009f);
   Span(6.30f,.51f,2.40f,.16f,Black,.014f);
   Floor(Black,.020f,3.1f,.42f,4.14f,.53f,5.25f,-.21f,5.93f,-.58f,6.52f,-.47f,
     6.62f,-.10f,6.24f,.32f,5.78f,.21f,5.83f,-.26f,6.25f,-.61f,7.44f,-.54f,8.35f,.04f);
   Flush("01 · ввод питания");
   Chain(32.78f,-.69f,8,56);
   Span(32.56f,.56f,1.33f,.34f,Khaki,.011f);
   Span(32.51f,.46f,1.6f,.25f,Black,.013f);
   Flush("01 · подъёмная точка");

   Place(-15,1,0,1,-.16f);
   Span(.30f,.39f,2.74f,.38f,Black,.016f);
   Span(.6f,.28f,1.56f,.17f,Grey,.010f);
   Floor(Grey,.023f,-1.57f,.44f,-.75f,-.26f,.34f,-.38f,1.18f,.54f,2.04f,.60f,2.92f,.11f);
   Flush("10 · ответвление");

   Place(-35.90f,-1.29f,4.5f,.59f);
   Span(.37f,.33f,3.1f,.19f,Grey,.013f);
   Span(2.62f,.47f,1.12f,.4f,Black,.009f);
   Span(2.72f,.55f,.91f,.31f,Khaki,.009f);
   Flush("41 · обрыв креплений");
   Place(-22.74f,-15.15f,3.42f,4.64f);
   Floor(Black,.018f,.28f,-.21f,1.52f,.42f,2.59f,.51f,3.46f,-.26f,3.10f,-.57f,2.40f,-.16f,2.63f,.19f,3.68f,.44f,4.82f,.16f);
   Flush("42 · бросовый удлинитель");
   Place(11.74f,-11.67f,3.91f,5.4f);
   Chain(1.44f,.67f,5,-22);
   Span(3.84f,.26f,2.20f,.22f,Black,.014f);
   Flush("45 · подвес тали");
   Place(28.075f,33,1,0);
   Span(-6.07f,-.46f,2.74f,.34f,Grey,.015f);
   Span(-3.20f,-.46f,1.26f,.17f,Grey,.015f);
   Chain(-1.6f,-.69f,7,28);
   Floor(Khaki,.019f,-4.76f,-.32f,-3.86f,-.51f,-3.14f,-.15f,-2.16f,.56f,-1.27f,.46f,
    -.52f,.15f,.14f,-.25f,.31f,-.94f,.03f,-1.48f,-.48f,-2.34f,-.34f,-3.13f,.06f,-3.78f);
   Place(28.075f,33,0,-1);
   Span(1.4f,-.53f,2.22f,.33f,Black,.012f);
   Span(1.85f,-.41f,1.57f,.49f,Black,.009f);
   Flush("46 · поворот");
  }
 }
}

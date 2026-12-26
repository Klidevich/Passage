using System.Collections.Generic;
using UnityEngine;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // A single, open-topped basket for both sizes of existing bin anchor.
  // Unit bounds allow the same fit and collision footprint as the other props.
  void StreetBin(Transform parent){
   const string key="Passazh/open-basket";
   if(!geo.TryGetValue(key,out var basket)){
    basket=Temp(new Mesh{name=key});
    var points=new List<Vector3>();
    var finish=new List<Vector2>();
    var triangles=new List<int>();
    // X selects liner, iron, timber or exposed steel. Y varies per stave.
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int surface,float shade=1){
     int i=points.Count;
     points.Add(a);points.Add(b);points.Add(c);points.Add(d);
     for(int j=0;j<4;j++)finish.Add(new Vector2(surface,shade));
     triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
     if(a!=d){triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);}
    }
    Vector3 Polar(float step,float radius,float y){
     float t=step*Mathf.PI/9;
     return new Vector3(Mathf.Cos(t)*radius,y,Mathf.Sin(t)*radius);
    }
    for(int i=0;i<18;i++){
     Vector3 A(float r,float y)=>Polar(i,r,y);
     Vector3 B(float r,float y)=>Polar(i+1,r,y);
     void Rim(float r,float y,float end,float top,int surface){
      Quad(A(r,y),A(end,top),B(end,top),B(r,y),surface);
     }
     Rim(.43f,0,.43f,.081f,1);
     Rim(.43f,.081f,.408f,.096f,1);
     Rim(.408f,.096f,.408f,.93f,0);
     Rim(.406f,.93f,.406f,.17f,0);
     Quad(A(0,.17f),B(.406f,.17f),A(.406f,.17f),A(0,.17f),0);
     Rim(.408f,.93f,.498f,.93f,1);
     Rim(.498f,.93f,.498f,.986f,1);
     Rim(.498f,.986f,.484f,1,3);
     Rim(.484f,1,.418f,1,1);
     Rim(.418f,1,.399f,.983f,3);
     Rim(.399f,.983f,.399f,.93f,1);
     Rim(.399f,.93f,.406f,.93f,0);
     Vector3 Slat(float offset,float radius,float h)=>Polar(i+offset,radius,h);
     var a=Slat(.047f,.472f,.094f);var b=Slat(.953f,.472f,.094f);
     var c=Slat(.953f,.415f,.094f);var d=Slat(.047f,.415f,.094f);
     Vector3 u=Vector3.up*.836f;
     Quad(a,a+u,b+u,b,2,.81f+.25f*Mathf.Abs(Mathf.Cos(i*7.26f)));
     Quad(b,b+u,c+u,c,2,.48f);Quad(d,d+u,a+u,a,2,.48f);
     Quad(a,b,c,d,2,.43f);
     foreach(float y in new[]{.133f,.826f}){
      Rim(.467f,y,.5f,y,1);
      Rim(.5f,y,.5f,y+.034f,1);
      Rim(.5f,y+.034f,.467f,y+.034f,3);
     }
    }
    basket.SetVertices(points);basket.SetUVs(0,finish);basket.SetTriangles(triangles,0);
    basket.RecalculateNormals();
    var material=Temp(new Material(Lookup("Passage/Local09")){name=key});
    material.EnableKeyword("PASSAGE_RIGID102");
    material.SetFloat("_ParkSurface",5);
    styles.Add(key,material);
    geo.Add(key,basket);
   }
   var piece=Node(key,parent);
   piece.AddComponent<MeshFilter>().sharedMesh=basket;
   piece.AddComponent<MeshRenderer>().sharedMaterial=styles[key];
   plainBins++;
  }
 }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class Models126 {
 internal sealed partial class Builder {
  // Millimetres in mount space. -Z faces the viewer. Keep all lettering
  // in the same lit material as the host rather than unlit world-space UI.
  static readonly Dictionary<char,string> strokes132=new Dictionary<char,string>{
   ['А']="002840 1333",['Б']="4808003041433404",['В']="00083847453404 3443413000",
   ['Г']="000848",['Д']="00014140 01183841",['Е']="48080040 0434",
   ['З']="083847453414 3443413000",['И']="08004840",['Й']="08004840 192839",
   ['К']="0008 480440",['Л']="00183840",['Н']="0008 4048 0444",
   ['О']="103041473818070110",['П']="00084840",['Р']="00083847453404",
   ['С']="481807011040",['Т']="0848 2820",['У']="082448 2410",
   ['Ф']="2028 16051434453616",['Х']="0840 0048",['Ц']="08014148 4140",
   ['Ч']="0805344448 4440",['Ы']="0008 042433312000 4840",
   ['Э']="083847413000 1444",['Я']="40481807051444 2410",
   ['0']="103041473818070110",['1']="062820 1040",['2']="07183847430040",
   ['3']="083847453414 3443413000",['9']="0434473818070304 47413000",
   ['4']="3830 280343",['5']="4808043443413000",['6']="48180701103041433404",
   ['7']="084810",['8']="103041433414030110 1405071838474534",['-']="0444",
   ['М']="0008244840",['Ш']="08004048 2820",['Ь']="0800043443413000",
   ['Ж']="082440 280020 482400 042444"
  };
  void Legend132(string label,float x,float y,float z,float h,Color ink,float space=.8f,float slant=0,int lastStroke=int.MaxValue){
   float u=h/8,w=h*.128f;
   for(int i=0;i<label.Length;i++){
    if(!strokes132.TryGetValue(label[i],out var glyph))continue;
    var origin=new V(x+(i-(label.Length-1)*.5f)*space*h,y,z);
    foreach(var run in glyph.Split(' ')){
     V Point132(int k)=>origin+new V((run[k]-'2'+slant*(run[k+1]-'4'))*u,(run[k+1]-'4')*u,0);
     for(int k=2;k<run.Length&&k<=lastStroke;k+=2){
      V a=Point132(k-2),b=Point132(k),d=b-a,c=(a+b)*.5f;
      if(d.sqrMagnitude<.01f)continue;
      var uAxis=d.normalized;
      var along=uAxis*(d.magnitude*.5f+w*.23f);
      var across=V.Cross(V.forward,uAxis)*(w*.5f);
      Face(c-along+across,c-along-across,c+along-across,c+along+across,ink);
     }
    }
   }
  }

  // The door headers and the landing are the carriers. No new board,
  // backing, mounting hardware or standalone model. Paint has one side.
  internal void Shop132(string caption,int type){
   float height=new[]{197f,174f,206f,189f,225f,166f}[type];
   Color ink=type==1?Ochre:type==4?new Color(.97f,.88f,.69f):Manila;
   Legend132(caption,0,0,0,height,ink,type==3?.90f:.77f,type==2?.115f:0);
  }
  internal void OldTwo134()=>Legend132("2",0,0,0,111,Color.Lerp(Black,Manila,.53f),lastStroke:10);
  internal void Storey132(int floor)=>Legend132(floor.ToString(),0,0,0,410,Manila);
  internal void Mark133(string label,float height,float strength=1,string sub=null){
   Color tone=Color.Lerp(Black,Manila,strength);
   Legend132(label,0,sub==null?0:height*.26f,0,height,tone,.8f);
   if(sub!=null)Legend132(sub,0,-height*.65f,0,height*.35f,tone,.77f);
  }
  internal void Bridge132(int id)=>Legend132("Г"+id,0,0,0,249,Ochre);
  // Match each independent rectangular pane by its horizontal edges. Do not span
  // a damaged or missing pane. Keep the structural glass and ballistics as
  // authored by PassazhStairGlass. The rebate already seats the glass
  // by 10 mm on the jambs and 16 mm under the transom.
  internal int Beading132(MeshFilter glass){
   var verts=glass.sharedMesh.vertices;
   var tri=glass.sharedMesh.triangles;
   var mx=glass.transform.localToWorldMatrix;
   for(int i=0;i<verts.Length;i++)verts[i]=mx.MultiplyPoint3x4(verts[i]);
   var panes=new List<(V center,V n,float w,float h)>();
   V core=new V(-15,0,5);
   for(int i=0;i<tri.Length;i+=3){
    for(int k=0;k<3;k++){
     var a=verts[tri[i+k]];var b=verts[tri[i+(k+1)%3]];var c=verts[tri[i+(k+2)%3]];
     V span=b-a;
     float rise=c.y-a.y;
     if(Mathf.Abs(span.y)>.001f||span.sqrMagnitude<.04f*.04f||Mathf.Abs(rise)<.27f)continue;
     // Either endpoint can carry the vertical edge. Mesh optimization
     // changes the index order, and the two broad faces wind oppositely.
     V center=(a+b+V.up*rise)*.5f;
     V n=V.Cross(span,V.up).normalized;
     if(V.Dot(n,core-center)<0)n=-n;
     int existing=panes.FindIndex(p=>(p.center-center).sqrMagnitude<.025f*.025f);
     var next=(center,n,span.magnitude*.5f,Mathf.Abs(rise)*.5f);
     if(existing<0)panes.Add(next);
     else if(V.Dot(center-panes[existing].center,n)>0)panes[existing]=next;
     break;
    }
   }
   for(int index=0;index<panes.Count;index++){
     var (center,n,w,h)=panes[index];
     V side=V.Cross(V.up,n);
     V At(float x,float y,float depth)=>(center+side*x+V.up*y+n*depth)*1000;
     void Seal(float l,float r,float low,float top,int seed){
      Color tone=Color.Lerp(Black,Frame,.13f+.06f*(seed%4));
      Face(At(l,low,.002f),At(r,low,.002f),At(r,top,.002f),At(l,top,.002f),tone);
     }
     foreach(int s in new[]{-1,1}){
      float x=(w-.013f)*s;
      Seal(x-.008f,x+.008f,-h+.018f,h-.018f,index);
     }
     Seal(-w,w,-h+.006f,-h+.020f,index+1);
     Seal(-w,w,h-.022f,h-.004f,index+2);
   }
   return panes.Count*4;
  }
 }
}

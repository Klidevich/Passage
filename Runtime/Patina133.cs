using System;
using UnityEngine;
using Pt133=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  void Patina133(Transform host) {
   Pharmacy133(host);
   Shower133();
   Laundry134(host);
   var bristles=new ScuffMask(130,24,1407);
   for(int i=3;i<127;i++){
    float u=i/130f;
    int start=6+(int)(bristles.Range(0,4)+2*Mathf.Sin(21*u));
    int end=start+(int)bristles.Range(4,11);
    for(int j=start;j<end;j++)
     if(bristles.Range(0,1)<Mathf.Sin(Mathf.PI*u)*.85f)
      bristles.pixels[j*130+i]=new Color32(65,59,46,(byte)bristles.Range(80,164));
   }
   Flat(bristles,1407,-14.48f,.003f,55.508f,0,.39f);
   TopPrint133(host,"R130_2:31_0477 · carpet_roll",true,new Pt133(8.009f,4.451f,-25.861f),233.998f,1.6f,.27f);
   TopPrint133(host,"R130_2:34_0495 · Table_wood_01",false,new Pt133(-17.008f,5.141f,-33.453f),92.001f,1.56f,.65f);
   void Flat(ScuffMask brush,int id,float x,float y,float z,float yaw,float wet=.037f,float cut=.185f){
    var rot=Quaternion.Euler(0,yaw,0);
    var up=rot*Pt133.forward;
    var start=new Pt133(x,y,z)-up*(brush.Height*.5f);
    var mat=Mask132(brush,"Поверхность "+id,cut);
    mat.SetFloat("_Wet",wet);
    PrintOn(host,mat.name,new Island(mat),brush.Width,brush.Height,up,u=>start+u*(rot*Pt133.right));
   }
   void Rim(int id,int type,int w,int h,float x,float y,float z,float yaw){
    var s=new ScuffMask(w,h,id);
    s.Rim133(type);Flat(s,id,x,y,z,yaw);
   }
   var patch=new ScuffMask(192,96,804);patch.Patch133();
   // r71/138: grout crosses at (14.72,10.60). The worn perimeter
   // meets the two seams instead of crossing the long one.
   Flat(patch,804,14.345f,.003f,10.7875f,0,.118f);
   // The steel facing in PassazhLoading extends from Front-.016 to
   // Front+.122. The fourth joint sits at 28.7, away from either ramp.
   var lip=new ScuffMask(253,25,805);
   lip.Abraded133();
   Flat(lip,805,29.556f,1.1528f,35.344f,0,.29f);
   var washed=new ScuffMask(186,78,1506);
   washed.Residue133(true,true);
   washed.ShowerEdge134();
   Flat(washed,1506,-18.715f,-2.5958f,-24.101f,6,.086f);
   // The lower edge of the seated body projects onto the slab. Keep
   // the print well inside the available space west of the loose item.
   var seated=new ScuffMask(184,132,1507);
   seated.Residue133(false,true);
   Flat(seated,1507,-11.505f,-2.5956f,18.999f,-6);
   var shop=new ScuffMask(244,101,1509);
   shop.Residue133(true,false);
   Flat(shop,1509,-10.345f,.4532f,31.942f,1,.022f,.21f);

   // Feet of cabinet 1293, facing the service aisle. The existing PC
   // stands to the west, outside the two compact bands of residue.
   Rim(16031,2,245,73,28.522f,4.2032f,14.081f,0);
   Rim(16032,2,142,54,29.158f,4.2032f,13.55f,90);
   ServerDust134(host);
   // Leave the entire approach to Д043 open. Dirt only at the two
   // returns and along the short sides of the baseboard.
   Rim(16041,0,350,73,-16.961f,.0033f,12.531f,180);
   Rim(16042,0,236,96,-13.351f,.0033f,12.486f,180);
   Rim(16043,0,195,49,-16.285f,.0034f,13.381f,90);
   Rim(16044,0,237,50,-13.727f,.0034f,13.492f,-90);
   // Toolstand 1800 is yawed 187 degrees. The wiped sector points at
   // the jack, without drawing metallic dust beneath the tool itself.
   Rim(16051,1,307,74,38.838f,.0032f,64.405f,187);
   Rim(16052,1,226,52,46.443f,.0033f,60.576f,-5);
   // Two independent prints at the blower and the mouth of 43. There
   // is no continuous projection through the partition at the bend.
   Rim(16081,4,162,94,3.713f,-2.596f,-18.762f,-14);
   Rim(16082,3,111,85,2.632f,-2.596f,-14.560f,-44);

   // Derive the actual feet from the original kitchen_table, keeping
   // legs and decals in the same coordinate system as the ritual floor.
   var table=loose?loose.transform.Find("Watch_0 · kitchen_table"):null;
   if(!table)return;
   var centres=new Pt133[4];
   var counts=new int[4];
   var pivot=new Pt133(50.52f,-2.597f,12.26f);
   var undo=Quaternion.Euler(0,-45f,0);
   foreach(var f in table.GetComponentsInChildren<MeshFilter>(true)){
    if(!f.sharedMesh||!f.sharedMesh.isReadable)continue;
    var local=host.worldToLocalMatrix*f.transform.localToWorldMatrix;
    foreach(var v in f.sharedMesh.vertices){
     var p=local.MultiplyPoint3x4(v);
     var q=undo*(p-pivot);
     if(Mathf.Abs(q.y)>.024f||Mathf.Abs(q.x)<.61f||Mathf.Abs(q.z)<.22f)continue;
     int k=(q.x<0?0:1)+(q.z<0?0:2);
     centres[k]+=p;counts[k]++;
    }
   }
   int contacts=0;
   for(int k=0;k<4;k++)if(counts[k]>0){
    var p=centres[k]/counts[k];
    var s=new ScuffMask(72+k*7,53+k*4,15050+k);
    s.Residue133(k==2,true);
    Flat(s,15050+k,p.x,-2.5878f,p.z,45+12*k,.029f,.173f);
    contacts++;
   }
   PassageClimate.Log.LogInfo("Passazh surface 1505 feet="+contacts);
  }
 }
}

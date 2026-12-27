using System;
using System.IO;
using System.Globalization;
using UnityEngine;

// A deterministic numerical harness for the runtime math. No player loop,
// camera, BepInEx or Unity native calls. Pass -p:GameRoot=<SPT directory>.
internal static class FixedSky100 {
 internal static readonly Vector3 Direction = DirectionAt(27.19,147.85);
 static Vector3 DirectionAt(double pitch,double yaw){
  pitch*=Math.PI/180; yaw*=Math.PI/180;
  return new Vector3((float)(-Math.Cos(pitch)*Math.Sin(yaw)),(float)Math.Sin(pitch),
                     (float)(-Math.Cos(pitch)*Math.Cos(yaw)));
 }
}

internal static class Program {
 static readonly System.Random random=new System.Random(132);
 static float Range(float a,float b)=>a+(b-a)*(float)random.NextDouble();
 static float Number(string raw)=>float.Parse(raw,CultureInfo.InvariantCulture);
 static void Check(bool value,string detail){
  if(!value)throw new InvalidOperationException(detail);
 }
 static Vector3 Move(Vector3 p,float radius){
  double a=Range(0,6.284f);
  return p+new Vector3((float)Math.Sin(a)*radius,0,(float)Math.Cos(a)*radius);
 }
 static Subgrade132.Target Sample(Subgrade132 rule,Vector3 c){
  var h=new Vector3(.02f,.02f,.02f);
  var t=Subgrade132.Bind(c,h);
  rule.Test(ref t,c,h);
  return t;
 }
 static void Main(){
  var rule=new Subgrade132();
  var sun=FixedSky100.Direction;
  int[] counts=new int[7];
  var lines=File.ReadAllLines(Path.Combine(AppContext.BaseDirectory,"acousticLinks.tsv"));
  foreach(var row in lines){
   var f=row.Split('\t');
   if(row.StartsWith("#")||f.Length<9)continue;
   var stair=f[1].StartsWith("b:Л")?f[1]:f[2];
   if(!stair.StartsWith("b:Л"))continue;
   int i=int.Parse(stair.Substring(3))-1;
   var rect=ShadowCells131.Mouth(i);
   float x=Number(f[3]),z=Number(f[5]),angle=Number(f[6])*(float)Math.PI/180;
   float half=Number(f[7])*.5f,top=Number(f[4])+Number(f[8])*.5f;
   Check(half<=1.15f&&top<=-.3f,"Aperture exceeds the guarded opening at "+stair);
   var foot=new Vector3(x,-1,z);
   Check(ShadowCells131.Mask(foot)==0,"Missing stair guard at "+stair);
   Check(ShadowCells131.Mask(new Vector3(x,1.55f,z))!=ShadowCells131.Basement,
         "Stairs should keep basement shadows at "+stair);
   Check(ShadowCells131.Mask(new Vector3(x,6f,z))==0,"Upper stair transition");
   for(int j=0;j<3200;j++){
    // Trace backwards from the slab through a point just inside the open frame.
    float across=Range(-half,half);
    var link=new Vector3(x+across*(float)Math.Cos(angle),Range(top-.2f,top),
                         z-across*(float)Math.Sin(angle));
    var slab=new Vector3(Range(rect.x,rect.z),-.10f,Range(rect.y,rect.w));
    var eye=link+(link-slab)*Range(.6f,3.8f);
    if(eye.y>-.74f||eye.y< -2.55f)continue;
    var anchor=Move(eye,.99f)+new Vector3(0,Math.Min(.24f,-.75f-eye.y),0);
    if(ShadowCells131.Mask(anchor)!=6||ShadowCells131.Mask(eye)!=6)continue;
    rule.Reset();rule.Select(anchor,true,true);
    Check(rule.Active&&!rule.Moved(eye),"Unexpected portal refresh at "+stair);
    var target=slab+(slab-link)*Range(.2f,4f);
    var seen=Sample(rule,target);
    Check(seen.surface&&!seen.hidden&&!seen.cut,"Visible target clipped at "+stair);
    var caster=Sample(rule,target+sun*Range(.5f,25));
    Check(!caster.cut,"Missing shadow on a visible landing at "+stair);
    Check(!Sample(rule,slab+sun*Range(1,22)).cut,"Sun path lost at "+stair);
    counts[i]++;
   }
  }
  for(int j=0;j<counts.Length;j++)Check(counts[j]>100,"No coverage for stair "+(j+1));
  Console.WriteLine("Sightlines verified per stair: "+string.Join(", ",counts));

  var center=new Vector3(12.6758f,-1.0586f,11.3934f);
  var outside=new Vector3(20f,.9f,16f);
  Check(ShadowCells131.Mask(center)==6,"Corridor guard");
  rule.Reset();
  Check(!rule.Select(center,false,false),"Baseline mutated");
  Check(rule.Select(center,false,true),"Shadow mode");
  var item=Sample(rule,outside);
  Check(!item.hidden&&item.cut,"Shadow-only test");
  Check(rule.Select(center,true,true),"Combined mode");
  item=Sample(rule,outside);
  Check(item.hidden&&item.cut,"Early rejection");
  Check(rule.Moved(center+new Vector3(1.05f,0,0)),"Missed horizontal move");
  Check(rule.Moved(center-new Vector3(0,.27f,0)),"Missed crouch");
  Check(!rule.Moved(center+new Vector3(0,.20f,0)),"Unexpected upward refresh");
  Check(rule.Select(center,false,false),"Did not restore");
  item=Sample(rule,outside);
  Check(!rule.Active&&!item.hidden&&!item.cut,"Stale visibility on ascent");
  Check(!Subgrade132.Bind(new Vector3(35,-.3f,11.5f),new Vector3(.3f,.6f,.2f)).surface,
        "An object crossing the slab cannot be suppressed");
  Console.WriteLine("Shadow isolation, movement, return path and slab intersection OK");
 }
}

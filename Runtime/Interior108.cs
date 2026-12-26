using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The existing roof lookup has three spare channels. Rasterize room footprints
// per floor so a room under an office window never inherits the office's light.
internal static class Interior108 {
 static byte[] coverage;
 static int size;
 internal static byte[] Pack(byte[] depth,int width){
  if(depth.Length!=width*width)throw new ArgumentException("Expected square roof grid",nameof(depth));
  var rgba=new byte[depth.Length*4];
  for(int n=0;n<depth.Length;n++)rgba[n*4]=depth[n];
  size=width;
  var spans=new List<float>();
  using(var stream=typeof(Interior108).Assembly.GetManifestResourceStream("Passage.Rooms130"))
  using(var reader=new StreamReader(stream)){
   for(string line;(line=reader.ReadLine())!=null;){
    var s=line.Split('\t');
    if(FixturePlan130.Powered(s[0]))continue;
    int channel=s[0][0]=='b'?1:s[0][0]=='2'?3:2;
    var pts=new Vector2[(s.Length-1)/2];
    float Scale(string value)=>(float.Parse(value,CultureInfo.InvariantCulture)+80f)*width/160f;
    float min=width,max=0;
    for(int i=0;i<pts.Length;i++){
     var p=new Vector2(Scale(s[1+2*i]),Scale(s[2+2*i]));
     pts[i]=p;min=Math.Min(min,p.y);max=Math.Max(max,p.y);
    }
    for(int j=Math.Max(0,(int)min);j<Math.Min(width,Mathf.CeilToInt(max));j++){
     float z=j+.5f;
     spans.Clear();
     for(int i=0;i<pts.Length;i++){
      var a=pts[i];var b=pts[(i+1)%pts.Length];
      if((a.y>z)!=(b.y>z))spans.Add(a.x+(b.x-a.x)*(z-a.y)/(b.y-a.y));
     }
     spans.Sort();
     for(int i=0;i+1<spans.Count;i+=2)
      for(int x=Math.Max(0,Mathf.CeilToInt(spans[i]-.5f));x<Math.Min(width,spans[i+1]-.5f);x++)
       rgba[4*(j*width+x)+channel]^=255;
    }
   }
  }
  coverage=rgba;
  return rgba;
 }
 internal static bool Closed(Vector3 p){
  if(coverage==null||p.y>=8.89f)return false;
  int i=Mathf.FloorToInt((p.x+80)*size/160f),j=Mathf.FloorToInt((p.z+80)*size/160f);
  if(i<0||j<0||i>=size||j>=size)return false;
  int c=p.y<-.01f?1:p.y<4.19f?2:3;
  return coverage[4*(j*size+i)+c]!=0;
 }
 internal static void Clear()=>coverage=null;
}

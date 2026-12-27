using UnityEngine;

// Independent caster budgets. Keep shaft approaches, large facade casters
// and the shared two-sided structural depth meshes at all times.
internal static class ShadowCells131 {
 internal const byte Basement=1,Second=2,Third=4;
 // XZ extents rounded out from the seven basement stair polygons in rooms130.
 static readonly Vector4[] mouths={
  new Vector4(-60.24f,-3.74f,-45.32f,3.92f),new Vector4(-40.19f,-34.56f,-28.58f,-20.07f),
  new Vector4(-1.42f,-34.56f,10.19f,-20.07f),new Vector4(-23,18,-16.5f,25),
  new Vector4(2,12.8f,8,18),new Vector4(33,5,39,10.2f),new Vector4(-53,50,-47,58)
 };
 internal static Vector4 Mouth(int index)=>mouths[index];
 internal static bool Shaft(Vector3 c,float x,float z){
  foreach(var s in mouths)
   if(c.x+x>=s.x&&c.x-x<=s.z&&c.z+z>=s.y&&c.z-z<=s.w)return true;
  return false;
 }
 internal static byte Classify(Vector3 c,Vector3 h){
  if(h.x>3||h.z>3||h.y>2.6f)return 0;
  if(c.y+h.y<=-.135f&&c.y-h.y>=-4.25f)
   return Shaft(c,h.x+.65f,h.z+.65f)?(byte)0:Basement;
  if(c.y-h.y<4.17f||c.y+h.y>13.65f||c.x-h.x< -62||c.x+h.x>56||c.z-h.z< -40||c.z+h.z>40)return 0;
  return c.y-h.y>=8.74f?Third:Second;
 }
 internal static byte Mask(Vector3 eye){
  // On the stairs retain the basement and the first return flight. Never
  // remove a visible top-storey caster seen through a stair window.
  if(eye.y>=.74f){
   if(!Shaft(eye,3,3))return Basement;
   return eye.y<2.45f&&Shaft(eye,0,0)?Third:(byte)0;
  }
  if(eye.y<=-.74f&&!Shaft(eye,2.4f,2.4f))return Second|Third;
  return 0;
 }
}

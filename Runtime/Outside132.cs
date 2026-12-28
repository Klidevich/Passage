using System.Collections.Generic;
using UnityEngine;
using V132=UnityEngine.Vector3;

internal static partial class LocalLibrary {
 sealed partial class LocalSet09 {
  // D194 is the checkpoint door. Its sign is installed by Inside132.
  // The desk sits on the existing s:25-03 pallet (top 0.22, 1.20 x 0.82)
  // to the right of that opening, behind the drive and clear of its trigger.
  // All four references also occur in yard.tsv. They must stay with their
  // parent desk, never enter the loot roll or follow the departing vehicle.
  static IEnumerable<string[]> DispatchDesk132(){
   yield return "5\t88626\tMetal_table_01\tDispatch132_Table\tyard\t-67.16\t0.22\t46.465\t0\t1.1\t0.68\t0.78\t-\tvisual".Split('\t');
   yield return "201\t25460\tPhone_disk_01\tDispatch132_Phone\tyard\t-67.42\t1.001\t46.53\t167\t0.373\t0.205\t0.157\t-\tvisual".Split('\t');
   yield return "43\t75715\tnotebook\tDispatch132_Book\tyard\t-66.99\t1.001\t46.36\t-12\t0.264\t0.223\t0.036\t-\tvisual".Split('\t');
   yield return "11\t30810\tPaper_cup_06\tDispatch132_Cup\tyard\t-66.81\t1.001\t46.62\t22\t0.075\t0.075\t0.086\t-\tvisual".Split('\t');
  }

  // Only existing full-detail vegetation from yard.tsv. All four roots
  // are in the outer band of s:19, clear of the three paved approaches.
  static IEnumerable<string[]> GardenMargin132(){
   yield return "25\t182519\tgrass02\tGarden132_Lawn1\tyard\t-12.47\t-0.017\t-18.09\t159\t0.405\t0.377\t0.177\t-\tplant".Split('\t');
   yield return "17\t90675\tfern02\tGarden132_Fern1\tyard\t-12.08\t-0.015\t-18.36\t34\t0.424\t0.394\t0.185\t-\tplant".Split('\t');
   yield return "25\t182519\tgrass02\tGarden132_Lawn2\tyard\t-11.78\t-0.012\t-18.27\t266\t0.322\t0.300\t0.141\t-\tplant".Split('\t');
   yield return "17\t90675\tfern02\tGarden132_Fern2\tyard\t-10.31\t-0.015\t-18.98\t103\t0.378\t0.351\t0.164\t-\tplant".Split('\t');
  }

  // PassazhMeadow.Patch.Blade packs five vertices per blade with two
  // ground vertices followed by two middle vertices and the tip. Preserve
  // root spacing, blade width, UVs and the generator's exclusion zones.
  void TrimWalk132(MeshFilter bed){
   if(!bed||!bed.sharedMesh)return;
   Mesh mesh=bed.sharedMesh;
   if(!mesh.isReadable||mesh.vertexCount==0||mesh.vertexCount%5!=0)return;
   var box=mesh.bounds;
   bool square=box.min.x< -56&&box.max.x> -72&&box.min.z<1&&box.max.z> -59;
   bool court=box.max.x> -42&&box.min.x<12&&box.min.z<4.2f&&box.max.z> -22;
   bool rear=box.max.z>66&&box.min.z<73;
   if(!square&&!court&&!rear)return;
   var vertices=mesh.vertices;
   var uv=mesh.uv;
   if(uv.Length!=vertices.Length)return;
   bool changed=false;
   for(int i=0;i<vertices.Length;i+=5){
    // Leave unrecognised mesh layouts unchanged, including reordered vertices.
    if(uv[i].y!=0||uv[i+1].y!=0||Mathf.Abs(uv[i+2].y-.59f)>.01f||
       Mathf.Abs(uv[i+3].y-.59f)>.01f||uv[i+4].y!=1)return;
    V132 foot=(vertices[i]+vertices[i+1])*.5f;
    float x=foot.x,z=foot.z,scale;
    if(rear&&Mathf.Abs(x+58.55f)<2.15f&&z>66&&z<67.65f){
     // North boiler downpipe ends at x=-58.55, z=66.436.
     float spread=.14f+.16f*(z-66)+.06f*Mathf.Sin(21*z);
     float dry=Mathf.SmoothStep(0,1,(Mathf.Abs(x+58.55f)-spread)/.32f);
     float fade=Mathf.SmoothStep(0,1,(z-67.03f)/.62f);
     scale=1-.78f*dry*(1-fade)*(1-Mathf.SmoothStep(0,1,(Mathf.Abs(x+58.55f)-1.4f)/.75f));
    }else if(rear&&z>66&&z<73){
     // Follow PassazhMeadow.RearTraffic around the two service spurs.
     float track=68.16f+.53f*Mathf.Sin(.163f*x)+.29f*Mathf.Sin(.34f*x+1);
     float gap=Mathf.Min(Mathf.Abs(x+36.5f),Mathf.Abs(x-32));
     if(gap>5||z>track+1.6f)continue;
     float part=Mathf.SmoothStep(0,1,(z-track+.86f)/1.57f);
     float wheel=Mathf.Min(Mathf.Abs(gap-.82f)+part,Mathf.Abs(Mathf.Abs(z-track)-.82f)+1-part);
     float tyre=Mathf.SmoothStep(0,1,(wheel-.09f)/.38f);
     float edge=Mathf.SmoothStep(0,1,(gap-2.8f)/2.2f);
     scale=Mathf.Lerp(.08f+tyre*(.46f+.45f*Mathf.PerlinNoise(x*1.6f+73,z*1.9f)),1,edge);
    }else if(x> -65&&x< -58&&z> -3&&z<3.2f){
     // Turn from x=-62 towards D076, with a loose outer verge.
     float side=z+.551f-.123f*(x+60.21f);
     float breadth=side>0?.94f+.38f*Mathf.PerlinNoise(x*2+151,z+6):1.24f;
     float bend=Mathf.SmoothStep(0,1,(Mathf.Abs(side)-breadth)/1.44f);
     float path=Mathf.SmoothStep(0,1,(Mathf.Abs(x+62)-1.12f)/1.28f);
     scale=Mathf.Lerp(.075f,1,Mathf.Min(bend,path));
    }else if(square&&x< -56&&x> -72&&z<1&&z> -59){
     // Both paths are two metres wide. Round the worn corners where
     // pedestrians cut between the L1 walk and the west exit.
     float north=Mathf.Abs(x+62);
     float west=z+38.06f;
     float dist=Mathf.Min(north,Mathf.Sqrt(west*west+Mathf.Pow(Mathf.Max(0,x+57),2)));
     if(dist>2.9f)continue;
     float border=Mathf.PerlinNoise(x*.84f+79,z*.91f+77);
     float wear=dist-.45f*border;
     float verge=Mathf.SmoothStep(0,1,(wear-.84f)/1.31f);
     scale=.12f+.88f*verge;
    }else if(court){
     float radius=Mathf.Sqrt((x+15)*(x+15)+(z-5)*(z-5));
     if(z>4.2f||radius<8.8f||radius>26.2f)continue;
     // Both curved frontages are cut close. A variable strip remains
     // around the old birch and along the sheltered beds between them.
     float margin=Mathf.Min(radius-8.8f,26.2f-radius);
     float growth=Mathf.PerlinNoise(x*.36f+59,z*.48f+26);
     float bedEdge=Mathf.SmoothStep(0,1,(margin-.7f)/2.45f);
     // Only cut back the underlying lawn. Taller accents are the client
     // meshes placed by GardenMargin132, never extruded or generated tufts.
     scale=Mathf.Lerp(.48f,.76f+.24f*Mathf.SmoothStep(0,1,(growth-.24f)*1.89f),bedEdge);
     if(x> -3&&z> -9){
      // s:18, only retain full height in isolated sheltered pockets.
      float street=Mathf.SmoothStep(0,1,(radius-19.8f)/5.65f);
      float inner=Mathf.SmoothStep(0,1,(growth-.54f)*5.5f)*bedEdge;
      float weight=Mathf.SmoothStep(0,1,Mathf.Min(x+3,z+9)*.58f);
      scale=Mathf.Lerp(scale,Mathf.Lerp(.6f+.4f*inner,.22f,street),weight);
     }
     scale=Mathf.Min(scale,.33f/Mathf.Max(.001f,vertices[i+4].y-foot.y));
    }else continue;
    if(Mathf.Abs(scale-1)<.01f)continue;
    V132 mid=(vertices[i+2]+vertices[i+3])*.5f;
    V132 shift=(mid-foot)*(scale-1);
    vertices[i+2]+=shift;vertices[i+3]+=shift;
    vertices[i+4]=foot+(vertices[i+4]-foot)*scale;
    changed=true;
   }
   if(!changed)return;
   var local=Temp(UnityEngine.Object.Instantiate(mesh));
   local.name=mesh.name;
   local.vertices=vertices;
   local.RecalculateBounds();
   var bounds=local.bounds;
   bounds.Expand(.06f);
   local.bounds=bounds;
   bed.sharedMesh=local;
  }

  sealed partial class ScuffMask {
   // Local masks on existing level surfaces. They share the original
   // brush's colour jitter and seed but have no blood or wet paint.
   public void Grit132(int grains,float strength,float angle,bool mineral=false,float fan=0,float turnRadius=0){
    var light=mineral?new Color32(124,119,110,255):new Color32(153,129,91,255);
    var dark=mineral?new Color32(76,72,67,255):new Color32(102,86,67,255);
    for(int i=0;i<grains;i++){
     float along=Range(-1,1);
     float side=Range(-1,1)*Range(.28f,.98f);
     float y=along*.46f*Height;
     float x=(side*.39f*(1-fan*(1-along)*.5f)+along*.063f)*Width;
     if(turnRadius>0){
      // D200: both masks are centred 1 m out from the threshold and
      // 7 cm inside their tangents. Use the same centre for both arcs.
      float run=1f+y;
      x=side*.094f+.07f+Mathf.Sqrt(turnRadius*turnRadius-run*run)-turnRadius;
     }
     float size=.003f+.023f*Mathf.Pow(Range(0,1),4);
     float load=strength*(1-.5f*Mathf.Abs(along))*Range(.58f,1.12f);
     Mark(x,y,size,size*Range(.36f,.88f),angle+Range(-.4f,.4f),i%4==0?dark:light,load);
    }
   }

   public void Edge132(bool pickup){
    var paint=pickup?new Color32(181,142,71,255):new Color32(183,167,122,255);
    // Broken curb stripe, not a second payment rectangle. The lighter
    // path variant follows the joints in the square's half-metre paving.
    for(float x=-Width*.47f;x<Width*.47f;x+=.006f){
     float u=Mathf.Abs(x);
     bool skip=pickup?(x>-.48f&&x<-.29f||x>.47f&&x<.52f):
       Mathf.Abs(x-Mathf.Round(x*2)*.5f)<.015f;
     if(skip||Range(0,1)<.15f)continue;
     float wear=.32f+.56f*Mathf.PerlinNoise(x*7+17,30);
     for(float y=-.052f;y<.052f;y+=.009f){
      if(Range(0,1)<.17f+u*.14f)continue;
      Mark(x,y,.012f,.008f,0,paint,wear*Range(.61f,1.13f),.61f);
     }
    }
   }
  }

  void EntryWear132(System.Action<ScuffMask,string,V132,V132,V132> paint){
   var right=V132.right;var ahead=V132.forward;
   // At-grade receiving gate D074, 3.8 m wide, centred on (-2.5,18).
   // Three independent prints stop on their own side of the door sill.
   var edge=new ScuffMask(432,216,7401);
   edge.Grit132(1920,.94f,1.41f);
   edge.Boot(-.18f,.12f,3.08f,-1,.87f,false);
   paint(edge,"Receiving grit 1",new V132(-2.51f,.005f,18.75f),right,ahead);
   var foot=new ScuffMask(300,220,7402);
   foot.Grit132(795,.70f,1.57f);
   foot.Boot(.09f,.17f,3.04f,1,.86f,false);
   foot.Boot(-.12f,-.21f,3.21f,-1,.58f,false);
   paint(foot,"Receiving grit 2",new V132(-2.55f,.005f,17.29f),right,ahead);
   var dust=new ScuffMask(196,140,7403);
   dust.Grit132(176,.53f,1.61f);
   paint(dust,"Receiving grit 3",new V132(-2.63f,.005f,16.53f),right,ahead);

   // Two shortened transfers on the level tiles before the L1 threshold.
   var stair=new ScuffMask(352,202,7601);
   stair.Grit132(535,.64f,.16f);
   stair.Boot(-.28f,-.113f,-1.62f,-1,.92f,false);
   stair.Boot(.226f,.102f,-1.45f,1,.67f,false);
   paint(stair,"West stair tread",new V132(-61.76f,.044f,-.58f),right,ahead);

   // End the crossing at X -65, the eastern side of Passage_Square.
   // The dry paint touches only the pavers, never the lawn.
   var cross=new ScuffMask(504,50,1002);
   cross.Edge132(false);
   paint(cross,"West path end",new V132(-65.07f,.044f,-38.06f),ahead,-right);
   // North edge of the service pickup lane, parallel to the car's path.
   var taxi=new ScuffMask(778,53,1005);
   taxi.Edge132(true);
   paint(taxi,"Worn pickup curb",new V132(-65.85f,.005f,43.84f),right,ahead);
   void Grit(int seed,float x,float y,float z,float width,float depth,int amount,float alpha,
      float yaw=0,bool mineral=false,float fan=0,float turnRadius=0){
    var q=Quaternion.Euler(0,yaw,0);
    var patch=new ScuffMask(Mathf.RoundToInt(width*256),Mathf.RoundToInt(depth*256),seed);
    patch.Grit132(amount,alpha,1.56f,mineral,fan,turnRadius);
    paint(patch,"Surface deposit "+seed,new V132(x,y,z),q*right,q*ahead);
   }
   // Keep the swept boiler entrance (-65 to -54) and drain at -50.5 clear.
   Grit(17041,-52.24f,.005f,45.31f,.23f,1.86f,906,.66f,89);
   Grit(17042,-49.04f,.005f,45.29f,.27f,1.47f,693,.75f,91);
   Grit(17043,-66.24f,.005f,45.30f,.19f,.93f,380,.59f,88);
   Grit(17061,30.11f,.005f,-24.86f,.29f,.41f,247,.76f,-16);
   Grit(17062,30.72f,.005f,-26.18f,.31f,.53f,362,.82f,21);
   Grit(17063,36.22f,.005f,-7.12f,.29f,.41f,198,.67f,57);
   // L7. Keep each brush several centimetres inside its own tread.
   Grit(17051,-49.36f,.005f,51.25f,.76f,.53f,945,.85f);
   Grit(17052,-49.27f,-.158f,51.797f,.53f,.21f,309,.71f);
   Grit(17053,-49.42f,-.3205f,52.13f,.46f,.19f,121,.58f);
   // The narrow end starts below the low bevel of kerb 10. Run out
   // onto the apron, away from the riser. Keep the remnant on slab 10
   // under the bench in Transit_003, clear of the baggage to the west.
   Grit(17071,43.60f,.005f,-56.20f,.49f,.65f,1023,.71f,0,fan:.78f);
   Grit(17072,46.58f,.073f,-59.19f,.17f,.82f,274,.65f,90);
   // Lateral foot of the repair bench. Stay west of b:32-N2.
   Grit(17081,-49.19f,-2.594f,-3.28f,.42f,.38f,371,.69f,-12,fan:.4f);
   // Roof r:02, in the existing scatter of broken masonry.
   Grit(17101,-22.53f,8.906f,15.08f,.48f,.61f,582,.67f,9,mineral:true);
   // Vaz_2109_Crush LOD0: rear track 1.418 m, wheelbase 2.469 m.
   // A gentle 12.2 degree steer puts the rear axle on an 11.4 m arc.
   const float halfTrack=.709f, radius=11.4f, centreX=56f-.07f;
   Grit(17031,centreX-halfTrack,.005f,37f,.42f,1.58f,1370,.82f,turnRadius:radius-halfTrack);
   Grit(17032,centreX+halfTrack,.005f,37f,.42f,1.58f,1491,.87f,turnRadius:radius+halfTrack);
   Grit(17033,56.767f,.005f,37.76f,.25f,.31f,237,.75f,64,fan:.72f);
  }
 }
}

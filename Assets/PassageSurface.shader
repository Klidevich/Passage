Shader "Passage/Faceted"
{
 Properties {
  _MainTex ("Colour",2D)="white"{}
  _Relief ("Normal",2D)="bump"{}
  _Rough ("Roughness",2D)="white"{}
  _Metal ("Metal",Range(0,1))=0
  _Patina ("Wear and damp",Range(0,1))=0
  _Brick09 ("Masonry",2D)="white"{}
  _Fragile ("Plaster",Float)=0
  _Aggregate28 ("Local wear",2D)="gray"{}
  _StoneN28 ("Local relief",2D)="bump"{}
  _Wear28 ("Surface detail",Float)=0
  _Depth28 ("Detail relief",Float)=0
  _Role28 ("Facing",Float)=0
  _Slab126 ("Outside paving / garage",Float)=0
  _StairStone ("Public stair finish",Float)=0
  _YardPaving ("Street floor number",Float)=0
  _Finish47 ("Weathering class",Float)=0
  _Gain ("Normal strength",Range(0,2))=.72
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows addshadow vertex:vertTone92
  // Keep the original fragment test for any material touching the cutout.
  // The other opaque draws and their shadow passes have no discard path.
  #pragma multi_compile_local __ PASSAGE_SOLID102 PASSAGE_SIMPLE108 PASSAGE_DRY109
  #if defined(PASSAGE_SIMPLE108)
   #define PASSAGE_SOLID102 1
  #endif
  #include "UnityCG.cginc"
  sampler2D _MainTex,_Relief,_Rough,_Brick09;
  sampler2D _Aggregate28,_StoneN28;
  half _Wear28,_Depth28,_Role28;
  half _Slab126;
  half _YardPaving,_StairStone;
  half _Fragile, _Finish47;
  half _PassazhSky;
  half _PassazhRain;
  // Only runtime instances in the fixed dry scene can select these.
  #if defined(PASSAGE_SOLID102) || defined(PASSAGE_DRY109)
   #define _PassazhRain 0.0
  #endif
  sampler2D _PassazhRoof92;
  #define PASSAGE_STRUCTURE 1
  #include "Indoor104.cginc"
  #include "MaterialDetail110.cginc"
  half _Metal,_Gain,_Patina;
  #if defined(PASSAGE_SOLID102)
  sampler2D _PassageGrain102;
  #endif
  // The simple variant is used only by static material instances with no
  // plaster, patina, wear, finish or per-renderer overrides.
  #if defined(PASSAGE_SIMPLE108)
   #define _Fragile 0.0
   #define _Wear28 0.0
   #define _Finish47 0.0
   #define _Patina 0.0
  #endif
  float noiseP(float2 p){
   float2 cell=floor(p),f=frac(p);
   f=f*f*(3-2*f);
   #if defined(PASSAGE_SOLID102)
   // Bilinear sampling performs the same four-corner interpolation.
   // Explicit LOD 0 preserves high frequencies on distant surfaces.
   return tex2Dlod(_PassageGrain102,float4((cell+f+.5)*(1./2048.),0.,0.)).r;
   #else
   float4 key=(cell.x+float4(0,1,0,1))*37.39+(cell.y+float4(0,0,1,1))*97.93;
   float4 k=frac(sin(key)*4181.548);
   return lerp(lerp(k.x,k.y,f.x),lerp(k.z,k.w,f.x),f.y);
   #endif
  }
  // Fade a world-locked octave to its mean once it spans less than a pixel.
  float band126(float2 p,float span,float hz){
   return lerp(noiseP(p*hz),.5,smoothstep(.32,1.14,span*hz));
  }
  // Use metres along the wall and metres above ground. A height offset
  // added to XZ collapses to a diagonal line on some of the curved bays.
  float2 wallMetres159(float3 w,float3 normal,out bool curved){
   curved=false;
   float2 d=w.xz-float2(-15.,5.);
   float r=length(d);
   if(d.y<0 && (abs(r-42.)<.6 || abs(r-27.)<.6) &&
      abs(dot(normal.xz,d))>.96*r*length(normal.xz)){
    curved=true;
    return float2((r>35.?42.:27.)*atan2(d.x,-d.y),w.y);
   }
   float u=w.x-w.z;
   if(abs(normal.x*normal.z)>.35*dot(normal.xz,normal.xz))
    u=(normal.x*normal.z<0?w.x+w.z:u)*.70710678;
   return float2(u,w.y);
  }
  // Old strikes on rendered masonry. Fixed seed per site. The radius is
  // measured from the impact, never from a texture level or camera.
  void strike159(float2 m,float2 cell,float amount,float span,inout SurfaceOutputStandard o){
   UNITY_BRANCH if(amount>.001 && dot(m,m)<.0064 && span<.095){
    float2 s=cell*13.7+float2(7.23,29.8);
    float size=.79+.46*noiseP(s);
    float2 v=m/size;
    float a=max(.00065,.48*span/size);
    float2 dir=v*rsqrt(max(1.e-9,dot(v,v)));
    float chips=noiseP(s+dir*3.27+v*74.);
    float grit=noiseP(s.yx+v*186.);
    float d=length(v);
    float lip=.031+.023*(chips-.5)+.011*(grit-.5);
    float broken=1.-smoothstep(lip-a,lip+a,d);
    float bore=.010+.005*(grit-.5)+.004*(chips-.5);
    float core=1.-smoothstep(bore-a,bore+a,d);
    float weight=smoothstep(.035,.65,amount)*(1.-smoothstep(.021,.095,span));
    float slope=dot(dir,float2(.38,.93));
    float bevel=smoothstep(.003,.012,d)*(1.-smoothstep(.013,.029,d));
    half3 rock=lerp(o.Albedo,half3(.33,.282,.214),.63);
    rock*=.62+.48*grit+.18*chips+.43*slope*bevel;
    half3 pit=lerp(rock,half3(.017,.012,.008)*(.53+.54*grit),core);
    o.Albedo=lerp(o.Albedo,pit,broken*weight);
    o.Normal=normalize(o.Normal-half3(dir,0)*(.36*bevel*weight*broken*(1.-smoothstep(.004,.016,span))));
    o.Smoothness=lerp(o.Smoothness,.066,weight*broken);
   }
  }
  // Local coordinates match the three shaded sitting areas in PassazhCourt.
  // Gradually lose grass colour towards seats and footsteps on the SAME surface.
  float gardenTread(float2 rel,float2 axis,float4 bay,float shoulder){
   float2 d=float2(dot(rel,axis),dot(rel,float2(-axis.y,axis.x))*sign(shoulder));
   float2 seat=(d-bay.xy)/bay.zw;
   float path=abs(d.x-bay.x-shoulder*saturate((bay.y-d.y)/bay.w));
   return min((length(seat)-1.)*bay.w,max(path-.28,abs(d.y-bay.y*.5)-bay.y*.5));
  }
  // Distances in metres. Only modify the diffuse surface below the rain pass.
  half3 yardPaving(float2 p,float span,half3 baseTint){
   half id=_YardPaving;
   half3 result=baseTint;
   float grit=band126(p,span,21.)-.5;
   float dirt=band126(p,span,1.58)-.5;
   UNITY_BRANCH if(id>=18. && id<=23.){
    // Mature birch beds, then the narrow bitumen paths under the galleries.
    float2 rel=p-float2(-15.,5.);
    float ring=length(rel);
    float broad=band126(p+7.,span,.51)-.5;
    float width=min(abs(dot(rel,float2(.122,-.993))),
                    abs(.857*abs(rel.x)+.515*rel.y));
    if(id<=20.){
     float worn=min(gardenTread(rel,float2(-.99255,-.12187),float4(16.9,3.50,1.94,1.19),.43),
                min(gardenTread(rel,float2(-.51504,-.85717),float4(18.3,4.75,1.53,1.61),-.89),
                    gardenTread(rel,float2(.51504,-.85717),float4(21.3,3.55,1.86,1.19),-.70)));
     float mottling=.44*dirt+.17*grit+.29*broad;
     float shoulder=smoothstep(-.47,.69,worn+mottling);
     float grass=smoothstep(-.46,.32,broad+mottling)*(.14+.86*shoulder);
     grass*=smoothstep(-.17,.71,min(min(27.-ring,ring-8.),width-1.82)+.43*mottling);
     float grain=band126(p+31.,span,58.)-.5;
     result=lerp(half3(.146,.111,.067),half3(.105,.122,.049),grass);
     result*=.99+.39*grit+.24*grain+.31*dirt+.25*broad;
    }else{
     float edge=smoothstep(1.47,1.94,width+.29*dirt+.14*grit);
     float split=abs(frac((ring+.27*dirt+.082*grit)*.192)-.5);
     float crack=(1.-smoothstep(.001,.008+.17*span,split))*saturate(.07/max(.001,span));
     result=lerp(half3(.095,.089,.079),half3(.131,.097,.058),edge);
     result*=.97+.39*grit+.26*dirt+.18*broad-.41*crack;
    }
   }else if(id==10.||id==11.||id==14.||id>=24.){
    // Truck aprons use long precast panels. Smaller, warmer concrete bays
    // under the parts stalls with a worn central service aisle.
    bool market=id==14.;
    float2 pitch=market?float2(3.4,3.):id==11.?float2(5.,4.):float2(6.,3.);
    float2 grid=(p-(market?float2(30.,-37.):id==11.?float2(-5.,18.):float2(-66.,13.)))/pitch;
    float slab=noiseP(floor(grid)*3.17)-.5;
    float2 edges=(.5-abs(frac(grid)-.5))*pitch;
    float edge=min(edges.x,edges.y);
    float cut=(1.-smoothstep(.007,.027+.66*span,edge))*saturate(.034/max(span,.001));
    float spall=1.-smoothstep(.015,.107,edge+.09*grit+.08*dirt);
    float stain=market?smoothstep(1.3,4.,abs(p.y+22.)):smoothstep(.09,.48,dirt+.26*grit);
    half3 aggregate=market?half3(.145,.116,.087):half3(.149,.142,.124);
    result=(baseTint*.84+aggregate*.37)*(1.+.27*slab+.19*grit+.15*dirt-.19*stain)
      *(1.-.54*cut-.21*spall);
   }else{
   // Follow each road axis. Do not lay a stripe or a track over the paint.
   float2 local=id==17.?p.yx-float2(0.,70.5):p-float2(0.,id==9.?42.:id==13.?-52.:id==15.?-47.:-69.);
   float lane=id==13.?1.37:id==16.?2.42:id==15.?0.:1.91;
   float track=abs(abs(abs(local.y)-lane)-.81+.08*dirt);
   float wheel=1.-smoothstep(.065,.34+span,track);
   // Saw-cut repairs with rough edges and irregular spacing along each lane.
   float2 block=(local+float2(4.,0.))/float2(11.,4.);
   float seed=noiseP(floor(block)*7.31+12.);
   float2 box=abs((frac(block)-float2(.26+.47*seed,.68-.36*seed))*float2(11.,4.))
     -float2(.62+1.53*seed,.44+.39*seed);
   float rim=max(box.x,box.y)+.11*dirt+.05*grit;
   float repair=(1.-smoothstep(-.02,.04+span,rim))*smoothstep(.48,.57,seed);
   half3 bitumen=id==9.?half3(.89,.84,.795):id==13.?half3(1.06,1.01,.944):half3(.94,.965,.981);
   result=baseTint*bitumen*(1.+.21*grit+.14*dirt-wheel*(.15+.19*dirt)-.32*repair);
   UNITY_BRANCH if(id==9.){
    // Utility trench crossing both lanes, with sealed saw cuts at each
    // shoulder. Leave worn asphalt showing through the older infill.
    float joint=min(abs(local.x+31.7+.033*local.y)-.56,
                    abs(local.x-22.6-.046*local.y)-.82)+.046*dirt+.023*grit;
    float fill=1.-smoothstep(-.032,.044+span,joint);
    float tar=(1.-smoothstep(.011,.042+.49*span,abs(joint)))*saturate(.07/max(.001,span));
    result=lerp(result,baseTint*half3(.641,.637,.605)*(1.+.42*grit+.22*dirt-.13*wheel),fill);
    // Dirt accumulates at the shoulders. The three maintenance covers
    // share one underground alignment south of the centreline.
    float lip=smoothstep(3.03,3.83,abs(local.y)+.27*dirt+.14*grit);
    float lateral=min(abs(local.x+53.7),min(abs(local.x+8.1),abs(local.x-34.85)));
    float halo=length(float2(lateral,local.y+1.69))+.067*dirt+.024*grit;
    float collar=1.-smoothstep(.475,.55+span,halo);
    result*=1.-.33*tar-.28*collar;
    result=lerp(result,result*half3(1.09,.93,.76),lip*saturate(.72+dirt+.31*grit));
    // Two metres on, four off, with bare bitumen where the trench was
    // patched after painting. Stop before the eastern intersection.
    float dash=abs(frac((local.x+74.)/6.)-.5)*6.-1.;
    float edge=max(dash,abs(local.y)-.055)+.026*grit+.035*dirt;
    float aa=clamp(.65*span,.006,.12);
    float mark=(1.-smoothstep(-aa,aa,edge))*saturate(.11/max(.001,span));
    float wear=saturate(.55+.98*dirt+.82*grit);
    mark*=smoothstep(-75.,-73.,local.x)*(1.-smoothstep(61.,63.,local.x));
    result=lerp(result,half3(.377,.354,.287),mark*wear*(1.-fill)*(1.-.84*repair));
   }
   }
   return result;
  }
  // r:07 uses 600 mm precast flags. The joints, chipped lips and water
  // use the same coordinates, including on the cut flags at either end.
  void terracePaving47(float2 p,float span,half rain,inout SurfaceOutputStandard o){
   float2 grid=(p-float2(-15.,-37.))/.60;
   float2 sides=(.5-abs(frac(grid)-.5))*.60;
   float edge=min(sides.x,sides.y);
   float tile=noiseP(floor(grid)*3.17)-.5;
   float age=band126(p,span,.81)*.61+band126(p,span,3.8)*.39;
   float grain=band126(p,span,37.)-.5;
   float chip=band126(p,span,12.7);
   float lip=edge-.013*smoothstep(.57,.86,chip+grain*.25);
   float joint=(1.-smoothstep(.003,.007+span*.65,lip))*saturate(.014/max(span,.001));
   float bevel=(1.-smoothstep(.006,.019+span*.4,lip))*saturate(.038/max(span,.001));
   // Existing broken outlet r:07-01 and the low side of the crescent.
   float drain=length((p-float2(-7.20,-34.60))*float2(1.,1.4));
   float rim=42.-length(p-float2(-15.,5.));
   float runoff=max(1.-smoothstep(.32,1.35,drain+.32*(age-.5)),1.-smoothstep(.10,.71,rim+.21*(chip-.5)));
   float stain=smoothstep(.46,.79,age+.13*grain+.24*runoff);
   float wet=saturate(rain*2.35)*smoothstep(.40,.81,age+.20*joint+.34*runoff);
   half3 flag=lerp(half3(.253,.225,.188),half3(.122,.108,.088),stain);
   flag*=1.+tile*.19+grain*.23+.10*(chip-.5);
   o.Albedo=flag*(1.-.56*joint-.15*bevel-.17*runoff-.23*wet);
   o.Metallic=0;
   o.Smoothness=.147+.038*tile+.28*wet;
   o.Normal=normalize(half3(o.Normal.xy*(.32-.23*wet),o.Normal.z));
  }
  struct Input { float3 worldPos; float2 uv_MainTex; float4 color:COLOR; float facing:VFACE; float2 irradianceUv92; };
  void vertTone92(inout appdata_full v,out Input data) {
   UNITY_INITIALIZE_OUTPUT(Input,data);
   #if defined(LIGHTMAP_ON) && !defined(UNITY_PASS_META)
    data.irradianceUv92=v.texcoord1.xy*unity_LightmapST.xy+unity_LightmapST.zw;
   #endif
  }
  half4 _PassazhResponse92;
  half4 _PassageTest97;
  void surf(Input i,inout SurfaceOutputStandard o){
   #if defined(UNITY_PASS_SHADOWCASTER) && (defined(PASSAGE_SOLID102) || defined(PASSAGE_DRY109))
    o.Alpha=1.;return;
   #endif
   // World coordinates, independent of the player's room. Outside stays wet through a window.
   float2 coverUv92=(i.worldPos.xz+80.)/160.;
   float ceiling92=tex2D(_PassazhRoof92,coverUv92).r*25.5-5.;
   // Exterior faces of the seven roof enclosures straddle the texel
   // boundary of the overhead cover mask. The interior has its own wall.
   if(i.facing>0 && i.worldPos.y>8.85 && _Finish47>2.5 && _Finish47<3.5 &&
      _Role28>2.5 && _Role28<3.5) ceiling92=-5.;
   half localRain92=_PassazhRain*lerp(1.,step(ceiling92,i.worldPos.y+.12),saturate(_PassazhResponse92.x));

   float3 plane126=cross(ddy(i.worldPos),ddx(i.worldPos));
   float span126=max(length(ddx(i.worldPos.xz)),length(ddy(i.worldPos.xz)));
   float filter126=max(length(ddx(i.worldPos)),length(ddy(i.worldPos)));
   float wallFacing108=abs(plane126.y)*rsqrt(max(dot(plane126,plane126),1.e-20));
   bool wall159=_Role28>2.5 && _Role28<3.5 && wallFacing108<.43;
   bool shell159=wall159 && _Role28>3.2 && _Role28<3.3;
   float2 metres159=float2(i.worldPos.x-i.worldPos.z,i.worldPos.y);
   bool curved=false;
   UNITY_BRANCH if(wall159)metres159=wallMetres159(i.worldPos,plane126,curved);
   // Keep the continuous 161 finish on the radial gallery. On flat walls
   // the worn areas reveal the authored plaster, including its local tint.
   bool solidArc=shell159 && curved;
   bool flatShell=shell159 && !curved;
   o.Metallic=_Metal*.6;
   o.Normal=half3(0,0,i.facing>0?1:-1);
   o.Albedo=0;
   o.Smoothness=.092;
   UNITY_BRANCH if(!solidArc || i.worldPos.y<.414){
   float2 uv=wall159 && !flatShell?metres159*.25:i.uv_MainTex;
   // Each physical brick has one clay face. The atlas also contains
   // mortar lines which must not repeat inside a single brick.
   float2 sample119=uv;
   bool masonry121=_Role28<-.5&&_Role28> -1.5;
   bool plank121=_Role28< -1.5;
   UNITY_BRANCH if(masonry121){
    // UV islands share the same dimensions but differ in flat vertex tint.
    // Select a clay tile per tint, inset from the 32 x 10.67 px mortar grid.
    // Every second row has the same half-brick offset as the bottom row.
    float2 tile121=floor(frac(i.color.rg*float2(21.3,36.7))*float2(15.,24.));
    float2 origin121=float2(20.,2.15)+tile121*float2(32.,512./24.);
    sample119=(origin121+saturate(uv/float2(.1902,.0662))*float2(24.,6.))*(1./512.);
   }else UNITY_BRANCH if(plank121){
    // Each row has two 256 texel planks staggered by ~94.6 texels.
    // Keep a whole face between cuts. At 0.81 the U derivative was
    // 3.68 times V, forcing the cross-grain detail into a coarse mip.
    float strip121=floor(frac(i.color.r*13.7)*14.);
    float cut122=frac((strip121-13.)*(94.6/256.))*.5;
    sample119=float2(cut122+12./512.+uv.x*.285,(strip121+.12+.76*saturate(uv.y/.2464))/14.);
   }
   float3 N=tex2D(_Relief,sample119).rgb*2-1;
   #if !defined(UNITY_COLORSPACE_GAMMA)
    N=LinearToGammaSpace(max(0,(N+1)*.5))*2-1;
   #endif
   N.y*=-1;
   o.Normal=normalize(float3(N.xy*_Gain,max(.45,N.z)))*(i.facing>0?1:-1);
   // Recover a small part of the detail lost at scaled render resolution.
   // Albedo only. Do not bias coverage, specular or normal maps.
   half enabled110=saturate(_PassazhResponse92.x);
   // Filter wall grain in three dimensions. At grazing angles even a
   // horizontal motion can put several centimetres inside one pixel.
   enabled110*=1.-smoothstep(.004,.032,filter126);
   // Avoid pumping the wall's local contrast as the texel footprint changes.
   // Keep the existing horizontal surface response and close brick detail.
   float wall126=1.-saturate(wallFacing108);
   enabled110*=wall159?0.:1.-wall126*lerp(.28,.92,smoothstep(.002,.016,filter126));
   // Back off texture sharpening only on unresolved metalwork.
   if(_Role28>3.5)enabled110*=1.-.84*smoothstep(.011,.046,length(fwidth(i.worldPos)));
   // The isolated atlas cores are just 6 and 28 texels high. Do not
   // import mortar / saw cuts from adjacent tiles as a contrast reference.
   bool atlas122=masonry121||plank121;
   half3 sharp110=tex2Dbias(_MainTex,float4(sample119,0.,(atlas122?-.38:-.24)*enabled110)).rgb;
   half3 local110=tex2Dbias(_MainTex,float4(sample119,0.,atlas122?.80:1.65)).rgb;
   o.Albedo=Detail110(sharp110,local110,enabled110)*i.color.rgb;
   half g=tex2D(_Rough,sample119).g;
   o.Smoothness=clamp(1-g,.08,.56);
   UNITY_BRANCH if (_Patina>.2) {
    float2 w=i.worldPos.xz + i.worldPos.y*float2(.496,.726);
    if(wall159 && curved)w=metres159;
    w=mul(float2x2(.8,.6,-.6,.8),w);
    float broad=noiseP(w*.758);
    // Patina also drives wetness. Projected texel size must never move its edge.
    float n=.52*broad+.27*noiseP(w*3.23)+.14*noiseP(w*9.41)+.035;
    half wear=smoothstep(.43,.74,n);
    half water=smoothstep(.637,.725,n)*step(.96,_Patina);
    o.Albedo*=lerp(half3(1,1,1),half3(.674,.645,.59),wear*_Patina);
    o.Smoothness=lerp(o.Smoothness,lerp(.415,.768,localRain92),water);
    o.Normal=normalize(lerp(o.Normal,half3(0,0,i.facing>0?1:-1),water*.86));
   }
   UNITY_BRANCH if(i.worldPos.z < -42. && i.worldPos.z > -62. && abs(i.worldPos.y)<.064 && abs(i.worldPos.x+14.)<39.){
    float2 pos=i.worldPos.xz;
    float yard=smoothstep(42.,44.,-pos.y)*(1.-smoothstep(59.,62.,-pos.y))*(1.-smoothstep(36.,39.,abs(pos.x+14.)));
    float soil=.44*band126(pos,span126,1.41)+.31*band126(pos,span126,4.25)+.16*band126(pos,span126,16)+.09*band126(pos,span126,47);
    float stripe=smoothstep(.624,.83,dot(o.Albedo,half3(.24,.62,.14)));
    o.Albedo=lerp(o.Albedo,half3(.26,.231,.192),.74*yard*stripe*smoothstep(.18,.65,soil));
    float path=length((pos-float2(-20,-57))*float2(1.05,.85));
    float tread=abs(abs(path-9.16)-.778);
    float wheel=(1.-smoothstep(.064,.217,tread))*smoothstep(.24,.57,soil);
    o.Albedo*=lerp(half3(1.,.992,.985),half3(.653,.55,.44),yard*smoothstep(.34,.72,soil));
    o.Albedo*=1.-.39*yard*wheel;
    o.Smoothness=lerp(o.Smoothness,lerp(.39,.709,localRain92),yard*smoothstep(.68,.76,soil));
   }
   UNITY_BRANCH if (_Fragile>.5) {
    float3 site=float3(i.worldPos.x+75,75-i.worldPos.z,i.worldPos.y);
    float R=length(site.xy-float2(60,70));
    float face=1-smoothstep(.35,1.22,abs(R-42));
    float2 front=site.xz;
    float2 p=float2(site.x+.71*site.y,site.z);
    float span127=max(length(ddx(p)),length(ddy(p)));
    // This field controls both the missing render and the damaged rim.
    // Its high bands must not disappear as the camera travels.
    float grain=.53*noiseP(p*3.1)+.27*noiseP(p*9.35)+.10;
    float scar=min(length((front-float2(49.48,5.75))/float2(1.43,2.4)),
                   length((front-float2(65.05,6.42))/float2(.85,1.13)));
    scar=min(scar,length((front-float2(69.7,1.31))/float2(1.31,.88)));
    scar=min(scar,length((front-float2(55.42,.63))/float2(2.4,.61)));
    scar=min(scar,length((front-float2(42.17,4.13))/float2(1.81,3.15)));
    scar=min(scar,length((front-float2(45.75,.93))/float2(3.43,1.36)));
    scar+=4*(1-face*step(96.,site.y));
    float d=min(scar,min(length((site-float3(74.8,57.,5.46))/float3(2.4,1.6,2.44)),
                         length((site-float3(67.4,78.,4.35))/float3(1.4,1.6,1.18))));
    // The failed render on the loading pier and the fractured courtyard
    // lintel are part of the wall. Keep the bond continuous across storeys.
    float dock127=length((i.worldPos.xy-float2(-2.01,5.63))/float2(2.42,3.27));
    dock127=min(dock127,length((i.worldPos.xy-float2(-3.23,3.85))/float2(1.58,.74)));
    dock127+=30.*max(0.,abs(i.worldPos.z-18.)-.041);
    float sill127=length((i.worldPos-float3(4.96,2.77,-13.21))/float3(.63,.67,.67));
    d=min(d,min(dock127,sill127));
    float chipped=d+(grain-.5)*1.61;
    float peel=1.-smoothstep(.629,.67,chipped);
    float outline=1.-smoothstep(.728,.784,chipped);
    // The 512 px atlas spans 16 stretchers and 48 courses per four metres.
    float2 uvBrick=float2(site.x+.71*(site.y-57.),-site.z)*.25;
    half3 brick=tex2D(_Brick09,uvBrick).rgb*half3(.81,.673,.565);
    half rim127=outline-peel;
    half2 joint127=uvBrick*float2(16.,48.);
    joint127.x+=.5*floor(joint127.y);
    joint127=frac(joint127)-.5;
    half2 bevel127=sign(joint127)*smoothstep(half2(.412,.30),half2(.49,.48),abs(joint127));
    half resolve127=1.-smoothstep(.009,.051,span127);
    o.Albedo=lerp(o.Albedo,half3(.46,.395,.32)*(.64+.39*grain),outline);
    o.Albedo=lerp(o.Albedo,brick*(.75+.32*grain),peel);
    o.Albedo*=1.-.33*rim127;
    o.Normal=normalize(o.Normal+half3(resolve127*(.175*peel*bevel127+
        rim127*half2(.45*(grain-.5),.29*sign(.69-chipped))),0));
    float2 cell=floor(p*1.65);
    float2 pin=frac(p*1.65)-.16-.68*float2(noiseP(cell+5.1),noiseP(cell.yx+19.2));
    float cluster=smoothstep(.68,.81,noiseP(cell*1.11))*(1-smoothstep(1.39,4.7,d));
    o.Albedo*=1.-.277*(1.-smoothstep(.72,1.93,chipped));
    strike159(pin/1.65,cell,cluster,filter126,o);
    o.Smoothness=lerp(o.Smoothness,.094,outline);
   }
   half exposed=smoothstep(-.86,.12,i.worldPos.y)*max(smoothstep(42.,43.,length(i.worldPos.xz-float2(-15.,5.)))*step(i.worldPos.z,4.),smoothstep(8.15,9.1,i.worldPos.y));
   o.Smoothness=lerp(o.Smoothness,.717,localRain92*exposed*.58);
   // Soot plume from the damaged corner of the club, fading into the soffit.
   float3 relative=i.worldPos-float3(-51.27,8.52,-14.42);
   UNITY_BRANCH if(relative.y> -4.31 && relative.y<.29 && abs(relative.x)<6.5 && abs(relative.z)<6.1){
    float2 s=relative.xz+relative.y*float2(.19,.42);
    float grain=.53*noiseP(s*2.35)+.31*noiseP(s*7+relative.y*.521)+.16*noiseP(s*34);
    float trail=length((s+float2(-.26,.14))/float2(1.09,.92)) + .31*abs(relative.y) - (grain-.5)*1.44;
    float burn=(1-smoothstep(.73,4.24,trail))*smoothstep(-4.3,-1.28,relative.y);
    o.Albedo*=lerp(half3(1,1,1),half3(.29,.268,.256),burn);
    o.Smoothness=lerp(o.Smoothness,.094,burn);
   }
   // Aggregate and brushed-metal breakup. Detail sampling is tied to metres,
   // so adjacent faces do not restart the grain at every mesh border.
   UNITY_BRANCH if(_Wear28>.001){
    float3 q=i.worldPos;
    float2 g=q.xz+q.y*float2(.416,.85);
    float2 plane=float2(.78*q.x+.57*q.z,q.y);
    if(wall159 && curved){g=metres159;plane=g;}
    float2 gravel=(g+.07*plane)*.682;
    if(!wall159&&_Slab126<.5&&_Role28<3.5)gravel+=float2(noiseP(g*1.63),noiseP(g*1.74))*.06;
    if(_Slab126>.5)gravel=(g+.07*plane)*.682;
    // Sample the fine relief in wall metres even on returns. The low
    // frequency damp and flake fields above use their original coordinates.
    if(wall159)gravel=metres159*.682;
    if(_Role28>=3.5&&wallFacing108<.43)gravel=float2(q.x-q.z,q.y)*.71;
    // Project the unwarped stock detail in facade metres. The old oblique
    // XZ projection coupled height to clay grain, including on vertical cuts.
    if(masonry121)gravel=float2(q.x+.34*q.z,q.y)*.37;
    if(plank121)gravel=uv*float2(.51,.29);
    half3 raw=tex2D(_Aggregate28,gravel).rgb;
    UNITY_BRANCH if(masonry121||plank121){
     half3 coarse121=tex2Dbias(_Aggregate28,float4(gravel,0.,1.9)).rgb;
     // Keep the local stock grain inside each face. Reconstruct only
     // diffuse texture detail, never a screen-space silhouette.
     half3 fine122=tex2Dbias(_Aggregate28,float4(gravel,0.,-.48*enabled110)).rgb;
     raw=Detail110(lerp(raw,fine122,.68),coarse121,enabled110);
    }
    half lum=saturate(dot(raw,half3(.28,.6,.12)));
    float k=band126(g,filter126,6.13)*.38+band126(g,filter126,21.35)*.24+band126(g,filter126,68.)*.17+.21*lum;
    o.Albedo*=lerp(half3(1,1,1),.622+1.12*lum+(raw-lum)*.43,_Wear28);
    half2 gradient=UnpackNormal(tex2D(_StoneN28,gravel)).xy;
    o.Normal=normalize(o.Normal+half3(gradient*_Depth28*(1.-.8*smoothstep(.009,.058,filter126)),0));
    if(_Role28>0.5&&_Role28<1.5){
     float crack=abs(noiseP(g*.765+noiseP(g*12)*.053)-.48);
     half seam=(1-smoothstep(.002,.011,crack))*smoothstep(.415,.621,noiseP(g*1.24));
     o.Albedo*=saturate(.756+.45*k)*(1-.47*seam);
     float blacktop=(1.-smoothstep(.035,.117,abs(q.y)))*smoothstep(41.,44.,-q.z);
     float track=noiseP(g*1.032)*.43+noiseP(g*5.2)*.34+k*.23;
     float mud=smoothstep(.46,.79,track)*blacktop;
     o.Albedo=lerp(o.Albedo,half3(.21,.173,.136)*(.37+1.31*lum),mud*.71);
     o.Albedo*=1.-.24*blacktop;
     o.Smoothness=lerp(o.Smoothness,.649,mud);
     float cellar=1-smoothstep(-1.85,-.54,q.y);
     float film=cellar*smoothstep(.52,.752,track)*.84;
     o.Albedo*=1-.38*film;o.Smoothness=lerp(o.Smoothness,.61,film);
    }else if(_Role28>1.5&&_Role28<3.5){
     float floorLevel=q.y<-.01?-2.6:(q.y<4.2?0.:4.2);
     float e=q.y-floorLevel;
     float baseGrain=wall159 && curved?noiseP(plane*5.61):k;
     float s=noiseP(plane*float2(7.21,.92))*.35+noiseP(plane*float2(21.3,1.43))*.3+.35*baseGrain;
     float damp=(1.-smoothstep(.03,.2+.71*s,e))*smoothstep(-.05,.006,e);
     float streak=smoothstep(.44,.77,s)*smoothstep(.07,.97,noiseP(plane*.84));
     float mottling=smoothstep(.417,.795,noiseP(g*1.234)*.58+baseGrain*.42);
     // Mineral rings collect along leaking slab joints. Stable world-space marks, softened at distance.
     if(_Role28<2.5){
       float2 top63=i.worldPos.xz+float2(7.46,14.33)*floor(i.worldPos.y*.26);
       float grain63=.56*noiseP(top63*.61)+.31*noiseP(top63*2.7)+.13*noiseP(top63*12.7);
       float line63=abs(frac(top63.x/3.2+grain63*.056)-.5);
       float wet63=smoothstep(.48,.71,grain63+.142*(1.-smoothstep(.0,.13,line63)));
       float rim63=1.-smoothstep(.015,.22,abs(wet63-.34));
       float crack63=(1.-smoothstep(.001,.006+fwidth(line63),line63))*wet63;
       o.Albedo*=1.-half3(.183,.234,.293)*wet63-.12*rim63-.31*crack63;
       o.Smoothness=lerp(o.Smoothness,.087,wet63);
     }
     float wash=_Role28>2.5?(.45*damp+.43*streak+.165*mottling):mottling*.43;
     o.Albedo*=1.-wash*half3(.83,.88,.92);
     o.Smoothness*=1-.57*wash;
     float paintFlake=smoothstep(.59,.689,s*.62+noiseP(plane*2.7)*.38+.104*damp);
     o.Albedo=lerp(o.Albedo,half3(.38,.275,.185)*(.45+.73*lum),paintFlake*.53);
    }else if(_Role28>3.5){
     if(_Role28>4.5){
      // Only window steel. Restrict unresolved pitting and glints, leave
      // the base paint, silhouette and resolved rust intact.
      float span124=length(fwidth(g));
      k+=(.5-noiseP(g*68.))*.17*smoothstep(.005,.017,span124)
        +(.5-noiseP(g*21.35))*.24*smoothstep(.016,.052,span124);
      float3 nx124=ddx(o.Normal),ny124=ddy(o.Normal);
      float variance124=dot(nx124,nx124)+dot(ny124,ny124);
      o.Smoothness=1.-sqrt(min(1.,(1.-o.Smoothness)*(1.-o.Smoothness)+min(.17,.55*variance124)));
     }
     float pits=smoothstep(.502,.68,k)*.77;
     o.Albedo=lerp(o.Albedo,half3(.247,.116,.052)*(.36+.92*lum),pits);
     o.Smoothness=lerp(o.Smoothness,.16,pits);
    }
   }
   UNITY_BRANCH if (max(abs(i.worldPos.x),abs(i.worldPos.z))>86. && i.worldPos.y<.03){
   float2 soil46=i.worldPos.xz;
   float fleck46=noiseP(soil46*.125)*.52+noiseP(soil46*.39)*.3+noiseP(soil46*1.6)*.18;
   o.Albedo*=lerp(half3(.33,.31,.29),half3(.97,.91,.72),smoothstep(.24,.73,fleck46));
  }
  // The actual roof decks top out at 8.90. Their soffits are at 8.74.
  bool roofDeck47=_Slab126>3.5 && abs(i.worldPos.y-8.90)<.04;
  UNITY_BRANCH if(roofDeck47 && _Slab126>4.5){
   terracePaving47(i.worldPos.xz,span126,localRain92,o);
  }else if(roofDeck47 || (_Finish47>.5 && _Finish47<2.5 && (i.worldPos.y>8.88 || (_Finish47<1.5 && i.worldPos.y>4.18)))){
   // Mineral-surfaced felt on the main roofs.
   float2 xz=i.worldPos.xz;
   float t47=band126(xz,span126,.87)*.51+band126(xz,span126,4.77)*.28+band126(xz,span126,13.4)*.21;
   float s47=noiseP(xz*.112+12.)*.66+noiseP(xz*.415)*.34;
   float2 strips=xz*float2(.989,.123)+float2(.0028,.0031)*(t47-.42);
   strips.y+=frac(floor(strips.x)*.617);
   float2 edge=min(frac(strips),1-frac(strips))/float2(.989,.123);
   float aa47=max(.003,span126);
   float seam47=(1-smoothstep(.011,.013+aa47,min(edge.x,edge.y)))*saturate(.084/aa47);
   float pitch47=step(1.5,_Finish47);
   float patch47=smoothstep(.155,.79,.47*s47+.53*t47);
   float grit47=band126(xz,span126,79.);
   half3 shingle=lerp(half3(.060,.061,.065),half3(.274,.261,.232),patch47);
   float damp47=1.-smoothstep(.386,.469,s47*.718+.192*t47+.09*grit47);
   o.Albedo=lerp(shingle*(.77+.39*grit47),o.Albedo*(.28+.47*s47),lerp(.24,.54,pitch47));
   o.Albedo*=1.-.41*seam47-.34*damp47;
   o.Smoothness=lerp(.246,.811,saturate(damp47*.95+seam47*.175));
   float2 grit73=xz+float2(.21,-.19)*t47;
   float peel73=smoothstep(.51,.68,.44*t47+.56*s47+.084*seam47);
   float crumbled=1.-smoothstep(.012,.036+aa47,abs(noiseP(grit73*.83)-.49));
   o.Albedo=lerp(o.Albedo,half3(.30,.231,.172)*(.59+grit47*.82),peel73*.7);
   o.Albedo*=1.-.56*crumbled*peel73;
   o.Smoothness=lerp(o.Smoothness,.126,peel73*.86);
   UNITY_BRANCH if(roofDeck47){
    // Occasional patches of newer felt, heat-sealed along the four edges.
    float roll=noiseP(floor(strips)*2.71);
    float2 cut=abs((frac(strips)-float2(.5,.23+.49*frac(roll*9.)))/float2(.989,.123))
               -float2(.375,.43+.92*frac(roll*6.));
    float cutEdge=max(cut.x,cut.y)+.045*(t47-.5);
    float repaired=smoothstep(.771,.81,roll);
    float patch=repaired*(1.-smoothstep(-.012,.012+aa47,cutEdge));
    float tar=repaired*(1.-smoothstep(.016,.043+aa47,abs(cutEdge)))*saturate(.073/aa47);
    // Water marks along the curved parapet and at the two service drains.
    float arc=abs(length(xz-float2(-15.,5.))-42.);
    float outlet=min(length(xz-float2(6.36,5.14)),length(xz-float2(19.22,9.85)));
    float low=min(xz.y<5.?arc:20.,outlet*.52)+.31*(t47-.5);
    float trail=1.-smoothstep(.08,.72,low);
    o.Albedo=lerp(o.Albedo,half3(.078,.077,.074)*(.63+.44*t47+.25*grit47),patch);
    o.Albedo*=(.91+.17*roll)*(1.-.43*tar-.31*trail);
    o.Smoothness=lerp(o.Smoothness,.18+.14*localRain92,patch);
   }
   o.Normal=normalize(lerp(o.Normal,half3(.018*(grit47-.49),.01*(t47-.4),i.facing>0?1:-1),.31+.62*damp47));
  }
  if(_Finish47>2.5 && _Finish47<3.5){
    float2 q=float2(i.worldPos.x+i.worldPos.z*.81,i.worldPos.y);
    // Keep the outline of each chalk patch in world space. Filtering a
    // fine octave *inside* the threshold made its edge move with the eye.
    float grain47=noiseP(q*5.61);
    float field=.55*noiseP(q*.88)+.28*grain47+.085;
    float skin47=smoothstep(.362,.498,field);
    float fine47=band126(q,filter126,22.)-.5;
    o.Albedo*=lerp(half3(.73,.64,.553),half3(.99,.986,.969),skin47);
    o.Albedo*=1.+fine47*(.068+.14*skin47*(1.-skin47));
    o.Albedo*=.77+.23*smoothstep(.04,1.39,i.worldPos.y);
    o.Smoothness*=.53;
    // Chalking on old lime render between the dark streaks, with exposed edges kept dark.
    float2 pp=float2(i.worldPos.x*.755+i.worldPos.z*.88,i.worldPos.y);
    float bands=abs(frac((pp.y+.14)*.2381)-.5);
    float vertical=noiseP(pp*float2(6.7,.74));
    float face73=smoothstep(.18,.67,field+.1*vertical);
    float height73=smoothstep(.12,1.31,pp.y);
    float wear73=lerp(.08,.31,height73)*(.45+.55*face73);
    o.Albedo=lerp(o.Albedo,half3(.718,.643,.554)*(.86+.21*vertical),wear73);
    float2 cell73=pp*float2(2.45,2.52);
    float2 id73=floor(cell73);
    float2 d73=frac(cell73)-.17-float2(noiseP(id73+2),noiseP(id73+58))*.66;
    float cluster73=smoothstep(.48,.71,noiseP(pp*.212)+noiseP(id73*1.1)*.159)*smoothstep(.48,.73,noiseP(id73));
    // Retain authored centres across all annexes, including plinths.
    strike159(d73/float2(2.45,2.52),id73,cluster73,filter126,o);
  }
  UNITY_BRANCH if(_Finish47>3.5 && _Finish47<4.5){
    float2 q=float2(i.worldPos.x+i.worldPos.z*.971,i.worldPos.y);
    float pane47=noiseP(floor(q*float2(.6,.9))*15.41);
    float streak=noiseP(q*float2(13.71,.96));
    o.Albedo=lerp(o.Albedo,half3(.22,.255,.288),.33*pane47)*(.66+streak*.32);
    o.Smoothness=.36+.23*pane47;o.Metallic=.23;
  }
  if(_Finish47>4.5){
    float2 q=i.worldPos.xz;
    float f=.52*noiseP(q*.22)+.27*noiseP(q*1.35)+.14*noiseP(q*6.8)+.07*noiseP(q*23.2);
    float grime=1.-smoothstep(.35,.465,f);
    o.Albedo*=lerp(half3(.532,.493,.438),half3(.965,.943,.904),smoothstep(.25,.74,f));
    o.Smoothness=lerp(o.Smoothness,.68,grime*.72);
    float seam63=abs(noiseP(q*float2(.37,.52)+.08*noiseP(q*8.6))-.5);
    float area63=smoothstep(.53,.69,f+.2*grime);
    float split63=area63*(1.-smoothstep(.001,.008+fwidth(seam63),seam63))*(1.-smoothstep(.01,.12,fwidth(seam63)));
    o.Albedo*=1.-split63*.49;
    o.Smoothness*=1.-split63*.82;
  }
  // Track the two wheel paths around the loading apron. Distances are in metres.
  float3 at48=i.worldPos;
  UNITY_BRANCH if(abs(at48.y)<.009 && at48.x>-5. && at48.x<40. && at48.z>18. && at48.z<38.){
    float2 p=at48.xz;
    float broken=.39*noiseP(p*1.04)+.31*noiseP(p*3.47)+.18*noiseP(p*14.23)+.12*noiseP(p*43.2);
    float d=abs(abs(p.x-16.13+.14*(p.y-25.)+.06*(broken-.5))-.85);
    d+=1.-smoothstep(20.,27.,p.y);
    float rim=(1.-smoothstep(.03,.63,d))*smoothstep(.16,.67,broken);
    float tread=(1.-smoothstep(.078,.202,d))*smoothstep(.215,.51,broken);
    float grime=smoothstep(.33,.773,broken+.081*rim)*(.84+.16*noiseP(p*4.3));
    float yard=smoothstep(18.04,21.32,p.y)*smoothstep(-4.97,-2.,p.x)*(1.-smoothstep(35.9,37.92,p.y))*(1.-smoothstep(22.,36.,p.x));
    o.Albedo*=lerp(half3(1,1,1),half3(.59,.469,.358),yard*grime);
    o.Albedo*=1.-yard*(.46*tread+.209*rim);
    o.Smoothness=lerp(o.Smoothness,.52,yard*saturate(tread*.68+grime*.36));
  }
  // Old finish and patchy water damage on the dance floors.
  float2 venue48=at48.xz;
  float north48=1.-smoothstep(.66,1.05,length((venue48-float2(-9.45,-30.51))/float2(7.7,6.1)));
  float rock48=1.-smoothstep(.65,1.06,length((venue48-float2(-44.1,-16.89))/float2(8.15,8.35)));
  UNITY_BRANCH if(abs(at48.y-4.2)<.013 && (north48+rock48)>.001){
    float2 p=venue48;
    float grit=.39*noiseP(p*.89)+.24*noiseP(p*2.9)+.21*noiseP(p*9.73)+.16*noiseP(p*38.1);
    float damp=smoothstep(.343,.69,grit);
    float dirt=(.29+damp*.46+.25*grit)*(north48+rock48*.49);
    o.Albedo*=lerp(half3(1,1,1),half3(.185,.222,.261),dirt);
    o.Albedo*=1.-north48*(.065+.11*damp);
    o.Smoothness=lerp(o.Smoothness,.51,dirt*.88);
  }
  // Water infiltration from the roof follows the soffit above the stage and the karaoke windows.
  float3 local73=i.worldPos;
  UNITY_BRANCH if(local73.y>5.87 && local73.y<8.82){
   float2 loc73=local73.xz;
   float club73=length((loc73-float2(-48.21,-14.86))/float2(3.53,2.1));
   float north73=length((loc73-float2(-8.51,-33.5))/float2(2.94,1.94));
   float leaks73=min(club73,north73);
   if(local73.y>8.22){
    float hall73=saturate(north48+rock48);
    o.Albedo*=1.-hall73*(.156+.16*smoothstep(8.22,8.4,local73.y));
   }
   if(leaks73<1.6){
    float p73=.48*noiseP(loc73*1.72)+.33*noiseP(loc73*5.22)+.19*noiseP(loc73*18.);
    float edge73=leaks73+.92*(p73-.53);
    float mold73=(1.-smoothstep(.76,1.26,edge73))*smoothstep(5.96,8.48,local73.y);
    float salts73=(1.-smoothstep(.01,.117,abs(edge73-1.11)));
    o.Albedo*=lerp(half3(1,1,1),half3(.331,.241,.15),mold73)+.16*salts73;
    o.Smoothness=lerp(o.Smoothness,.099,mold73);
   }
  }
  // The sauna vestibule now receives baked spill from its doorway. The previous
   // fill duplicated it. Deposits follow the wet slab and concentrate overhead.
   float room73=1.-smoothstep(.72,1.08,length((at48.xz-float2(-24.4,-22.9))/float2(5.2,4.27)));
   UNITY_BRANCH if(room73>.001 && at48.y<-.028 && at48.y>-2.73){
     float ceiling73=smoothstep(-.46,-.135,at48.y);
     float foot73=1.-smoothstep(-2.51,-2.14,at48.y);
     float salt73=.52*noiseP(at48.xz*1.45)+.30*noiseP(at48.xz*6.37)+.18*noiseP(at48.xz*27.);
     float seep73=smoothstep(.26,.64,salt73);
     float film73=room73*foot73*seep73;
     o.Albedo*=1.-room73*(.092+ceiling73*(.265+.27*seep73)+foot73*(.1+.36*seep73));
     o.Smoothness=lerp(o.Smoothness,.63,film73);
   }
   // The parapet on the inside of the service court retains moisture below the flashing.
   UNITY_BRANCH if(at48.y>2. && at48.y<9.27 && _Fragile>.1){
     float court73=length((at48.xz-float2(-3.4,-4.1))/float2(12.,10.4));
     if(court73<1.){
       float edge=smoothstep(2.1,4.,at48.y)*(1.-smoothstep(.61,1.,court73));
       float2 strip73=float2(at48.x+.937*at48.z,at48.y);
       float streak73=.36*noiseP(strip73*float2(4.8,.47))+.42*noiseP(strip73*1.3)+.22*noiseP(strip73*8.92);
       o.Albedo*=1.-edge*(.106+.353*smoothstep(.25,.68,streak73));
     }
   }
   // Track wear over the court on a continuous path leading from the inner entrance, under the bridge.
   float3 w78=i.worldPos;
   UNITY_BRANCH if(abs(w78.y)<.021 && w78.x>-13. && w78.x<6. && w78.z>-16.8 && w78.z<5.){
     float2 p=w78.xz;
     float f=.48*noiseP(p*1.41)+.31*noiseP(p*4.83)+.21*noiseP(p*21.15);
     float q=abs(p.y+5.88-.36*p.x-.72*sin(.49*p.x))+.53*(f-.5);
     float fork=abs(p.x+.417*p.y+5.46-.68*cos(.584*p.y))+.42*(f-.5);
     float wear=1.-smoothstep(.35,1.56,min(q,fork));
     float edge=(1.-smoothstep(8.7,10.,abs(p.y+5.64)))*(1.-smoothstep(7.,9.2,abs(p.x+3.46)));
     float hollows=smoothstep(.35,.68,f+.028*noiseP(p*37.));
     float foot=(1.-smoothstep(.03,.135,abs(min(q,fork)-.39)))*hollows;
     float3 soil=lerp(o.Albedo*half3(.52,.46,.39),half3(.111,.084,.057),f);
     o.Albedo=lerp(o.Albedo,soil,.81*wear*edge);
     o.Albedo*=1.-edge*(foot*.28+.21*hollows);
     o.Smoothness=lerp(o.Smoothness,.58,edge*wear*hollows);
   }
   UNITY_BRANCH if(w78.y>-.025 && w78.y<.021 && (w78.z>18.||w78.z< -36.||length(w78.xz-float2(16.6,-12.91))<5.9)){
     float2 p=w78.xz;
     float grit=.43*band126(p,span126,.89)+.34*band126(p,span126,6.4)+.23*band126(p,span126,28.7);
     // No concentric wheel-ring decal in front of the loading platform.
     float straight=abs(abs(p.y+12.88+.113*(p.x-15))-.791);
     float path=straight+.16*(grit-.5);
     float muddy=1.-smoothstep(.053,.44,path);
     float lug=1.-smoothstep(.052,.126,path);
     float garage=saturate(6.-length(p-float2(16.6,-12.91)));
     float apron=saturate(13.-length(p-float2(5.89,24.5)));
     float yard=saturate(15.-length(p-float2(-22.04,-49.12)));
     float zone=saturate(garage+apron+yard);
     float damp=smoothstep(.28,.65,grit);
     float trail=saturate((.27+.54*grit)*muddy+.41*lug*damp);
     o.Albedo*=1.-zone*(.047+.126*damp+.241*trail+.162*garage);
     float dual84=abs(abs(p.x+24.93+.422*(p.y+45.)+.011*(p.y+45.)*(p.y+45.))-.71);
     float arc84=(1.-smoothstep(.067,.181,dual84+.165*(grit-.55)))*yard;
     float pooled=garage*(1.-smoothstep(.59,1.46,abs(p.y+12.91)+.83*(grit-.5)));
     o.Albedo=lerp(o.Albedo,half3(.114,.077,.055),arc84*(.55+.25*grit));
     o.Albedo*=1.-pooled*.32;
     o.Smoothness=lerp(o.Smoothness,.64,saturate(zone*(.34+.31*damp+.27*trail)+.34*pooled+.16*arc84));
   }
   UNITY_BRANCH if(w78.y< -2.556 && w78.y> -2.611 && abs(w78.z-56.5)<1.405){
     float2 p=w78.xz;
     float damp=smoothstep(.291,.65,.49*noiseP(p*.94)+.29*noiseP(p*3.47)+.22*noiseP(p*14.3));
     o.Albedo*=1.-damp*half3(.33,.344,.321);
     o.Smoothness=lerp(o.Smoothness,.67,damp);
   }
   UNITY_BRANCH if(w78.y>-.01&&w78.y<8.93&&_Fragile>.5){
     float3 w=w78;
     float court=1.-smoothstep(.91,1.1,length((w.xz-float2(-3.82,-4.32))/float2(12.,14.)));
     float dock=1.-smoothstep(.58,1.21,length((w.xz-float2(-5.65,19.1))/float2(14.,10.)));
     float wing=1.-smoothstep(.76,1.14,length((w.xz-float2(-24.4,-35.74))/float2(18.,4.1)));
     float weight=saturate(court+dock+wing);
     if(weight>.01){
      float2 f=float2(w.x+.827*w.z,w.y);
      float grain=.44*noiseP(f*1.3)+.29*noiseP(f*4.2)+.17*noiseP(f*10.23)+.05;
      float down=.75*noiseP(f*float2(6.11,.647))+.25*noiseP(f*float2(29,1.55));
      float toe=1.-smoothstep(.28,1.44,w.y+.73*(grain-.5));
      float salt=smoothstep(.562,.71,grain+.094*toe+.046*down);
      float soot=smoothstep(.65,.766,grain+.114*toe+.055*down);
      half3 under=tex2D(_Brick09,float2(w.x+75.+.71*(18.-w.z),-w.y)*.25).rgb*half3(.91,.679,.516);
      o.Albedo=lerp(o.Albedo,half3(.456,.38,.31)*(.4+.98*grain),salt*weight);
      o.Albedo=lerp(o.Albedo,under,soot*weight);
      float run=smoothstep(.36,.86,down)*(1.-smoothstep(.17,1.9,abs(frac((w.y-.76)/4.2)*4.2-2.85)));
      o.Albedo*=1.-weight*(.22*toe+.146*run+.101*soot);
      // Old lime cure, fresh spalls, and water streaks under cap flashing.
      float pock=noiseP(f*3.67)*.59+.27*noiseP(f*10.5)+.07;
      float wash=smoothstep(.22,.62,pock);
      float melt=1.-smoothstep(.41,.84,pock+.22*down);
      float bare=smoothstep(.63,.732,pock+.065*down+.037*toe);
      half3 lime=half3(.745,.696,.629)*(.639+.55*pock);
      o.Albedo=lerp(o.Albedo,lime,.264*weight*wash*(1.-toe));
      o.Albedo=lerp(o.Albedo,under,weight*bare*.569);
      o.Albedo*=1.-.189*melt*weight;
      o.Smoothness=lerp(o.Smoothness,.121,weight*bare);
      float roofline=1.-smoothstep(.13,1.29,abs(8.43-w.y)+.41*(pock-.5));
      o.Albedo*=1.-weight*.49*roofline*down;
      float edge=1.-smoothstep(.019,.098,abs(.42-pock));
      o.Normal=normalize(o.Normal+half3(.219*(pock-.5),.227*(down-.48),0)*edge*weight);
     }
   }

   // Faded ground coat under the letters. Dust lodges in the pitted brick returns.
   float3 site84=i.worldPos;
   bool letter113=site84.y>3.86&&site84.y<4.84&&site84.z< -37.350&&site84.z> -37.43&&abs(site84.x+15.)<4.02;
   UNITY_BRANCH if(site84.y>3.81&&site84.y<4.92&&site84.z< -37.29&&site84.z> -37.35&&abs(site84.x+15.)<4.65){
     float frost=noiseP(site84.xy*22.4);
     o.Albedo=o.Albedo*half3(.88,.9,.87)+half3(.042,.038,.033)*frost;
     o.Smoothness=.128;
   }
   UNITY_BRANCH if(letter113){
     // Oxide-red enamel on the face, dimmer folded steel at the returns.
     float frost=noiseP(site84.xy*15.3);
     float face=1.-smoothstep(.001,.009,abs(site84.z+37.4235));
     half3 enamel=half3(.57,.232,.145)*(.84+.27*frost);
     o.Albedo=lerp(o.Albedo,enamel,.63)*lerp(.57,1.,face);
     o.Smoothness=.18;
   }else UNITY_BRANCH if((site84.z< -31.||abs(site84.z-18.)<.56||abs(site84.x+7.)<.52&&site84.z>18.)&&site84.y>.31&&site84.y<8.63){
    float2 pos=float2(site84.x+site84.z*.819,site84.y);
    float bright=noiseP(pos*2.7)*.51+noiseP(pos*18.)*.32+noiseP(pos*63.1)*.17;
    float red=smoothstep(.011,.096,o.Albedo.r-o.Albedo.g*1.14);
    float weak=(1.-smoothstep(.067,.321,o.Albedo.g))*red;
    o.Albedo=lerp(o.Albedo,half3(.48,.35,.274)*(.462+.649*bright),weak*(.367+.291*bright));
   }
   UNITY_BRANCH if(site84.y>-.005&&site84.y<.051&&length(site84.xz-float2(-2.87,-6.37))<9.){
     float2 h=site84.xz;
     float f=.52*noiseP(h*.86)+.31*noiseP(h*4.3)+.17*noiseP(h*27.4);
     float path=abs(h.y+4.96-.29*h.x-.93*sin(h.x*.42));
     float margin=1.-smoothstep(6.6,8.35,length(h-float2(-2.87,-6.37)));
     float muck=smoothstep(.92,2.38,path+f)*margin;
     o.Albedo=lerp(o.Albedo,half3(.133,.142,.065)*(.27+1.14*f),muck*(.22+.66*f));
     o.Albedo*=1.-.25*margin*(1.-muck);
     o.Smoothness=lerp(o.Smoothness,.68,(1.-muck)*margin*smoothstep(.29,.83,f));
   }
   #if !defined(PASSAGE_SOLID102) && !defined(PASSAGE_DRY109)
   // Cut through just the hanging fabric on the olive van. World frame is shared by reflections.
   UNITY_BRANCH if(site84.x>14.45 && site84.x<14.91 && site84.z> -11.71 && site84.z< -9.83 && site84.y>1.085 && site84.y<1.959){
    float2 local84=site84.xz-float2(17.,-10.6);
    float t84=dot(local84,float2(.99756,.06976));
    float z84=dot(local84,float2(-.06976,.99756));
    if(t84< -2.202){
     float2 h=float2(z84,site84.y);
     float n=noiseP(h*99.)*.55+.45*noiseP(h*29.);
     float dist=length((h-float2(.185,1.455))/float2(.243,.378));
     float rip=dist+.45*(n-.5)+.12*sin(88.*z84);
     clip(rip-.78);
     o.Albedo=lerp(o.Albedo*1.07,half3(.678,.518,.322),1.-smoothstep(.781,.903,rip));
     o.Albedo*=.847+.4*n;
    }
   }
   #endif
   UNITY_BRANCH if(site84.y>3.984 && site84.y<4.2 && length((site84.xz-float2(16.74,-12.912))/float2(7.5,5.1))<1.){
    float2 p=site84.xz;
    float seam=min(abs(frac((p.x-.61)/3.12)-.5),abs(frac((p.y+.04)/2.31)-.5));
    float damp=noiseP(p*2.35)*.47+noiseP(p*8.46)*.32+noiseP(p*58.7)*.21;
    float bleed=smoothstep(.609,.734,damp+.084*(1.-smoothstep(.0,.11,seam)));
    o.Albedo*=1.-.44*bleed-.221*(1.-smoothstep(.002,.011,seam));
   }
   // Ground-facing dry grit between wet seams and a cold skylight lift on faded floor tiles.
   UNITY_BRANCH if(site84.y>=-.006 && site84.y<.079 && site84.z< -39.){
     float2 h=site84.xz;
     float apron=1.-smoothstep(.72,1.34,length((h-float2(-25.8,-49.26))/float2(12.,8.)));
     float grains=noiseP(h*4.74)*.39+noiseP(h*32.1)*.34+noiseP(h*139.)*.27;
     float grit84=apron*smoothstep(.22,.74,grains);
     float tar=1.-smoothstep(.094,.202,abs(abs(h.x+24.93+.422*(h.y+45.)+.011*(h.y+45.)*(h.y+45.))-.71));
     o.Albedo=o.Albedo*(1.+.27*apron)+half3(.137,.118,.116)*grit84*(1.-tar*.93);
     o.Smoothness=lerp(o.Smoothness,.37,grit84*.71);
   }
   UNITY_BRANCH if(site84.y>4.18 && site84.y<4.254 && site84.x< -16.){
     float2 q=site84.xz-float2(-20.8746,-8.3881);
     float y2=dot(q,float2(.515,.857));
     float x2=dot(q,float2(.857,-.515))+1.86;
     float lift=(1.-smoothstep(1.63,2.1,abs(x2)))*(1.-smoothstep(7.7,9.12,abs(y2+.76)));
     float sheen=noiseP(q*5.33);
     o.Albedo+=half3(.049,.05,.058)*lift*(.45+.73*sheen);
     o.Smoothness=lerp(o.Smoothness,.724,lift*(.49+.46*sheen));
   }
   // Damp load-bearing wall facing north across the courtyard, shared by balcony and ground views.
   UNITY_BRANCH if(abs(site84.z-5.)<.28&&site84.x> -9.83&&site84.x<8.13&&site84.y>0.&&site84.y<8.86){
     float2 x=site84.xy;
     float streak=noiseP(x*float2(9.64,.72))*.46+noiseP(x*2.7)*.34+noiseP(x*.57)*.2;
     float fringe=1.-smoothstep(.39,2.3,abs(site84.y-8.29)+.833*(streak-.51));
     float wet=1.-smoothstep(.32,1.83,site84.y+streak-.65);
     float aged=1.-smoothstep(.27,.58,streak);
     o.Albedo*=1.-.136-.217*aged-.26*fringe-.28*wet;
   }
   // The cable parapet and the two steel tubes use a weathered coat instead of light slab paint.
   UNITY_BRANCH if(site84.y>9.341 && site84.y<10.226 && length(site84.xz-float2(6.76,-11.33))<4.6){
    float2 s=site84.xz*float2(1.47,1.31)+site84.y*float2(4.44,6.21);
    float fleck=.5*noiseP(s*6.79)+.29*noiseP(s*41.7)+.21*noiseP(s*126.1);
    float rust=smoothstep(.598,.738,fleck);
    float3 steel=lerp(half3(.086,.08,.075),half3(.196,.119,.087),rust);
    float slab=1.-smoothstep(.011,.026,abs(site84.y-9.5));
    o.Albedo=lerp(o.Albedo,steel*(.36+1.12*fleck),.902-.17*slab);
    o.Smoothness=lerp(.342,.13,rust);
   }
   UNITY_BRANCH if(site84.y>1.3 && site84.y<8.78 && (abs(site84.z-5.)<.28&&site84.x> -7.3&&site84.x<9.5 ||
      abs(length(site84.xz-float2(-15.,5.))-8.)<.26 && site84.x> -11.2 && site84.z>.0)){
     float2 h=float2(site84.x+site84.z*.64,site84.y);
     float n=.44*noiseP(h*.833)+.34*noiseP(h*4.77)+.22*noiseP(h*37.);
     float seep=smoothstep(.43,.67,n+.067*noiseP(h*float2(23.,.58)));
     o.Albedo*=.846-.21*seep;
   }
   UNITY_BRANCH if(site84.y>8.85&&site84.y<9.012 && site84.x> -16. && site84.x<11. && site84.z> -17. && site84.z<12.){
     float f=.31+.41*noiseP(site84.xz*.726)+.24*noiseP(site84.xz*12.88);
     o.Albedo*=.61+.28*f;
   }
   // Runoff collects below sill lips, around the bottom course and on vertical plaster.
   UNITY_BRANCH if(!letter113 && site84.y>-.11 && site84.y<8.76 && wallFacing108<.43 && (_Finish47<2.5||_Finish47>3.5)){
    float2 patch92=float2(site84.x+.733*site84.z,site84.y);
    if(wall159 && curved)patch92=metres159;
    float base92=site84.y>4.18?4.2:0.;
    float rise92=site84.y-base92;
    float rain92=.47*noiseP(patch92*float2(7.7,.67))+.33*noiseP(patch92*float2(23.4,1.3))+.2*noiseP(patch92*float2(161,16));
    float low92=1.-smoothstep(.07,.53,rise92+.52*(rain92-.5));
    float wall92=1.-smoothstep(.76,1.11,abs(site84.y-base92-.53));
    float flakes92=noiseP(patch92*5.87)*.57+.32*noiseP(patch92*12.4)+.055;
    if(wall159 && !curved)flakes92=.57*noiseP(patch92*5.87)+.32*band126(patch92,filter126,39.4)+.11*band126(patch92,filter126,159.);
    float face92=1.-smoothstep(.15,.43,wallFacing108);
    float chalk92=smoothstep(.57,.631,flakes92+.14*low92)*face92;
    if(_Finish47<2.5||_Finish47>3.5){
     o.Albedo=lerp(o.Albedo,o.Albedo*half3(.66,.62,.56)+half3(.078,.06,.044),chalk92*.73);
     o.Albedo*=1.-face92*(.24*low92+.142*smoothstep(.52,.693,rain92)*(.46+.54*wall92));
     o.Smoothness=lerp(o.Smoothness,.215,.53*chalk92);
    }
   }
   // The brick reliefs have separate UV islands per face. Filter the
   // two mortar edges independently. Grazing along the bed should not
   // blur the still-resolved horizontal joint, or vice versa.
   UNITY_BRANCH if(masonry121){
    float2 dx122=ddx(uv),dy122=ddy(uv);
    float2 footprint=max(sqrt(dx122*dx122+dy122*dy122),.0001);
    float2 lip=saturate((.012-uv)/footprint+.5)-saturate(-uv/footprint+.5);
    lip*=1.-smoothstep(.021,.055,footprint);
    float2 along=float2(site84.x+.34*site84.z,site84.y);
    float grit=noiseP(along*19.7);
    float dust=noiseP(along*4.77);
    half joint=max(lip.x,lip.y)*(.83+.17*grit);
    half3 clay=half3(.48,.271,.162)*(.49+.55*dust+.46*grit);
    o.Albedo=lerp(o.Albedo,clay,.23);
    if(_Role28< -1.12){
     // Narrow, weathered mortar on the west reveal. The aggregate on the
     // clay continues into the joint instead of outlining every face in white.
     float2 lip124=saturate((.006-uv)/footprint+.5)-saturate(-uv/footprint+.5);
     float2 edge124=saturate((.009-uv)/footprint+.5)-saturate((.006-uv)/footprint+.5);
     float2 fade124=1.-smoothstep(.021,.055,footprint);
     lip124*=fade124;edge124*=fade124;
     o.Albedo*=1.-.085*max(edge124.x,edge124.y);
     half3 mortar124=half3(.31,.245,.176)*(.65+.26*dust+.24*grit);
     o.Albedo=lerp(o.Albedo,mortar124,max(lip124.x,lip124.y)*.65);
    }else o.Albedo=lerp(o.Albedo,half3(.755,.682,.572),joint);
    o.Smoothness=.093;
   }else UNITY_BRANCH if(plank121){
    // Narrow end-grain splinters and sun-bleached fibres rotate with the
    // board. Suppress subpixel fibres as the player backs away.
    float width122=max(.0001,fwidth(uv.y));
    float fade121=1.-smoothstep(.010,.026,width122);
    float fibre121=noiseP(uv*float2(3.2,38.)+i.color.rg*19.);
    float split121=noiseP(uv*float2(9.,19.)+i.color.gr*37.);
    float grain122=noiseP(uv*float2(3.,16.)+i.color.gr*41.);
    float rim122=min(uv.y,.2464-uv.y);
    float worn122=saturate((.008-rim122)/width122+.5)-saturate(-rim122/width122+.5);
    o.Albedo*=1.+fade121*((fibre121-.5)*.78+.4*worn122)+
              (1.-smoothstep(.025,.065,width122))*((grain122-.5)*.37+(split121-.5)*.30);
    o.Smoothness=min(o.Smoothness,.175);
   }
   }
   UNITY_BRANCH if(shell159){
    float2 face=metres159;
    // Full footprint of a pixel along each wall axis, including rolled views.
    float2 pixel=abs(ddx(face))+abs(ddy(face));
    // Keep material coverage and course positions fixed in metres. Only
    // filter contrast within the plaster and brick, never their boundary.
    float grainShape=.53*noiseP(face*3.8)+.31*noiseP(face*8.5)+.08;
    // Original whitewash on the straight elevations. Resolve the 17 and
    // 92 cycles/m components only where the pixel footprint supports them.
    float grain=curved?grainShape:.53*noiseP(face*3.8)+.31*band126(face,filter126,17.)+.16*band126(face,filter126,92.);
    float2 bed=face*float2(1./.26,1./.076);
    bed+=.052*(grainShape-.5);
    bed.x+=.5*floor(bed.y);
    float clay=noiseP(floor(bed)*8.71+3.33);
    float2 rim=frac(bed)-.5;
    float2 gap=(.5-abs(rim))*float2(.26,.076);
    // Integrate the two mortar strips separately. The mean is invariant
    // as a joint becomes narrower than one pixel, including at a grazing view.
    float2 width=max(pixel,.0014);
    float2 halfWidth=.5*width;
    float2 cycle=float2(.26,.076);
    float2 lo=(gap-halfWidth+.004)/cycle,hi=(gap+halfWidth+.004)/cycle;
    float2 mortar=(.008*(floor(hi)-floor(lo))+
                   min(frac(hi)*cycle,.008)-min(frac(lo)*cycle,.008))/width;
    float joint=saturate(mortar.x+mortar.y-mortar.x*mortar.y);
    // Remove energy above the Nyquist limit gradually, with no change in
    // average radiance at the boundary between resolved and distant masonry.
    float cover161=max(pixel.y,pixel.x*.31);
    float resolve=exp2(-750.*cover161*cover161);
    float bloom=noiseP((face+2.74)*.65);
    float rain=noiseP(face*float2(4.,.21));
    float toe=1.-smoothstep(.5,1.8,face.y+.4*grainShape);
    float soot=(.83+.28*rain-.16*toe)*(.78+.36*grain);
    half3 fire=lerp(half3(.184,.063,.029),half3(.469,.216,.096),.5+resolve*(clay-.5));
    half3 bond=lerp(fire,half3(.333,.293,.236),joint)*soot;
    // Fixed coverage. The large islands and broken edges are driven only by
    // the site coordinates, including when a camera zooms or turns.
    float coat=smoothstep(.39,.414,face.y);
    float fissure=noiseP(face*17.64);
    float field=.67*bloom+.33*grainShape+.07*rain+.044*(fissure-.5);
    float edge161=min(.040,.38*fwidth(field));
    float lime=.86*smoothstep(.681-edge161,.708+edge161,field);
    float lip=(1.-smoothstep(.002,.013+edge161,abs(field-.686)))*.013/(.013+edge161);
    half3 chalk=half3(.579,.493,.385)*(.77+.21*grainShape+.13*rain+.095*fissure);
    half3 painted=lerp(bond,chalk,lime)*(1.-.145*lip);
    if(!curved){
     float whitewash=smoothstep(.651,.745,.67*bloom+.33*grain+.07*rain);
     coat*=1.-.77*whitewash;
     painted=bond;
    }
    o.Albedo=lerp(o.Albedo*lerp(.58,1.,step(.398,face.y)),painted,coat);
    // Integrate opposing bevels as one signed slope. The subpixel
    // contributions cancel across mortar instead of alternating every frame.
    float2 sz161=max(pixel,.0008);
    float2 offset161=rim*cycle-sign(rim)*.5*cycle;
    float2 left161=saturate((.012-abs(offset161-.5*sz161))/.008);
    float2 right161=saturate((.012-abs(offset161+.5*sz161))/.008);
    half2 bevel=(right161-left161)*(.008/sz161)*resolve;
    half2 relief=lerp(bevel*.26,half2(grainShape-.5,rain-.5)*.064,lime);
    half2 slope=curved?lerp(o.Normal.xy,relief,coat):o.Normal.xy*.69+coat*bevel*.38;
    o.Normal=normalize(half3(slope,i.facing>0?1:-1));
    o.Smoothness=lerp(o.Smoothness,.092+.147*localRain92,coat);
   }
   o.Emission=0;
   o.Alpha=1;

   // Scene-local compensation for the EFT renderer. Unity preview leaves x at zero.
   if (_PassazhResponse92.x > .5){

    half below92 = 1.-smoothstep(-1.85,-.22,i.worldPos.y);
    half attenuation92 = lerp(_PassazhResponse92.y, _PassazhResponse92.z, below92);
    half luma92=dot(o.Albedo,half3(.24,.68,.08));
    half retain92 = (1.-smoothstep(.028,.28,luma92))*.19;
    attenuation92 = lerp(attenuation92,1.,retain92);
    attenuation92*=1.+.18*(1.-smoothstep(.025,.16,luma92))-.19*smoothstep(.22,.62,luma92);
    o.Albedo *= attenuation92;
    o.Smoothness *= lerp(.84,.72,below92);
    // Diffuse wet-weather response for ordinary surfaces. Pooled water
    // receives its own roughness later, separate from the surrounding slab.
    half grey99=lerp(.50,1.,step(ceiling92,i.worldPos.y+.12));
    o.Smoothness=lerp(o.Smoothness,min(.26,o.Smoothness),grey99);
    // Reduce excess radiance from the two window banks along the covered walkway.
    // Use the corridor axes with a fade across both thresholds.
    float2 g98=i.worldPos.xz-float2(-20.8746,-8.3881);
    float side98=abs(dot(g98,float2(.857,-.515))+1.86);
    float len98=dot(g98,float2(.515,.857));
    half walk98=(1.-smoothstep(1.82,2.38,side98))*(1.-smoothstep(7.05,8.35,abs(len98+1.81)))
       *smoothstep(3.83,4.16,i.worldPos.y)*(1.-smoothstep(8.30,8.67,i.worldPos.y));
    o.Albedo*=1.-.33*walk98;
    o.Smoothness*=1.-.20*walk98;
    // Exterior paving is lit by the EFT sky. Keep wet tarmac rough under cloud cover.
    bool groundSlab = _Slab126>.5 && _Slab126<1.5;
    if((groundSlab || ceiling92<=i.worldPos.y+.12) && abs(i.worldPos.y)<.075){
     // Keep the point-sampled roof mask for rain. At the diagonal edges
     // of the gallery use continuous daylight distance for the surface tone.
     half sky94=1.;
     if(groundSlab){
      half depth94=tex2D(_PassazhDepth104,coverUv92).r*13.28125;
      sky94=1.-smoothstep(.015,1.65,depth94);
     }
     half savedGloss94=o.Smoothness, savedMetal94=o.Metallic;
     // The courtyard as well as the road receives direct sun. Use a soft sky
     // floor for shadow detail and retain the original diffuse texture.
     float2 pavement94=i.worldPos.xz;
     half wet94=saturate(localRain92*2.35)*(1.-_PassageTest97.w);
     half basin94=0.,damp94=0.;
     UNITY_BRANCH if(_PassazhRain>0.){
     float height94=noiseP(pavement94*float2(.75,.49))*.49
         +noiseP(pavement94*1.63)*.25+noiseP(pavement94*4.76)*.16
         +noiseP(pavement94*12.18)*.07+noiseP(pavement94*28.5)*.03;
     half edge94=max(.027,min(.09,fwidth(height94)));
     basin94=smoothstep(.627-edge94,.66+edge94,height94)*wet94;
     damp94=smoothstep(.48,.65,height94)*wet94;
     }
     half yard94=1.-smoothstep(13.,20.,-pavement94.y);
     half diffuse94=lerp(.90,.53,yard94)*(1.-.18*damp94-.13*basin94);
     // The box-projected local reflection is sharpest in standing water.
     // Filter both the fine normal and highlight as a pixel grows across the ground.
     float sample97=length(fwidth(pavement94));
     half resolved97=1.-smoothstep(.012,.065,sample97);
     half pool97=lerp(.41,.613,resolved97);
     o.Smoothness=lerp(min(o.Smoothness,.17)+.077*damp94,pool97,basin94);
     o.Metallic=0;
     UNITY_BRANCH if(_PassazhRain>0.){
     float2 drift99=float2(.038,.021)*_Time.y;
     float2 ripples94=float2(noiseP(pavement94*8.6+drift99),noiseP(pavement94*12.7-drift99.yx))-.5;
     o.Normal=normalize(lerp(o.Normal,half3(ripples94*(.015*resolved97),i.facing>0?1:-1),basin94));
     }
     // Overcast exterior response. Preserve the texture as direct light
     // rises and use diffuse skylight to soften the shadowed end.
     if(_PassageTest97.x<.5){
      diffuse94*=.71;
     }
     UNITY_BRANCH if(groundSlab && _YardPaving>.5){
      half finish=_YardPaving>=18. && _YardPaving<=23.?1.:sky94*(1.-basin94);
      o.Albedo=lerp(o.Albedo,yardPaving(pavement94,span126,o.Albedo),finish);
     }
     o.Albedo*=lerp(1.,diffuse94,sky94);
     o.Smoothness=lerp(savedGloss94,o.Smoothness*(1.-_PassageTest97.z),sky94);
     o.Metallic=lerp(savedMetal94,o.Metallic,sky94);
    }
    if(_Slab126>.5){
     // One opaque surface owns the height, dirt and reflection. No
     // distance-dependent transparent sorting or screen-space distortion.
     half unresolved126=smoothstep(.009,.083,span126);
     o.Normal=normalize(half3(o.Normal.xy*(.84-.68*unresolved126),o.Normal.z));
     o.Smoothness=min(o.Smoothness,.175-.061*unresolved126);
     if(_Slab126>3.5 && abs(i.worldPos.y-4.2)<.01){
      // Discolour the actual floor. The old stage used transparent
      // water quads on top of a second, reflective wet mesh.
      float2 slab=i.worldPos.xz;
      float warp=.58*noiseP(slab*1.08)+.29*noiseP(slab*4.7)+.13*noiseP(slab*21.);
      float patch127=length((slab-float2(-46.2,-17.8))/float2(3.9,1.65))+.89*(warp-.5);
      half stain=(1.-smoothstep(.58,1.13,patch127))*smoothstep(.22,.62,warp);
      o.Albedo*=1.-.21*stain;
      o.Smoothness=lerp(o.Smoothness,.247,stain);
     }else if(_Slab126>1.5&&_Slab126<2.5){
      float2 slab=i.worldPos.xz;
      float2 d=(slab-float2(16.33,-12.97))/float2(2.94,.634);
      float warp=.56*noiseP(slab*1.12)+.28*noiseP(slab*4.66)+.16*noiseP(slab*19.);
      float stain=length(d)+.82*(warp-.5);
      half core=1.-smoothstep(.69,.86,stain);
      half film=1.-smoothstep(.81,1.16,stain);
      o.Albedo*=1.-.185*core-.113*film;
      o.Smoothness=lerp(o.Smoothness,.32+.087*warp,core);
      o.Normal=normalize(half3(o.Normal.xy*(1.-.79*core),o.Normal.z));
     }
    }
    // Rusty seepage on basement concrete. Keep the tiled bath wing, stair
    // finishes and upper slabs dry. World metres join the separate bays.
    UNITY_BRANCH if(_Role28>.5 && _Role28<1.5 && _StairStone<.5 &&
                    abs(i.worldPos.y+2.6)<.014 && i.worldPos.z> -19.25){
     float2 cellPos=i.worldPos.xz;
     float cellWarp=band126(cellPos+13.,span126,1.53)-.5;
     float cellGrit=band126(cellPos,span126,18.3)-.5;
     float2 cellBed=cellPos+float2(.37,-.29)*cellWarp;
     float cellDrain=band126(cellBed,span126,.36);
     float cellSilt=band126(cellBed,span126,4.27)-.5;
     float cellBasin=.65*cellDrain+.35*band126(cellBed+5.,span126,.85)
                     +.17*cellWarp+.102*cellSilt+.056*cellGrit;
     // Narrow broken rivulets lead away from the large damp patches.
     float2 cellRun=cellBed*float2(.34,3.8);
     if(cellPos.x>5.)cellRun=cellBed.yx*float2(.56,4.2);
     float cellVein=band126(cellRun,span126,1.)+.14*cellSilt+.075*cellGrit;
     float cellReach=smoothstep(-19.25,-17.35,cellPos.y);
     float cellFlow=smoothstep(.70,.82,cellVein)*smoothstep(.41,.70,cellDrain)
                   *smoothstep(.0,.85,abs(cellPos.x-5.));
     float cellFilm=max(smoothstep(.49,.67,cellBasin),cellFlow)*cellReach;
     float cellPool=max(smoothstep(.667,.701,cellBasin),cellFlow*.73)*cellReach;
     float cellRim=smoothstep(.53,.583,cellBasin)*(1.-smoothstep(.59,.63,cellBasin))*cellReach;
     o.Albedo*=1.-half3(.24,.287,.32)*cellFilm-.17*cellPool;
     o.Albedo*=1.-half3(.06,.12,.19)*cellRim*(.86+cellGrit);
     o.Smoothness=lerp(o.Smoothness,.275+.06*cellSilt,cellFilm);
     o.Smoothness=lerp(o.Smoothness,.475+.064*cellWarp,cellPool);
     o.Normal=normalize(half3(o.Normal.xy*(1.-.72*cellPool),o.Normal.z));
    }
    UNITY_BRANCH if(_StairStone>.5){
     // Terrazzo treads and 15 cm pressed ceramic squares on the landings.
     // Local stair axes keep the joints normal to each flight.
     float2 floorXZ=i.worldPos.xz;
     float2 dir=floorXZ.x< -44.?float2(-.992546,-.121869):
                float2(floorXZ.x< -15.?-.529919:.529919,-.848048);
     float2 at=float2(dot(floorXZ,dir),dot(floorXZ,float2(-dir.y,dir.x)));
     float a=band126(at,filter126,73.);
     float b=band126(at,filter126,142.);
     float weather=band126(at,filter126,2.4);
     half3 marble=lerp(half3(.093,.081,.069),half3(.39,.365,.316),.52*a+.31*b+.17*weather);
     if(_StairStone>1.5){
      float2 cell=at/.15;
      float2 d=.5-abs(frac(cell)-.5);
      float joint=(1.-smoothstep(.007,.018+filter126*3.,min(d.x,d.y)))*saturate(.018/max(.0001,filter126));
      float ink=noiseP(floor(cell)*2.12);
      float odd=abs(fmod(floor(cell.x)+floor(cell.y),2.));
      marble=lerp(half3(.156,.136,.111),half3(.253,.225,.184),odd)*(.72+.29*ink+.3*weather-.58*joint);
     }
     o.Albedo=lerp(o.Albedo,marble,.78);
     o.Smoothness=.164+.10*a;
     o.Metallic=0;
    }
    // Filter unresolved specular lobes without shifting the material UVs.
    // Use this pixel's normal variance, including tall and oblique surfaces.
    float3 nx128=ddx(o.Normal),ny128=ddy(o.Normal);
    half noise128=saturate(1.7*(dot(nx128,nx128)+dot(ny128,ny128)));
    half distant128=smoothstep(.009,.058,filter126);
    half rough128=1.-o.Smoothness;
    o.Smoothness=1.-sqrt(saturate(rough128*rough128+.115*noise128+.055*distant128));
    o.Normal=normalize(half3(o.Normal.xy*(1.-.41*distant128),o.Normal.z));
    o.Occlusion=Indoor120(coverUv92,i.worldPos.y,ceiling92);
    o.Emission+=Indirect129(i.worldPos,o.Albedo,o.Metallic);
   }
  }
  ENDCG
 }
 Dependency "PassageDepth103" = "Hidden/Passage/Depth103"
 FallBack "Diffuse"
}
// Solid variant 102

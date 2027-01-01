Shader "Passage/Residue27" {
 Properties{ _MainTex("UV",2D)="white"{} _Gloss("Water",Range(0,1))=0
  _Soil124("Dry residue",Range(0,1))=0
  [HideInInspector] _FilmSrc("Source blend",Float)=1 }
 SubShader{
  Tags{"Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True"}
  ZWrite Off Cull Off Offset -1,-1
  // The game uses destination colour as reflectance. No second camera,
  // additive glow or change to destination alpha. Preview retains One.
  Blend [_FilmSrc] OneMinusSrcAlpha, Zero One
  Pass{
   Tags{"LightMode"="Always"}
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
    half _Gloss, _Soil124, _FilmSrc;
   half4 _PassazhResponse92;
   float4 _PassageClub155;
   float4 _MainTex_ST;
   sampler2D _Passage48Color;
   float _Passage48Y, _Passage48Active;
   float4x4 _Passage48VP;
   struct Varyings{
    float4 position:SV_POSITION;
    float2 uv:TEXCOORD0;
    float3 world:TEXCOORD1;
    half4 color:COLOR0;
   };
   Varyings vert(appdata_full v){
    Varyings o;
    o.position=UnityObjectToClipPos(v.vertex);
    o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.color=v.color;
    return o;
   }
   float n(float2 p){
    float2 i=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    float4 a=frac(sin(dot(i,float2(37.39,97.93))+float4(0,37.39,97.93,135.32))*4181.47);
    return lerp(lerp(a.x,a.y,f.x),lerp(a.z,a.w,f.x),f.y);
   }
   half4 frag(Varyings i):SV_Target{
    float2 p=i.world.xz+i.world.y*float2(.45,.86);
    float broad=n(p*1.35);
    float b=.49*broad+.34*n(p*4.8)+.17*n(p*13.7);
    float d=length(i.uv*2.-1.)+(b-.5)*.51;
    half water=step(.5,_Gloss)*(1.-step(.5,_Soil124));
    half cover=1.-smoothstep(lerp(.08,.27,water),.99,d);
    half dirt=saturate(i.color.a)*(.14+.24*b)*smoothstep(.17,.72,b);
    dirt*=lerp(.59,1.,smoothstep(-1.85,-.54,i.world.y));
    // At grazing angles a wet surface returns more of the incident light.
    half pool=1.-smoothstep(.68,.785,d);
    half facing=saturate(normalize(_WorldSpaceCameraPos-i.world).y);
    half skim=1.-facing;
    half sheen=skim*skim*(.018+.046*smoothstep(.35,.68,b));
    // Mirror the powered pendant in the local water plane.
    float3 lamp=_PassageClub155.xyz-i.world;
    float3 eye=_WorldSpaceCameraPos-i.world;
    float height=max(.04,eye.y+lamp.y);
    float2 glint=(lamp.xz*eye.y+eye.xz*lamp.y)/height;
    glint+=float2(b-.5,broad-.5)*.24;
    half mount=saturate(1.-abs(lamp.y-3.13)*2.);
    half lobe=1.-smoothstep(.015,.38,dot(glint,glint));
    UNITY_BRANCH if(water>.5 && _FilmSrc>1.5){
     // Keep deposits in world space. Only the ripples and the edge
     // antialiasing depend on pixel footprint, never the basin extent.
     bool boards=abs(i.world.y-4.2)<.065;
     bool cellar=i.world.y< -1.85;
     float2 along=float2(p.x+.21*p.y,p.y-.21*p.x);
     float run=n(p*5.);
     float vein=n(p*14.);
     float grit=n(p*39.);
     float chips=.51*run+.29*vein+.15*grit+.025;
     float2 basin=i.uv*2.-1.;
     // Fine broken contours of the original wet patches. The anisotropy
     // of the planks affects only the ripple, not the shape of the whole pool.
     float edge=length(basin)+.64*(chips-.5)+.145*(b-.5);
     float scale=clamp(.54*fwidth(edge),.009,.095);
     half mask=1.-smoothstep(.88,.995,max(abs(basin.x),abs(basin.y)));
     half depth=1.-smoothstep(.715-scale,.924+scale,edge);
     half inside=smoothstep(.125,.85,depth);
     half border=4.*depth*(1.-depth);
     half ripple=smoothstep(.24,.76,.58*b+.24*vein+.18*grit);
     half spec=saturate(_PassageClub155.w)*mount*(1.-smoothstep(42.,72.,dot(lamp.xz,lamp.xz)));
     half broken=.28+.72*smoothstep(.24,.71,.53*b+.47*vein);
     half grain=boards?n(along*float2(1.3,12.)):run;
     // Many of the small cellar pools overlap. Keep the centre close to
     // unity gain so neither occlusion nor bright reflections compound.
     half wet=depth*(cellar?.139:.245);
     half shine=border*broken*(cellar?.59:.88)
                +inside*((cellar?.096:.137)+(.118+.20*skim*skim)*ripple*(.42+.58*grain))
                +inside*lobe*spec*(.57+.55*vein);
     half3 light=lerp(half3(.82,.94,1.),half3(1.,.91,.79),cellar?.67:.29);
     return half4(light*shine*mask,wet*mask);
    }
    sheen+=.08*_PassageClub155.w*mount*lobe;
    half film=.095*cover+pool*(.35+.06*b-sheen);
    half opacity=lerp(dirt*cover,film,water);
    if(_PassazhResponse92.x>.5)
     return half4(0,0,0,opacity);
    // Standalone preview may explicitly request its planar reflection.
    half3 rgb=i.color.rgb*(.25+.15*b)*opacity;
    if(_Passage48Active>.5 && water>.5 && abs(i.world.y-_Passage48Y)<.065){
     float4 h=mul(_Passage48VP,float4(i.world.x,_Passage48Y,i.world.z,1));
     float2 uv=h.xy/max(h.w,.001)*.5+.5;
     float2 v=min(uv,1-uv);
     half visible=saturate(min(v.x,v.y)*35)*step(.02,h.w);
     half inv=1.-saturate(normalize(_WorldSpaceCameraPos-i.world).y);
     half3 reflected=tex2Dlod(_Passage48Color,float4(clamp(uv,.003,.997),0,.41+.53*b)).rgb;
     rgb=lerp(rgb,reflected*opacity,visible*(.257+.512*inv*inv));
    }
    return half4(rgb,opacity);
   }
   ENDCG
  }
 }
}

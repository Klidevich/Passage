// Sky visibility darkens indirect diffuse and specular only. No added light.
sampler2D _PassazhDepth104;
half Indoor120(float2 uv,float y,float ceiling){
 half4 room=tex2D(_PassazhDepth104,uv);
 half depth=room.r*13.28125;
 half sealedRoom=y<-.01?room.g:y<4.19?room.b:y<8.89?room.a:0.;
 half indoor=smoothstep(.04,2.4,depth)*smoothstep(.07,.22,ceiling-y);
 half basement=smoothstep(.025,.20,-y);
 return lerp(lerp(1.-.68*indoor,.18,basement),.016,sealedRoom);
}

 // RGB holds the current lamp and sun return. Alpha is sky visibility
 // propagated from the exterior and openings through the room grid.
 sampler3D _PassazhBounce;
 float4 _PassazhBounceGrid;
 half _PassazhBounceGain, _PassazhBounceSun;
 #if UNITY_VERSION >= 600000
 half4 _PassazhDayScatter;
 float4 _CloudLight98;
 #endif
 half3 Indirect129(float3 world,half3 albedo,half metallic){
  #if !defined(UNITY_PASS_SHADOWCASTER) && !defined(UNITY_PASS_FORWARDADD)
  // Sample on the visible side of thin walls. A geometric normal avoids
  // bump detail dragging the sample across the floor or behind a panel.
  float3 n=cross(ddy(world),ddx(world));
  n*=rsqrt(max(dot(n,n),1.e-20));
  n*=dot(_WorldSpaceCameraPos-world,n)<0.?-1.:1.;
  float3 pos=world+n*float3(.39,.30,.39);
  float3 uvw=float3(pos.xz*_PassazhBounceGrid.x+.5,(pos.y+_PassazhBounceGrid.z)*_PassazhBounceGrid.y);
  half4 flux=tex3D(_PassazhBounce,uvw);
  half sky=flux.a*_PassazhBounceSun;
  half3 skyColor=lerp(half3(.060,.054,.045),half3(.047,.062,.083),.5+.5*n.y);
  half3 bounce=skyColor*sky+flux.rgb*half3(.119,.112,.103);
  #if UNITY_VERSION >= 600000
  // The strong daylight correction is calibrated for sun-facing masonry.
  // A shaded door or the sides of cargo must not inherit that correction.
  // Use the geometric face, never a normal map or a camera-space highlight.
  half wall=1.-saturate(abs(n.y));
  half facingSun=smoothstep(.03,.65,dot(n,_CloudLight98.xyz));
  #if defined(PASSAGE_STRUCTURE)
   half response=lerp(.435,1.,facingSun);
  #else
   // Keep sky fill in shade. Sunlit props already receive a direct key.
   half response=lerp(.32,.115,facingSun);
  #endif
  half2 gain=lerp(_PassazhDayScatter.xz,_PassazhDayScatter.yw,wall*response);
  half outside=smoothstep(.008,.066,sky)*saturate((world.y+.22)*5.);
  half3 diffuseSky=sky*half3(.052,.059,.069);
  // The RGB field also contains lamp return. Cap its daylight contribution
  // on the back of a wall. The original, coloured fixture term above stays.
  half3 reflected=min(flux.rgb,sky*(1.35-.57*wall*(1.-facingSun)))*half3(.135,.098,.067);
  bounce+=outside*(diffuseSky*gain.x+reflected*gain.y);
  #endif
  // Only diffuse reflectance participates. Gloss, independent luminaires,
  // the sky and transparent materials keep their own lighting.
  return bounce*_PassazhBounceGain*albedo*(1.-saturate(metallic));
  #else
  return 0;
  #endif
 }

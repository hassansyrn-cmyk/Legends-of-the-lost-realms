Shader "LostRealms/Weathered" {
 Properties { _Color("Base", Color)=(.2,.4,.3,1) _Detail("Detail",Color)=(.3,.5,.25,1) _MainTex("Realm Terrain",2D)="white"{} _Scale("Scale",Float)=1 _TileScale("Terrain Tile Scale",Float)=.13 }
 SubShader { Tags { "RenderType"="Opaque" } LOD 200
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma multi_compile_instancing
 #pragma target 3.0
 fixed4 _Color,_Detail; sampler2D _MainTex; float _Scale,_TileScale;
 UNITY_INSTANCING_BUFFER_START(Props)
 UNITY_INSTANCING_BUFFER_END(Props)
 struct Input { float3 worldPos; };
 void surf(Input IN,inout SurfaceOutputStandard o){
  float3 tile=tex2D(_MainTex,IN.worldPos.xz*_TileScale).rgb;
  float3 macroTex=tex2D(_MainTex,IN.worldPos.xz*(_TileScale*0.21*_Scale)+float2(0.37,0.61)).rgb;
  float lum=dot(macroTex,float3(0.299,0.587,0.114));
  float elev=saturate(IN.worldPos.y*0.08+0.5);
  float3 weathering=lerp(_Color.rgb,_Detail.rgb,smoothstep(0.22,0.78,lum*0.85+elev*0.15));
  float3 terrain=tile*lerp(_Color.rgb,_Detail.rgb,0.30);
  o.Albedo=lerp(weathering,terrain,0.82);
  o.Metallic=0;
  o.Smoothness=lerp(0.08,0.24,saturate(lum));
  o.Occlusion=0.94;
 }
 ENDCG
 } FallBack "Diffuse"
}

// Wind-swayed foliage for scattered trees, bushes, grass and flowers. Built-in-renderer port of the idea behind the
// open world's LostRealmsFoliage (URP): a slow trunk bend plus a faster leaf flutter, both growing with height above
// the prop's base, phase-shifted by world position so a grove never moves in lockstep. Works in WORLD space, so the
// rotated imports of the desert/snow packs (root rotation (270,x,0)) bend the right way. Shadows sway too (addshadow).
// Loaded through Resources (Shaders/FoliageWind) so player builds never strip it; RealmProps falls back to Standard.
Shader "LostRealms/FoliageWind" {
 Properties {
  _Color("Tint",Color)=(1,1,1,1)
  _MainTex("Albedo",2D)="white"{}
  _Glossiness("Smoothness",Range(0,1))=.18
  _Sway("Trunk sway (m)",Float)=.12
  _Flutter("Leaf flutter (m)",Float)=.035
  _SwayHeight("Height for full sway (m)",Float)=3
  _WindDir("Wind direction (xz)",Vector)=(1,0,.35,0)
  _WindSpeed("Wind speed",Float)=1
 }
 SubShader {
  Tags{"RenderType"="Opaque" "DisableBatching"="True"}
  LOD 200
  CGPROGRAM
  #pragma surface surf Standard vertex:vert addshadow fullforwardshadows
  #pragma target 3.0
  sampler2D _MainTex;fixed4 _Color;half _Glossiness;
  float _Sway,_Flutter,_SwayHeight,_WindSpeed;float4 _WindDir;
  struct Input{float2 uv_MainTex;};
  void vert(inout appdata_full v){
   float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
   float3 origin=float3(unity_ObjectToWorld._m03,unity_ObjectToWorld._m13,unity_ObjectToWorld._m23);
   float h=saturate((world.y-origin.y)/max(.1,_SwayHeight));
   float bend=h*h;
   float t=_Time.y*_WindSpeed;
   float phase=dot(origin.xz,float2(.37,.53));
   float2 dir=normalize(_WindDir.xz+1e-4);
   // Trunk: a slow lean with a gust swell; leaves: a quicker per-vertex flutter.
   float trunk=(sin(t*1.1+phase)*.6+sin(t*.43+phase*1.7)*.4+.35)*_Sway*bend;
   float leaf=sin(t*4.7+dot(world,float3(1.3,.9,1.7)))*_Flutter*h;
   world.xz+=dir*trunk+float2(leaf,leaf*.6);
   world.y+=leaf*.35;
   v.vertex.xyz=mul(unity_WorldToObject,float4(world,1)).xyz;
  }
  void surf(Input IN,inout SurfaceOutputStandard o){
   fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color;
   o.Albedo=c.rgb;o.Metallic=0;o.Smoothness=_Glossiness;o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}

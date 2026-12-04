Shader "LostRealms/RealmAurora" {
 Properties {
  _ColorA ("Primary Curtain", Color) = (0.28, 0.95, 0.72, 0.28)
  _ColorB ("Secondary Curtain", Color) = (0.35, 0.62, 1.0, 0.24)
  _Speed ("Flow Speed", Float) = 0.45
  _Intensity ("HDR Intensity", Range(0.2, 4.0)) = 1.6
 }
 SubShader {
  Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Blend SrcAlpha One
  Cull Off
  ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"

   fixed4 _ColorA, _ColorB;
   float _Speed, _Intensity;

   struct appdata {
    float4 vertex : POSITION;
    float2 uv : TEXCOORD0;
   };

   struct v2f {
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    float worldX : TEXCOORD1;
   };

   v2f vert(appdata v) {
    v2f o;
    float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
    float wave = sin(_Time.y * _Speed + wp.x * 0.14 + wp.z * 0.08) * 1.4;
    v.vertex.y += wave * 0.22 * (v.uv.y - 0.5);
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv;
    o.worldX = wp.x;
    return o;
   }

   half4 frag(v2f i) : SV_Target {
    float t = _Time.y * _Speed;
    float ribbon = 0.5 + 0.5 * sin(i.uv.x * 18.0 + t * 1.7 + sin(i.uv.y * 6.0 - t) * 1.2 + i.worldX * 0.1);
    float shimmer = 0.5 + 0.5 * cos(i.uv.x * 9.0 - t * 1.1 + i.worldX * 0.05);
    float fadeX = smoothstep(0.0, 0.2, i.uv.x) * smoothstep(1.0, 0.8, i.uv.x);
    float fadeY = smoothstep(0.0, 0.35, i.uv.y) * smoothstep(1.0, 0.72, i.uv.y);
    float mask = fadeX * fadeY * lerp(0.35, 1.0, ribbon * shimmer);
    half3 tint = lerp(_ColorA.rgb, _ColorB.rgb, ribbon);
    half alpha = saturate(mask * lerp(_ColorA.a, _ColorB.a, shimmer));
    return half4(tint * _Intensity * alpha, alpha);
   }
   ENDCG
  }
 }
}

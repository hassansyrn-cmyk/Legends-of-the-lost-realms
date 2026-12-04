Shader "LostRealms/RealmLiquid" {
 Properties {
  _ShallowColor ("Shallow Color", Color) = (0.14, 0.45, 0.46, 0.85)
  _DeepColor ("Deep Color", Color) = (0.05, 0.16, 0.22, 0.95)
  _FoamColor ("Crest / Glow Color", Color) = (0.55, 0.92, 0.88, 1)
  _Speed ("Flow Speed", Float) = 0.22
  _WaveScale ("Wave Scale", Float) = 0.08
  _Emission ("HDR Emission", Range(0, 3)) = 0.4
 }
 SubShader {
  Tags { "Queue"="Transparent-50" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Blend SrcAlpha OneMinusSrcAlpha
  ZWrite Off
  Cull Back
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma target 3.0
   #include "UnityCG.cginc"

   fixed4 _ShallowColor, _DeepColor, _FoamColor;
   float _Speed, _WaveScale, _Emission;

   struct appdata {
    float4 vertex : POSITION;
    float2 uv : TEXCOORD0;
   };

   struct v2f {
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 worldPos : TEXCOORD1;
    UNITY_FOG_COORDS(2)
   };

   v2f vert(appdata v) {
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv;
    o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
   }

   half4 frag(v2f i) : SV_Target {
    float2 p = i.worldPos.xz * _WaveScale;
    float t = _Time.y * _Speed;
    float w1 = sin(p.x * 1.9 + t * 2.1 + cos(p.y * 1.4 - t * 1.6));
    float w2 = cos(p.y * 2.3 - t * 1.8 + sin(p.x * 1.7 + t * 1.3));
    float crest = saturate((w1 * w2) * 0.5 + 0.5);
    float band = smoothstep(0.66, 0.96, crest);

    float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
    float fresnel = pow(saturate(1.0 - abs(viewDir.y)), 2.5);

    half3 col = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(0.35 + crest * 0.65));
    col = lerp(col, _FoamColor.rgb * (1.0 + _Emission), saturate(band * 0.72 + fresnel * 0.35));

    float2 edge = abs(i.uv - 0.5) * 2.0;
    float radial = 1.0 - smoothstep(0.55, 0.98, length(edge));
    half alpha = saturate(lerp(_DeepColor.a, _ShallowColor.a, crest) * radial);

    fixed4 outCol = fixed4(col, alpha);
    UNITY_APPLY_FOG(i.fogCoord, outCol);
    return outCol;
   }
   ENDCG
  }
 }
}

Shader "LostRealms/VfxAdditive" {
    Properties {
        _TintColor ("Tint Color", Color) = (1,1,1,1)
        _MainTex ("Particle Texture", 2D) = "white" {}
        _InvFade ("Soft Particles Factor", Range(0.01,3.0)) = 1.5
        _RimPower ("Fresnel Rim", Range(0,4)) = 0
    }
    Category {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Blend SrcAlpha One
        Cull Off Lighting Off ZWrite Off
        SubShader {
            Pass {
                CGPROGRAM
                #pragma vertex vert
                #pragma fragment frag
                #pragma multi_compile_particles
                #pragma target 3.0
                #include "UnityCG.cginc"
                sampler2D _MainTex;
                fixed4 _TintColor;
                float4 _MainTex_ST;
                float _InvFade;
                float _RimPower;
                #ifdef SOFTPARTICLES_ON
                UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
                #endif
                struct appdata_t {
                    float4 vertex : POSITION;
                    float3 normal : NORMAL;
                    fixed4 color : COLOR;
                    float2 texcoord : TEXCOORD0;
                };
                struct v2f {
                    float4 vertex : SV_POSITION;
                    fixed4 color : COLOR;
                    float2 texcoord : TEXCOORD0;
                    half rimBoost : TEXCOORD1;
                    #ifdef SOFTPARTICLES_ON
                    float4 projPos : TEXCOORD2;
                    #endif
                };
                v2f vert (appdata_t v) {
                    v2f o;
                    o.vertex = UnityObjectToClipPos(v.vertex);
                    o.color = v.color * _TintColor;
                    o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                    half rimOn = step(0.01, _RimPower);
                    float3 viewN = normalize(mul((float3x3)UNITY_MATRIX_IT_MV, v.normal) + float3(0,0,1e-5));
                    float3 viewV = normalize(-UnityObjectToViewPos(v.vertex) + float3(0,0,1e-5));
                    half fres = pow(saturate(1.0 - abs(dot(viewN, viewV))), max(0.01, _RimPower));
                    o.rimBoost = lerp(1.0, 0.55 + fres * 1.45, rimOn);
                    #ifdef SOFTPARTICLES_ON
                    o.projPos = ComputeScreenPos(o.vertex);
                    COMPUTE_EYEDEPTH(o.projPos.z);
                    #endif
                    return o;
                }
                fixed4 frag (v2f i) : SV_Target {
                    #ifdef SOFTPARTICLES_ON
                    float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.projPos)));
                    float partZ = i.projPos.z;
                    float fade = saturate(_InvFade * (sceneZ - partZ));
                    i.color.a *= fade;
                    #endif
                    fixed4 tex = tex2D(_MainTex, i.texcoord);
                    return i.color * 2.0f * i.rimBoost * tex;
                }
                ENDCG
            }
        }
    }
}

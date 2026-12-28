// Flat bright colour: lasers, sparks, instruments, shadows and shockwave.
Shader "HollowPlanet/Glow"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
        _Rim ("Rim only", Range(0,1)) = 0
        _Soft ("Round particle", Range(0,1)) = 0
        _Painted ("Vertex colours are screen colours", Range(0,1)) = 0
        [IntRange] _Stencil ("Stay off this stencil value", Range(0,255)) = 255
        _Offset ("Depth offset", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha [_DstBlend]
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            Offset [_Offset], [_Offset]
            Stencil { Ref [_Stencil] Comp NotEqual }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Eyes.cginc"

            struct appdata
            {
                float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 _Color;
            float _Rim, _Soft, _Painted;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = ForThisEye(UnityObjectToClipPos(v.vertex));
                float4 c = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = lerp(c.rgb, GammaToLinearSpace(c.rgb), _Painted);
                #endif
                o.color = c * _Color;
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 c = i.color;
                if (_Rim > 0)
                {
                    float3 view = normalize(_WorldSpaceCameraPos - i.world);
                    float facing = abs(dot(normalize(i.normal), view));
                    c.a *= lerp(1, pow(1 - facing, 2.5), _Rim);
                }
                if (_Soft > 0)
                {
                    float r = length(i.uv - 0.5) * 2;
                    c.a *= lerp(1, saturate(1.2 - r * r * 1.2), _Soft);
                }
                return c;
            }
            ENDCG
        }
    }
}

// Ships, people and the cockpit: soft shading, and a bright rim that keeps shapes readable without colour.
Shader "HollowPlanet/Solid"
{
    Properties
    {
        _Color ("Main", Color) = (1,1,1,1)
        _Accent ("Accent", Color) = (1,1,1,1)
        _Metal ("Bare metal", Color) = (0.36,0.4,0.48,1)
        _EdgeColor ("Rim", Color) = (1,1,1,1)
        _EdgeWidth ("Rim width in pixels", Float) = 2
        _Fill ("Light from the pilot's side", Range(0,1)) = 0.5
        _Shine ("Shine", Range(0,1)) = 0.22
        [IntRange] _Stencil ("Stencil value to write", Range(0,255)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Stencil { Ref [_Stencil] Comp Always Pass Replace }

        CGINCLUDE
        #pragma target 3.0
        #pragma multi_compile_instancing
        #include "UnityCG.cginc"
        #include "Light.cginc"

        struct appdata
        {
            float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float3 rim : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        float4 _Color, _Accent, _Metal, _EdgeColor;
        float _EdgeWidth, _Fill, _Shine;
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct v2f
            {
                float4 pos : SV_POSITION; float4 recipe : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.recipe = v.color;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), sun = SunDirection(i.world);
                float3 eye = normalize(_WorldSpaceCameraPos - i.world);
                float3 paint = lerp(_Metal.rgb, lerp(_Color.rgb, _Accent.rgb, i.recipe.g), i.recipe.a) * i.recipe.r;
                float light = 0.16 + 0.84 * saturate(dot(n, sun));
                light = max(light, _Fill * (0.3 + 0.7 * saturate(dot(n, eye))));
                float shine = pow(saturate(dot(n, normalize(sun + eye))), 36) * _Shine;
                float3 col = lerp(paint * light + shine, paint, i.recipe.b);
                return float4(col, 1);
            }
            ENDCG
        }

        Pass
        {
            // The same shape pushed outwards and turned inside out, so only its rim shows around the edge.
            // The offset keeps thin parts, seen edge on, in front of their own rim.
            Cull Front
            Offset 2, 2
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct v2f
            {
                float4 pos : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 world = mul((float3x3)unity_ObjectToWorld, v.rim);
                float2 push = mul((float3x3)UNITY_MATRIX_VP, world).xy * _ScreenParams.xy;
                push /= max(length(push), 0.0001);
                o.pos.xy += push * (_EdgeWidth * 2 / _ScreenParams.xy) * o.pos.w;
                // Parts without a rim collapse to nothing.
                if (dot(v.rim, v.rim) < 0.01) o.pos = float4(0, 0, 0, 1);
                return o;
            }

            float4 frag (v2f i) : SV_Target { return float4(_EdgeColor.rgb, 1); }
            ENDCG
        }
    }
}

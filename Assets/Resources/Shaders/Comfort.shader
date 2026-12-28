// Drawn on a small sphere around the player's head: darkens the edges of the view during turns, and fades to black.
Shader "HollowPlanet/Comfort"
{
    Properties { _Color ("Colour", Color) = (0,0,0,1) _Vignette ("Vignette", Range(0,1)) = 0 _Fade ("Fade", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Eyes.cginc"

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 local : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            fixed4 _Color;
            float _Vignette, _Fade;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = ForThisEye(UnityObjectToClipPos(v.vertex));
                o.local = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float ahead = normalize(i.local).z;               // 1 straight ahead, 0 at the side
                float inner = lerp(0.35, 0.86, _Vignette);
                float ring = _Vignette * (1 - smoothstep(inner - 0.18, inner + 0.06, ahead));
                return fixed4(_Color.rgb, saturate(max(ring, _Fade)));
            }
            ENDCG
        }
    }
}

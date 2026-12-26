// Solid shapes with bright outlines. The outline is what makes objects readable without relying on colour.
Shader "HollowPlanet/Neon"
{
    Properties
    {
        _Color ("Fill", Color) = (1,1,1,1)
        _EdgeColor ("Edge", Color) = (1,1,1,1)
        _EdgeWidth ("Edge width in pixels", Float) = 1.6
        _Glow ("Unlit amount", Range(0,1)) = 0.35
        _FogColor ("Fog", Color) = (0,0,0,1)
        _FogEnd ("Fog distance, 0 for none", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float3 bary : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION; fixed4 color : COLOR; float3 bary : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color, _EdgeColor, _FogColor;
            float _EdgeWidth, _Glow, _FogEnd;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.bary = v.bary;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 toEye = _WorldSpaceCameraPos - i.world;
                float dist = length(toEye);
                // Lit from the pilot's side, so shapes you look at are never lost in shadow.
                float light = saturate(dot(normalize(i.normal), toEye / max(dist, 0.001)));
                fixed3 col = _Color.rgb * i.color.rgb * lerp(0.35 + 0.65 * light, 1, _Glow);

                float3 w = max(fwidth(i.bary), 1e-5);
                float3 e = smoothstep(w * _EdgeWidth * 0.5, w * (_EdgeWidth * 0.5 + 1.0), i.bary);
                float edge = 1 - min(e.x, min(e.y, e.z));
                // Triangles only a few pixels wide would turn into shimmering noise, so ease their lines out.
                float fade = saturate(1.6 - 4.0 * max(w.x, max(w.y, w.z)));
                col = lerp(col, _EdgeColor.rgb, edge * lerp(0.35, 1, fade) * _EdgeColor.a);

                if (_FogEnd > 0) col = lerp(col, _FogColor.rgb, saturate(dist / _FogEnd) * 0.75);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}

// Cratered rock, and the walls of the caves, which are lit by the ship's own lights and by lamps.
// Vertex colours: red is the tone, green is lamp light, blue is how far underground it is, alpha is 0 for yellow light.
// One small texture holds slopes and brightness, and is wrapped around the planet from three
// sides at two sizes, so there are no seams and it stays sharp up close.
Shader "HollowPlanet/Moon"
{
    Properties
    {
        _MainTex ("Slopes (RG) and tone (B)", 2D) = "gray" {}
        _Color ("Brightest ground", Color) = (0.42,0.41,0.4,1)
        _Shade ("Ground in shadow", Color) = (0.06,0.07,0.12,1)
        _Rock ("Brightest cave wall", Color) = (0.35,0.42,0.49,1)
        _BandRock ("Brightest wall in yellow light", Color) = (0.47,0.41,0.23,1)
        _FogColor ("Space", Color) = (0,0,0,1)
        _FogEnd ("Fade distance", Float) = 600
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
            #include "Eyes.cginc"
            #include "Light.cginc"

            struct appdata
            {
                float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION; float4 cave : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _Color, _Shade, _Rock, _BandRock, _FogColor;
            float _FogEnd;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = ForThisEye(UnityObjectToClipPos(v.vertex));
                o.cave = v.color;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            // Slope as a push on the normal (xyz) and tone (w).
            float4 Rock (float3 p, float3 weight)
            {
                float3 x = tex2D(_MainTex, p.yz).rgb, y = tex2D(_MainTex, p.xz).rgb, z = tex2D(_MainTex, p.xy).rgb;
                float3 push = weight.x * float3(0, x.rg * 2 - 1) + weight.z * float3(z.rg * 2 - 1, 0);
                push.xz += weight.y * (y.rg * 2 - 1);
                return float4(-push, dot(weight, float3(x.b, y.b, z.b)));
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 weight = pow(abs(n), 4);
                weight /= weight.x + weight.y + weight.z;
                float4 broad = Rock(i.world / 118, weight), fine = Rock(i.world / 27 + 0.37, weight);
                n = normalize(n + broad.xyz * 1.5 + fine.xyz * 1.1);

                float light = saturate(dot(n, SunDirection(i.world)) * 1.3 - 0.05);
                float tone = saturate(lerp(0.5, 1.0, i.cave.r) * (broad.w + 0.38) * (0.62 + 0.62 * fine.w));
                float3 col = lerp(_Shade.rgb, _Color.rgb, light) * tone;
                float3 eye = _WorldSpaceCameraPos - i.world;
                float away = length(eye);
                // The ship's lights fade with distance. The lamps do not, so they show where the tunnel goes.
                float head = saturate(dot(n, eye / max(away, 0.001)) * 1.15 + 0.1) * exp(-away / 85);
                float3 rock = lerp(_Rock.rgb, _BandRock.rgb, (1 - i.cave.a) * i.cave.g);
                float3 lit = lerp(_Shade.rgb, rock, saturate(0.06 + head * 0.6 + i.cave.g * (0.6 + 0.4 * light))) * tone;
                col = lerp(max(col, _Rock.rgb * tone * i.cave.g * 0.9), lit, i.cave.b);
                col = lerp(col, _FogColor.rgb, saturate(away / _FogEnd) * 0.6);
                return float4(col, 1);
            }
            ENDCG
        }
    }
}

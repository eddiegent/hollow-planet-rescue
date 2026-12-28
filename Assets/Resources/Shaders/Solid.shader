// Ships, people, bases and the cockpit: painted metal, glass and rubber that reflect what is around them, with
// shadows of their own. A bright rim keeps shapes readable without colour. It fades out when you are close.
Shader "HollowPlanet/Solid"
{
    Properties
    {
        _Color ("Main", Color) = (1,1,1,1)
        _Accent ("Accent", Color) = (1,1,1,1)
        _Metal ("Bare metal", Color) = (0.36,0.4,0.48,1)
        _EdgeColor ("Rim", Color) = (1,1,1,1)
        _EdgeWidth ("Rim width in pixels", Float) = 2
        _EdgeNear ("Rim is gone closer than this", Float) = 14
        _Fill ("Light from the pilot's side, far away", Range(0,1)) = 0.5
        _FillNear ("Light from the pilot's side, close up", Range(0,1)) = 0.1
        [NoScaleOffset] _Hull ("Grime, seams and slopes", 2D) = "gray" {}
        _Tile ("Metres across for one tile of hull", Float) = 4
        _Plates ("Seams and bolts", Range(0,1)) = 0.5
        _Grime ("Grime", Range(0,1)) = 0.5
        _Rough ("Roughness of the paint", Range(0,1)) = 0.2
        _Flake ("Metal in the paint", Range(0,1)) = 0.8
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
        #include "Eyes.cginc"
        #include "Reflect.cginc"

        struct appdata
        {
            float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 rim : TEXCOORD0; // w is how open it is to the sky
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        float4 _Color, _Accent, _Metal, _EdgeColor;
        float _EdgeWidth, _EdgeNear, _Fill, _FillNear, _Tile, _Plates, _Grime, _Rough, _Flake;
        sampler2D _Hull;
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct v2f
            {
                float4 pos : SV_POSITION; float4 recipe : TEXCOORD0; float4 world : TEXCOORD1; float3 normal : TEXCOORD2;
                float3 local : TEXCOORD3; float3 face : TEXCOORD4; float3 turnX : TEXCOORD5; float3 turnY : TEXCOORD6; float3 turnZ : TEXCOORD7;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = ForThisEye(UnityObjectToClipPos(v.vertex));
                o.recipe = v.color;
                o.world = float4(mul(unity_ObjectToWorld, v.vertex).xyz, v.rim.w);
                o.local = v.vertex.xyz;
                o.face = v.normal;
                o.normal = UnityObjectToWorldNormal(v.normal);
                // The object's own axes in the world, to turn bumps the right way.
                o.turnX = normalize(mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0)));
                o.turnY = normalize(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0)));
                o.turnZ = normalize(mul((float3x3)unity_ObjectToWorld, float3(0, 0, 1)));
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 world = i.world.xyz, sun = SunDirection(world), up = normalize(world);
                float3 eye = _WorldSpaceCameraPos - world;
                float away = length(eye), open = i.world.w, painted = i.recipe.a;
                eye /= max(away, 0.001);

                float3 paint = lerp(_Metal.rgb, lerp(_Color.rgb, _Accent.rgb, i.recipe.g), painted) * i.recipe.r;
                if (i.recipe.b > 0.5) return float4(Film(lerp(paint, float3(1, 1, 1), 0.2) * 1.5), 1);

                // The hull texture is laid on from the side that this surface faces most.
                float3 at = i.local / _Tile, dx = ddx(at), dy = ddy(at), k = abs(i.face), push = 0;
                float4 hull;
                if (k.y > k.x && k.y > k.z) { hull = tex2Dgrad(_Hull, at.xz, dx.xz, dy.xz); push.xz = hull.ba * 2 - 1; }
                else if (k.x > k.z) { hull = tex2Dgrad(_Hull, at.zy, dx.zy, dy.zy); push.zy = hull.ba * 2 - 1; }
                else { hull = tex2Dgrad(_Hull, at.xy, dx.xy, dy.xy); push.xy = hull.ba * 2 - 1; }

                // What it is made of: paint, bare metal, rubber or glass.
                float dark = (1 - painted) * step(i.recipe.r, 0.1), glass = dark * step(i.recipe.r, 0.04), rubber = dark - glass;
                float metal = 1 - max(painted, dark), seam = hull.g * _Plates * (1 - dark), clean = smoothstep(0.25, 0.6, hull.r);
                float3 body = paint / max(i.recipe.r, 0.1) * lerp(1, i.recipe.r, painted) * lerp(1, 0.75 * (0.35 + 0.65 * i.recipe.r), metal);
                body *= lerp(float3(1, 1, 1), lerp(float3(0.66, 0.63, 0.6), float3(1.03, 1.03, 1.03), clean), _Grime);
                body *= 1 - seam * 0.7;
                body = lerp(lerp(body, float3(0.022, 0.024, 0.028), rubber), float3(0.006, 0.008, 0.012), glass);
                float rough = lerp(0.27, _Rough, painted) + (0.5 - hull.r) * 0.5 * _Grime + seam * 0.3;
                rough = clamp(lerp(lerp(rough, 0.6, rubber), 0.04, glass), 0.04, 0.95);

                float3 surface = normalize(i.normal);
                float3 n = normalize(surface - (i.turnX * push.x + i.turnY * push.y + i.turnZ * push.z) * (_Plates * (1 - dark) * 0.8));
                float3 mid = normalize(sun + eye), mirror = reflect(-eye, n);
                float facing = max(dot(n, eye), 0.03), nh = saturate(dot(n, mid)), vh = saturate(dot(eye, mid));
                float direct = saturate(dot(n, sun));
                if (direct > 0) direct *= SunShadow(world, surface) * (0.45 + 0.55 * open);

                float3 base = lerp(lerp(float3(0.05, 0.05, 0.05), body, _Flake * 0.6 * (1 - dark)), body, metal);
                float a = rough * rough, a2 = a * a, d = nh * nh * (a2 - 1) + 1, g = a * 0.5;
                float spot = min(a2 / (3.1416 * d * d + 0.0001) / (4 * (direct * (1 - g) + g) * (facing * (1 - g) + g)), 9);
                float3 edgeOn = base + (max(1 - rough, base) - base) * pow(1 - facing, 5);
                float3 shine = base + (1 - base) * pow(1 - vh, 5);

                // Softer light from everything around, more of it from the pilot's side as things get further away.
                float fill = lerp(_FillNear, _Fill, smoothstep(12, 80, away));
                float3 soft = Around(n, up, 1) * 0.34 + 0.02 + fill * (0.35 + 0.65 * facing);
                soft *= open;
                float toSun = saturate(dot(mirror, sun));
                float3 seen = Around(mirror, up, rough);
                seen += float3(1, 0.96, 0.9) * (pow(toSun, lerp(900, 9, sqrt(rough))) * lerp(9, 0.5, rough) * step(0.001, direct) + pow(toSun, 7) * 0.35 + pow(toSun, 2) * 0.05);
                seen *= saturate(open * open + open * facing);

                float3 col = body * (1 - metal) * (direct * 1.25 + soft * 1.05) * (1 - _Flake * 0.45 * painted);
                col += shine * (spot * direct * 2.6) + seen * edgeOn * lerp(1, 1.35, metal) + metal * body * soft * 0.8;
                // A thin cool edge, so that dark shapes stand out from a dark sky.
                col += pow(1 - facing, 4) * float3(0.5, 0.7, 1) * 0.28 * (1 - glass * 0.6) * open;
                return float4(Film(col * 0.92), 1);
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
                float3 world = mul((float3x3)unity_ObjectToWorld, v.rim.xyz);
                float2 push = mul((float3x3)UNITY_MATRIX_VP, world).xy * _ScreenParams.xy;
                push /= max(length(push), 0.0001);
                float wide = _EdgeWidth * smoothstep(_EdgeNear, _EdgeNear * 3 + 0.01, o.pos.w);
                o.pos.xy += push * (wide * 2 / _ScreenParams.xy) * o.pos.w;
                // Parts without a rim collapse to nothing.
                if (dot(v.rim.xyz, v.rim.xyz) < 0.01) o.pos = float4(0, 0, 0, 1);
                o.pos = ForThisEye(o.pos);
                return o;
            }

            float4 frag (v2f i) : SV_Target { return float4(_EdgeColor.rgb, 1); }
            ENDCG
        }
    }
}

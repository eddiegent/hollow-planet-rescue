// Draws how far things are from the sun, for the shadows in the Solid shader.
Shader "HollowPlanet/Shadow"
{
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4x4 _ShadowInto;

            struct v2f { float4 pos : SV_POSITION; float depth : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                float4 world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1));
                o.pos = mul(UNITY_MATRIX_VP, world);
                o.depth = mul(_ShadowInto, world).z;
                return o;
            }

            float4 frag (v2f i) : SV_Target { return i.depth; }
            ENDCG
        }
    }
}

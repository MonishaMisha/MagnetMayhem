// Per-vertex fake lighting (fixed light direction + rim), vertex colour * _Color.
// No Unity lights, no shadows, no keywords -> one tiny shader variant.
Shader "MagnetMayhem/Lit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Emission ("Emission", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "IgnoreProjector"="True" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            half _Emission;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 n = normalize(UnityObjectToWorldNormal(v.normal));
                float3 l = normalize(float3(-0.45, 0.8, -0.55));
                float diffuse = dot(n, l) * 0.5 + 0.5;
                float3 viewN = mul((float3x3)UNITY_MATRIX_V, n);
                float rim = pow(1.0 - saturate(abs(viewN.z)), 3.0) * 0.25;
                float light = lerp(0.42 + 0.78 * diffuse * diffuse + rim, 1.0, _Emission);
                o.color = v.color * _Color;
                o.color.rgb *= light;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
    Fallback Off
}

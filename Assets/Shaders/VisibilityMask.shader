Shader "Custom/VisibilityMask"
{
    Properties
    {
        _Color ("Mask Color", Color) = (0, 0, 0, 1)
        _CenterX ("Center X", Float) = 0
        _CenterZ ("Center Z", Float) = 0
        _Radius ("Hole Radius", Float) = 30
        _Softness ("Edge Softness", Range(0, 10)) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+100" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            fixed4 _Color;
            float _CenterX;
            float _CenterZ;
            float _Radius;
            float _Softness;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Calculate distance from center in XZ plane
                float2 center = float2(_CenterX, _CenterZ);
                float2 pos = float2(i.worldPos.x, i.worldPos.z);
                float dist = distance(pos, center);

                // Discard pixels inside the hole (creates the cutout)
                if (dist < _Radius)
                {
                    discard;
                }

                // Optional: soft edge (gradient from hole edge)
                float alpha = saturate((dist - _Radius) / _Softness);

                return fixed4(_Color.rgb, alpha);
            }
            ENDCG
        }
    }
}

// Плоское низкополигональное освещение: ламберт + мягкий заполняющий свет + туман. Built-in pipeline.
Shader "Mamalyga/Flat"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR; UNITY_FOG_COORDS(1) };
            v2f vert (appdata_base v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                float3 n = normalize(UnityObjectToWorldNormal(v.normal));
                float3 l = normalize(float3(0.35, 0.85, -0.4));
                float d = saturate(dot(n, l));
                float sky = 0.5 + 0.5 * n.y;
                float k = 0.52 + 0.38 * d + 0.12 * sky;
                o.col = fixed4(_Color.rgb * k, 1);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { fixed4 c = i.col; UNITY_APPLY_FOG(i.fogCoord, c); return c; }
            ENDCG
        }
    }
    Fallback "Unlit/Color"
}

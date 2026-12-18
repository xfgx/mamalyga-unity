// Мягкое контактное пятно тени под персонажами (дёшево для слабых телефонов).
Shader "Mamalyga/Blob"
{
    Properties { _Color ("Color", Color) = (0.15,0.2,0.32,0.35) }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            fixed4 frag (v2f i) : SV_Target { float r = length(i.uv - 0.5) * 2; float a = saturate(1 - r); a = a * a * (3 - 2 * a); return fixed4(_Color.rgb, _Color.a * a); }
            ENDCG
        }
    }
}

// Плоский цвет вершин с прозрачностью: панели ворот, интерфейс, конфетти, пятна теней.
// uv — круг: (0,0) сплошная заливка, углы (±1,±1) дают диск; _Soft размывает край.
Shader "Mama/Flat"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) _Soft ("Soft", Float) = 0 _ZTest ("ZTest", Float) = 4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off ZTest [_ZTest] Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Soft;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv); fixed4 c = i.color;
                c.a *= _Soft > 0.5 ? pow(saturate(1 - r), 1.4) : 1 - smoothstep(0.92, 1.0, r);
                return c;
            }
            ENDCG
        }
    }
}

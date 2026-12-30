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
            fixed4 _Color; float _Soft, _ZTest;
            // Изгиб мира: дальше 15 м от камеры дорога уходит вбок и вверх-вниз. Игра при этом остаётся прямой.
                    float4 _Bend, _BendO;
                    void Bend(inout float4 v) { float3 w = mul(unity_ObjectToWorld, v).xyz; float d = max(0, w.z - _BendO.z - 15); w.xy += _Bend.xy * d * d; v = mul(unity_WorldToObject, float4(w, 1)); }
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; if (_ZTest < 5) Bend(v.vertex); o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; return o; }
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

// Скруглённые прямоугольники интерфейса: форма считается в пикселе, край гладкий на любом экране.
// normal = (полуширина, полувысота, радиус), uv = (x, y, мягкость тени, толщина обводки; 0 — заливка).
Shader "Mama/Ui"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" } // склейка мелких сеток нормализует нормали, а в них размер панели: без запрета панели сжимаются в точку
        ZWrite Off ZTest Always Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct appdata { float4 vertex : POSITION; float3 box : NORMAL; float4 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 box : TEXCOORD1; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.box = v.box; o.color = v.color * _Color; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 q = abs(i.uv.xy) - i.box.xy + i.box.z; float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - i.box.z, w = max(fwidth(d) * 0.75, 0.001);
                if (i.uv.w > 0) d = abs(d + i.uv.w * 0.5) - i.uv.w * 0.5;
                fixed4 c = i.color; float s = i.uv.z; float a = s > 0 ? 1 - smoothstep(-s, s, d) : 1 - smoothstep(-w, w, d); c.a *= s > 0 ? a * a : a; return c;
            }
            ENDCG
        }
    }
}

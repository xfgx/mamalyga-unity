// SDF-текст: чёткая заливка и один ровный контур при любом размере.
Shader "Mama/Text"
{
    Properties { _MainTex ("Atlas", 2D) = "white" {} _Color ("Color", Color) = (1,1,1,1) _OutlineColor ("Outline", Color) = (0,0,0,1) _Outline ("Outline 0..0.45", Float) = 0.25 _ZTest ("ZTest", Float) = 4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "IgnoreProjector"="True" }
        ZWrite Off ZTest [_ZTest] Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color, _OutlineColor; float _Outline, _ZTest; float4 _FogP;
            // Изгиб мира: дальше 15 м от камеры дорога уходит вбок и вверх-вниз. Игра при этом остаётся прямой.
            float4 _Bend, _BendO;
            void Bend(inout float4 v) { float3 w = mul(unity_ObjectToWorld, v).xyz; float d = max(0, w.z - _BendO.z - 15); w.xy += _Bend.xy * d * d; v = mul(unity_WorldToObject, float4(w, 1)); }
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; if (_ZTest < 5) Bend(v.vertex); o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; if (_ZTest < 5) { float f = saturate((distance(_WorldSpaceCameraPos, mul(unity_ObjectToWorld, v.vertex).xyz) - _FogP.x) * _FogP.y); o.color.a *= 1 - f * f * _FogP.z; } return o; } // вдали текст тает вместе с миром, интерфейс — нет
            fixed4 frag (v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a, w = max(fwidth(a) * 0.75, 0.004);
                float fill = smoothstep(0.5 - w, 0.5 + w, a), e = 0.5 - _Outline, body = smoothstep(e - w, e + w, a);
                return fixed4(lerp(_OutlineColor.rgb, i.color.rgb * _Color.rgb, fill), body * i.color.a * _Color.a);
            }
            ENDCG
        }
    }
}

// Картинки интерфейса: иконки и портреты из общего листа. Цвет вершины подкрашивает и даёт прозрачность.
Shader "Mama/Pic"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _Color ("Color", Color) = (1,1,1,1) _ZTest ("ZTest", Float) = 8 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+21" "IgnoreProjector"="True" }
        ZWrite Off ZTest [_ZTest] Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color; float _ZTest; float4 _FogP, _Bend, _BendO;
            void Bend(inout float4 v) { float3 w = mul(unity_ObjectToWorld, v).xyz; float d = max(0, w.z - _BendO.z - 15); w.xy += _Bend.xy * d * d; v = mul(unity_WorldToObject, float4(w, 1)); } // в мире (ZTest < 5) картинка гнётся и тает вдали, как текст
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; if (_ZTest < 5) Bend(v.vertex); o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; if (_ZTest < 5) { float f = saturate((distance(_WorldSpaceCameraPos, mul(unity_ObjectToWorld, v.vertex).xyz) - _FogP.x) * _FogP.y); o.color.a *= 1 - f * f * _FogP.z; } return o; }
            fixed4 frag (v2f i) : SV_Target { return tex2D(_MainTex, i.uv) * i.color; }
            ENDCG
        }
    }
}

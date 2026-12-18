// Мягкий «глиняный» свет как в референсе: обёрнутый ламберт от солнца, тени сцены, небо/земля в заполнении,
// лёгкий ободок и блик. Опционально — текстура в мировых координатах (дорога, тротуар, фасады). Built-in pipeline.
Shader "Mamalyga/Lit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _WorldUV ("World UV (0 mesh, 1 XZ, 2 auto)", Float) = 0
        _Tiling ("World tiling", Float) = 0.25
        _Gloss ("Gloss", Range(0,1)) = 0.25
        _Rim ("Rim", Range(0,1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            fixed4 _Color; sampler2D _MainTex; float4 _MainTex_ST; float _WorldUV, _Tiling, _Gloss, _Rim;
            fixed4 _LightColor0;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION; float3 wn : TEXCOORD0; float3 wp : TEXCOORD1; float2 uv : TEXCOORD2; fixed4 vc : COLOR;
                SHADOW_COORDS(3) UNITY_FOG_COORDS(4)
            };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wn = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.vc = v.color;
                TRANSFER_SHADOW(o); UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float2 uv = i.uv;
                if (_WorldUV > 0.5)
                {
                    float3 an = abs(n);
                    float2 xz = i.wp.xz, xy = i.wp.xy, zy = i.wp.zy;
                    uv = (_WorldUV > 1.5) ? ((an.y > an.x && an.y > an.z) ? xz : (an.x > an.z ? zy : xy)) * _Tiling : xz * _Tiling;
                }
                fixed4 tex = tex2D(_MainTex, uv);
                fixed3 albedo = _Color.rgb * tex.rgb * i.vc.rgb;
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = dot(n, l);
                float wrap = saturate((ndl + 0.45) / 1.45);
                float sh = SHADOW_ATTENUATION(i);
                float direct = wrap * lerp(0.55, 1.0, sh);
                float3 sky = float3(0.80, 0.88, 1.00), ground = float3(0.62, 0.68, 0.78);
                float3 ambient = lerp(ground, sky, n.y * 0.5 + 0.5);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float rim = pow(1 - saturate(dot(n, v)), 3) * _Rim;
                float3 h = normalize(l + v);
                float spec = pow(saturate(dot(n, h)), 40) * _Gloss * sh;
                fixed3 c = albedo * (ambient * 0.62 + _LightColor0.rgb * direct * 0.55) + rim * float3(0.9, 0.95, 1.0) + spec;
                fixed4 col = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert (appdata_base v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag (v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}

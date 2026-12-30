// Небо: от дымки у горизонта к цвету зенита, облака из шума, ночью и на луне — звёзды. Рисуется последним из непрозрачного, поэтому считается только там, где небо видно.
// _SkyP: x — сколько облаков, y — звёзды, z — время, w — сила солнца.
Shader "Mama/Sky"
{
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Geometry+400" "IgnoreProjector"="True" }
        ZWrite Off ZTest LEqual Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _PalFog, _PalSky, _PalLight, _Mood; float4 _SkyP, _SkySun;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; float3 w = mul(unity_ObjectToWorld, v).xyz; o.d = w - _WorldSpaceCameraPos; o.pos = UnityObjectToClipPos(v); return o; }
            float hash(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y); }
            float fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 4; k++) { s += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d); float y = saturate(d.y * 1.15 + 0.02); fixed3 c = lerp(_PalFog.rgb, _PalSky.rgb, pow(y, 0.55));
                float su = saturate(dot(d, _SkySun.xyz)); c += _SkyP.w * (pow(su, 6) * 0.10 + pow(su, 60) * 0.25) * fixed3(1, 0.93, 0.76) + _SkyP.w * smoothstep(0.9975, 0.9985, su);
                if (_SkyP.y > 0) { float2 g = float2(atan2(d.x, d.z) * 34, d.y * 40), q = floor(g); float h = hash(q); float2 o = frac(g) - 0.5 - (float2(hash(q + 7.7), hash(q + 3.1)) - 0.5) * 0.6; c += _SkyP.y * step(0.80, h) * smoothstep(0.13, 0.02, length(o)) * (0.45 + 0.55 * h) * saturate(d.y * 5); }
                if (_SkyP.x > 0 && d.y > 0.015)
                {
                    float2 p = d.xz / (d.y + 0.16) * 1.15 + float2(_SkyP.z * 0.012, 0); float n = fbm(p * 1.5), n2 = fbm(p * 1.5 + float2(0.10, -0.13)); float a = smoothstep(1 - _SkyP.x, 1.22 - _SkyP.x, n + 0.18) * smoothstep(0.015, 0.14, d.y);
                    fixed3 lit = lerp(_PalFog.rgb * 0.88, fixed3(1, 1, 1), saturate(0.62 + (n - n2) * 4.5)); c = lerp(c, lerp(lit, _PalSky.rgb * 1.25, _SkyP.y * 0.75), a * 0.92);
                }
                return fixed4(lerp(c, dot(c, fixed3(0.3, 0.55, 0.15)) * _Mood.rgb * 1.5, _Mood.a), 1);
            }
            ENDCG
        }
    }
}

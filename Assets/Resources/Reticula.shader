// Lente con reticula colimada: el punto marca siempre adonde apunta el cañon, se mire desde donde se mire.
Shader "Voltaje/Reticula"
{
    Properties { _Color ("Color", Color) = (1,0.1,0.05,1) _Tipo ("Tipo", Float) = 0 _Forma ("Redonda", Float) = 1 _Tinte ("Cristal", Color) = (0.3,0.6,0.7,0.1) _Fuerza ("Fuerza", Float) = 6 }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half4 _Color, _Tinte; float _Tipo, _Forma, _Fuerza;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.vertex.xy * 2; o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float ln (float d, float t) { float f = fwidth(d) + 1e-5; return 1 - smoothstep(t, t + f * 1.3, abs(d)); }
            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv); float mask = _Forma > 0.5 ? step(r, 1) : 1;
                float3 F = normalize(unity_ObjectToWorld._m02_m12_m22), R = normalize(unity_ObjectToWorld._m00_m10_m20), U = normalize(unity_ObjectToWorld._m01_m11_m21), d = normalize(i.w - _WorldSpaceCameraPos);
                float2 a = float2(dot(d, R), dot(d, U)) / max(0.05, dot(d, F)) * 57.3; float l = length(a), m = 0;
                if (_Tipo < 0.5) m = ln(l, 0.24) + exp(-l * l * 7) * 0.35;
                else if (_Tipo < 1.5) m = ln(l, 0.1) + ln(l - 1.9, 0.085) + step(abs(abs(a.x) - 2.25), 0.3) * ln(a.y, 0.07) + step(abs(abs(a.y) - 2.25), 0.3) * ln(a.x, 0.07);
                else if (_Tipo < 2.5) { float2 b = abs(a); m = ln(l, 0.07) + ln(a.y, 0.035) * step(0.35, b.x) + ln(a.x, 0.035) * step(0.35, b.y) + ln(a.y, 0.11) * step(3.2, b.x) + ln(a.x, 0.11) * step(3.2, -a.y); float2 q = abs(frac(b * 2 + 0.5) - 0.5) / 2; m += ln(q.x, 0.025) * step(b.y, 0.16) * step(b.x, 3.2) * step(0.3, b.x) + ln(q.y, 0.025) * step(b.x, 0.16) * step(b.y, 3.2) * step(0.3, b.y); }
                else { float k = a.y + abs(a.x) * 1.15; m = ln(k + 0.12, 0.1) * step(abs(a.x), 0.62) + ln(a.x, 0.05) * step(a.y, -1.1) * step(-3, a.y) + ln(a.y + 1.6, 0.05) * step(abs(a.x), 0.4) + ln(a.y + 2.3, 0.05) * step(abs(a.x), 0.28); }
                float3 N = F * (dot(F, d) > 0 ? -1 : 1); float fr = pow(1 - saturate(dot(-d, N)), 3);
                half4 e = UNITY_SAMPLE_TEXCUBE(unity_SpecCube0, reflect(d, normalize(N + R * i.uv.x * 0.25 + U * i.uv.y * 0.25))); float3 ref = DecodeHDR(e, unity_SpecCube0_HDR);
                float edge = _Forma > 0.5 ? smoothstep(0.72, 1, r) : smoothstep(0.86, 1, max(abs(i.uv.x), abs(i.uv.y)));
                float al = saturate(_Tinte.a + edge * 0.45); float3 c = _Tinte.rgb * _Tinte.a + min(ref, 3) * (0.035 + fr * 0.4 + edge * 0.05);
                m = saturate(m); c = lerp(c, 0, m * _Color.a * 0.6) + _Color.rgb * m * _Fuerza; al = max(al, m * _Color.a);
                return half4(c, al) * mask;
            }
            ENDCG
        }
    }
}
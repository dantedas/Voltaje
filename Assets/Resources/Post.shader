// Imagen final: brillos, rayos de sol, tono de cine, nitidez y vineta. Pases: 0 filtro, 1 baja, 2 sube, 3 final, 4 mascara de sol, 5 rayos, 6 sombra ambiental, 7 mezcla de sombra.
Shader "Hidden/Voltaje/Post"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    #pragma target 3.0
    sampler2D _MainTex, _Bloom, _Rays, _Ao; float4 _MainTex_TexelSize, _Ao_TexelSize; UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4 _SunPos, _K; half4 _SunCol; float2 _Tan;
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert (appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
    float3 S (float2 u) { float3 c = tex2D(_MainTex, u).rgb; return (c.r >= 0 && c.g >= 0 && c.b >= 0) ? min(c, 40) : 0; }
    float3 box (float2 u, float k) { float4 e = _MainTex_TexelSize.xyxy * float4(-k, -k, k, k); return (S(u + e.xy) + S(u + e.zy) + S(u + e.xw) + S(u + e.zw)) * 0.25; }
    float eye (float2 u) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(u, 0, 0))); }
    float3 vp (float2 u) { float z = eye(u); return float3((u * 2 - 1) * _Tan, 1) * z; }
    float ign (float2 p) { return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))); }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (v2f i) : SV_Target { float3 c = box(i.uv, 1); float b = max(c.r, max(c.g, c.b)), k = max(0, b - 1.0); k = max(k, pow(clamp(b - 0.7, 0, 0.6), 2) / 1.2 * 0.5); return half4(c * k / max(b, 1e-4), 1); }
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (v2f i) : SV_Target { return half4(box(i.uv, 1) * 0.5 + S(i.uv) * 0.2 + box(i.uv, 2) * 0.3, 1); }
            ENDCG }
        Pass { Blend One One CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (v2f i) : SV_Target { return half4(box(i.uv, 0.5) * 0.4 + box(i.uv, 1.2) * 0.4, 1); }
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 aces (float3 v)
            {
                v = float3(dot(v, float3(0.59719, 0.35458, 0.04823)), dot(v, float3(0.07600, 0.90834, 0.01566)), dot(v, float3(0.02840, 0.13383, 0.83777)));
                v = (v * (v + 0.0245786) - 0.000090537) / (v * (0.983729 * v + 0.4329510) + 0.238081);
                return saturate(float3(dot(v, float3(1.60475, -0.53108, -0.07367)), dot(v, float3(-0.10208, 1.10813, -0.00605)), dot(v, float3(-0.00327, -0.07276, 1.07602))));
            }
            half4 frag (v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy; float3 c = S(i.uv);
                // _K: exposicion, brillo, nitidez, vineta
                float3 m = (S(i.uv + float2(e.x, 0)) + S(i.uv - float2(e.x, 0)) + S(i.uv + float2(0, e.y)) + S(i.uv - float2(0, e.y))) * 0.25;
                c = max(0, c + clamp(c - m, -0.12, 0.12) * _K.z);
                c += tex2D(_Bloom, i.uv).rgb * _K.y + tex2D(_Rays, i.uv).rgb * _SunCol.rgb;
                c = aces(c * _K.x * 1.65);
                float l = dot(c, float3(0.2126, 0.7152, 0.0722)); c = lerp(l.xxx, c, 1.12);
                c = lerp(c, c * c * (3 - 2 * c), 0.18);
                c *= lerp(float3(0.985, 1.0, 1.03), float3(1.02, 1.0, 0.975), saturate(l * 1.6));
                float2 v = (i.uv - 0.5); c *= 1 - dot(v, v) * _K.w;
                c += (ign(i.pos.xy) - 0.5) / 255;
                return half4(c, 1);
            }
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (v2f i) : SV_Target { float sky = step(200, eye(i.uv)); float2 d = (i.uv - _SunPos.xy) * float2(_SunPos.w, 1); return half4((sky * (0.25 + 0.75 * smoothstep(0.5, 0.0, length(d))) * smoothstep(0.9, 0.0, length(d))).xxx, 1); }
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (v2f i) : SV_Target
            {
                float2 st = (_SunPos.xy - i.uv) * 0.9 / 24, u = i.uv + st * ign(i.pos.xy); float s = 0, k = 1;
                for (int j = 0; j < 24; j++) { s += tex2Dlod(_MainTex, float4(u, 0, 0)).r * k * step(0, u.x) * step(u.x, 1) * step(0, u.y) * step(u.y, 1); u += st; k *= 0.955; }
                return half4((s / 16 * _SunPos.z).xxx, 1);
            }
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (v2f i) : SV_Target
            {
                float2 e = (_ScreenParams.zw - 1) * 1.0; float3 p = vp(i.uv); if (p.z > 90) return 1;
                float3 r = vp(i.uv + float2(e.x, 0)) - p, l = p - vp(i.uv - float2(e.x, 0)), u = vp(i.uv + float2(0, e.y)) - p, d = p - vp(i.uv - float2(0, e.y));
                float3 n = normalize(cross(abs(r.z) < abs(l.z) ? r : l, abs(u.z) < abs(d.z) ? u : d)); n *= n.z > 0 ? -1 : 1;
                float a = ign(i.pos.xy) * 6.2832, s = 0; const int N = 14; float R = 0.85; float2 ruv = min(R / p.z / _Tan * 0.5, 0.16);
                for (int j = 0; j < N; j++) { float t = (j + 0.5) / N, an = a + j * 2.4; float3 v = vp(i.uv + float2(cos(an), sin(an)) * t * ruv) - p; float q = dot(v, v); s += max(0, dot(v, n) - 0.012 * p.z - 0.01) / (q + 0.03) * step(q, R * R * 1.8); }
                return lerp(saturate(1 - s * 0.85 / N), 1, saturate((p.z - 60) / 30));
            }
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (v2f i) : SV_Target
            {
                float z = eye(i.uv), s = 0, w = 1e-4;
                for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) { float2 u = i.uv + float2(x, y) * _Ao_TexelSize.xy; float k = 1 / (0.02 + abs(eye(u) - z) / z * 12); s += tex2Dlod(_Ao, float4(u, 0, 0)).r * k; w += k; }
                float a = s / w; float3 c = S(i.uv); return half4(c * lerp(float3(a, a, a), float3(1, 1, 1), 0.08 + 0.4 * saturate(dot(c, 0.33) - 0.8)), 1);
            }
            ENDCG }
    }
}
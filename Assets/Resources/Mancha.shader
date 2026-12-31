// Sangre y manchas: la fresca tiene grosor, borde abultado y brillo de espejo; la seca (_Wet bajo) queda mate.
Shader "Voltaje/Mancha"
{
    Properties { _MainTex ("Forma", 2D) = "white" {} _Color ("Color", Color) = (.4,.01,.03,1) _Wet ("Mojado", Range(0,1)) = .96 }
    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderType"="Transparent" "ForceNoShadowCasting"="True" }
        Offset -2, -2
        ZWrite Off
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0
        sampler2D _MainTex; fixed4 _Color; float _Wet;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.55); }
        float noise (float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y); }
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            const float e = .012; float2 u = i.uv_MainTex; float a = tex2D(_MainTex, u).a, ax = tex2Dbias(_MainTex, float4(u + float2(e, 0), 0, 1.5)).a - tex2Dbias(_MainTex, float4(u - float2(e, 0), 0, 1.5)).a, ay = tex2Dbias(_MainTex, float4(u + float2(0, e), 0, 1.5)).a - tex2Dbias(_MainTex, float4(u - float2(0, e), 0, 1.5)).a;
            float3 w = i.worldPos; float2 q = w.xz * 2.3 + w.y * 1.7; float n = noise(q), rx = noise(q + float2(.15, 0)) - n, ry = noise(q + float2(0, .15)) - n;
            // la capa fina deja ver el suelo y es más roja; donde hay grosor es casi negra
            float clot = smoothstep(.5, .85, noise(q * 1.9 + 9)), thick = smoothstep(.32, .95, a), grain = noise(w.xz * 46 + w.y * 31);
            o.Normal = normalize(float3(-float2(ax, ay) * .42 * _Wet - float2(rx, ry) * .09 * _Wet, 1));
            o.Albedo = _Color.rgb * lerp(.8, .3, thick) * lerp(1, .6, clot * _Wet) * (.88 + grain * .24); o.Smoothness = _Wet * lerp(.86, 1, thick) - clot * .14 * grain; o.Metallic = 0; o.Occlusion = .38; o.Alpha = smoothstep(.22, .42, a) * lerp(.8, .985, thick) * _Color.a;
        }
        ENDCG
    }
}

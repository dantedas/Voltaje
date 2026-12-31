Shader "Voltaje/Sky"
{
    Properties
    {
        _Top ("Arriba", Color) = (0.1,0.2,0.4,1)
        _Mid ("Horizonte", Color) = (1,0.7,0.5,1)
        _Low ("Abajo", Color) = (0.3,0.3,0.4,1)
        _Sun ("Sol", Color) = (1,0.9,0.7,1)
        _Dir ("Direccion sol", Vector) = (0,0.3,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half4 _Top, _Mid, _Low, _Sun; float4 _Dir; sampler2D _Detalle;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float cloud (float2 u) { return tex2D(_Detalle, u).r * 0.6 + tex2D(_Detalle, u * 2.3 + 0.2).r * 0.27 + tex2D(_Detalle, u * 5.9).r * 0.13; }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d), L = normalize(_Dir.xyz);
                float3 c = d.y > 0 ? lerp(_Mid.rgb, _Top.rgb, pow(saturate(d.y), 0.5)) : lerp(_Mid.rgb, _Low.rgb, saturate(-d.y * 3));
                float s = dot(d, L);
                c += _Sun.rgb * (pow(saturate(s), 12) * 0.35 + pow(saturate(s), 120) * 0.8);
                float2 u = d.xz / (max(d.y, 0) + 0.2) * 0.034 + _Time.y * 0.0009;
                float n = cloud(u), k = smoothstep(0.47, 0.68, n) * smoothstep(0.02, 0.2, d.y), lit = saturate(0.55 + (n - cloud(u + L.xz * 0.018)) * 5);
                float3 cl = lerp(_Mid.rgb * 0.55 + _Top.rgb * 0.25, _Sun.rgb * 1.25, lit) + _Sun.rgb * pow(saturate(s), 8) * 0.6;
                c = lerp(c, cl, k * 0.85);
                c += _Sun.rgb * smoothstep(0.9988, 0.9992, s) * 14 * (1 - k * 0.9);
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
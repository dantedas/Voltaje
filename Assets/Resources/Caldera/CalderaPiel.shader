Shader "Voltaje/Caldera"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) _MainTex ("Color", 2D) = "white" {} [Normal] _Nor ("Normal", 2D) = "bump" {} _MR ("Metal y lisura", 2D) = "black" {} _Glow ("Brillo", 2D) = "black" {} _GlowK ("Fuerza", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" } LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _Nor, _MR, _Glow; fixed4 _Color; half _GlowK;
        struct Input { float2 uv_MainTex; };
        void surf (Input i, inout SurfaceOutputStandard o)
        {
            o.Albedo = tex2D(_MainTex, i.uv_MainTex).rgb * _Color.rgb; o.Normal = UnpackNormal(tex2D(_Nor, i.uv_MainTex)); half4 m = tex2D(_MR, i.uv_MainTex); o.Metallic = m.r; o.Smoothness = m.a; o.Emission = tex2D(_Glow, i.uv_MainTex).rgb * _GlowK;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

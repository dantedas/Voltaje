// Letras luminosas de los letreros: respetan la profundidad.
Shader "Voltaje/Rotulo"
{
    Properties { _MainTex ("Letras", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.c = v.color; return o; }
            half4 frag (v2f i) : SV_Target { return half4(i.c.rgb * 1.7, i.c.a * tex2D(_MainTex, i.uv).a); }
            ENDCG
        }
    }
}

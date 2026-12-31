Shader "Voltaje/Smoke"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };
            v2f vert (appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = WorldSpaceViewDir(i.vertex);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float d = abs(dot(normalize(i.n), normalize(i.v)));
                fixed4 c = _Color;
                c.rgb *= 0.85 + 0.15 * normalize(i.n).y;
                c.a *= smoothstep(0.0, 0.7, d);
                return c;
            }
            ENDCG
        }
    }
}

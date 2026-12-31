Shader "Voltaje/Agua" {
  Properties { _Dye ("Sangre", 2D) = "black" {} _Ref ("Reflejo", 2D) = "gray" {} _Has ("Hay reflejo", Float) = 0 }
  SubShader {
    Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
    Pass {
      Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
      CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma multi_compile_fog
      #include "UnityCG.cginc"
      sampler2D _Dye, _Ref; float _Has;
      struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; float4 sc : TEXCOORD2; UNITY_FOG_COORDS(3) };
      V v(appdata_base i) { V o; o.pos = UnityObjectToClipPos(i.vertex); o.w = mul(unity_ObjectToWorld, i.vertex).xyz; o.uv = i.texcoord.xy; o.sc = ComputeScreenPos(o.pos); UNITY_TRANSFER_FOG(o, o.pos); return o; }
      float2 wave(float2 p, float2 d, float k, float s) { return d * cos(dot(p, d) * k + _Time.y * s) * .5; }
      fixed4 f(V i) : SV_Target {
        float2 p = i.w.xz;
        float2 g = wave(p, float2(.8,.6), 3.1, 1.7) + wave(p, float2(-.5,.87), 5.3, 2.3) + wave(p, float2(.2,-.98), 9.7, 3.1) * .6 + wave(p, float2(-.97,-.24), 17, 4.3) * .3;
        float3 n = normalize(float3(-g.x * .12, 1, -g.y * .12));
        float3 eye = normalize(_WorldSpaceCameraPos - i.w);
        float fres = .06 + .94 * pow(1 - saturate(dot(eye, n)), 4);
        float blood = saturate(tex2D(_Dye, i.uv + n.xz * .03).a * 1.3);
        float3 body = lerp(float3(.05,.24,.28), float3(.24,.004,.006), blood);
        float3 sky = ShadeSH9(float4(reflect(-eye, n), 1)) * 1.4;
        float3 ref = _Has > .5 ? tex2Dproj(_Ref, UNITY_PROJ_COORD(float4(i.sc.xy + n.xz * i.sc.w * .06, i.sc.zw))).rgb : sky;
        ref = lerp(ref, ref * float3(1,.35,.32), blood * .7);
        float3 h = normalize(eye + _WorldSpaceLightPos0.xyz);
        float spec = pow(saturate(dot(n, h)), 250) * 1.5;
        float3 c = lerp(body, ref, saturate(fres + .12)) + spec * lerp(float3(1,1,1), float3(1,.5,.45), blood);
        float edge = saturate(min(min(i.uv.x, 1 - i.uv.x), min(i.uv.y, 1 - i.uv.y)) * 25);
        fixed4 col = fixed4(c, lerp(.55 + fres * .4, .93, blood) * edge);
        UNITY_APPLY_FOG(i.fogCoord, col); return col;
      }
      ENDCG
    }
  }
}
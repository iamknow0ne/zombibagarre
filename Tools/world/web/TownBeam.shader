// The lighthouse's beam seen from the side: an open cone that glows most where one looks along its skin's middle, and only where there is haze.
Shader "ZB/TownBeam" {
 Properties { _Power("brightness", Float) = 5.5 }
 HLSLINCLUDE
 #pragma target 3.5
 #include "../../Shaders/ZBWeb.hlsl"
 #include "../../Shaders/WebDepth.hlsl"
 float4 _ZBClimate, _ZBWind; CBUFFER_START(UnityPerMaterial) float _Power; CBUFFER_END
 struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
 float h2(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
 float n2(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h2(i), h2(i + float2(1, 0)), f.x), lerp(h2(i + float2(0, 1)), h2(i + 1), f.x), f.y); }
 V vert(A i) { V o; o.w = TransformObjectToWorld(i.p); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
 float4 frag(V i) : SV_Target
 {
     float3 v = normalize(i.w - _WorldSpaceCameraPos), axis = normalize(TransformObjectToWorldDir(float3(0, 0, 1))); float3 across = normalize(v - axis * dot(v, axis) + 1e-5), n = normalize(i.n); float k = abs(dot(n, across)); k = k * k * k; // soft at the edges of the cone, whichever side one looks from
     float3 P = i.w; float haze = .55 + .9 * n2(P.xz * .07 + _ZBWind.xz * _ZBClimate.z * .4) * n2(P.xz * .021 + 4), far = pow(1 - i.uv.y, 2.2), scene = wSceneDepth(i.p.xy), own = LinearEyeDepth(i.p.z, _ZBufferParams);
     float a = k * haze * far * saturate((scene - own) * .5) * saturate(own * .25 - .2) / (1 + i.uv.y * 9); return float4(float3(.80, .92, 1) * _Power * a * _WExp.x, 0);
 }
 ENDHLSL
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" "RenderType"="Transparent" }
  Pass { Tags { "LightMode"="UniversalForward" } Blend One One, Zero One ZWrite Off ZTest LEqual Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   ENDHLSL } }
}

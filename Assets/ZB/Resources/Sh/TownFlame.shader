// Standing fires: a few upright cards that turn to the camera, with flame and smoke worked out from noise.
Shader "ZB/TownFlame" {
 Properties { _Size("width, height, brightness, smoke", Vector) = (1, 2, 1, 0) _Seed("seed", Float) = 0 }
 HLSLINCLUDE
 #pragma target 4.5
 #pragma only_renderers d3d11 metal vulkan
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
 #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
 float4 _ZBClimate, _ZBWind; CBUFFER_START(UnityPerMaterial) float4 _Size; float _Seed; CBUFFER_END
 struct A { float3 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float s : TEXCOORD1; };
 float h2(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
 float n2(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h2(i), h2(i + float2(1, 0)), f.x), lerp(h2(i + float2(0, 1)), h2(i + 1), f.x), f.y); }
 float f2(float2 p) { return n2(p) * .5 + n2(p * 2.07 + 7) * .27 + n2(p * 4.2 + 3) * .15 + n2(p * 8.7 + 1) * .08; }
 V vert(A i)
 {
     V o; float3 c = TransformObjectToWorld(float3(0, 0, 0)); float3 f = c; f.y *= .55; f = normalize(f); float3 side = normalize(cross(float3(0, 1, 0), f)), up = lerp(float3(0, 1, 0), normalize(cross(f, side)), .45);
     float s = h2(float2(i.p.z * 7.3, _Seed)); float3 off = side * (s - .5) * _Size.x * .7 * i.p.z + f * (h2(float2(i.p.z, _Seed + 3)) - .5) * _Size.x * .5; float grow = .75 + .5 * h2(float2(i.p.z + 5, _Seed));
     float3 w = c + off + side * i.p.x * _Size.x * grow + up * i.p.y * _Size.y * grow; w.xz += _ZBWind.xz * _ZBWind.w * i.p.y * i.p.y * _Size.y * .35; o.p = TransformWorldToHClip(w); o.uv = i.uv; o.s = s * 40 + _Seed; return o;
 }
 float4 flame(V i) : SV_Target
 {
     float t = _ZBClimate.z; float2 u = i.uv, p = float2(u.x * 2 - 1, u.y); float n = f2(float2(p.x * 1.6 + i.s, p.y * 2.1 - t * 1.75)), m = f2(float2(p.x * 3.7 + i.s * 1.7, p.y * 4.3 - t * 3.1)); p.x += (n - .5) * .9 * p.y;
     float body = (1 - abs(p.x) * (1.15 + 1.6 * p.y)) * smoothstep(0, .06, u.y); float k = body - p.y * .95 + (n - .45) * 1.05 + (m - .5) * .55; float a = smoothstep(.10, .42, k), hot = smoothstep(.35, 1.05, k);
     float scene = LinearEyeDepth(LoadCameraDepth(i.p.xy), _ZBufferParams), own = LinearEyeDepth(i.p.z, _ZBufferParams); a *= saturate((scene - own) * 3 + .4) * step(own, scene + .3);
     float3 c = lerp(float3(1, .16, .02), float3(1, .50, .10), hot) * lerp(26, 420, hot * hot + .10) * _Size.z; return float4(c * a * GetCurrentExposureMultiplier(), a * .35 * (1 - hot));
 }
 float4 smoke(V i) : SV_Target
 {
     float t = _ZBClimate.z; float2 p = float2(i.uv.x * 2 - 1, i.uv.y); float n = f2(float2(p.x * 1.3 + i.s, p.y * 1.7 - t * .42)), m = f2(float2(p.x * 3 + i.s, p.y * 3.4 - t * .7)); float r = length(float2(p.x / (.35 + .65 * p.y), 0)); float a = saturate(1 - r) * smoothstep(0, .25, p.y) * smoothstep(1, .45, p.y) * smoothstep(.30, .70, n * .7 + m * .3 + .10) * .62 * _Size.w;
     float scene = LinearEyeDepth(LoadCameraDepth(i.p.xy), _ZBufferParams), own = LinearEyeDepth(i.p.z, _ZBufferParams); a *= saturate((scene - own) * .7) * saturate((own - .5) * .5);
     float3 c = lerp(float3(2.6, 1.0, .30) * 2.2, float3(.16, .15, .15), smoothstep(.0, .42, p.y)) * (.5 + m); return float4(c * a * GetCurrentExposureMultiplier(), a);
 }
 ENDHLSL
 SubShader { Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent+5" "RenderType"="HDUnlitShader" }
  Pass { Name "ForwardOnly" Tags { "LightMode"="ForwardOnly" } Blend One OneMinusSrcAlpha, Zero One ZWrite Off ZTest LEqual Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment pick
   float4 pick(V i) : SV_Target { if (_Size.w > 0) return smoke(i); return flame(i); }
   ENDHLSL } }
}

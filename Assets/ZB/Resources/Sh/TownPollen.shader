// Pollen and spores: the rain's mesh of quads, small, round and hardly moving, lit by the ten lamps nearest to it.
Shader "ZB/TownPollen" {
 HLSLINCLUDE
 #pragma target 4.5
 #pragma only_renderers d3d11 metal vulkan
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
 #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
 float4 _ZBClimate, _ZBWind, _ZBSky, _ZBLampP[10], _ZBLampC[10];  // sky: light of the night on a drop
 struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
 struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
 V vert(A i)
 {
     V o; const float box = 17; float t = _ZBClimate.z; float3 v = float3(_ZBWind.x * _ZBWind.w * .28, -.035 + .05 * (i.c.g - .5), _ZBWind.z * _ZBWind.w * .28); float3 P = i.p * box + v * t + float3(sin(t * (.3 + i.c.r * .5) + i.c.g * 40), sin(t * (.23 + i.c.b * .4) + i.c.r * 40), cos(t * .31 + i.c.b * 40)) * .28, cam = _WorldSpaceCameraPos, r = (frac((P - cam) / box + .5) - .5) * box; float d = length(r);
     float3 n = r / max(d, .01), side = normalize(cross(float3(0, 1, 0), n)), up = cross(n, side); float size = (.0035 + .0075 * i.c.b * i.c.b) * (1 + d * .06); float3 w = r + (side * i.uv.x + up * i.uv.y) * size, W = r + cam, L = _ZBSky.rgb * .35;
     [loop] for (int k = 0; k < 10; k++) { float3 q = _ZBLampP[k].xyz - W; float dd = dot(q, q); L += _ZBLampC[k].rgb / (dd + 1.5) * saturate(1 - dd / (_ZBLampP[k].w * _ZBLampP[k].w)) * lerp(1, saturate(q.y * .5 + .2), _ZBLampC[k].w) * .09; }
     o.p = TransformWorldToHClip(w); o.uv = i.uv; o.c = float4(L, saturate((d - .9) * .8) * saturate((box * .5 - d) * .4) * (.45 + .55 * i.c.r)); return o;
 }
 float4 frag(V i) : SV_Target
 {
     float a = saturate(1 - dot(i.uv, i.uv)); a *= a * i.c.a; float scene = LinearEyeDepth(LoadCameraDepth(i.p.xy), _ZBufferParams); a *= step(LinearEyeDepth(i.p.z, _ZBufferParams), scene); return float4(i.c.rgb * GetCurrentExposureMultiplier() * a, 0);
 }
 ENDHLSL
 SubShader { Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent+20" "RenderType"="HDUnlitShader" }
  Pass { Name "ForwardOnly" Tags { "LightMode"="ForwardOnly" } Blend One OneMinusSrcAlpha, Zero One ZWrite Off ZTest LEqual Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   ENDHLSL } }
}

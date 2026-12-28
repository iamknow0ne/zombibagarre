// Rain: one fixed mesh of streaks wrapped round the camera, lit by the ten lamps nearest to it. Based on Gloamreach's GloamFall.
Shader "ZB/TownRain" {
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
     V o; const float box = 22; float3 v = float3(_ZBWind.x * _ZBWind.w * 3.5, -11.5, _ZBWind.z * _ZBWind.w * 3.5); float speed = .8 + i.c.g * .45;
     float3 P = i.p * box + v * speed * _ZBClimate.z, cam = _WorldSpaceCameraPos, r = (frac((P - cam) / box + .5) - .5) * box; float d = length(r);
     float3 up = normalize(v), side = normalize(cross(up, normalize(r))); float wide = (.0013 + .0012 * i.c.b) * (1 + d * .05), tall = .11 + .12 * i.c.g; float3 w = r + side * i.uv.x * wide + up * i.uv.y * tall;
     float on = step(i.c.a, _ZBClimate.y); float3 W = r + cam, L = _ZBSky.rgb;
     [loop] for (int k = 0; k < 10; k++) { float3 q = _ZBLampP[k].xyz - W; float dd = dot(q, q); L += _ZBLampC[k].rgb / (dd + 1.5) * saturate(1 - dd / (_ZBLampP[k].w * _ZBLampP[k].w)) * lerp(1, saturate(q.y * .5 + .2), _ZBLampC[k].w) * .055; }
     o.p = on > .5 ? TransformWorldToHClip(w) : 0; o.uv = i.uv; o.c = float4(L, on * saturate((d - 1.6) * .55) * saturate((box * .5 - d) * .35)); return o;
 }
 float4 frag(V i) : SV_Target
 {
     float a = saturate(1 - i.uv.x * i.uv.x) * saturate(1 - i.uv.y * i.uv.y) * i.c.a; float scene = LinearEyeDepth(LoadCameraDepth(i.p.xy), _ZBufferParams); a *= step(LinearEyeDepth(i.p.z, _ZBufferParams), scene);
     return float4(i.c.rgb * GetCurrentExposureMultiplier() * a, a * .10);
 }
 ENDHLSL
 SubShader { Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent+20" "RenderType"="HDUnlitShader" }
  Pass { Name "ForwardOnly" Tags { "LightMode"="ForwardOnly" } Blend One OneMinusSrcAlpha, Zero One ZWrite Off ZTest LEqual Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   ENDHLSL } }
}

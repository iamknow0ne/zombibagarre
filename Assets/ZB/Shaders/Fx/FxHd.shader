// All effects on the Mac. Every material writes light and cover already multiplied, so one blend serves all: One, OneMinusSrcAlpha.
Shader "ZB/Fx"
{
    Properties
    {
        _Tex("Sheet", 2D) = "white" {} _Tex2("Second sheet", 2D) = "black" {}
        _Mode("0 smoke 1 smoke with fire 2 flame 3 streak 4 glow 5 flash 6 blood 7 blade 8 arc 9 ring 10 water", Float) = 0
        _Gain("Brightness", Float) = 1 _Soft("Fade against solids, metres", Float) = .4 _Near("Fade near the eye, metres", Float) = .5
        _Flip("Blend between frames", Float) = 0 _Albedo("Lit colour", Float) = 1 _Heat("Heat", Float) = 1 _Haze("Fog", Float) = 1
        _ZTest("Depth test", Float) = 4
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.high-definition" }
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent" "RenderType" = "HDUnlitShader" }
        Pass
        {
            Name "ForwardOnly" Tags { "LightMode" = "ForwardOnly" }
            Blend One OneMinusSrcAlpha, Zero One ZWrite Off ZTest [_ZTest] Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 metal vulkan
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/AtmosphericScattering/AtmosphericScattering.hlsl"
            float3 FxWorld(float3 p) { return TransformObjectToWorld(p); }          // relative to the camera
            float4 FxClip(float3 w) { return TransformWorldToHClip(w); }
            float3 FxAbs(float3 w) { return GetAbsolutePositionWS(w); }
            float3 FxEye() { return GetAbsolutePositionWS(float3(0, 0, 0)); }
            float FxOwnDepth(float4 p) { return LinearEyeDepth(p.z, _ZBufferParams); }
            float FxDepth(float2 px) { return LinearEyeDepth(LoadCameraDepth(px), _ZBufferParams); }
            void FxHaze(float4 p, float3 w, float dep, out float3 col, out float op)
            {
                PositionInputs pi = GetPositionInput(p.xy, _ScreenSize.zw, p.z, p.w, w); float3 o;
                EvaluateAtmosphericScattering(pi, normalize(-w), col, o); op = o.x;
            }
            #include "FxBody.hlsl"
            ENDHLSL
        }
    }
}

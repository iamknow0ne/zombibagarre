// Warnings painted on whatever ground is there, kerbs and rubble included: a box is drawn, the depth buffer says where the ground is.
// _Shape: 0 disc, 1 ring, 2 lane, 3 fan. _Fill 0..1: how close the blow is.
Shader "ZB/Tell"
{
    Properties { _Tint("Tint", Color) = (1,.3,.1,1) _Shape("Shape", Float) = 0 _Fill("Fill", Float) = 0 _Size("Size", Vector) = (1,1,0,0) _Power("Power", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+50" "RenderType" = "Transparent" }
        Pass
        {
            Name "ForwardOnly" Tags { "LightMode" = "ForwardOnly" }
            Blend One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            float4 _Tint, _Size; float _Shape, _Fill, _Power;
            struct A { float3 p : POSITION; };
            struct V { float4 p : SV_POSITION; };
            V Vert(A i) { V o; o.p = TransformWorldToHClip(TransformObjectToWorld(i.p)); return o; }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            float Line(float d, float w) { return exp(-d * d / (w * w)); }

            float4 Frag(V i) : SV_Target
            {
                float depth = LoadCameraDepth(i.p.xy); float2 uv = i.p.xy * _ScreenSize.zw;
                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);            // relative to the camera
                float3 local = TransformWorldToObject(world); clip(.5 - abs(local));
                float2 p = local.xz * _Size.xy * 2;                                                // metres from the centre
                float up = local.y * _Size.w; float flat = 1 - smoothstep(.25, .6, up);            // legs standing in it stay clean
                float3 at = GetAbsolutePositionWS(world); float dirt = .55 + .45 * Noise(at.xz * 7) * (.6 + .8 * Noise(at.xz * 1.7));
                float r = length(p), R = _Size.x, line1 = 0, body = 0;
                if (_Shape < .5) { line1 = Line(r - R * .97, .05) + .8 * Line(r - R * .97 * _Fill, .09) * step(.02, _Fill); body = step(r, R * .97) * (.10 + .22 * smoothstep(0, R, r) + .28 * step(r, R * _Fill)); }
                else if (_Shape < 1.5) { float w = _Size.z; line1 = Line(r - (R - w), w * .30); body = Line(r - (R - w * 1.7), w * .9) * .35; }
                else if (_Shape < 2.5) { float2 e = _Size.xy - abs(p); float edge = min(e.x, 9); float ahead = p.y + _Size.y; line1 = Line(edge - .06, .06) + .8 * Line(ahead - 2 * _Size.y * _Fill, .12); float chev = frac((ahead - abs(p.x) * .8) * .7 - _Fill * 1.5); body = .10 + .26 * step(ahead, 2 * _Size.y * _Fill) + .16 * smoothstep(.75, .95, chev); }
                else { float a = abs(atan2(p.x, p.y)); float inside = step(a, _Size.z) * step(r, R * .97); float side = r * max(0, _Size.z - a); line1 = inside * (Line(side, .06) + Line(r - R * .95, .05) + .8 * Line(r - R * _Fill, .1)); body = inside * (.10 + .28 * step(r, R * _Fill)); }
                line1 *= 1 + .7 * step(.001, _Fill) * (1 - _Fill);                                 // a warning is clear from its first moment, on bright smoke too; marks that only lie there have no _Fill
                body *= .62; float k = saturate(line1 * 1.15 + body) * dirt * flat * _Power * _Tint.a;
                float3 c = _Tint.rgb * (line1 * .85 + body * .55) * dirt * flat * _Power * _Tint.a;
                return float4(c, k * .85);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

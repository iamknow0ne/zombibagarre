Shader "Hidden/ZB/Lens" { Properties{ _MainTex("t",2DArray)="grey"{} }
HLSLINCLUDE
#pragma target 4.5
#pragma only_renderers d3d11 vulkan metal
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
struct A{ uint id:SV_VertexID; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V{ float4 p:SV_POSITION; float2 u:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
V Vert(A i){ V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p=GetFullScreenTriangleVertexPosition(i.id); o.u=GetFullScreenTriangleTexCoord(i.id); return o; }
TEXTURE2D_X(_MainTex); Texture3D<float2> _Grid; Texture2D<float2> _Wide; Texture2D<float4> _Glow;
float4 _LE; // highlight contrast, shadow contrast, detail, middle grey in stops
float4 _LN; // night strength, level of light where the eye gives up on colour, amount of halation, bilateral share
// painted air: haze takes one colour toward the sun, another away from it, and grows warmer or deeper with height; the sky opens toward the star
float4 _LAs,_LAc,_LAf,_LAz,_LAstar,_LAst; // sun dir + reach; colour toward the sun + strength; colour away + strength; zenith/horizon colour + strength; star position + radius; star colour + strength
float3 Air(float3 c,float2 uv){ float d=SampleCameraDepth(uv); bool sky=d==UNITY_RAW_FAR_CLIP_VALUE; float3 P=ComputeWorldSpacePosition(uv,sky?1e-5:max(d,1e-6),UNITY_MATRIX_I_VP); float L=length(P); float3 v=P/max(L,1e-3); float t=sky?1:1-exp(-max(L-8,0)/_LAs.w); float Y=dot(c,float3(.2126,.7152,.0722));
 float s=dot(v,_LAs.xyz)*.5+.5; float3 h=lerp(_LAf.rgb,_LAc.rgb,smoothstep(.15,.95,s)); float k=lerp(_LAf.w,_LAc.w,smoothstep(.1,.9,s)); float up=saturate(v.y*2.2+.06); h=lerp(h,_LAz.rgb,up*.8); k=lerp(k,_LAz.w,up); k*=t*(sky?lerp(1,.6,up):1); { float mx=max(c.r,max(c.g,c.b)); k*=1-smoothstep(.40,.72,(c.r-c.b)/max(mx,1e-5))*smoothstep(.0,.06,mx); } /* flames and embers keep their own colour */ c=lerp(c,Y*h,k);
 [branch] if(_LAst.w>.001){ float3 q=_LAstar.xyz-_WorldSpaceCameraPos; float D=length(q); q/=D; float a=acos(clamp(dot(v,q),-1,1)); float w=_LAstar.w/D; float g=exp(-a/max(w*2.6,.05))*.75+exp(-a/max(w*9,.3))*.25; float2 e=float2(atan2(v.x*q.z-v.z*q.x,dot(v.xz,q.xz)),v.y-q.y); float an=atan2(e.y,e.x); float tt=_Time.y*.035; float ray=.5+.24*sin(an*3+tt*1.7+1.1)+.20*sin(an*7-tt*2.3+4.2)*sin(an*4+tt+.6)+.16*sin(an*13+tt*3.1+2.4)*sin(an*5-tt*1.3); ray=lerp(1,.66+.62*ray*ray,smoothstep(w*1.0,w*3.5,a)); float m=sky?1:saturate((L-D*.55)/(D*.8))*.75+.10*t; c+=_LAst.rgb*_LAst.w*g*ray*m; }
 return c; }
float2 Cub(float2 uv){ float2 s=float2(64,36),p=uv*s-.5,i=floor(p),f=p-i; float2 w0=(1-f)*(1-f)*(1-f)/6,w1=(4-6*f*f+3*f*f*f)/6,w3=f*f*f/6,w2=1-w0-w1-w3; float2 g0=w0+w1,g1=w2+w3,h0=(i-1+w1/g0+.5)/s,h1=(i+1+w3/g1+.5)/s; return (_Wide.SampleLevel(s_linear_clamp_sampler,h0,0)*g0.x+_Wide.SampleLevel(s_linear_clamp_sampler,float2(h1.x,h0.y),0)*g1.x)*g0.y+(_Wide.SampleLevel(s_linear_clamp_sampler,float2(h0.x,h1.y),0)*g0.x+_Wide.SampleLevel(s_linear_clamp_sampler,h1,0)*g1.x)*g1.y; }
float4 F(V i):SV_Target{ UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); uint2 px=i.p.xy; float3 c=LOAD_TEXTURE2D_X(_MainTex,px).rgb; float Y=max(dot(c,float3(.2126,.7152,.0722)),1e-5); float l=clamp(log2(Y),-9,7); c=Air(c,i.u); // the light is measured before the air is painted, as the grid was: measured after, the sky fell between its steps and broke into blocks
 float2 g=_Grid.SampleLevel(s_linear_clamp_sampler,float3(i.u,((l+9)/16*31+.5)/32),0); float wide=Cub(i.u).x*16-9; float bi=(g.x+.012*(wide+9)/16)/(g.y+.012)*16-9; float base=lerp(wide,bi,_LN.w); float det=l-base; float o=base-_LE.w; o*=o>0?_LE.x:_LE.y; float t=o+_LE.w+det*_LE.z; c*=exp2(t-l);
 // the eye at night: rods see blue-green, have no colour, and take over where the surroundings are dark
 float n=_LN.x; [branch] if(n>.001){ float3 X=mul(float3x3(.4124,.3576,.1805,.2126,.7152,.0722,.0193,.1192,.9505),max(c,0)); float sc=max(0,X.y*(1.33*(1+(X.y+X.z)/max(X.x,1e-5))-1.68)); float k=n*(1-smoothstep(_LN.y-3,_LN.y+1.5,lerp(l,wide,.35))); c=lerp(c,sc*float3(.60,.74,1.0)*.62,k); }
 c+=_Glow.SampleLevel(s_linear_clamp_sampler,i.u,0).rgb*float3(1,.40,.11)*_LN.z; return float4(max(c,0),1); }
ENDHLSL
SubShader{ Pass{ ZWrite Off ZTest Always Blend Off Cull Off HLSLPROGRAM
#pragma vertex Vert
#pragma fragment F
ENDHLSL } } Fallback Off }

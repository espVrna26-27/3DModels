Shader "BlocVFX/Particules URP"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Atlas lineal 8 x 8", 2D) = "white" {}
        [IntRange] _Mode("Capa", Range(0,8)) = 0
        _Gain("Llum", Range(0,5)) = 1
        _Density("Opacitat", Range(0,2)) = 1
        _Soft("Interseccio suau (m)", Range(0,1)) = 0.18
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Particules"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Mode, _Gain, _Density, _Soft;
            CBUFFER_END

            struct Attributes
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
                float4 data : TEXCOORD0; // UV, AgePercent, StableRandomX
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 data : TEXCOORD0;
                half4 color : COLOR;
                float eyeDepth : TEXCOORD1;
                half3 ambient : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(v.vertex.xyz);
                o.positionCS = pos.positionCS;
                o.eyeDepth = -pos.positionVS.z;
                o.data = v.data;
                o.color = v.color;
                half3 sky = max(half3(0,0,0), half3(unity_SHAr.w,unity_SHAg.w,unity_SHAb.w));
                o.ambient = clamp(0.43h + sky*0.68h + _MainLightColor.rgb*0.18h, 0.32h, 1.65h);
                return o;
            }

            float2 Tile(float frame, float2 uv)
            {
                float2 cell = float2(fmod(frame,8.0),7.0-floor(frame/8.0));
                return (cell + 0.008 + uv*0.984)*0.125;
            }
            half4 Atlas(float4 data)
            {
                float2 uv = data.xy;
                if(data.w > 0.5) uv.x=1.0-uv.x;
                float t = saturate(data.z)*63.0;
                float f = floor(t);
                half4 a = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,Tile(f,uv));
                half4 b = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,Tile(min(63.0,f+1.0),uv));
                return lerp(a,b,frac(t));
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float soft = 1.0;
                if (_Soft > 0.0001)
                {
                    float depth = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS));
                    // Unbound or cleared depth must leave particles visible.
                    if(depth > 0.000001 && depth < 0.999999)
                    {
                        float scene = LinearEyeDepth(depth,_ZBufferParams);
                        if(unity_OrthoParams.w > 0.5)
                        {
                            #if UNITY_REVERSED_Z
                            depth=1.0-depth;
                            #endif
                            scene=lerp(_ProjectionParams.y,_ProjectionParams.z,depth);
                        }
                        soft=saturate((scene-i.eyeDepth)/_Soft);
                    }
                }
                float2 p = i.data.xy*2.0-1.0;
                float rad2 = dot(p,p);
                half3 rgb = 0;
                half a = 1;
                half occlusion = 1;
                if (_Mode < 3.5)
                {
                    half4 s = Atlas(i.data);
                    a = s.a;
                    if(_Mode < 0.5)
                    {
                        rgb = half3(0.88h+1.60h*s.r, 0.023h+0.39h*s.r+0.65h*s.g, 0.002h+0.048h*s.g+0.31h*s.b);
                        a *= smoothstep(0.013h,0.12h,s.a);
                        occlusion = 0.68h;
                    }
                    else if(_Mode < 1.5)
                    {
                        half l = 0.026h+0.31h*s.r*s.r+0.046h*s.r;
                        rgb = half3(l,l*1.012h,l*1.06h)*i.ambient;
                        rgb += half3(0.049h,0.017h,0.002h)*s.g*s.b*(1.0h-i.data.z);
                    }
                    else if(_Mode < 2.5)
                    {
                        half fire = saturate(s.g*2.85h + 0.24h-i.data.z*1.15h);
                        half ash = 0.035h + 0.30h*s.r;
                        rgb = (ash*i.ambient)*(1.0h-fire)+fire*half3(2.4h,0.083h+s.g*0.87h,0.006h+0.38h*s.g*s.g);
                        occlusion = 1.0h-fire*0.33h;
                    }
                    else rgb = (0.50h + 0.47h*s.r)*half3(0.86h,0.92h,1.0h)*i.ambient;
                }
                else if (_Mode < 5.5)
                {
                    a = saturate(1.0-rad2);
                    if (_Mode < 4.5)
                    {
                        rgb = half3(3.2h,0.23h+1.55h*a*a,0.02h+0.43h*a*a);
                        a *= a;
                    }
                    else
                    {
                        rgb = half3(1.3h,0.235h,0.022h);
                        a = a*a*exp2(-3.8*rad2);
                    }
                    occlusion = 0;
                }
                else
                {
                    float r = sqrt(rad2);
                    float spec = exp2(-18.0*dot(p+float2(0.22,0.29),p+float2(0.22,0.29)));
                    float rim = exp2(-85.0*(r-0.65)*(r-0.65));
                    a = (1.0-smoothstep(0.35,1.0,r))*(0.62+0.31*rim);
                    rgb = (half3(0.38h,0.54h,0.65h)+spec*1.27h + 0.22h*rim)*i.ambient;
                    if (_Mode > 7.5)
                    {
                        rgb = half3(0.79h,0.89h,0.98h)*i.ambient;
                        a = saturate(1.0-rad2);
                        a *= a;
                    }
                }
                a = saturate(a * i.color.a * _Density * soft);
                return half4(rgb * _Gain * i.color.rgb * a, a*occlusion);
            }
            ENDHLSL
        }
    }
}

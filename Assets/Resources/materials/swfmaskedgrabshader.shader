Shader "FlashTools/SwfMaskedGrab"
{
    Properties
    {
        [PerRendererData] _MainTex ("Main Texture", 2D) = "white" {}
        [PerRendererData] _AlphaTex ("Alpha Texture", 2D) = "white" {}
        [PerRendererData] _ExternalAlpha ("External Alpha", Float) = 0
        [PerRendererData] _Tint ("Tint", Color) = (1,1,1,1)
        _StencilID ("Stencil ID", Int) = 0
        [Enum(UnityEngine.Rendering.BlendOp)] _BlendOp ("BlendOp", Int) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("SrcBlend", Int) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("DstBlend", Int) = 10
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        BlendOp [_BlendOp]
        Blend [_SrcBlend] [_DstBlend]

        Pass
        {
            Name "SwfMaskedGrab"
            Tags { "LightMode" = "UniversalForward" }

            Stencil
            {
                Ref [_StencilID]
                Comp Equal
            }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ SWF_DARKEN_BLEND SWF_DIFFERENCE_BLEND SWF_INVERT_BLEND SWF_OVERLAY_BLEND SWF_HARDLIGHT_BLEND

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_AlphaTex);
            SAMPLER(sampler_AlphaTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Tint;
                float _ExternalAlpha;
                int _StencilID;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 mulcolor : COLOR;
                float4 addcolor : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 mulcolor : COLOR;
                half4 addcolor : TEXCOORD1;
                float2 screenUV : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.mulcolor = input.mulcolor * _Tint;
                output.addcolor = input.addcolor;
                output.screenUV = GetNormalizedScreenSpaceUV(positionInputs.positionCS);
                return output;
            }

            half4 BlendSceneColor(half4 sceneColor, half4 spriteColor)
            {
                half4 result = spriteColor;
                #if defined(SWF_DARKEN_BLEND)
                    result.rgb = min(sceneColor.rgb, spriteColor.rgb);
                #elif defined(SWF_DIFFERENCE_BLEND)
                    result.rgb = abs(sceneColor.rgb - spriteColor.rgb);
                #elif defined(SWF_INVERT_BLEND)
                    result.rgb = 1.0h - sceneColor.rgb;
                #elif defined(SWF_OVERLAY_BLEND)
                    result.rgb = lerp(
                        2.0h * sceneColor.rgb * spriteColor.rgb,
                        1.0h - 2.0h * (1.0h - sceneColor.rgb) * (1.0h - spriteColor.rgb),
                        step(0.5h, sceneColor.rgb)
                    );
                #elif defined(SWF_HARDLIGHT_BLEND)
                    result.rgb = lerp(
                        2.0h * sceneColor.rgb * spriteColor.rgb,
                        1.0h - 2.0h * (1.0h - sceneColor.rgb) * (1.0h - spriteColor.rgb),
                        step(0.5h, spriteColor.rgb)
                    );
                #endif
                result.a = spriteColor.a;
                return result;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half alpha = SAMPLE_TEXTURE2D(_AlphaTex, sampler_AlphaTex, input.uv).r;
                color.a = lerp(color.a, alpha, _ExternalAlpha);
                color = color * input.mulcolor + step(0.01h, color.a) * input.addcolor;

                half4 sceneColor = half4(SampleSceneColor(input.screenUV), 1.0h);
                color = BlendSceneColor(sceneColor, color);
                color.rgb *= color.a;
                return color;
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}

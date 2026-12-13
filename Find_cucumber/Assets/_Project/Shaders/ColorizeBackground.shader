Shader "Custom/FindCucumber/ColorizeBackground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _MaskTex ("Color Reveal Mask", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _GlobalReveal ("Global Reveal Wave", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        struct Attributes
        {
            float3 positionOS : POSITION;
            float4 color      : COLOR;
            float2 uv         : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4  color      : COLOR;
            float2 uv         : TEXCOORD0;
        };

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        TEXTURE2D(_MaskTex);
        SAMPLER(sampler_MaskTex);

        float4 _Color;
        float _GlobalReveal;

        Varyings Vert(Attributes input)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(input.positionOS);
            o.uv = input.uv;
            o.color = input.color * _Color;
            return o;
        }

        half4 Frag(Varyings input) : SV_Target
        {
            half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
            half4 col = tex * input.color;

            half mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv).r;

            float dist = length(input.uv - float2(0.5, 0.5));
            float waveRadius = _GlobalReveal * 0.95;
            float wave = smoothstep(dist - 0.14, dist + 0.02, waveRadius) * step(0.001, _GlobalReveal);

            half reveal = saturate(max(mask, (half)wave));

            half luma = dot(col.rgb, half3(0.299h, 0.587h, 0.114h));
            half3 warmGray = luma * half3(1.02h, 1.00h, 0.96h);

            col.rgb = lerp(warmGray, col.rgb, reveal);
            return col;
        }
        ENDHLSL

        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}

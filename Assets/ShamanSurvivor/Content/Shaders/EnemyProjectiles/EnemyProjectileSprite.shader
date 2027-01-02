Shader "ShamanSurvivor/EnemyProjectileSprite"
{
    Properties
    {
        _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _Brightness("Brightness", Range(0,3)) = 1.25
        _OutlineColor("Outline Color", Color) = (0.12,0.07,0.09,1)
        _OutlineWidth("Outline Width (pixels)", Range(0,4)) = 1
        _GlowColor("Glow Color", Color) = (1,0.7,0.18,0.55)
        _GlowWidth("Glow Radius (pixels)", Range(0,8)) = 3
        [HideInInspector] _SpriteUVRect("Sprite UV Rect", Vector) = (0,0,1,1)
        [HideInInspector] _TexelSizeXY("Texel Size", Vector) = (0,0,0,0)
        [HideInInspector] _TrailMode("Trail Mode", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half4 _OutlineColor;
            half4 _GlowColor;
            float4 _SpriteUVRect;
            float4 _TexelSizeXY;
            float _Brightness;
            float _OutlineWidth;
            float _GlowWidth;
            float _TrailMode;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.uv = input.uv;
            return output;
        }

        half4 ReadSprite(float2 uv)
        {
            float2 lo = _SpriteUVRect.xy;
            float2 hi = _SpriteUVRect.zw;
            float2 inset = min(_TexelSizeXY.xy * 0.5, (hi - lo) * 0.5);
            float inside = step(lo.x, uv.x) * step(lo.y, uv.y) * step(uv.x, hi.x) * step(uv.y, hi.y);
            return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, clamp(uv, lo + inset, hi - inset)) * inside;
        }

        half CardinalCoverage(float2 uv, float2 d)
        {
            half a = ReadSprite(uv + float2(d.x, 0)).a;
            half b = ReadSprite(uv - float2(d.x, 0)).a;
            half c = ReadSprite(uv + float2(0, d.y)).a;
            half e = ReadSprite(uv - float2(0, d.y)).a;
            return max(max(a, b), max(c, e));
        }

        half OutlineCoverage(float2 uv, float radius)
        {
            float2 d = _TexelSizeXY.xy * radius;
            half result = CardinalCoverage(uv, d);
            d *= 0.70710678;
            result = max(result, ReadSprite(uv + d).a);
            result = max(result, ReadSprite(uv - d).a);
            result = max(result, ReadSprite(uv + float2(d.x, -d.y)).a);
            result = max(result, ReadSprite(uv + float2(-d.x, d.y)).a);
            return result;
        }

        half4 Fragment(Varyings input) : SV_Target
        {
            if (_TrailMode > 0.5)
            {
                half x = saturate(input.uv.x);
                half width = lerp(0.12h, 1.0h, x);
                half edge = abs(input.uv.y * 2.0h - 1.0h);
                half alpha = smoothstep(0.0h, 1.0h, x) * (1.0h - smoothstep(width * 0.65h, width, edge)) * _Color.a;
                return half4(_Color.rgb * alpha, alpha);
            }

            half4 body = ReadSprite(input.uv);
            half bodyAlpha = body.a;
            half nearCoverage = 0;
            half outlineAlpha = 0;
            half glowAlpha = 0;
            if (_OutlineWidth > 0 && _OutlineColor.a > 0)
            {
                nearCoverage = OutlineCoverage(input.uv, _OutlineWidth);
                outlineAlpha = nearCoverage * _OutlineColor.a;
            }
            if (_GlowWidth > 0 && _GlowColor.a > 0)
            {
                if (_OutlineWidth <= 0 || _OutlineColor.a <= 0)
                    nearCoverage = CardinalCoverage(input.uv, _TexelSizeXY.xy * max(0.5, _GlowWidth * 0.5));
                half farCoverage = CardinalCoverage(input.uv, _TexelSizeXY.xy * _GlowWidth);
                glowAlpha = max(nearCoverage * 0.7h, farCoverage * 0.3h) * _GlowColor.a;
            }
            half3 rgb = _GlowColor.rgb * glowAlpha;
            half a = glowAlpha;
            rgb = _OutlineColor.rgb * outlineAlpha + rgb * (1.0h - outlineAlpha);
            a = outlineAlpha + a * (1.0h - outlineAlpha);
            rgb = body.rgb * _Color.rgb * _Brightness * bodyAlpha + rgb * (1.0h - bodyAlpha);
            a = bodyAlpha + a * (1.0h - bodyAlpha);
            return half4(rgb, a) * _Color.a;
        }
        ENDHLSL

        Pass
        {
            Name "EnemyProjectile2D"
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            ENDHLSL
        }

        Pass
        {
            Name "EnemyProjectileForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            ENDHLSL
        }
    }
    Fallback Off
}

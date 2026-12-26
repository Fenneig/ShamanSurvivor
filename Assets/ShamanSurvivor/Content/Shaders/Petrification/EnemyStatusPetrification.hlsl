#ifndef SHAMAN_ENEMY_STATUS_PETRIFICATION_INCLUDED
#define SHAMAN_ENEMY_STATUS_PETRIFICATION_INCLUDED

// Declare these outside UnityPerMaterial in each pass that uses the effect.
TEXTURE2D(_StoneTex);
SAMPLER(sampler_StoneTex);
TEXTURE2D(_CrackTex);
SAMPLER(sampler_CrackTex);

// Scalar/color uniforms must be declared in the shader's existing material CBUFFER.
half4 ApplyPetrification(half4 source, float2 uv)
{
    half amount = saturate(_PetrificationAmount);
    if (amount <= 0.0001h) return source;
    float2 stoneUV = uv * _StoneTiling;
    half4 stone = SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, stoneUV);
    half4 cracks = SAMPLE_TEXTURE2D(_CrackTex, sampler_CrackTex, stoneUV);
    half luminance = dot(source.rgb, half3(0.299h, 0.587h, 0.114h));
    half3 baseStone = lerp(source.rgb, luminance.xxx, saturate(_Desaturation));
    baseStone *= _StoneColor.rgb;
    half3 textured = baseStone * lerp(half3(1,1,1), stone.rgb, saturate(_StoneStrength * stone.a));
    textured *= 1.0h - saturate(cracks.a * (1.0h - cracks.r) * _CrackStrength);
    return half4(lerp(source.rgb, textured, amount), source.a);
}
#endif

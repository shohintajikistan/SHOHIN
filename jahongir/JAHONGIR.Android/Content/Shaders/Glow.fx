#if OPENGL
    #define SV_POSITION POSITION
    #define VS_SHADERMODEL vs_3_0
    #define PS_SHADERMODEL ps_3_0
#else
    #define VS_SHADERMODEL vs_4_0_level_9_1
    #define PS_SHADERMODEL ps_4_0_level_9_1
#endif

Texture2D SpriteTexture;

sampler2D SpriteTextureSampler = sampler_state
{
    Texture = <SpriteTexture>;
    MinFilter = Linear;
    MagFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

float Time;
float GlowStrength;

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 TextureCoordinates : TEXCOORD0;
};

float4 MainPS(VertexShaderOutput input) : COLOR
{
    float4 texel = tex2D(SpriteTextureSampler, input.TextureCoordinates);
    float2 centered = input.TextureCoordinates - float2(0.5, 0.5);
    float radial = saturate(1.0 - dot(centered, centered) * 2.0);
    float pulse = 0.90 + 0.10 * sin(Time * 2.8);
    float shimmer = 0.92 + 0.08 * radial;
    float alpha = texel.a * input.Color.a * GlowStrength * pulse;
    float3 rgb = texel.rgb * input.Color.rgb * shimmer;
    return float4(rgb, alpha);
}

technique SpriteDrawing
{
    pass P0
    {
        PixelShader = compile PS_SHADERMODEL MainPS();
    }
};

// Slash arcs, sparks, flashes and dust. TEXCOORD1.x picks the shape: 0 slash, 1 streak, 2 dust, 3 flash.
Shader "SwordAndSpirit/Painted Effects"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Brush noise", 3D) = "" {}
        _Brightness ("Brightness", Range(1, 4)) = 1.7
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Brightness;
            CBUFFER_END
            TEXTURE3D(_Noise); SAMPLER(sampler_Noise);

            struct Input { float4 position : POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; };
            struct Middle { float4 clip : SV_POSITION; float4 colour : COLOR; float4 uv : TEXCOORD0; };
            Middle Vert(Input i) { Middle o; o.clip = TransformObjectToHClip(i.position.xyz); o.colour = i.colour; o.uv = float4(i.uv, i.kind); return o; }

            float Noise(float3 p) { return SAMPLE_TEXTURE3D(_Noise, sampler_Noise, p / 32.0).r; }
            float4 Out(float3 srgb, float alpha, float boost) { alpha = saturate(alpha); return float4(SRGBToLinear(srgb) * boost * alpha, alpha); }

            float4 Frag(Middle i) : SV_Target
            {
                float2 p = i.uv.xy * 2.0 - 1.0; float kind = i.uv.z, life = i.colour.a;
                if (kind < 0.5) // slash: u = 0 at the blade to 1 at the tail, v = inner to outer edge
                {
                    float k = i.uv.x, z = i.uv.y;
                    float streaks = Noise(float3(z * 14.0, k * 2.2, 2.0)) * 0.65 + Noise(float3(z * 34.0, k * 3.0, 7.0)) * 0.35;
                    float alpha = saturate((1.0 - k) * smoothstep(0.0, 0.9, z) * (0.45 + 0.9 * streaks));
                    float core = smoothstep(0.62, 1.0, z * (1.08 - k * 0.35));
                    float rim = smoothstep(0.90, 0.95, z) * step(k, 0.97);
                    alpha = max(alpha, rim * (1.0 - k * 0.6)); core = max(core, rim);
                    alpha *= smoothstep(1.0 - life - 0.25, 1.0 - life + 0.15, streaks * 0.6 + z * 0.5 - k * 0.25 + 0.1 + life * 0.6) * saturate(life * 2.5);
                    return Out(lerp(i.colour.rgb, 1.0, core), alpha, lerp(1.25, _Brightness, core));
                }
                if (kind < 1.5) { float a = saturate((1.0 - abs(p.x) - abs(p.y)) * 6.0) * life; return Out(i.colour.rgb, a, _Brightness); }
                if (kind < 2.5)
                {
                    float r = length(p) + (Noise(float3(p * 3.0, i.uv.w * 9.0)) - 0.5) * 0.7;
                    float a = smoothstep(0.80, 0.70, r + (1.0 - life) * 0.55) * 0.85;
                    float lit = smoothstep(-0.35, 0.25, p.y - p.x * 0.6 + (0.5 - r) * 0.4);
                    return Out(lerp(i.colour.rgb * float3(0.76, 0.66, 0.76), min(i.colour.rgb * 1.12, 1.0), lit), a, 1.0);
                }
                float angle = atan2(p.y, p.x), star = 0.30 + 0.62 * pow(abs(cos(angle * 2.0 + i.uv.w)), 9.0) + 0.2 * pow(abs(cos(angle * 3.0 + 0.7)), 14.0);
                float d = length(p) / max(star, 0.05);
                return Out(lerp(i.colour.rgb, 1.0, smoothstep(0.9, 0.35, d)), smoothstep(1.0, 0.88, d) * saturate(life * 1.6), _Brightness);
            }
            ENDHLSL
        }
    }
}

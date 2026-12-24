// Slash arcs, sparks, flashes and dust. TEXCOORD1.x picks the shape: 0 slash, 1 streak, 2 dust, 3 flash, 4 magic circle, 5 soft light, 6 shockwave, 7 beam.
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
                if (kind > 6.5) // beam: a hard white core in a soft sheath, with light running along it
                {
                    float y = abs(p.y), run = Noise(float3(i.uv.x * 40.0 - i.uv.w * 26.0, p.y * 2.0, i.uv.w)) - 0.5, wide = 0.30 + 0.10 * run;
                    float core = smoothstep(wide, wide * 0.55, y), sheath = (1.0 - y) * (1.0 - y) * (0.60 + 0.5 * run), ends = smoothstep(0.0, 0.004, i.uv.x);
                    return Out(lerp(i.colour.rgb, 1.0, core), max(core, sheath) * life * ends, lerp(1.3, 3.2, core));
                }
                if (kind > 3.5)
                {
                    float far = length(p);
                    if (kind < 4.5) // magic circle: rings, two turning squares and tick marks
                    {
                        float turn = i.uv.w, c = cos(turn), s = sin(turn); float2 q = float2(c * p.x - s * p.y, s * p.x + c * p.y), h = float2(q.x + q.y, q.x - q.y) * 0.70711, back = float2(c * p.x + s * p.y, c * p.y - s * p.x);
                        float w = max(fwidth(far), 0.002);
                        #define LINE(d, thick) (1.0 - smoothstep(thick, thick + w * 1.5, abs(d)))
                        float mark = max(LINE(far - 0.95, 0.022), LINE(far - 0.80, 0.010)); mark = max(mark, LINE(far - 0.36, 0.012));
                        mark = max(mark, max(LINE(max(abs(q.x), abs(q.y)) - 0.566, 0.010), LINE(max(abs(h.x), abs(h.y)) - 0.566, 0.010)));
                        float tick = abs(frac(atan2(back.y, back.x) * 24.0 / 6.28318) - 0.5) * 2.0;
                        mark = max(mark, step(0.80, far) * step(far, 0.93) * smoothstep(0.72, 0.80, tick) * 0.8);
                        float fill = (0.10 + 0.16 * far * far) * step(far, 0.95), alpha = (mark + fill) * life * smoothstep(1.0, 0.985, far);
                        return Out(lerp(i.colour.rgb, 1.0, mark * 0.12), alpha, lerp(1.0, 1.35, mark));
                    }
                    if (kind < 5.5) { float soft = saturate(1.0 - far); return Out(lerp(i.colour.rgb, 1.0, soft * soft * 0.7), soft * soft * life, _Brightness); }
                    float grain = Noise(float3(p * 5.0, i.uv.w)) * 0.5 + 0.5, band = smoothstep(0.62, 0.92, far) * smoothstep(1.0, 0.95, far);
                    return Out(lerp(i.colour.rgb, 1.0, smoothstep(0.85, 0.95, far) * 0.7), band * grain * life, 1.25);
                }
                float angle = atan2(p.y, p.x), star = 0.30 + 0.62 * pow(abs(cos(angle * 2.0 + i.uv.w)), 9.0) + 0.2 * pow(abs(cos(angle * 3.0 + 0.7)), 14.0);
                float d = length(p) / max(star, 0.05);
                return Out(lerp(i.colour.rgb, 1.0, smoothstep(0.9, 0.35, d)), smoothstep(1.0, 0.88, d) * saturate(life * 1.6), _Brightness);
            }
            ENDHLSL
        }
    }
}

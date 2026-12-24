// Painted daylight: soft two-tone light with a brushed edge, cool shadows, a warm rim and a thin coloured outline.
// Every vertex carries its own sunlit colour (COLOR) and shaded colour (TEXCOORD1.xy, TEXCOORD2.x).
Shader "SwordAndSpirit/Painted Toon"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Brush noise", 3D) = "" {}
        [NoScaleOffset] _FaceTex ("Face", 2D) = "black" {}
        [Enum(Character,0,Stone,1,Paving,2)] _Surface ("Surface", Float) = 0
        _Softness ("Shadow edge softness", Range(0.01, 0.4)) = 0.17
        _Rim ("Rim light", Range(0, 1)) = 0.7
        _Outline ("Outline width", Range(0, 4)) = 1.3
        _Sway ("Wind sway", Range(0, 1)) = 0
        _Twist ("Waist twist, radians", Float) = 0
        _Glow ("Glow", Range(0, 1)) = 0
        _GlowColour ("Glow colour", Color) = (0.45, 0.95, 1, 1)
        _HazeColour ("Haze", Color) = (0.969, 0.867, 0.753, 1)
        _Haze ("Haze density", Range(0, 0.1)) = 0.022
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _HazeColour, _GlowColour;
            float _Surface, _Softness, _Rim, _Outline, _Sway, _Glow, _Haze, _Twist;
        CBUFFER_END
        TEXTURE3D(_Noise); SAMPLER(sampler_Noise);
        TEXTURE2D(_FaceTex); SAMPLER(sampler_FaceTex);

        // Turns the lower end of a part that runs along z, for a waist that follows the hips
        float3 Twist(float3 v, float height)
        {
            float a = _Twist * (1.0 - smoothstep(0.02, 0.36, height)), s = sin(a), c = cos(a);
            return float3(v.x * c - v.y * s, v.x * s + v.y * c, v.z);
        }

        float3 Sway(float3 p)
        {
            p = Twist(p, p.z);
            float loose = saturate(-p.y * 0.45) * _Sway;
            p.z += loose * (0.16 * sin(_Time.y * 1.7 + p.y * 2.3 + p.x) + 0.06 * sin(_Time.y * 4.1 + p.y * 5.0));
            p.x += loose * 0.05 * sin(_Time.y * 1.1 + p.y * 1.4);
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "Painted"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Input { float4 position : POSITION; float3 normal : NORMAL; float4 lit : COLOR; float2 uv : TEXCOORD0; float2 shadeRG : TEXCOORD1; float2 shadeB : TEXCOORD2; };
            struct Middle { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 lit : TEXCOORD2; float3 shade : TEXCOORD3; float3 face : TEXCOORD4; };

            Middle Vert(Input i)
            {
                Middle o;
                o.world = TransformObjectToWorld(Sway(i.position.xyz));
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(Twist(i.normal, i.position.z));
                o.lit = i.lit.rgb; o.shade = float3(i.shadeRG, i.shadeB.x); o.face = float3(i.uv, i.shadeB.y);
                return o;
            }

            float Noise(float3 p) { return SAMPLE_TEXTURE3D(_Noise, sampler_Noise, p / 32.0).r; }
            // Brush marks: two sizes of noise, or three where the edges need more character. Every look-up counts: this runs for nearly every pixel on screen.
            float Brush(float3 p) { return Noise(p) * 0.60 + Noise(p * 2.03 + 3.1) * 0.31 + 0.045; }
            float Brush3(float3 p) { return Noise(p) * 0.54 + Noise(p * 2.03 + 3.1) * 0.29 + Noise(p * 4.1 + 7.7) * 0.15 + 0.01; }

            // Ring-shaped paving stones. x = distance to the nearest joint, y = a random number per stone.
            float2 Paving(float3 p)
            {
                float r = length(p.xz), ring = floor(r / 1.15), across = abs(r / 1.15 - ring - 0.5);
                float count = 6.0 + ring * 5.0, along = atan2(p.x, p.z) / 6.28318 * count + ring * 0.37, stone = floor(along);
                float joint = min((0.5 - across) * 1.15, (0.5 - abs(along - stone - 0.5)) * 6.28318 * max(r, 0.2) / count);
                return float2(joint, frac(sin(ring * 127.1 + stone * 311.7) * 43758.5453));
            }

            float4 Frag(Middle i) : SV_Target
            {
                float3 n = normalize(i.normal), view = normalize(GetWorldSpaceViewDir(i.world)), lit = i.lit, shade = i.shade;
                float away = distance(i.world, GetCameraPositionWS());
                float stroke;
                if (_Surface > 0.5)
                {
                    float wide = Brush(i.world * float3(1.1, 0.8, 1.1)), fine = Brush(i.world * float3(6.0, 2.2, 6.0));
                    float tone = smoothstep(0.38, 0.62, wide) * 0.6 + smoothstep(0.42, 0.58, fine) * 0.4;
                    lit *= lerp(0.88, 1.07, tone); shade *= lerp(0.88, 1.08, tone);
                    float crack = abs(Brush3(i.world * 1.9 + 11.0) - 0.5);
                    float cracked = (1.0 - smoothstep(0.003, 0.008, crack)) * smoothstep(0.47, 0.52, wide) * saturate(1.4 - away * 0.06);
                    lit *= 1.0 - 0.28 * cracked; shade *= 1.0 - 0.25 * cracked;
                    if (_Surface > 1.5)
                    {
                        float2 stone = Paving(i.world);
                        float blur = max(fwidth(stone.x), 0.004), gap = 1.0 - smoothstep(0.014, 0.014 + blur * 1.5, stone.x);
                        gap *= saturate(1.3 - away * 0.035);
                        lit *= lerp(0.90, 1.08, stone.y); shade *= lerp(0.92, 1.06, stone.y);
                        lit *= 1.0 - 0.40 * gap; shade *= 1.0 - 0.34 * gap;
                    }
                    stroke = wide - 0.5;
                }
                else { stroke = Brush(i.world * 9.0) - 0.5; }

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float facing = dot(n, sun.direction) + stroke * (_Surface > 0.5 ? 0.45 : 0.16);
                float light = smoothstep(0.06 - _Softness, 0.06 + _Softness, facing) * smoothstep(0.1, 0.9, sun.shadowAttenuation);

                float3 colour = lerp(shade, lit, light);
                colour = lerp(colour, lit * 1.10, smoothstep(0.5, 0.95, facing) * light * 0.75);
                colour = lerp(colour, lerp(shade, float3(0.435, 0.624, 0.847), 0.30), (1.0 - light) * saturate(n.y * 0.6 + 0.2) * 0.6); // sky light in the shadows

                if (_Surface < 0.5)
                {
                    float4 face = SAMPLE_TEXTURE2D(_FaceTex, sampler_FaceTex, i.face.xy);
                    colour = lerp(colour, LinearToSRGB(face.rgb) * lerp(0.86, 1.0, light), face.a * step(0.9, i.face.z));
                    float edge = 1.0 - saturate(dot(n, view));
                    float back = smoothstep(0.0, 0.35, dot(n, normalize(float3(-sun.direction.x, 0.55, -sun.direction.z))) + 0.05);
                    colour = lerp(colour, float3(1.0, 0.965, 0.847), smoothstep(0.55, 0.85, edge) * saturate(back + light * 0.4) * _Rim);
                    colour = lerp(colour, LinearToSRGB(_GlowColour.rgb), _Glow);
                }
                colour = lerp(colour, LinearToSRGB(_HazeColour.rgb), 1.0 - exp(-max(0.0, away - 6.0) * _Haze));
                return float4(SRGBToLinear(saturate(colour)), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Input { float4 position : POSITION; float3 normal : NORMAL; float2 shadeRG : TEXCOORD1; float2 shadeB : TEXCOORD2; };
            struct Middle { float4 clip : SV_POSITION; float3 colour : TEXCOORD0; };

            Middle Vert(Input i)
            {
                Middle o;
                float3 world = TransformObjectToWorld(Sway(i.position.xyz)), n = TransformObjectToWorldNormal(Twist(i.normal, i.position.z));
                float away = distance(world, GetCameraPositionWS());
                world += n * _Outline * 0.0011 * clamp(away, 1.0, 7.0);
                o.clip = _Outline > 0.01 ? TransformWorldToHClip(world) : float4(0, 0, 0, 0);
                o.colour = lerp(float3(0.353, 0.165, 0.227), float3(i.shadeRG, i.shadeB.x) * 0.45, 0.65);
                return o;
            }
            float4 Frag(Middle i) : SV_Target { return float4(SRGBToLinear(i.colour), 1.0); }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(float4 position : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float3 world = TransformObjectToWorld(Sway(position.xyz));
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, TransformObjectToWorldNormal(normal), _LightDirection)));
            }
            float4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 position : POSITION) : SV_POSITION { return TransformObjectToHClip(Sway(position.xyz)); }
            float4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

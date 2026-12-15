Shader "GoStraight/Title Backdrop"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" }
        Pass
        {
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 value)
            {
                return frac(sin(dot(value, float2(127.1, 311.7))) * 43758.5453);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 p = (uv - float2(.73, .51)) * float2(aspect, 1);
                float radius = length(p);
                float angle = atan2(p.y, p.x);
                float rightFade = smoothstep(.33, .68, uv.x);
                float3 color = float3(.003, .006, .015);
                color += float3(.010, .058, .107) * exp(-dot(p, p) * 11) * rightFade;
                float2 violet = p - float2(.16, -.13);
                color += float3(.045, .009, .075) * exp(-dot(violet, violet) * 17) * rightFade;

                float2 grid = abs(frac(p * 20 + .5) - .5) / max(fwidth(p * 20), .001);
                color += float3(.010, .020, .029) * (1 - saturate(min(grid.x, grid.y))) * rightFade;

                float ringWidth = max(fwidth(radius), .001);
                float outer = 1 - smoothstep(ringWidth, ringWidth * 2, abs(radius - .39));
                float inner = 1 - smoothstep(ringWidth * .6, ringWidth * 1.5, abs(radius - .315));
                float segments = step(.23, frac(angle * 1.9 + .21));
                color += float3(.028, .24, .30) * outer * segments * rightFade;
                color += float3(.11, .08, .22) * inner * step(.45, frac(angle * 3.2)) * rightFade;

                float2 grain = p * 31;
                float2 cell = floor(grain);
                float seed = Hash(cell);
                float2 spark = frac(grain) - float2(seed, Hash(cell + 7.2));
                float motes = (1 - smoothstep(.016, .075, length(spark))) * step(.70, seed);
                color += float3(.13, .38, .50) * motes * rightFade * exp(-radius * 2);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}

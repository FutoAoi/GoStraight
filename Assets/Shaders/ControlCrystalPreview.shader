Shader "GoStraight/Control Crystal Preview"
{
    SubShader
    {
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4x4 _PreviewViewProjection;
            float4 _CrystalTint;
            float _CrystalPulse;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = mul(_PreviewViewProjection, float4(TransformObjectToWorld(input.positionOS.xyz), 1));
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float key = saturate(dot(normal, normalize(float3(-.6, .8, 1))));
                float rim = pow(1 - abs(normal.z), 2);
                float3 color = _CrystalTint.rgb * (.22 + .78 * key + .36 * rim) * _CrystalPulse;
                color += float3(.76, .9, 1) * (pow(key, 6) * .28 + rim * .12);
                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}

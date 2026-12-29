// 공중의 액체 덩어리와 방울. 공 메시를 길게 늘이고 출렁이게 한다. PaintInstancer가 한꺼번에 그린다.
Shader "Hidden/Paint/Liquid"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma multi_compile_instancing
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_DEFINE_INSTANCED_PROP(float4, _LiquidColor)
        UNITY_DEFINE_INSTANCED_PROP(float4, _LiquidA) // 길이 배율, 꼬리, 출렁임, 시간+씨앗
    UNITY_INSTANCING_BUFFER_END(Props)

    struct Attributes
    {
        float3 positionOS : POSITION;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    // 앞은 +z. 부피가 비슷하게 유지되도록 길어지면 가늘어진다.
    float3 Deform(float3 p, float4 shape)
    {
        float t = shape.w;
        float wave = sin(p.x * 3.1 + t) * sin(p.y * 2.7 - t * 1.3) + 0.6 * sin(p.z * 4.3 + t * 0.8 + p.x * 2.0);
        p *= 1.0 + shape.z * wave;
        float back = saturate(-p.z);
        p.xy *= 1.0 - 0.8 * smoothstep(0.0, 1.1, back * min(shape.y, 1.3));
        p.z -= back * back * shape.y;
        p.xy += back * back * shape.y * shape.z * 1.2 * float2(sin(t * 1.1), cos(t * 0.9));
        return float3(p.xy / sqrt(shape.x), p.z * shape.x);
    }

    // 모양이 바뀐 뒤의 법선은 가까운 두 점을 같이 옮겨서 구한다.
    void Transform(float3 p, float4 shape, out float3 positionWS, out float3 normalWS)
    {
        float3 normal = normalize(p);
        float3 side = normalize(cross(normal, abs(normal.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0)));
        float3 up = cross(side, normal);
        positionWS = TransformObjectToWorld(Deform(p, shape));
        float3 a = TransformObjectToWorld(Deform(normalize(p + side * 0.06), shape)) - positionWS;
        float3 b = TransformObjectToWorld(Deform(normalize(p + up * 0.06), shape)) - positionWS;
        normalWS = cross(b, a);
        normalWS *= dot(normalWS, TransformObjectToWorldDir(normal, false)) < 0.0 ? -1.0 : 1.0;
        normalWS = normalWS / max(length(normalWS), 1e-9);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "PaintLit.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half3 color : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                Transform(input.positionOS, UNITY_ACCESS_INSTANCED_PROP(Props, _LiquidA), output.positionWS, output.normalWS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = UNITY_ACCESS_INSTANCED_PROP(Props, _LiquidColor).rgb;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return ShadePaint(input.color, input.positionWS, normalize(input.normalWS), input.positionCS, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS, normalWS;
                Transform(input.positionOS, UNITY_ACCESS_INSTANCED_PROP(Props, _LiquidA), positionWS, normalWS);
                float4 positionCS = TransformWorldToHClip(positionWS - normalWS * 0.02);
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

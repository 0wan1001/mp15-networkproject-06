// 표면의 칠 텍스처를 고친다. 색은 rgb, 두께는 a에 쌓는다. PaintSurface가 쓴다.
Shader "Hidden/Paint/Stamp"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off
            Blend Off
            Conservative True // UV 조각의 가장자리 픽셀도 빠짐없이 칠해 이음새가 비지 않게 한다

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PaintShape.hlsl"

            #define OUTSIDE_WIDTH 0.05 // m. 외곽선 바깥으로 값이 줄어드는 폭. 가장자리를 부드럽게 그릴 때 쓴다
            #define MAX_STROKES 48 // PaintSurface.cs와 같아야 한다

            TEXTURE2D(_Previous);
            float4 _StampRect; // 이번에 칠이 닿는 네모 (픽셀. 왼쪽, 아래, 오른쪽, 위)
            float4x4 _SurfaceToWorld;
            int _StrokeCount;
            float4 _StrokeA[MAX_STROKES]; // 가운데, 반지름
            float4 _StrokeB[MAX_STROKES]; // 표면 방향, 길어지는 배율 (줄기면 0)
            float4 _StrokeC[MAX_STROKES]; // 앞 방향 또는 줄기 끝, 퍼진 정도
            float4 _StrokeD[MAX_STROKES]; // 외곽선 굴곡, 가지 길이, 가지 수, 씨앗
            float4 _StrokeColor[MAX_STROKES];

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = mul(_SurfaceToWorld, float4(input.positionOS, 1.0)).xyz;
                output.normalWS = mul((float3x3)_SurfaceToWorld, input.normalOS);
                output.positionCS = float4(input.uv * 2.0 - 1.0, 0.5, 1.0);
                #if UNITY_UV_STARTS_AT_TOP
                output.positionCS.y = -output.positionCS.y;
                #endif
                return output;
            }

            // 외곽선까지의 거리 (m). PaintStroke.cs의 GetDistance와 같다.
            float StrokeDistance(int i, float3 position, float3 surfaceNormal, out float dome)
            {
                float radius = _StrokeA[i].w;
                float3 normal = _StrokeB[i].xyz;
                float stretch = _StrokeB[i].w;
                float3 offset = position - _StrokeA[i].xyz;
                dome = 0.0;
                if (dot(surfaceNormal, normal) < -0.1) return -1.0;
                float height = dot(offset, normal);
                if (height > 0.02 && dot(offset, surfaceNormal) > 0.02) return -1.0; // 옆에 선 벽의 뒷면

                if (stretch <= 0.0)
                {
                    float3 segment = _StrokeC[i].xyz - _StrokeA[i].xyz;
                    float along = saturate(dot(offset, segment) / max(dot(segment, segment), 1e-6));
                    float fromLine = length(offset - segment * along);
                    return radius - fromLine;
                }

                if (height < -0.5 * radius) return -1.0;
                float3 forward = _StrokeC[i].xyz;
                float z = dot(offset, forward) / stretch;
                float x = dot(offset, cross(normal, forward)) * sqrt(stretch);
                float distance = sqrt(x * x + z * z + height * height) / radius;
                if (distance > 2.5) return -1.0;
                float angle = atan2(x, z);
                float outline = PaintOutline(angle, _StrokeC[i].w, _StrokeD[i].x, _StrokeD[i].y, _StrokeD[i].z, _StrokeD[i].w);
                float next = PaintOutline(angle + 0.02, _StrokeC[i].w, _StrokeD[i].x, _StrokeD[i].y, _StrokeD[i].z, _StrokeD[i].w);
                // 가지의 옆면처럼 외곽선이 가파른 곳은 실제 거리가 더 짧다. 둥근 가장자리 폭을 고르게 맞춘다.
                float steepness = (next - outline) / 0.02 / max(distance, 0.1);
                // 가운데 쪽까지 적용하면 방사형 홈이 파여서 가지가 있는 바깥쪽에만 쓴다.
                steepness *= smoothstep(0.7, 0.9, distance / max(_StrokeC[i].w, 0.01));
                dome = saturate(1.0 - distance * distance);
                return (outline - distance) * radius / sqrt(1.0 + steepness * steepness);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (any(input.positionCS.xy < _StampRect.xy) || any(input.positionCS.xy > _StampRect.zw)) discard;
                if (_StrokeCount == 0) return 0.0; // 처음 만들 때 표면이 있는 픽셀을 비운다
                half4 paint = LOAD_TEXTURE2D(_Previous, uint2(input.positionCS.xy));
                float3 normal = normalize(input.normalWS);

                for (int i = 0; i < _StrokeCount; i++)
                {
                    float dome;
                    float inside = StrokeDistance(i, input.positionWS, normal, dome);
                    // 안쪽은 평평하고 가장자리만 둥글다. 그래서 같은 색이 겹치면 사이의 경계가 사라진다.
                    float rim = min(0.14, _StrokeA[i].w * 0.6);
                    float flat = 1.0 - saturate(inside / rim);
                    float value = inside > 0.0
                        ? PAINT_EDGE + 0.4 * (1.0 - flat * flat) + 0.25 * dome * dome * (1.0 - flat)
                        : PAINT_EDGE * saturate(1.0 + inside / OUTSIDE_WIDTH);
                    if (value <= 0.0) continue;

                    half3 color = _StrokeColor[i].rgb;
                    bool isSame = distance(color, paint.rgb) < 0.02;
                    if (isSame) paint.a = max(paint.a, value);
                    // 다른 색 위에 칠하면 색을 섞지 않고 덮는다. 두께를 조금 남겨 경계에 바닥이 비치지 않게 한다.
                    else if (value >= PAINT_EDGE) paint = half4(color, max(value, min(paint.a, 0.5)));
                    else if (value > paint.a) paint = half4(color, value);
                }
                return paint;
            }
            ENDHLSL
        }
    }
}

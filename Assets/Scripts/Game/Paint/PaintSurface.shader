// 칠해진 자국을 원래 표면 위에 덧그린다. 원래 머티리얼은 바꾸지 않는다. PaintSurface가 쓴다.
Shader "Hidden/Paint/Surface"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PaintShape.hlsl"
            #include "PaintLit.hlsl"

            TEXTURE2D(_Paint);
            float4 _Paint_TexelSize;
            float _PaintOutlineWidth; // m

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 LoadPaint(int2 pixel)
            {
                return LOAD_TEXTURE2D(_Paint, clamp(pixel, 0, int2(_Paint_TexelSize.zw) - 1));
            }

            // UV 조각 바깥이라 표면이 없는 픽셀. PaintSurface가 흰색에 두께 0으로 표시해 둔다.
            bool IsOutside(half4 paint)
            {
                return paint.a <= 0.0 && paint.r > 0.9;
            }

            // 부드럽게 읽되 표면이 없는 픽셀은 뺀다. 그래서 UV 이음새에 선이 생기지 않는다.
            half4 SamplePaint(float2 uv)
            {
                float2 position = uv * _Paint_TexelSize.zw - 0.5;
                int2 corner = int2(floor(position));
                float2 f = position - corner;
                half4 sum = 0.0;
                float total = 0.0;
                for (int i = 0; i < 4; i++)
                {
                    int2 step = int2(i & 1, i >> 1);
                    half4 paint = LoadPaint(corner + step);
                    float weight = lerp(1.0 - f.x, f.x, step.x) * lerp(1.0 - f.y, f.y, step.y);
                    if (IsOutside(paint)) continue;
                    sum += paint * weight;
                    total += weight;
                }
                return total > 0.001 ? sum / total : 0.0;
            }

            // 옆이 완전히 비어 있으면 UV 조각이 끝난 곳이다. 가짜 경사가 생기지 않게 가운데 값을 쓴다.
            float SampleThickness(float2 uv, float center)
            {
                float value = SamplePaint(uv).a;
                return value > 0.0 ? value : center;
            }

            // x: 칠해진 정도, y: 같은 색으로 칠해진 정도 (0~1). 표면이 없는 곳은 같은 색으로 친다.
            float2 GetCover(float2 uv, half3 color)
            {
                float2 position = uv * _Paint_TexelSize.zw - 0.5;
                int2 corner = int2(floor(position));
                float2 f = position - corner;
                float2 cover = 0.0;
                for (int i = 0; i < 4; i++)
                {
                    int2 step = int2(i & 1, i >> 1);
                    half4 paint = LoadPaint(corner + step);
                    float weight = lerp(1.0 - f.x, f.x, step.x) * lerp(1.0 - f.y, f.y, step.y);
                    float isPainted = smoothstep(PAINT_EDGE - 0.1, PAINT_EDGE + 0.1, paint.a);
                    float isColor = 1.0 - smoothstep(0.02, 0.06, distance(paint.rgb, color));
                    cover += weight * (IsOutside(paint) ? 1.0 : isPainted * float2(1.0, isColor));
                }
                return cover;
            }

            // 흰 테두리 (0~1). 빈 곳에서는 테두리 두께만큼, 다른 색과는 양쪽에서 반씩 그린다.
            float GetBorder(float2 uv, half3 color, float2 metersPerUv)
            {
                if (_PaintOutlineWidth <= 0.0) return 0.0;
                float2 reach = _PaintOutlineWidth / max(metersPerUv, 1e-4);
                float painted = 1.0;
                float same = 1.0;
                float thin = 0.0;
                for (int i = 0; i < 4; i++)
                {
                    float2 direction;
                    sincos(i * PI / 4.0, direction.y, direction.x);
                    float ahead = GetCover(uv + direction * reach, color).x;
                    float behind = GetCover(uv - direction * reach, color).x;
                    painted = min(painted, min(ahead, behind));
                    thin = max(thin, 1.0 - max(ahead, behind));
                    float2 near = direction * reach * 0.45;
                    same = min(same, min(GetCover(uv + near, color).y, GetCover(uv - near, color).y));
                }
                // 양쪽이 다 비었으면 작은 방울이나 가는 줄기다. 색이 남게 얇은 테두리만 그린다.
                float outer = (1.0 - smoothstep(0.35, 0.65, painted)) * (1.0 - smoothstep(0.3, 0.7, thin));
                return max(outer, 1.0 - smoothstep(0.35, 0.65, same));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 paint = SamplePaint(input.uv);
                // clip 전에 구해야 미분값이 깨지지 않는다.
                float3 dpx = ddx(input.positionWS), dpy = ddy(input.positionWS);
                float2 duvx = ddx(input.uv), duvy = ddy(input.uv);
                float blur = max(fwidth(paint.a), 0.02);
                clip(paint.a - 0.02);

                float3 normal = normalize(input.normalWS);
                float2 texel = _Paint_TexelSize.xy * 1.5;
                float2 slope = float2(
                    SampleThickness(input.uv + float2(texel.x, 0), paint.a) - SampleThickness(input.uv - float2(texel.x, 0), paint.a),
                    SampleThickness(input.uv + float2(0, texel.y), paint.a) - SampleThickness(input.uv - float2(0, texel.y), paint.a)) / (2.0 * texel);
                float area = duvx.x * duvy.y - duvx.y * duvy.x;
                float3 tangent = (dpx * duvy.y - dpy * duvx.y) / (abs(area) > 1e-12 ? area : 1e-12);
                float3 bitangent = (dpy * duvx.x - dpx * duvy.x) / (abs(area) > 1e-12 ? area : 1e-12);
                float3 gradient = tangent / max(dot(tangent, tangent), 1e-6) * slope.x + bitangent / max(dot(bitangent, bitangent), 1e-6) * slope.y;
                gradient *= _PaintLook2.z * 2.0;

                gradient += PaintBumps(input.positionWS, 0.0) * _PaintLook.w;
                gradient -= normal * dot(gradient, normal);
                float3 bent = normalize(normal - gradient);

                float2 metersPerUv = float2(length(tangent), length(bitangent));
                float border = GetBorder(input.uv, paint.rgb, metersPerUv);
                half3 color = lerp(paint.rgb, half3(1, 1, 1), border);
                bent = normalize(lerp(bent, normal, border * 0.7)); // 테두리는 굴곡 그림자로 어두워지지 않게 한다
                half4 result = ShadePaint(color, input.positionWS, bent, input.positionCS, 0.0);
                // 가장자리 바로 바깥을 살짝 어둡게 해서 두께가 있어 보이게 한다.
                float cover = smoothstep(PAINT_EDGE - blur, PAINT_EDGE + blur, paint.a);
                float shade = smoothstep(0.0, PAINT_EDGE, paint.a) * 0.3;
                result.rgb *= cover;
                result.a = cover + (1.0 - cover) * shade;
                return result;
            }
            ENDHLSL
        }
    }
}

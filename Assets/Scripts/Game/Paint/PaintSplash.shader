// 부딪힌 순간 솟는 3D 물튀김. 눌린 덩어리, 퍼지는 막, 왕관을 한 메시로 만든다.
// 바닥 쪽 외곽선은 칠해지는 자국과 같은 식을 써서, 가라앉으면 자국과 이어진다. PaintInstancer가 한꺼번에 그린다.
Shader "Hidden/Paint/Splash"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma multi_compile_instancing
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "PaintShape.hlsl"

    UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SplashColor)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SplashA) // 반지름(m), 길어지는 배율, 퍼진 정도, 씨앗
        UNITY_DEFINE_INSTANCED_PROP(float4, _SplashB) // 왕관 높이(m), 벽 두께(배율), 가운데 덩어리 높이(m), 막 두께(m)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SplashC) // 외곽선 굴곡, 가지 길이, 가지 수, 들쭉날쭉함
        UNITY_DEFINE_INSTANCED_PROP(float4, _SplashD) // 앞쪽으로 쏠림, 지난 시간(초), 뒤로 넘어가는 속도(m/s), 넘어간 부분이 끊어진 정도
        UNITY_DEFINE_INSTANCED_PROP(float4, _SplashE) // 벽 끝 직선 둘 (바깥쪽 각도, 거리 m)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SplashF) // 벽 끝 직선 둘
    UNITY_INSTANCING_BUFFER_END(Props)

    struct Attributes
    {
        float2 uv : TEXCOORD0; // x: 한 바퀴(0~1), y: 가운데에서 왕관 바깥까지(0~1)
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float _PaintOutlineWidth; // m. PaintManager가 넣는다
    float _PaintGravity; // m/s²

    // 칠 외곽선에서 흰 테두리 두께만큼 안으로 들어온 외곽선 (반지름의 배율). 터지는 순간부터 테두리가 물튀김 둘레로 드러난다.
    float InnerOutline(float angle, float4 a, float4 c)
    {
        float outer = PaintOutline(angle, a.z, c.x, c.y, c.z, a.w);
        float metersPerUnit = a.x * length(float2(sin(angle) / sqrt(a.y), cos(angle) * a.y));
        float width = min(_PaintOutlineWidth / metersPerUnit, outer * 0.3);
        float inner = outer - width;
        for (int i = -2; i <= 2; i++)
        {
            float turn = i * 0.45 * width / outer;
            float nearby = PaintOutline(angle + turn, a.z, c.x, c.y, c.z, a.w);
            float side = nearby * sin(turn);
            inner = min(inner, nearby * cos(turn) - sqrt(max(width * width - side * side, 0.0)));
        }
        return max(inner, outer * 0.4);
    }

    // 벽 끝에서 바깥으로 나간 거리 (m). 0보다 작으면 벽 위다.
    float Beyond(float2 plane)
    {
        float4 e = UNITY_ACCESS_INSTANCED_PROP(Props, _SplashE);
        float4 f = UNITY_ACCESS_INSTANCED_PROP(Props, _SplashF);
        float4 angles = float4(e.xz, f.xz);
        float4 beyond = sin(angles) * plane.x + cos(angles) * plane.y - float4(e.yw, f.yw);
        return max(max(beyond.x, beyond.y), max(beyond.z, beyond.w));
    }

    // 벽 끝을 넘어간 부분은 뒤로 가면서 떨어진다. 끝에 가까울수록 벽에 붙잡혀 늦게 떨어져서 모서리에서 휜다.
    // PaintSplashes.cs의 BreakOverhang과 같은 식이다.
    float3 Overhang(float3 p, float radius, float4 d)
    {
        float free = smoothstep(0.0, 0.2 + 0.3 * radius, Beyond(p.xz));
        float fallTime = d.y * free;
        float3 down = TransformWorldToObjectDir(float3(0, -1, 0));
        p.y *= 1.0 - 0.6 * free;
        p.y -= d.z * fallTime;
        return p + down * (0.5 * _PaintGravity * fallTime * fallTime);
    }

    // 넘어간 막에 구멍이 나고 커져서 끊어진다.
    void ClipBroken(float4 sheet)
    {
        float2 q = sheet.xy * 5.0;
        float holes = 0.5 + 0.25 * sin(q.x + 1.7 * sin(q.y * 0.8)) + 0.25 * sin(q.y * 1.3 + 1.9 * sin(q.x * 0.7 + 2.0));
        clip(holes - sheet.z * 1.05 + 0.001);
    }

    // 표면에서 y만큼 떠 있는 점. +z가 날아가던 방향이다.
    float3 SplashPoint(float turn, float s, float4 a, float4 b, float4 c, float4 d, out float2 spot)
    {
        float angle = turn * TWO_PI;
        float finger = PaintFinger(angle, c.z, a.w);
        float outer = InnerOutline(angle, a, c);
        float wall = min(b.y, outer * 0.3);
        float middle = outer - wall;
        float fromCenter, y;

        if (s < 0.45)
        {
            fromCenter = s / 0.45 * (middle - wall);
            float bulge = fromCenter / 0.4;
            y = b.w + b.z * exp(-bulge * bulge);
        }
        else
        {
            float around = (s - 0.45) / 0.55; // 안쪽 밑 → 꼭대기 → 바깥쪽 밑
            float rise = saturate(sin(PI * around));
            float uneven = 0.5 + 0.2 * sin(angle * 2.0 + PaintPhase(a.w, 157.3)) + 0.15 * sin(angle * 5.0 + PaintPhase(a.w, 191.7));
            float height = b.x * lerp(0.8, uneven + 1.3 * finger, saturate(c.w)) * (1.0 + d.x * cos(angle));
            y = b.w * (1.0 - around) + height * pow(rise, 0.75);
            // 위로 갈수록 얇아지다가, 가지 끝에는 둥근 방울이 맺힌다.
            float thickness = wall * (1.0 - 0.72 * rise + 0.9 * finger * pow(rise, 6.0));
            fromCenter = middle + (around * 2.0 - 1.0) * thickness + 0.35 * height / a.x * rise * rise;
        }

        float2 plane = float2(sin(angle), cos(angle)) * fromCenter * a.x;
        spot = float2(plane.x / sqrt(a.y), plane.y * a.y);
        return Overhang(float3(spot.x, y, spot.y), a.x, d);
    }

    // sheet: 펼쳤을 때의 자리(m), 끊어진 정도, 벽 끝에서 나간 거리(m)
    void Transform(float2 uv, out float3 positionWS, out float3 normalWS, out float4 sheet)
    {
        float4 a = UNITY_ACCESS_INSTANCED_PROP(Props, _SplashA);
        float4 b = UNITY_ACCESS_INSTANCED_PROP(Props, _SplashB);
        float4 c = UNITY_ACCESS_INSTANCED_PROP(Props, _SplashC);
        float4 d = UNITY_ACCESS_INSTANCED_PROP(Props, _SplashD);
        float s = max(uv.y, 0.01);
        float2 spot, unused;
        float3 p = SplashPoint(uv.x, uv.y, a, b, c, d, spot);
        float beyond = Beyond(spot);
        sheet = float4(spot, d.w * saturate(beyond / 0.08), beyond);
        float3 along = SplashPoint(uv.x, min(s + 0.012, 1.0), a, b, c, d, unused) - SplashPoint(uv.x, s - 0.012, a, b, c, d, unused);
        float3 across = SplashPoint(uv.x + 0.004, s, a, b, c, d, unused) - SplashPoint(uv.x - 0.004, s, a, b, c, d, unused);
        float3 normal = cross(along, across);
        positionWS = TransformObjectToWorld(p);
        normalWS = TransformObjectToWorldDir(normal, false);
        normalWS /= max(length(normalWS), 1e-9);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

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
                float4 sheet : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                Transform(input.uv, output.positionWS, output.normalWS, output.sheet);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = UNITY_ACCESS_INSTANCED_PROP(Props, _SplashColor).rgb;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipBroken(input.sheet);
                float3 normal = normalize(input.normalWS);
                // 넘어간 막은 뒷면도 보인다.
                if (input.sheet.w > 0.0 && dot(normal, GetWorldSpaceViewDir(input.positionWS)) < 0.0) normal = -normal;
                normal += PaintBumps(input.positionWS, _Time.y * 4.0 * _PaintLook2.y) * _PaintLook.w;
                return ShadePaint(input.color, input.positionWS, normalize(normal), input.positionCS, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 sheet : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 positionWS, normalWS;
                Transform(input.uv, positionWS, normalWS, output.sheet);
                float4 positionCS = TransformWorldToHClip(positionWS - normalWS * 0.02);
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipBroken(input.sheet);
                return 0;
            }
            ENDHLSL
        }
    }
}

// 날아가는 페인트, 물튀김, 칠해진 자국이 같이 쓰는 젖은 재질. 값은 PaintManager가 넣는다.
#ifndef PAINT_LIT_INCLUDED
#define PAINT_LIT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _PaintLook; // 매끈함, 하이라이트, 가장자리 밝기, 굴곡
float4 _PaintLook2; // 굴곡 촘촘함, 움직임, 두께(m), 젖은 정도

// 굴곡의 기울기. 여러 방향의 물결을 겹쳐 반복돼 보이지 않게 한다.
float3 PaintBumps(float3 position, float time)
{
    float3 p = position * _PaintLook2.x;
    float3 slope = 0.0;
    slope += float3(1.0, 0.3, 0.2) * cos(dot(p, float3(1.0, 0.3, 0.2)) * 2.1 + 1.7 * sin(p.z * 1.3) + time);
    slope += float3(-0.4, 0.2, 1.0) * cos(dot(p, float3(-0.4, 0.2, 1.0)) * 2.9 + 1.4 * sin(p.x * 1.7 + p.y) - time * 1.3);
    slope += float3(0.3, 1.0, -0.5) * cos(dot(p, float3(0.3, 1.0, -0.5)) * 2.5 + 1.5 * sin(p.x * 1.1 - p.z * 0.7) + time * 0.8);
    return slope * 0.4;
}

half4 ShadePaint(half3 color, float3 positionWS, float3 normalWS, float4 positionCS, float wetness)
{
    float3 view = GetWorldSpaceNormalizeViewDir(positionWS);

    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.positionCS = positionCS;
    inputData.normalWS = normalWS;
    inputData.viewDirectionWS = view;
    inputData.shadowCoord = TransformWorldToShadowCoord(positionWS);
    inputData.bakedGI = SampleSH(normalWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    inputData.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = color;
    surface.specular = 0.0;
    surface.smoothness = saturate(_PaintLook.x + wetness * _PaintLook2.w * (0.97 - _PaintLook.x));
    surface.occlusion = 1.0;
    surface.alpha = 1.0;
    half3 lit = UniversalFragmentPBR(inputData, surface).rgb;

    // 크고 또렷한 하이라이트. 멀리서 내려다봐도 젖어 보이게 한다.
    Light light = GetMainLight(inputData.shadowCoord);
    float highlight = pow(saturate(dot(normalWS, normalize(light.direction + view))), 90.0);
    lit += light.color * light.shadowAttenuation * smoothstep(0.25, 0.75, highlight) * _PaintLook.y * (0.35 + 0.35 * wetness);

    // 해를 등지고 있어도 젖어 보이도록, 카메라 맞은편 위쪽에 가상의 조명을 둔다. 굴곡과 가장자리에서만 반짝인다.
    float3 skyLight = normalize(reflect(-view, float3(0, 1, 0)) + float3(0.28, 0.1, 0.0));
    float glint = pow(saturate(dot(normalWS, normalize(skyLight + view))), 160.0);
    lit += (light.color * light.shadowAttenuation * 0.6 + inputData.bakedGI * 0.4) * smoothstep(0.35, 0.85, glint) * _PaintLook.y * 0.45;

    float fresnel = pow(1.0 - saturate(dot(normalWS, view)), 4.0);
    lit += (color * 0.6 + 0.25) * fresnel * _PaintLook.z;
    return half4(lit, 1.0);
}

#endif

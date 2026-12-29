// 얼룩 외곽선. 칠(PaintStamp)과 3D 물튀김(PaintSplash)이 같이 써서 둘의 모양이 맞는다.
// PaintStroke.cs의 GetOutline과 같아야 화면과 판정이 맞는다.
#ifndef PAINT_SHAPE_INCLUDED
#define PAINT_SHAPE_INCLUDED

#define PAINT_EDGE 0.35 // 두께 값이 이보다 크면 칠해진 곳이다

float PaintPhase(float seed, float scale) { return frac(seed * scale) * TWO_PI; }

// 가지가 뻗는 곳일수록 1에 가깝다
float PaintFinger(float angle, float count, float seed)
{
    float lobe = 0.5 + 0.5 * cos(count * angle + PaintPhase(seed, 71.1) + 1.3 * sin(2.0 * angle + PaintPhase(seed, 97.3)));
    lobe = smoothstep(0.3, 1.0, lobe); // 끝이 뾰족하지 않고 둥글게 뭉친다
    return max(lobe * (0.45 + 0.55 * sin(3.0 * angle + PaintPhase(seed, 113.9))), 0.0);
}

// 각도에 따른 외곽선 (반지름의 배율)
float PaintOutline(float angle, float growth, float edgeNoise, float fingerLength, float count, float seed)
{
    float noise = 0.17 * sin(2.0 * angle + PaintPhase(seed, 13.7)) + 0.13 * sin(3.0 * angle + PaintPhase(seed, 29.3))
        + 0.08 * sin(5.0 * angle + PaintPhase(seed, 47.9));
    return growth * (0.86 + edgeNoise * noise + fingerLength * growth * PaintFinger(angle, count, seed));
}

#endif

using System;
using UnityEngine;

/// <summary>
/// 페인트의 발사, 비행, 튀김, 흘러내림, 재질, 성능 값을 모두 담는 데이터 에셋. 플레이 중에 바꾸면 바로 반영된다.
/// 텍스처 해상도와 최대 개수만 다시 플레이해야 반영된다.
/// </summary>
[CreateAssetMenu(fileName = "PaintSettings", menuName = "Game/Paint Settings")]
public class PaintSettings : ScriptableObject
{
    [SerializeField] private ShootingSettings _shooting = new();
    [SerializeField] private ProjectileSettings _projectile = new();
    [SerializeField] private SplashSettings _splash = new();
    [SerializeField] private DropletSettings _droplet = new();
    [SerializeField] private DripSettings _drip = new();
    [SerializeField] private MaterialSettings _material = new();
    [SerializeField] private OptimizationSettings _optimization = new();

    [Tooltip("고를 수 있는 페인트 색. Docs/Design/13-화면-스케치.md의 10색")]
    [SerializeField] private Color[] _colors =
    {
        new Color32(0xF0, 0x37, 0x2E, 0xFF), new Color32(0xFF, 0x8A, 0x1F, 0xFF), new Color32(0xFF, 0xD2, 0x1F, 0xFF),
        new Color32(0xA4, 0xE0, 0x2E, 0xFF), new Color32(0x12, 0x90, 0x4A, 0xFF), new Color32(0x35, 0xC4, 0xF0, 0xFF),
        new Color32(0x24, 0x56, 0xE6, 0xFF), new Color32(0x8A, 0x3F, 0xE0, 0xFF), new Color32(0xFF, 0x7D, 0xBD, 0xFF),
        new Color32(0x34, 0x34, 0x4A, 0xFF),
    };

    public ShootingSettings Shooting => _shooting;
    public ProjectileSettings Projectile => _projectile;
    public SplashSettings Splash => _splash;
    public DropletSettings Droplet => _droplet;
    public DripSettings Drip => _drip;
    public MaterialSettings Material => _material;
    public OptimizationSettings Optimization => _optimization;

    /// <summary>고를 수 있는 페인트 색</summary>
    public Color[] Colors => _colors;

    /// <summary>발사 값</summary>
    [Serializable]
    public class ShootingSettings
    {
        [Tooltip("발사 간격 (초, 0.03~2). 누르고 있으면 이 간격으로 나간다")]
        [Range(0.03f, 2f)] public float FireInterval = 0.14f;
        [Tooltip("날아가는 속도 (m/s, 3~60)")]
        [Range(3f, 60f)] public float Speed = 22f;
        [Tooltip("날아가는 덩어리의 반지름 (m, 0.05~1). 칠하는 크기도 같이 커진다")]
        [Range(0.05f, 1f)] public float Size = 0.26f;
        [Tooltip("날아가는 최대 시간 (초, 0.5~10)")]
        [Range(0.5f, 10f)] public float Lifetime = 4f;
        [Tooltip("날아가는 최대 거리 (m, 1~100). 넘으면 힘을 잃고 바로 아래로 떨어진다")]
        [Range(1f, 100f)] public float MaxDistance = 35f;
        [Tooltip("떨어지는 가속도 (m/s², 0~50)")]
        [Range(0f, 50f)] public float Gravity = 16f;
        [Tooltip("탄퍼짐 (도, 0~20)")]
        [Range(0f, 20f)] public float SpreadAngle = 1.2f;
    }

    /// <summary>날아가는 덩어리 모양</summary>
    [Serializable]
    public class ProjectileSettings
    {
        [Tooltip("속도에 따라 길어지는 정도 (0~3)")]
        [Range(0f, 3f)] public float Stretch = 0.9f;
        [Tooltip("부딪힌 순간 납작하게 눌리는 덩어리의 높이 (덩어리 크기의 배율, 0~3)")]
        [Range(0f, 3f)] public float Squash = 1.3f;
        [Tooltip("겉모양이 울퉁불퉁한 정도 (0~0.5)")]
        [Range(0f, 0.5f)] public float Deformation = 0.12f;
        [Tooltip("발사 직후 출렁이는 정도 (0~0.6)")]
        [Range(0f, 0.6f)] public float WobbleStrength = 0.22f;
        [Tooltip("출렁이는 빠르기 (0~60)")]
        [Range(0f, 60f)] public float WobbleSpeed = 24f;
        [Tooltip("뒤로 끌리는 꼬리 길이 (0~4)")]
        [Range(0f, 4f)] public float TailLength = 1.5f;
        [Tooltip("날면서 떨어뜨리는 방울 (개/초, 0~100)")]
        [Range(0f, 100f)] public float TrailDrops = 22f;
        [Tooltip("쏠 때 총구에서 튀는 방울 (개, 0~20)")]
        [Range(0, 20)] public int MuzzleDrops = 5;
    }

    /// <summary>부딪혀 터지는 모양</summary>
    [Serializable]
    public class SplashSettings
    {
        [Tooltip("칠하는 반지름 (덩어리 반지름의 배율, 1~12)")]
        [Range(1f, 12f)] public float Radius = 4.2f;
        [Tooltip("이 속도로 부딪히면 보통 크기로 터진다 (m/s, 1~60)")]
        [Range(1f, 60f)] public float ReferenceSpeed = 20f;
        [Tooltip("속도가 크기와 높이에 주는 영향 (0~1). 0이면 속도와 상관없다")]
        [Range(0f, 1f)] public float Force = 0.55f;
        [Tooltip("비스듬히 부딪혔을 때 길어지는 정도 (0~2)")]
        [Range(0f, 2f)] public float ObliqueStretch = 0.7f;
        [Tooltip("솟았다 가라앉아 멈출 때까지 (초, 0.1~3)")]
        [Range(0.1f, 3f)] public float Duration = 0.65f;
        [Tooltip("퍼지는 빠르기 (0.3~4). 클수록 빨리 다 퍼진다")]
        [Range(0.3f, 4f)] public float SpreadSpeed = 1f;
        [Tooltip("시간(0~1)에 따라 퍼진 크기(0~1). 끝은 반드시 1이어야 한다")]
        public AnimationCurve SpreadCurve = new(new Keyframe(0f, 0.2f, 6f, 6f), new Keyframe(0.12f, 0.68f, 2.6f, 2.6f),
            new Keyframe(0.35f, 0.92f, 0.5f, 0.5f), new Keyframe(1f, 1f, 0f, 0f));

        [Header("왕관")]
        [Tooltip("왕관 높이 (칠하는 반지름의 배율, 0~2)")]
        [Range(0f, 2f)] public float CrownHeight = 0.62f;
        [Tooltip("왕관 벽 두께 (칠하는 반지름의 배율, 0.02~0.4)")]
        [Range(0.02f, 0.4f)] public float CrownWidth = 0.1f;
        [Tooltip("솟는 가지 수 (개, 3~20). 터질 때마다 조금씩 달라진다")]
        [Range(3, 20)] public int SpikeCount = 9;
        [Tooltip("가지 높이가 들쭉날쭉한 정도 (0~2)")]
        [Range(0f, 2f)] public float CrownIrregularity = 1f;
        [Tooltip("벽에서 왕관 높이 (바닥의 배율, 0~1)")]
        [Range(0f, 1f)] public float WallCrown = 0.45f;
        [Tooltip("시간(0~1)에 따른 왕관 높이(0~1)")]
        public AnimationCurve CrownCurve = new(new Keyframe(0f, 0f, 10f, 10f), new Keyframe(0.16f, 1f, 0f, 0f),
            new Keyframe(0.44f, 0.16f, -1.6f, -1.6f), new Keyframe(0.62f, 0f, 0f, 0f), new Keyframe(1f, 0f, 0f, 0f));

        [Header("외곽선")]
        [Tooltip("외곽선이 울퉁불퉁한 정도 (0~1)")]
        [Range(0f, 1f)] public float EdgeNoise = 0.5f;
        [Tooltip("외곽선에서 뻗는 가지 길이 (반지름의 배율, 0~1)")]
        [Range(0f, 1f)] public float FingerLength = 0.42f;

        [Header("벽 끝을 넘어간 부분")]
        [Tooltip("뒤로 넘어가는 빠르기 (벽에 부딪힌 속도의 배율, 0~0.5)")]
        [Range(0f, 0.5f)] public float OverhangSpeed = 0.12f;
        [Tooltip("넘어간 페인트가 끊어져 떨어지는 덩어리 (얼룩 전체가 넘어갔을 때의 개수, 0~100). 떨어진 자리를 칠한다")]
        [Range(0, 100)] public int OverhangDrops = 50;
    }

    /// <summary>작은 방울</summary>
    [Serializable]
    public class DropletSettings
    {
        [Tooltip("작은 물방울 켜기. 끄면 큰 덩어리만 날아가고 터진다. 벽에서 흘러내리는 줄기는 항상 나온다")]
        public bool IsEnabled = true;
        [Tooltip("보통 속도로 부딪힐 때 튀는 방울 (개, 0~60)")]
        [Range(0, 60)] public int Count = 16;
        [Tooltip("가장 작은 방울 (덩어리 반지름의 배율, 0.02~1)")]
        [Range(0.02f, 1f)] public float MinSize = 0.1f;
        [Tooltip("가장 큰 방울 (덩어리 반지름의 배율, 0.02~1)")]
        [Range(0.02f, 1f)] public float MaxSize = 0.36f;
        [Tooltip("가장 느린 방울 (m/s, 0~20)")]
        [Range(0f, 20f)] public float MinSpeed = 2.2f;
        [Tooltip("가장 빠른 방울 (m/s, 0~20)")]
        [Range(0f, 20f)] public float MaxSpeed = 6.5f;
        [Tooltip("방울 중력 배율 (0~3)")]
        [Range(0f, 3f)] public float GravityMultiplier = 1f;
        [Tooltip("방울이 사라질 때까지 (초, 0.1~5)")]
        [Range(0.1f, 5f)] public float Lifetime = 1.6f;
        [Tooltip("떨어진 자리에 칠하는 크기 (방울 반지름의 배율, 0.5~6)")]
        [Range(0.5f, 6f)] public float PaintRadius = 2.4f;
        [Tooltip("자국을 남기는 큰 방울의 비율 (0~1). 나머지는 눈에만 보인다")]
        [Range(0f, 1f)] public float PaintChance = 0.4f;
    }

    /// <summary>벽에서 흘러내리기</summary>
    [Serializable]
    public class DripSettings
    {
        [Tooltip("한 번 터질 때 흐르는 줄기 (개, 0~12)")]
        [Range(0, 12)] public int Count = 5;
        [Tooltip("줄기 길이 (m, 0~6). 줄기마다 0.2~1.3배로 달라진다")]
        [Range(0f, 6f)] public float Length = 1.8f;
        [Tooltip("줄기 반지름 (m, 0.01~0.3)")]
        [Range(0.01f, 0.3f)] public float Width = 0.065f;
        [Tooltip("흐르기 시작하는 속도 (m/s, 0.05~5)")]
        [Range(0.05f, 5f)] public float Speed = 1.25f;
        [Tooltip("흐르기 전에 모이는 시간 (초, 0~2)")]
        [Range(0f, 2f)] public float Delay = 0.3f;
        [Tooltip("흐르는 최대 시간 (초, 0.5~10)")]
        [Range(0.5f, 10f)] public float Duration = 3.2f;
        [Tooltip("걸쭉한 정도 (0~4). 클수록 빨리 느려진다")]
        [Range(0f, 4f)] public float Viscosity = 0.65f;
        [Tooltip("기울기가 흐르는 속도에 주는 영향 (0~1). 1이면 완만한 곳에서 거의 안 흐른다")]
        [Range(0f, 1f)] public float GravityInfluence = 1f;
        [Tooltip("줄기 끝에서 방울이 떨어질 확률 (0~1)")]
        [Range(0f, 1f)] public float DetachChance = 0.3f;
    }

    /// <summary>젖은 재질</summary>
    [Serializable]
    public class MaterialSettings
    {
        [Tooltip("매끈한 정도 (0~1)")]
        [Range(0f, 1f)] public float Smoothness = 0.86f;
        [Tooltip("하이라이트 세기 (0~3)")]
        [Range(0f, 3f)] public float Specular = 1f;
        [Tooltip("갓 칠했을 때 더 반짝이는 정도 (0~1)")]
        [Range(0f, 1f)] public float Wetness = 0.7f;
        [Tooltip("자국의 두께 (m, 0~0.3)")]
        [Range(0f, 0.3f)] public float Thickness = 0.1f;
        [Tooltip("흰 테두리 두께 (m, 0~0.3). 빈 곳이나 다른 색과 맞닿은 가장자리에만 나온다. 0이면 없다")]
        [Range(0f, 0.3f)] public float OutlineWidth = 0.06f;
        [Tooltip("가장자리가 밝아지는 정도 (0~2)")]
        [Range(0f, 2f)] public float EdgeHighlight = 0.5f;
        [Tooltip("표면 굴곡 (0~1)")]
        [Range(0f, 1f)] public float NormalStrength = 0.3f;
        [Tooltip("굴곡의 촘촘함 (0.2~10)")]
        [Range(0.2f, 10f)] public float NoiseScale = 1.8f;
        [Tooltip("갓 칠한 표면이 움직이는 정도 (0~3)")]
        [Range(0f, 3f)] public float SurfaceMovement = 1f;
    }

    /// <summary>성능 제한</summary>
    [Serializable]
    public class OptimizationSettings
    {
        [Tooltip("동시에 날아가는 덩어리 (개, 8~256)")]
        [Range(8, 256)] public int MaxProjectiles = 64;
        [Tooltip("동시에 보이는 물튀김 (개, 8~128). 넘으면 칠하기만 한다")]
        [Range(8, 128)] public int MaxSplashes = 48;
        [Tooltip("동시에 보이는 방울 (개, 32~2000)")]
        [Range(32, 2000)] public int MaxDroplets = 600;
        [Tooltip("동시에 흐르는 줄기 (개, 16~512)")]
        [Range(16, 512)] public int MaxDrips = 200;
        [Tooltip("칠 텍스처 촘촘함 (픽셀/m, 8~128)")]
        [Range(8f, 128f)] public float TexelsPerMeter = 40f;
        [Tooltip("표면 하나의 최대 텍스처 크기 (픽셀, 256~4096)")]
        [Range(256, 4096)] public int MaxTextureSize = 2048;
        [Tooltip("효과 품질 (0~1). 방울 수에 곱한다. 칠하는 자국은 줄지 않는다")]
        [Range(0f, 1f)] public float EffectQuality = 1f;
        [Tooltip("이 거리보다 멀면 물튀김과 눈에만 보이는 방울을 만들지 않는다 (m, 10~200)")]
        [Range(10f, 200f)] public float EffectDistance = 80f;
    }
}

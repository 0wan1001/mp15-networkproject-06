using UnityEngine;

/// <summary>
/// 고를 수 있는 페인트 색을 담는 데이터 에셋. RoomSlots가 읽는다.
/// 색은 Docs/Design/13-화면-스케치.md 6번을 따른다.
/// </summary>
[CreateAssetMenu(fileName = "PaintColors", menuName = "Game/Paint Color Data")]
public class PaintColorData : ScriptableObject
{
    [Tooltip("페인트 색. 순서가 색 번호(0부터)이고, 처음 들어온 사람은 남은 색 중 앞의 것을 받는다")]
    [SerializeField] private Color32[] _colors =
    {
        new(0xF0, 0x37, 0x2E, 0xFF), // 빨강
        new(0xFF, 0x8A, 0x1F, 0xFF), // 주황
        new(0xFF, 0xD2, 0x1F, 0xFF), // 노랑
        new(0xA4, 0xE0, 0x2E, 0xFF), // 연두
        new(0x12, 0x90, 0x4A, 0xFF), // 초록
        new(0x35, 0xC4, 0xF0, 0xFF), // 하늘
        new(0x24, 0x56, 0xE6, 0xFF), // 파랑
        new(0x8A, 0x3F, 0xE0, 0xFF), // 보라
        new(0xFF, 0x7D, 0xBD, 0xFF), // 분홍
        new(0x34, 0x34, 0x4A, 0xFF), // 먹색
    };

    /// <summary>고를 수 있는 색의 수 (개)</summary>
    public int Count => _colors.Length;

    /// <summary>색 번호(0부터)로 색을 찾는다.</summary>
    public Color32 GetColor(int colorIndex) => _colors[colorIndex];
}

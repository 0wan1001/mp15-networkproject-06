using UnityEngine;
using UnityEngine.UI;

/// <summary>시간 옆의 한 사람 칸. 얼굴, 닉네임, 퍼센트. MatchScoreUI가 채운다.</summary>
public class PlayerScoreUI : MonoBehaviour
{
    [Tooltip("칸 바탕")]
    [SerializeField] private Image _background;

    [Tooltip("다른 사람 칸 그림")]
    [SerializeField] private Sprite _normalSprite;

    [Tooltip("내 칸 그림 (노란 테두리)")]
    [SerializeField] private Sprite _mineSprite;

    [Tooltip("칸 바탕 위의 흰색 그림. 페인트 색을 입힌다")]
    [SerializeField] private Image _fill;

    [Tooltip("얼굴")]
    [SerializeField] private Image _face;

    [Tooltip("얼굴 그림. 순서가 CharacterType과 같다 (블레이즈, 닥터 스플래시, 헥스, 글리치)")]
    [SerializeField] private Sprite[] _faceSprites;

    [Tooltip("닉네임 글자")]
    [SerializeField] private Text _nameText;

    [Tooltip("퍼센트 글자")]
    [SerializeField] private Text _percentText;

    [Tooltip("1등 왕관. 개인전에서만 켠다")]
    [SerializeField] private GameObject _crown;

    private int _shownPercent = -1; // %. 처음에 0도 쓰게 -1로 둔다

    /// <summary>사람 정보를 채우고 켠다.</summary>
    public void Show(RoomSlot slot, Color color, bool isMine)
    {
        _background.sprite = isMine ? _mineSprite : _normalSprite;
        _fill.color = color;
        // 캐릭터를 안 골랐으면 게임에서 블레이즈로 나온다.
        _face.sprite = _faceSprites[Mathf.Max((int)slot.Character - 1, 0)];
        _nameText.text = slot.Nickname.ToString();
        gameObject.SetActive(true);
    }

    /// <summary>퍼센트를 바꾼다. 같은 값이면 아무것도 안 한다.</summary>
    public void SetPercent(int percent)
    {
        if (percent == _shownPercent) return;

        _shownPercent = percent;
        _percentText.text = $"{percent}%";
    }

    /// <summary>1등 왕관을 켜거나 끈다.</summary>
    public void SetLeader(bool isLeader) => _crown.SetActive(isLeader);
}

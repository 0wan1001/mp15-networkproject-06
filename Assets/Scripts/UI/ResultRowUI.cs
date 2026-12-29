using UnityEngine;
using UnityEngine.UI;

/// <summary>결과창의 한 사람 줄. 개인전과 팀전이 같이 쓴다. ResultUI가 채운다.</summary>
public class ResultRowUI : MonoBehaviour
{
    [Header("바탕")]
    [Tooltip("줄 바탕")]
    [SerializeField] private Image _background;
    [Tooltip("다른 사람 줄 그림")]
    [SerializeField] private Sprite _normalBackground;
    [Tooltip("내 줄 그림")]
    [SerializeField] private Sprite _mineBackground;

    [Header("얼굴")]
    [Tooltip("얼굴 뒤 배경. 페인트 색을 입힌다")]
    [SerializeField] private Image _portraitBack;
    [Tooltip("얼굴 테두리")]
    [SerializeField] private Image _portraitFrame;
    [Tooltip("다른 사람 얼굴 테두리 그림")]
    [SerializeField] private Sprite _normalFrame;
    [Tooltip("내 얼굴 테두리 그림")]
    [SerializeField] private Sprite _mineFrame;

    [Header("내용")]
    [Tooltip("닉네임 글자")]
    [SerializeField] private Text _nameText;
    [Tooltip("막대. 개인전은 퍼센트, 팀전은 기여도")]
    [SerializeField] private Image _bar;
    [Tooltip("큰 숫자. 개인전은 퍼센트, 팀전은 스코어")]
    [SerializeField] private Text _mainText;
    [Tooltip("작은 숫자. 개인전은 스코어, 팀전은 기여도")]
    [SerializeField] private Text _subText;

    /// <summary>받은 결과로 줄을 채우고 켠다.</summary>
    public void Show(ResultRow row, bool isMine, bool isTeam)
    {
        _background.sprite = isMine ? _mineBackground : _normalBackground;
        _portraitFrame.sprite = isMine ? _mineFrame : _normalFrame;
        _portraitBack.color = row.Color;
        _bar.color = row.Color;
        _nameText.text = isMine ? $"{row.Nickname} (나)" : row.Nickname.ToString();

        _bar.fillAmount = (isTeam ? row.Contribution : row.Percent) / 100f;
        _mainText.text = isTeam ? $"{row.Score:N0}" : $"{row.Percent}%";
        _subText.text = isTeam ? $"기여도 {row.Contribution}%" : $"{row.Score:N0}";
        gameObject.SetActive(true);
    }
}

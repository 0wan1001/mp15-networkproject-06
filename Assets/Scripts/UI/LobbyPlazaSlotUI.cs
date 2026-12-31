using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>광장에 서 있는 다른 유저 한 명. 캐릭터 그림과 머리 위 이름표를 보여 주고, 누르면 알린다. LobbyPlazaUI가 채운다.</summary>
public class LobbyPlazaSlotUI : MonoBehaviour
{
    [Tooltip("누르는 영역. 캐릭터와 이름표를 덮는다")]
    [SerializeField] private Button _button;
    [Tooltip("캐릭터 그림. 광장 무대를 찍은 그림에서 자기 칸만 잘라 보여 준다")]
    [SerializeField] private RawImage _modelImage;
    [Tooltip("머리 위 닉네임 글자")]
    [SerializeField] private Text _nicknameText;

    /// <summary>눌렀을 때</summary>
    public event Action OnClicked;

    private void Awake() => _button.onClick.AddListener(() => OnClicked?.Invoke());

    /// <summary>그림에서 자를 칸을 정한다. 만든 뒤 한 번만 부른다.</summary>
    public void SetCell(Rect cell) => _modelImage.uvRect = cell;

    /// <summary>닉네임을 바꾸고 보여 준다.</summary>
    public void Show(string nickname)
    {
        _nicknameText.text = nickname;
        gameObject.SetActive(true);
    }

    /// <summary>자리를 비운다.</summary>
    public void Hide() => gameObject.SetActive(false);
}

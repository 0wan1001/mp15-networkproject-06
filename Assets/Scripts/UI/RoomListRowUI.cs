using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>방 리스트의 한 줄. 누르면 그 방으로 들어간다. JoinRoomPopup이 만들고 채운다.</summary>
public class RoomListRowUI : MonoBehaviour
{
    [Tooltip("줄 전체 버튼. 게임 중인 방은 잠근다")]
    [SerializeField] private Button _button;

    [Header("내용")]
    [Tooltip("맵 이름 글자")]
    [SerializeField] private Text _mapText;
    [Tooltip("방 제목 글자")]
    [SerializeField] private Text _titleText;
    [Tooltip("개인전, 팀전 글자")]
    [SerializeField] private Text _modeText;
    [Tooltip("아이템전, 노템전 글자")]
    [SerializeField] private Text _itemText;
    [Tooltip("인원 글자 (지금 / 최대)")]
    [SerializeField] private Text _playerCountText;

    [Header("상태")]
    [Tooltip("상태 태그 그림")]
    [SerializeField] private Image _statusTag;
    [Tooltip("상태 글자")]
    [SerializeField] private Text _statusText;
    [Tooltip("대기 중 태그")]
    [SerializeField] private Sprite _waitingTag;
    [Tooltip("게임 중 태그")]
    [SerializeField] private Sprite _inGameTag;

    /// <summary>방 정보로 줄을 채운다. 누르면 onSelected에 방 Id를 넘긴다. 만든 뒤 한 번만 부른다.</summary>
    public void Show(RoomInfo room, Action<string> onSelected)
    {
        _mapText.text = RoomSettings.GetMapName(room.Settings.MapNumber);
        _titleText.text = room.Settings.Title;
        _modeText.text = room.Settings.Mode == RoomMode.Solo ? "개인전" : "팀전";
        _itemText.text = room.Settings.HasItems ? "아이템전" : "노템전";
        _playerCountText.text = $"{room.PlayerCount}/{room.MaxPlayers}";

        _statusTag.sprite = room.IsInGame ? _inGameTag : _waitingTag;
        _statusText.text = room.IsInGame ? "게임 중" : "대기 중";
        _button.interactable = !room.IsInGame;
        _button.onClick.AddListener(() => onSelected(room.Id));
    }
}

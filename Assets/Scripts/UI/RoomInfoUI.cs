using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실 위쪽에 방 제목, 맵, 모드, 아이템 여부를 보여 준다. 방장이 설정을 바꾸면 모두의 화면이 바뀐다.</summary>
public class RoomInfoUI : MonoBehaviour
{
    [Tooltip("방 제목 글자")]
    [SerializeField] private Text _titleText;

    [Tooltip("맵 이름 글자")]
    [SerializeField] private Text _mapText;

    [Tooltip("개인전 / 팀전 글자")]
    [SerializeField] private Text _modeText;

    [Tooltip("아이템전 / 노템전 글자")]
    [SerializeField] private Text _itemText;

    private void OnEnable()
    {
        RoomService.OnRoomChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => RoomService.OnRoomChanged -= Refresh;

    private void Refresh()
    {
        // 참가자는 대기실이 열린 뒤에 방 정보가 올 수 있다. 오면 OnRoomChanged로 다시 불린다.
        if (!RoomService.IsInRoom)
        {
            _titleText.text = _mapText.text = _modeText.text = _itemText.text = string.Empty;
            return;
        }

        RoomSettings settings = RoomService.Settings;
        _titleText.text = settings.Title;
        _mapText.text = RoomSettings.GetMapName(settings.MapNumber);
        _modeText.text = settings.Mode == RoomMode.Solo ? "개인전" : "팀전";
        _itemText.text = settings.HasItems ? "아이템전" : "노템전";
    }
}

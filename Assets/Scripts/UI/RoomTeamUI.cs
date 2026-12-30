using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실의 팀 줄과 팀 옮기기 버튼. 팀전에서만 보인다. 왼쪽이 상대 팀, 오른쪽이 우리 팀이다.</summary>
public class RoomTeamUI : MonoBehaviour
{
    [Tooltip("팀전에서만 켜는 부분")]
    [SerializeField] private GameObject _content;

    [Tooltip("상대 팀 줄 바탕. 팀 색을 입힌다")]
    [SerializeField] private Image _otherHeader;

    [Tooltip("상대 팀 인원 글자")]
    [SerializeField] private Text _otherCountText;

    [Tooltip("우리 팀 줄 바탕. 팀 색을 입힌다")]
    [SerializeField] private Image _myHeader;

    [Tooltip("우리 팀 인원 글자")]
    [SerializeField] private Text _myCountText;

    [Tooltip("상대 팀으로 옮기는 버튼. 상대 팀이 다 찼거나 내가 준비했으면 잠근다")]
    [SerializeField] private Button _changeButton;

    [Tooltip("아무도 없는 팀의 줄 색")]
    [SerializeField] private Color _emptyTeamColor = Color.gray;

    private void Awake() => _changeButton.onClick.AddListener(() => RoomSlots.Instance.RequestTeamChange());

    private void OnEnable()
    {
        RoomSlots.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => RoomSlots.OnChanged -= Refresh;

    private void Refresh()
    {
        // 참가자는 대기실이 열린 뒤에 슬롯이 올 수 있다. 오면 OnChanged로 다시 불린다.
        RoomSlots slots = RoomSlots.Instance;
        RoomSlot mySlot = default;
        bool isTeamMode = slots != null
            && slots.TryGetSlot(PlayerNumbers.Instance.LocalNumber, out mySlot) && mySlot.Team != 0;
        _content.SetActive(isTeamMode);
        if (!isTeamMode) return;

        int myCount = slots.GetTeamCount(mySlot.Team);
        int otherCount = 0;
        _otherHeader.color = _emptyTeamColor;
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            if (!slots.TryGetSlot(number, out RoomSlot slot) || slot.Team == mySlot.Team) continue;
            otherCount++;
            _otherHeader.color = slots.GetColor(slot);
        }

        _myHeader.color = slots.GetColor(mySlot);
        _myCountText.text = $"{myCount} / {RoomSlots.TeamSize}";
        _otherCountText.text = $"{otherCount} / {RoomSlots.TeamSize}";
        _changeButton.interactable = otherCount < RoomSlots.TeamSize && !mySlot.IsReady;
    }
}

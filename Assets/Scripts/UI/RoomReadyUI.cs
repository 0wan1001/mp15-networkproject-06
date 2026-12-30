using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실의 준비 / 시작 버튼. 참가자에게는 준비, 방장에게는 시작 버튼이 된다.</summary>
public class RoomReadyUI : MonoBehaviour
{
    [Tooltip("준비 / 시작 버튼")]
    [SerializeField] private Button _button;

    [Tooltip("버튼 글자")]
    [SerializeField] private Text _buttonText;

    [Tooltip("버튼 아래 안내 글자")]
    [SerializeField] private Text _hintText;

    private void Awake() => _button.onClick.AddListener(HandleClick);

    private void OnEnable()
    {
        RoomSlots.OnChanged += Refresh;
        RoomService.OnRoomChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        RoomSlots.OnChanged -= Refresh;
        RoomService.OnRoomChanged -= Refresh;
    }

    private void Refresh()
    {
        // 참가자는 대기실이 열린 뒤에 방 정보와 슬롯이 올 수 있다. 오면 다시 불린다.
        bool hasSlot = TryGetMySlot(out RoomSlot slot);
        _button.gameObject.SetActive(hasSlot);
        _hintText.gameObject.SetActive(hasSlot);
        if (!hasSlot) return;

        if (RoomSlots.Instance.IsServer)
        {
            _button.interactable = RoomSlots.Instance.CanStart;
            _buttonText.text = "시작";
            _hintText.text = RoomService.Settings.Mode == RoomMode.Team
                ? "모두 준비하고 팀마다 2명이면 시작할 수 있어요"
                : "2명 이상이고 모두 준비하면 시작할 수 있어요";
            return;
        }

        bool hasCharacter = slot.Character != CharacterType.None;
        _button.interactable = hasCharacter;
        _buttonText.text = slot.IsReady ? "준비 해제" : "준비";
        _hintText.text = hasCharacter ? "준비 중에는 캐릭터와 색을 바꿀 수 없어요" : "캐릭터를 고르면 준비할 수 있어요";
    }

    private void HandleClick()
    {
        if (!TryGetMySlot(out RoomSlot slot)) return;

        if (RoomSlots.Instance.IsServer) _ = RoomSlots.Instance.StartGameAsync();
        else RoomSlots.Instance.RequestReady(!slot.IsReady);
    }

    private static bool TryGetMySlot(out RoomSlot slot)
    {
        slot = default;
        return RoomService.IsInRoom && RoomSlots.Instance != null
            && RoomSlots.Instance.TryGetSlot(PlayerNumbers.Instance.LocalNumber, out slot);
    }
}

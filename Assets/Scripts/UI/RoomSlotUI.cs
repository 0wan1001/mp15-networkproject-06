using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실 슬롯 한 칸. 맡은 번호의 값을 RoomSlots에서 읽어 보여 준다. 칸마다 하나씩 붙인다.</summary>
public class RoomSlotUI : MonoBehaviour
{
    [Tooltip("보여 줄 플레이어 번호 (1~4)")]
    [Range(1, PlayerNumbers.MaxPlayers)]
    [SerializeField] private int _number = 1;

    [Header("카드")]
    [Tooltip("카드 바탕")]
    [SerializeField] private Image _card;
    [Tooltip("빈 칸 그림")]
    [SerializeField] private Sprite _emptyCard;
    [Tooltip("다른 사람 칸 그림")]
    [SerializeField] private Sprite _normalCard;
    [Tooltip("내 칸 그림")]
    [SerializeField] private Sprite _mineCard;
    [Tooltip("빈 칸일 때만 켜는 부분")]
    [SerializeField] private GameObject _emptyContent;
    [Tooltip("사람이 있을 때만 켜는 부분")]
    [SerializeField] private GameObject _content;

    [Header("내용")]
    [Tooltip("발밑 원. 페인트 색을 입힌다")]
    [SerializeField] private Image _footCircle;
    [Tooltip("닉네임 글자")]
    [SerializeField] private Text _nameText;
    [Tooltip("캐릭터를 안 골랐을 때 켜는 ? 그림")]
    [SerializeField] private GameObject _unknownCharacter;
    [Tooltip("고른 캐릭터 글자")]
    [SerializeField] private Text _characterText;

    [Header("태그")]
    [Tooltip("방장 태그")]
    [SerializeField] private GameObject _hostTag;
    [Tooltip("나 태그")]
    [SerializeField] private GameObject _mineTag;
    [Tooltip("팀 태그. 개인전이면 끈다")]
    [SerializeField] private GameObject _teamTag;
    [Tooltip("팀 글자")]
    [SerializeField] private Text _teamText;
    [Tooltip("상태 태그 바탕")]
    [SerializeField] private Image _stateTag;
    [Tooltip("준비 전 태그 그림")]
    [SerializeField] private Sprite _waitingTag;
    [Tooltip("준비 완료 태그 그림")]
    [SerializeField] private Sprite _readyTag;
    [Tooltip("상태 글자")]
    [SerializeField] private Text _stateText;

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
        RoomSlot slot = default;
        bool hasPlayer = slots != null && slots.TryGetSlot(_number, out slot);
        _content.SetActive(hasPlayer);
        _emptyContent.SetActive(!hasPlayer);
        if (!hasPlayer)
        {
            _card.sprite = _emptyCard;
            return;
        }

        PlayerNumbers numbers = PlayerNumbers.Instance;
        bool isMine = numbers.LocalNumber == _number;
        bool isHost = numbers.GetNumber(NetworkManager.ServerClientId) == _number;
        bool hasCharacter = slot.Character != CharacterType.None;

        _card.sprite = isMine ? _mineCard : _normalCard;
        _footCircle.color = slots.GetColor(slot);
        _nameText.text = slot.Nickname.ToString();
        _unknownCharacter.SetActive(!hasCharacter);
        _characterText.text = hasCharacter ? slot.Character.ToString() : string.Empty;

        _hostTag.SetActive(isHost);
        _mineTag.SetActive(isMine);
        _teamTag.SetActive(slot.Team != 0);
        _teamText.text = $"{slot.Team}팀";
        _stateTag.sprite = slot.IsReady ? _readyTag : _waitingTag;
        _stateText.text = GetStateText(slot, isHost, hasCharacter);
    }

    private static string GetStateText(RoomSlot slot, bool isHost, bool hasCharacter)
    {
        if (!hasCharacter) return "캐릭터 고르는 중";
        if (isHost) return "시작 대기";
        return slot.IsReady ? "준비 완료" : "준비 전";
    }
}

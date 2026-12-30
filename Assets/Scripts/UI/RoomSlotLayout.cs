using System;
using UnityEngine;

/// <summary>
/// 대기실 카드를 늘어놓는 순서. 내 카드를 맨 오른쪽 큰 자리에, 팀전이면 우리 팀을 그 옆에 둔다.
/// 사람마다 자기 화면의 순서만 다르고 플레이어 번호는 바뀌지 않는다.
/// </summary>
public class RoomSlotLayout : MonoBehaviour
{
    [Tooltip("카드 4장. 순서가 플레이어 번호와 같다 (1~4)")]
    [SerializeField] private RectTransform[] _cards;

    [Tooltip("카드가 놓일 자리. 왼쪽부터 순서대로. 위치와 크기(Scale)를 카드에 그대로 쓴다")]
    [SerializeField] private RectTransform[] _places;

    private readonly int[] _orders = new int[PlayerNumbers.MaxPlayers];
    private readonly RectTransform[] _sortedCards = new RectTransform[PlayerNumbers.MaxPlayers];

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
        if (slots == null) return;

        int myNumber = PlayerNumbers.Instance.LocalNumber;
        if (!slots.TryGetSlot(myNumber, out RoomSlot mySlot)) return;

        for (int i = 0; i < _cards.Length; i++)
        {
            int number = i + 1;
            _sortedCards[i] = _cards[i];
            // 같은 묶음 안에서는 번호 순서로 둔다.
            _orders[i] = GetGroup(slots, number, myNumber, mySlot.Team) * _cards.Length + number;
        }
        Array.Sort(_orders, _sortedCards);

        for (int i = 0; i < _sortedCards.Length; i++)
        {
            _sortedCards[i].anchoredPosition = _places[i].anchoredPosition;
            _sortedCards[i].localScale = _places[i].localScale;
        }
    }

    // 왼쪽부터 상대 팀(0), 빈 칸(1), 우리 팀(2), 나(3). 개인전은 나만 빼고 모두 같은 묶음이다.
    private static int GetGroup(RoomSlots slots, int number, int myNumber, int myTeam)
    {
        if (number == myNumber) return 3;
        if (myTeam == 0 || !slots.TryGetSlot(number, out RoomSlot slot)) return 1;
        return slot.Team == myTeam ? 2 : 0;
    }
}

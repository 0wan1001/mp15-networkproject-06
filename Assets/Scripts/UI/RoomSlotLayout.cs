using System;
using UnityEngine;

/// <summary>
/// 대기실 카드를 늘어놓는 순서. 내 카드를 맨 오른쪽 큰 자리에, 팀전이면 우리 팀을 그 옆에 둔다.
/// 사람마다 자기 화면의 순서만 다르고 플레이어 번호는 바뀌지 않는다.
/// 팀이 바뀌어도 내 카드는 제자리에 있고 다른 카드가 움직인다.
/// </summary>
public class RoomSlotLayout : MonoBehaviour
{
    [Tooltip("카드 4장. 순서가 플레이어 번호와 같다 (1~4)")]
    [SerializeField] private RectTransform[] _cards;

    [Tooltip("개인전에서 카드가 놓일 자리. 왼쪽부터 순서대로. 위치와 크기(Scale)를 카드에 그대로 쓴다")]
    [SerializeField] private RectTransform[] _places;

    [Tooltip("팀전에서 카드가 놓일 자리. 왼쪽 두 자리가 상대 팀, 오른쪽 두 자리가 우리 팀이다")]
    [SerializeField] private RectTransform[] _teamPlaces;

    [Tooltip("카드가 새 자리로 움직이는 시간 (초, 0.05~1)")]
    [Range(0.05f, 1f)]
    [SerializeField] private float _moveTime = 0.3f;

    private readonly int[] _orders = new int[PlayerNumbers.MaxPlayers];
    private readonly int[] _sortedIndexes = new int[PlayerNumbers.MaxPlayers];

    // 아래 셋은 순서가 _cards와 같다.
    private readonly RectTransform[] _targets = new RectTransform[PlayerNumbers.MaxPlayers];
    private readonly Vector2[] _startPositions = new Vector2[PlayerNumbers.MaxPlayers];
    private readonly Vector3[] _startScales = new Vector3[PlayerNumbers.MaxPlayers];

    private float _elapsedTime; // 초
    private bool _isPlaced;
    private bool _isMoving;

    private void OnEnable()
    {
        RoomSlots.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => RoomSlots.OnChanged -= Refresh;

    private void Update()
    {
        if (!_isMoving) return;

        _elapsedTime += Time.deltaTime;
        MoveCards(Mathf.SmoothStep(0f, 1f, _elapsedTime / _moveTime));
        _isMoving = _elapsedTime < _moveTime;
    }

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
            _sortedIndexes[i] = i;
            // 같은 묶음 안에서는 번호 순서로 둔다.
            _orders[i] = GetGroup(slots, number, myNumber, mySlot.Team) * _cards.Length + number;
            // 움직이는 동안 빈 칸이 사람 카드를 가리지 않게 뒤로 보낸다.
            if (!slots.TryGetSlot(number, out _)) _cards[i].SetAsFirstSibling();
        }
        Array.Sort(_orders, _sortedIndexes);

        RectTransform[] places = mySlot.Team == 0 ? _places : _teamPlaces;
        bool isChanged = false;
        for (int i = 0; i < places.Length; i++)
        {
            int cardIndex = _sortedIndexes[i];
            isChanged |= _targets[cardIndex] != places[i];
            _targets[cardIndex] = places[i];
        }
        if (isChanged) StartMove();
    }

    private void StartMove()
    {
        // 대기실에 처음 들어왔을 때는 움직이는 모습 없이 바로 놓는다.
        if (!_isPlaced)
        {
            _isPlaced = true;
            MoveCards(1f);
            return;
        }

        for (int i = 0; i < _cards.Length; i++)
        {
            _startPositions[i] = _cards[i].anchoredPosition;
            _startScales[i] = _cards[i].localScale;
        }
        _elapsedTime = 0f;
        _isMoving = true;
    }

    // progress: 0이면 출발한 자리, 1이면 새 자리
    private void MoveCards(float progress)
    {
        for (int i = 0; i < _cards.Length; i++)
        {
            _cards[i].anchoredPosition = Vector2.Lerp(_startPositions[i], _targets[i].anchoredPosition, progress);
            _cards[i].localScale = Vector3.Lerp(_startScales[i], _targets[i].localScale, progress);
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

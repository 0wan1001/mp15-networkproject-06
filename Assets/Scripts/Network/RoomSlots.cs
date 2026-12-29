using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 대기실 슬롯 4칸. 호스트가 채우고 비우며, 모든 PC가 같은 값을 읽는다.
/// PlayerNumbers 프리팹에 함께 붙어 있어서 게임에 갔다 와도 값이 남는다.
/// </summary>
[RequireComponent(typeof(PlayerNumbers))]
public class RoomSlots : NetworkBehaviour
{
    private const int NoTeam = 0; // 개인전
    private const int FirstTeam = 1;
    private const int SecondTeam = 2;

    [Tooltip("페인트 색 목록")]
    [SerializeField] private PaintColorData _paintColors;

    private readonly NetworkList<RoomSlot> _slots = new();

    // 호스트만 쓴다. 닉네임은 받았지만 아직 칸을 못 준 사람 (접속 ID, 닉네임)
    private readonly Dictionary<ulong, FixedString64Bytes> _waitingNicknames = new();

    private PlayerNumbers _numbers;

    /// <summary>접속 중일 때만 있다. 접속 전과 나간 뒤에는 null이다.</summary>
    public static RoomSlots Instance { get; private set; }

    /// <summary>슬롯을 읽을 수 있게 되었을 때, 값이 바뀌었을 때, 접속이 끝났을 때</summary>
    public static event Action OnChanged;

    private void Awake() => _numbers = GetComponent<PlayerNumbers>();

    public override void OnNetworkSpawn()
    {
        Instance = this;
        _slots.OnListChanged += HandleListChanged;
        if (IsServer)
        {
            _numbers.OnNumberAssigned += HandleNumberAssigned;
            _numbers.OnNumberReleased += RemoveSlot;
            RoomService.OnRoomChanged += AddWaitingSlots;
        }

        RegisterRpc(PlayerAccount.Nickname);
        OnChanged?.Invoke();
    }

    public override void OnNetworkDespawn()
    {
        if (Instance == this) Instance = null;
        _slots.OnListChanged -= HandleListChanged;
        if (IsServer)
        {
            _numbers.OnNumberAssigned -= HandleNumberAssigned;
            _numbers.OnNumberReleased -= RemoveSlot;
            RoomService.OnRoomChanged -= AddWaitingSlots;
        }
        OnChanged?.Invoke();
    }

    /// <summary>플레이어 번호(1~4)의 칸을 읽는다. 빈 칸이면 false다.</summary>
    public bool TryGetSlot(int number, out RoomSlot slot)
    {
        foreach (RoomSlot current in _slots)
        {
            if (current.Number != number) continue;
            slot = current;
            return true;
        }
        slot = default;
        return false;
    }

    /// <summary>칸의 페인트 색을 읽는다.</summary>
    public Color32 GetColor(RoomSlot slot) => _paintColors.GetColor(slot.ColorIndex);

    /// <summary>내 캐릭터를 바꿔 달라고 호스트에게 요청한다. 받아들여지면 OnChanged로 알린다.</summary>
    public void RequestCharacter(CharacterType character) => ChangeCharacterRpc(character);

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ChangeCharacterRpc(CharacterType character, RpcParams rpcParams = default)
    {
        if (character == CharacterType.None || !Enum.IsDefined(typeof(CharacterType), character)) return;

        int number = _numbers.GetNumber(rpcParams.Receive.SenderClientId);
        for (int i = 0; i < _slots.Count; i++)
        {
            RoomSlot slot = _slots[i];
            if (slot.Number != number) continue;
            // 준비한 뒤에는 바꿀 수 없다.
            if (slot.IsReady) return;

            slot.Character = character;
            _slots[i] = slot;
            return;
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RegisterRpc(FixedString64Bytes nickname, RpcParams rpcParams = default)
    {
        _waitingNicknames[rpcParams.Receive.SenderClientId] = nickname;
        AddWaitingSlots();
    }

    private void HandleNumberAssigned(ulong clientId, int number) => AddWaitingSlots();

    // 닉네임, 플레이어 번호, 방 정보가 오는 순서는 정해져 있지 않다. 셋이 다 모인 사람에게만 칸을 준다.
    private void AddWaitingSlots()
    {
        if (!RoomService.IsInRoom) return;

        bool isTeamMode = RoomService.Settings.Mode == RoomMode.Team;
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            if (TryGetSlot(number, out _) || !_numbers.TryGetClientId(number, out ulong clientId)) continue;
            if (!_waitingNicknames.Remove(clientId, out FixedString64Bytes nickname)) continue;

            int team = isTeamMode ? PickTeam() : NoTeam;
            _slots.Add(new RoomSlot
            {
                Number = number,
                Nickname = nickname,
                Team = team,
                ColorIndex = PickColorIndex(team),
            });
        }
    }

    // 인원이 적은 팀. 같으면 1팀
    private int PickTeam()
    {
        int balance = 0;
        foreach (RoomSlot slot in _slots) balance += slot.Team == FirstTeam ? 1 : -1;
        return balance <= 0 ? FirstTeam : SecondTeam;
    }

    // 팀원이 있으면 팀 색, 없으면 아무도 안 쓰는 첫 번째 색
    private int PickColorIndex(int team)
    {
        if (team != NoTeam)
        {
            foreach (RoomSlot slot in _slots)
            {
                if (slot.Team == team) return slot.ColorIndex;
            }
        }

        int colorIndex = 0;
        while (IsColorUsed(colorIndex)) colorIndex++;
        return colorIndex;
    }

    private bool IsColorUsed(int colorIndex)
    {
        foreach (RoomSlot slot in _slots)
        {
            if (slot.ColorIndex == colorIndex) return true;
        }
        return false;
    }

    private void RemoveSlot(ulong clientId, int number)
    {
        _waitingNicknames.Remove(clientId);
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Number != number) continue;
            _slots.RemoveAt(i);
            return;
        }
    }

    private void HandleListChanged(NetworkListEvent<RoomSlot> change) => OnChanged?.Invoke();
}

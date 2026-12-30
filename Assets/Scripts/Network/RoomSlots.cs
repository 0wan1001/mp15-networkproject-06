using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 대기실 슬롯 4칸. 호스트가 채우고 비우며, 모든 PC가 같은 값을 읽는다.
/// PlayerNumbers 프리팹에 함께 붙어 있어서 게임에 갔다 와도 값이 남는다.
/// </summary>
[RequireComponent(typeof(PlayerNumbers))]
public class RoomSlots : NetworkBehaviour
{
    /// <summary>한 팀의 최대 인원 (명)</summary>
    public const int TeamSize = 2;

    private const int NoTeam = 0; // 개인전
    private const int FirstTeam = 1;
    private const int SecondTeam = 2;
    private const int MinPlayers = 2; // 명. 개인전 최소 인원

    [Tooltip("페인트 색 목록")]
    [SerializeField] private PaintColorData _paintColors;

    private readonly NetworkList<RoomSlot> _slots = new();

    // 호스트만 쓴다. 닉네임과 계정 ID는 받았지만 아직 칸을 못 준 사람 (접속 ID, 닉네임과 계정 ID)
    private readonly Dictionary<ulong, (FixedString64Bytes Nickname, FixedString64Bytes UserId)> _waitingPlayers = new();

    private PlayerNumbers _numbers;
    private bool _isStarting;
    private bool _isChangingSettings;

    /// <summary>접속 중일 때만 있다. 접속 전과 나간 뒤에는 null이다.</summary>
    public static RoomSlots Instance { get; private set; }

    /// <summary>슬롯을 읽을 수 있게 되었을 때, 값이 바뀌었을 때, 접속이 끝났을 때</summary>
    public static event Action OnChanged;

    /// <summary>
    /// 시작할 수 있으면 true. 모두 캐릭터를 골랐고, 방장 외 전원이 준비했고, 개인전 2명 이상 또는 팀전 2:2일 때다.
    /// 방에 있을 때만 읽는다.
    /// </summary>
    public bool CanStart
    {
        get
        {
            int hostNumber = _numbers.GetNumber(NetworkManager.ServerClientId);
            foreach (RoomSlot slot in _slots)
            {
                if (slot.Character == CharacterType.None) return false;
                if (slot.Number != hostNumber && !slot.IsReady) return false;
            }
            return HasEnoughPlayers;
        }
    }

    /// <summary>인원이 시작 조건에 맞으면 true. 개인전 2명 이상 또는 팀전 2:2다. 방에 있을 때만 읽는다.</summary>
    public bool HasEnoughPlayers => RoomService.Settings.Mode == RoomMode.Team
        ? GetTeamCount(FirstTeam) == TeamSize && GetTeamCount(SecondTeam) == TeamSize
        : _slots.Count >= MinPlayers;

    /// <summary>시작 버튼을 눌러 게임으로 가는 중이면 true. 호스트에서만 맞는 값이고, 모두 들어오면 false가 된다.</summary>
    public bool IsStarting => _isStarting;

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
            NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadCompleted;
        }

        // 로그인하지 않았으면 계정 ID가 null이다. 네트워크로는 빈 글자로 보낸다.
        RegisterRpc(PlayerAccount.Nickname, PlayerAccount.UserId ?? string.Empty);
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
            // 접속이 끝나는 중이면 SceneManager가 먼저 사라진다.
            if (NetworkManager.SceneManager != null) NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadCompleted;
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

    /// <summary>상대 팀으로 옮겨 달라고 호스트에게 요청한다. 팀전에서만 쓴다. 받아들여지면 OnChanged로 알린다.</summary>
    public void RequestTeamChange() => ChangeTeamRpc();

    /// <summary>내 페인트 색을 바꿔 달라고 호스트에게 요청한다. 팀전이면 팀 전체가 바뀐다. 받아들여지면 OnChanged로 알린다.</summary>
    public void RequestColor(int colorIndex) => ChangeColorRpc(colorIndex);

    /// <summary>그 칸의 사람이 고를 수 있는 색이면 true. 자기와 팀원이 쓰는 색은 막지 않는다.</summary>
    public bool IsColorAvailable(RoomSlot mySlot, int colorIndex)
    {
        foreach (RoomSlot slot in _slots)
        {
            if (slot.ColorIndex == colorIndex && !HasSameColor(slot, mySlot)) return false;
        }
        return true;
    }

    /// <summary>팀의 인원 (명)</summary>
    public int GetTeamCount(int team)
    {
        int count = 0;
        foreach (RoomSlot slot in _slots)
        {
            if (slot.Team == team) count++;
        }
        return count;
    }

    /// <summary>준비하거나 준비를 푼다고 호스트에게 요청한다. 방장은 준비하지 않는다. 받아들여지면 OnChanged로 알린다.</summary>
    public void RequestReady(bool isReady) => SetReadyRpc(isReady);

    /// <summary>입장을 막고 모두 게임으로 간다. 방장만 부른다. 시작 조건이 안 맞으면 아무것도 하지 않는다.</summary>
    public async Task StartGameAsync()
    {
        // 버튼을 연달아 눌러도 한 번만 시작한다.
        if (!IsServer || _isStarting || !CanStart) return;

        _isStarting = true;
        if (!await RoomService.CloseEntryAsync())
        {
            _isStarting = false;
            return;
        }
        // 입장을 막는 동안 접속이 끝났을 수 있다.
        if (!IsSpawned) return;

        // 그동안 누가 준비를 풀거나, 나가거나, 막 들어와서 아직 칸이 없을 수 있다.
        if (CanStart && _slots.Count == NetworkManager.ConnectedClientsIds.Count)
        {
            SceneFlow.LoadForEveryone(SceneFlow.Game);
            return;
        }

        await RoomService.OpenEntryAsync();
        _isStarting = false;
    }

    /// <summary>
    /// 방 설정을 바꾼다. 방장만 부른다. 제목만 바뀌면 준비를 유지하고, 나머지가 바뀌면 전원 준비를 푼다.
    /// 저장하지 못했으면 아무것도 바꾸지 않고 false다.
    /// </summary>
    public async Task<bool> ChangeSettingsAsync(RoomSettings settings)
    {
        // 접속이 끊겨 나가는 중에는 팝업이 아직 떠 있어도 방 정보가 없다.
        if (!IsServer || _isStarting || _isChangingSettings || !RoomService.IsInRoom) return false;

        RoomSettings oldSettings = RoomService.Settings;
        _isChangingSettings = true;
        bool isSaved = await RoomService.SaveSettingsAsync(settings);
        _isChangingSettings = false;
        // 저장하는 동안 접속이 끝났을 수 있다.
        if (!IsSpawned) return false;
        if (!isSaved)
        {
            AddWaitingSlots();
            return false;
        }

        bool isModeChanged = settings.Mode != oldSettings.Mode;
        if (isModeChanged) ResetTeams(settings.Mode == RoomMode.Team);
        if (isModeChanged || settings.MapNumber != oldSettings.MapNumber || settings.HasItems != oldSettings.HasItems)
        {
            ClearReady();
        }
        AddWaitingSlots();
        return true;
    }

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
    private void ChangeTeamRpc(RpcParams rpcParams = default)
    {
        int number = _numbers.GetNumber(rpcParams.Receive.SenderClientId);
        for (int i = 0; i < _slots.Count; i++)
        {
            RoomSlot slot = _slots[i];
            if (slot.Number != number) continue;
            // 준비한 뒤에는 바꿀 수 없다.
            if (slot.Team == NoTeam || slot.IsReady) return;

            int newTeam = slot.Team == FirstTeam ? SecondTeam : FirstTeam;
            if (GetTeamCount(newTeam) >= TeamSize) return;

            // 혼자 있던 팀에서 빈 팀으로 가면 고른 색을 그대로 쓴다.
            bool canKeepColor = GetTeamCount(newTeam) == 0 && GetTeamCount(slot.Team) == 1;
            if (!canKeepColor) slot.ColorIndex = PickColorIndex(newTeam);
            slot.Team = newTeam;
            _slots[i] = slot;
            return;
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ChangeColorRpc(int colorIndex, RpcParams rpcParams = default)
    {
        if (colorIndex < 0 || colorIndex >= _paintColors.Count) return;

        int number = _numbers.GetNumber(rpcParams.Receive.SenderClientId);
        if (!TryGetSlot(number, out RoomSlot mySlot)) return;
        // 준비한 뒤에는 바꿀 수 없다. 두 사람이 동시에 골랐으면 먼저 도착한 요청만 받는다.
        if (mySlot.IsReady || !IsColorAvailable(mySlot, colorIndex)) return;

        for (int i = 0; i < _slots.Count; i++)
        {
            RoomSlot slot = _slots[i];
            // 팀원이 이미 준비했어도 팀 색은 함께 바뀐다.
            if (!HasSameColor(slot, mySlot)) continue;
            slot.ColorIndex = colorIndex;
            _slots[i] = slot;
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SetReadyRpc(bool isReady, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (clientId == NetworkManager.ServerClientId) return;

        int number = _numbers.GetNumber(clientId);
        for (int i = 0; i < _slots.Count; i++)
        {
            RoomSlot slot = _slots[i];
            if (slot.Number != number) continue;
            if (slot.Character == CharacterType.None) return;

            slot.IsReady = isReady;
            _slots[i] = slot;
            return;
        }
    }

    // 게임에 들어갔을 때 준비를 풀어 두면 대기실로 돌아왔을 때 이미 풀려 있다.
    private void HandleLoadCompleted(string sceneName, LoadSceneMode mode, List<ulong> loadedClients, List<ulong> timedOutClients)
    {
        if (sceneName != SceneFlow.Game) return;

        _isStarting = false;
        ClearReady();
    }

    private void ClearReady()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            RoomSlot slot = _slots[i];
            slot.IsReady = false;
            _slots[i] = slot;
        }
    }

    // 모드가 바뀌면 팀과 색을 다시 정한다. 팀전은 팀을 무작위로 나누고, 개인전은 팀을 없애고 겹치는 색만 바꾼다.
    private void ResetTeams(bool isTeamMode)
    {
        List<RoomSlot> slots = new();
        foreach (RoomSlot slot in _slots) slots.Add(slot);
        // 색은 번호가 빠른 사람의 것을 남긴다.
        slots.Sort((a, b) => a.Number.CompareTo(b.Number));

        int[] teams = isTeamMode ? PickRandomTeams(slots.Count) : new int[slots.Count];
        for (int i = 0; i < slots.Count; i++)
        {
            RoomSlot slot = slots[i];
            slot.Team = teams[i];
            int sameColorIndex = slots.FindIndex(0, i, other => other.ColorIndex == slot.ColorIndex);
            int teammateIndex = isTeamMode ? slots.FindIndex(0, i, other => other.Team == slot.Team) : -1;
            if (teammateIndex >= 0) slot.ColorIndex = slots[teammateIndex].ColorIndex;
            else if (sameColorIndex >= 0) slot.ColorIndex = PickColorIndex(NoTeam);
            slots[i] = slot;
            SetSlot(slot);
        }
    }

    // 두 팀의 인원 차이가 1명을 넘지 않게 섞는다.
    private static int[] PickRandomTeams(int count)
    {
        int[] teams = new int[count];
        int firstTeam = UnityEngine.Random.Range(FirstTeam, SecondTeam + 1);
        for (int i = 0; i < count; i++)
        {
            teams[i] = i % 2 == 0 ? firstTeam : FirstTeam + SecondTeam - firstTeam;
            int other = UnityEngine.Random.Range(0, i + 1);
            (teams[i], teams[other]) = (teams[other], teams[i]);
        }
        return teams;
    }

    private void SetSlot(RoomSlot newSlot)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Number == newSlot.Number) _slots[i] = newSlot;
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RegisterRpc(FixedString64Bytes nickname, FixedString64Bytes userId, RpcParams rpcParams = default)
    {
        _waitingPlayers[rpcParams.Receive.SenderClientId] = (nickname, userId);
        AddWaitingSlots();
    }

    private void HandleNumberAssigned(ulong clientId, int number) => AddWaitingSlots();

    // 닉네임과 계정 ID, 플레이어 번호, 방 정보가 오는 순서는 정해져 있지 않다. 셋이 다 모인 사람에게만 칸을 준다.
    private void AddWaitingSlots()
    {
        // 설정을 저장하는 중에 들어온 사람은 모드가 정해진 뒤에 팀을 받는다. ChangeSettingsAsync가 다시 부른다.
        if (!RoomService.IsInRoom || _isChangingSettings) return;

        bool isTeamMode = RoomService.Settings.Mode == RoomMode.Team;
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            if (TryGetSlot(number, out _) || !_numbers.TryGetClientId(number, out ulong clientId)) continue;
            if (!_waitingPlayers.Remove(clientId, out (FixedString64Bytes Nickname, FixedString64Bytes UserId) player)) continue;

            int team = isTeamMode ? PickTeam() : NoTeam;
            _slots.Add(new RoomSlot
            {
                Number = number,
                Nickname = player.Nickname,
                UserId = player.UserId,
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

    // 같은 사람이거나 같은 팀이면 색을 함께 쓴다.
    private static bool HasSameColor(RoomSlot a, RoomSlot b) =>
        a.Number == b.Number || (a.Team != NoTeam && a.Team == b.Team);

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
        _waitingPlayers.Remove(clientId);
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Number != number) continue;
            _slots.RemoveAt(i);
            return;
        }
    }

    private void HandleListChanged(NetworkListEvent<RoomSlot> change) => OnChanged?.Invoke();
}

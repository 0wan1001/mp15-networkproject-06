using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>광장에 서 있는 다른 유저 한 명분</summary>
public readonly struct PlazaUser
{
    public PlazaUser(string userId, string nickname, CharacterType character)
    {
        UserId = userId;
        Nickname = nickname;
        Character = character;
    }

    /// <summary>Firebase 계정 ID</summary>
    public string UserId { get; }

    /// <summary>닉네임</summary>
    public string Nickname { get; }

    /// <summary>대표 캐릭터</summary>
    public CharacterType Character { get; }
}

/// <summary>
/// 로비 광장. 같은 로비에 있는 다른 유저를 세우고, 누르면 그 사람의 프로필을 연다.
/// 자리가 모자라면 친구, 먼저 들어온 사람 순서로 세운다. 내가 차단한 사람은 세우지 않는다.
/// </summary>
public class LobbyPlazaUI : MonoBehaviour
{
    [Tooltip("다른 유저를 세우는 무대. 자리 순서가 아래 칸 순서와 같다")]
    [SerializeField] private RoomCharacterStage _stage;
    [Tooltip("다른 유저 칸. 앞에 있는 칸부터 채운다")]
    [SerializeField] private LobbyPlazaSlotUI[] _slots;
    [Tooltip("무대 그림의 가로 칸 수")]
    [SerializeField] private int _columns = 5;
    [Tooltip("무대 그림의 세로 칸 수")]
    [SerializeField] private int _rows = 2;
    [Tooltip("누른 사람을 보여 줄 유저 프로필 팝업")]
    [SerializeField] private UserProfilePopup _profilePopup;

    private readonly LobbyPresence _presence = new();
    private readonly Dictionary<string, Action> _stopListening = new(); // 계정 ID별로 프로필 받기를 멈추는 함수
    private readonly Dictionary<string, PlayerProfileData> _profiles = new(); // 받은 프로필

    private PlazaUser?[] _users; // 칸마다 서 있는 사람
    private bool _hasBlockList; // 차단 목록을 한 번이라도 받았으면 true

    private void Awake()
    {
        _users = new PlazaUser?[_slots.Length];
        for (int i = 0; i < _slots.Length; i++)
        {
            int index = i;
            // 무대는 왼쪽 위부터 세우고, 그림 좌표는 왼쪽 아래가 0이다.
            float y = 1f - (i / _columns + 1f) / _rows;
            _slots[i].SetCell(new Rect((float)(i % _columns) / _columns, y, 1f / _columns, 1f / _rows));
            _slots[i].OnClicked += () => OpenProfile(index);
            _slots[i].Hide();
        }
    }

    private void Start()
    {
        // 테스트용 버튼으로 들어왔으면 Firebase를 쓸 수 없다. 내 캐릭터만 보인다.
        if (PlayerAccount.UserId == null) return;

        _presence.OnChanged += Refresh;
        FriendService.OnChanged += Refresh;
        Connect();
    }

    private void OnDestroy()
    {
        _presence.OnChanged -= Refresh;
        FriendService.OnChanged -= Refresh;
        _presence.Disconnect();
        foreach (Action stop in _stopListening.Values) stop();
    }

    private async void Connect()
    {
        // 차단한 사람이 잠깐이라도 보이지 않게 차단 목록을 먼저 받는다.
        await FriendService.ConnectAsync();
        try
        {
            await PlayerAccount.SendAsync(() =>
            {
                // 기다리는 동안 로비를 떠났을 수 있다.
                if (this != null) _presence.Connect();
                return Task.CompletedTask;
            });
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"광장 연결 실패: {exception}");
        }
    }

    // 로비에 있는 사람, 친구, 차단 목록이 바뀔 때마다 세울 사람을 다시 고른다.
    private void Refresh()
    {
        _hasBlockList |= FriendService.IsConnected;
        // 차단 목록을 모르면 누구를 숨겨야 하는지 알 수 없다. 받으면 다시 불린다.
        if (!_hasBlockList) return;

        List<string> userIds = _presence.UserIds
            .Where(userId => !FriendService.IsBlocked(userId))
            .OrderByDescending(FriendService.IsFriend)
            .Take(_slots.Length)
            .ToList();
        foreach (string userId in _stopListening.Keys.Except(userIds).ToList())
        {
            _stopListening[userId]();
            _stopListening.Remove(userId);
            _profiles.Remove(userId);
        }
        foreach (string userId in userIds)
        {
            if (_stopListening.ContainsKey(userId)) continue;
            _stopListening[userId] = PlayerProfile.Listen(userId, profile => HandleProfileChanged(userId, profile));
        }
        ShowUsers();
    }

    private void HandleProfileChanged(string userId, PlayerProfileData profile)
    {
        _profiles[userId] = profile;
        ShowUsers();
    }

    // 방금 가입한 사람은 프로필이 아직 저장되지 않아 닉네임이 비어 있을 수 있다. 저장되면 다시 불린다.
    private void ShowUsers() => Show(_profiles
        .Where(pair => pair.Value.Nickname.Length > 0)
        .Select(pair => new PlazaUser(pair.Key, pair.Value.Nickname, pair.Value.Character))
        .ToList());

    // 이미 서 있는 사람은 자리를 옮기지 않는다. 칸 수보다 많이 넘기지 않는다.
    private void Show(IReadOnlyList<PlazaUser> users)
    {
        for (int i = 0; i < _users.Length; i++)
        {
            if (_users[i] is { } shown && FindIndex(users, shown.UserId) < 0) SetUser(i, null);
        }

        foreach (PlazaUser user in users)
        {
            int index = FindSlot(user.UserId);
            if (index < 0) index = Array.FindIndex(_users, slot => slot == null);
            SetUser(index, user);
        }
    }

    private void SetUser(int index, PlazaUser? user)
    {
        _users[index] = user;
        _stage.Show(index + 1, user?.Character ?? CharacterType.None, false);
        if (user is { } shown) _slots[index].Show(shown.Nickname);
        else _slots[index].Hide();
    }

    private void OpenProfile(int index)
    {
        if (_users[index] is { } user) _profilePopup.Open(user.UserId, user.Nickname);
    }

    private int FindSlot(string userId) => Array.FindIndex(_users, slot => slot?.UserId == userId);

    private static int FindIndex(IReadOnlyList<PlazaUser> users, string userId)
    {
        for (int i = 0; i < users.Count; i++)
        {
            if (users[i].UserId == userId) return i;
        }
        return -1;
    }
}

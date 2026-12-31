using System;
using System.Collections.Generic;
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

/// <summary>로비 광장. 같은 로비에 있는 다른 유저를 세우고, 누르면 그 사람의 프로필을 연다.</summary>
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

    private PlazaUser?[] _users;

    /// <summary>세울 수 있는 다른 유저 수. 나는 빼고 센다.</summary>
    public int Capacity => _slots.Length;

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

    /// <summary>보여 줄 유저를 바꾼다. 이미 서 있는 사람은 자리를 옮기지 않는다. Capacity명까지만 넘긴다.</summary>
    public void Show(IReadOnlyList<PlazaUser> users)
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

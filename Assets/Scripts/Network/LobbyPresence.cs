using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

/// <summary>
/// 지금 로비에 있는 사람들. 로비에 있는 동안만 Firebase Realtime Database의 lobbyUsers에 나를 적어 두고, 다른 사람의 목록을 받는다.
/// 귓속말도 받는 사람이 로비에 있는지 이것으로 확인한다. LobbyPlazaUI가 켜고 끈다.
/// </summary>
public static class LobbyPresence
{
    // lobbyUsers/(계정 ID) = 로비에 들어온 시각
    private const string UsersPath = "lobbyUsers";

    private static readonly PresenceRecord Record = new(UsersPath);

    private static DatabaseReference _users;
    private static bool _isReceived; // 목록을 받았고 지금도 받는 중이면 true

    /// <summary>나를 뺀 로비에 있는 사람들의 계정 ID. 먼저 들어온 순서다.</summary>
    public static IReadOnlyList<string> UserIds { get; private set; } = Array.Empty<string>();

    /// <summary>UserIds가 바뀌었을 때</summary>
    public static event Action OnChanged;

    /// <summary>내가 로비에 있다고 적고 목록을 받기 시작한다. PlayerAccount.SendAsync 안에서 부른다.</summary>
    public static void Connect()
    {
        Record.Write(ServerValue.Timestamp);
        _users = FirebaseDatabase.DefaultInstance.GetReference(UsersPath);
        _users.ValueChanged += HandleUsersChanged;
    }

    /// <summary>받기를 멈추고, 로비에 없다고 적는다. 로비를 떠날 때 부른다. 돌려준 Task는 서버에 적히면 끝난다.</summary>
    public static Task Disconnect()
    {
        StopListening();
        return Record.Remove();
    }

    /// <summary>그 사람이 지금 로비에 있으면 true. 귓속말을 보내기 전에 PlayerAccount.SendAsync 안에서 부른다.</summary>
    public static async Task<bool> IsInLobbyAsync(string userId)
    {
        // 목록을 받는 중에 그 안의 없는 값을 따로 읽으면, 그 사람이 로비에 올 때까지 답이 오지 않는다.
        if (_isReceived) return UserIds.Contains(userId);
        return (await FirebaseDatabase.DefaultInstance.GetReference($"{UsersPath}/{userId}").GetValueAsync()).Exists;
    }

    private static void StopListening()
    {
        _isReceived = false;
        UserIds = Array.Empty<string>();
        if (_users == null) return;
        _users.ValueChanged -= HandleUsersChanged;
        _users = null;
    }

    private static void HandleUsersChanged(object sender, ValueChangedEventArgs args)
    {
        // 멈춘 뒤에 늦게 온 값이다.
        if (_users == null) return;
        if (args.DatabaseError != null)
        {
            // 목록만 못 받는 것이다. 내가 로비에 있다는 표시는 귓속말에 필요하므로 남긴다.
            Debug.LogWarning($"로비에 있는 사람 받기 실패: {args.DatabaseError.Message}");
            StopListening();
            return;
        }

        UserIds = args.Snapshot.Children
            .Where(child => child.Key != PlayerAccount.UserId)
            .OrderBy(child => Convert.ToInt64(child.Value))
            .Select(child => child.Key)
            .ToList();
        _isReceived = true;
        OnChanged?.Invoke();
    }
}

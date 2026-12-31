using System;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

/// <summary>
/// 내가 어디에 있는지 Firebase에 적어 두는 값 하나. 위치는 (경로)/(내 계정 ID)이다.
/// 게임이 꺼지거나 연결이 끊기면 서버가 지우고, 다시 연결되면 새로 적는다.
/// </summary>
public class PresenceRecord
{
    private const string ConnectionPath = ".info/connected"; // Firebase가 정해 둔 자리. 서버와 연결돼 있으면 true

    private readonly string _path;

    private DatabaseReference _mine;
    private DatabaseReference _connection;
    private object _value;

    public PresenceRecord(string path) => _path = path;

    /// <summary>값을 적는다. 이미 적었으면 바꾼다. 처음에는 PlayerAccount.SendAsync 안에서 부른다.</summary>
    public void Write(object value)
    {
        _value = value;
        if (_mine != null)
        {
            _ = WaitAsync(_mine.SetValueAsync(_value), $"{_path} 바꾸기");
            return;
        }

        FirebaseDatabase database = FirebaseDatabase.DefaultInstance;
        _mine = database.GetReference($"{_path}/{PlayerAccount.UserId}");
        _connection = database.GetReference(ConnectionPath);
        _connection.ValueChanged += HandleConnectionChanged;
    }

    /// <summary>적은 값을 지운다. 적은 적이 없으면 아무것도 하지 않는다. 돌려준 Task는 서버가 지우면 끝나고, 예외는 나지 않는다.</summary>
    public Task Remove()
    {
        if (_mine == null) return Task.CompletedTask;

        _connection.ValueChanged -= HandleConnectionChanged;
        Task removing = WaitAsync(_mine.RemoveValueAsync(), $"{_path} 지우기");
        _mine = null;
        return removing;
    }

    private void HandleConnectionChanged(object sender, ValueChangedEventArgs args)
    {
        if (_mine == null || args.DatabaseError != null || args.Snapshot.Value is not true) return;

        _ = WaitAsync(_mine.OnDisconnect().RemoveValue(), $"{_path} 연결 끊김 예약");
        _ = WaitAsync(_mine.SetValueAsync(_value), $"{_path} 적기");
    }

    // 실패하면 로그만 남긴다.
    private static async Task WaitAsync(Task request, string name)
    {
        try
        {
            await request;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"{name} 실패: {exception.Message}");
        }
    }
}

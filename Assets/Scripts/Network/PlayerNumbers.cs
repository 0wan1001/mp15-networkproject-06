using System;
using Unity.Netcode;

/// <summary>
/// 접속한 사람에게 플레이어 번호(1~4)를 준다. 호스트만 정하고, 모든 PC가 같은 값을 읽는다.
/// 서버가 시작될 때 NetworkBootstrap이 만들고, 씬이 바뀌어도 남는다.
/// </summary>
public class PlayerNumbers : NetworkBehaviour
{
    /// <summary>번호가 없다는 뜻</summary>
    public const int None = 0;

    /// <summary>최대 인원 (명)</summary>
    public const int MaxPlayers = 4;

    private readonly NetworkList<PlayerNumberEntry> _entries = new();

    /// <summary>접속 중일 때만 있다. 접속 전과 나간 뒤에는 null이다.</summary>
    public static PlayerNumbers Instance { get; private set; }

    /// <summary>번호를 받았을 때 (접속 ID, 번호). 구독하기 전에 받은 번호는 GetNumber로 읽는다.</summary>
    public event Action<ulong, int> OnNumberAssigned;

    /// <summary>나가서 번호가 비었을 때 (접속 ID, 번호)</summary>
    public event Action<ulong, int> OnNumberReleased;

    /// <summary>내 번호. 아직 못 받았으면 0이다.</summary>
    public int LocalNumber => GetNumber(NetworkManager.LocalClientId);

    public override void OnNetworkSpawn()
    {
        Instance = this;
        _entries.OnListChanged += HandleListChanged;
        if (!IsServer) return;

        NetworkManager.OnClientConnectedCallback += Assign;
        NetworkManager.OnClientDisconnectCallback += Release;
        // 이 오브젝트가 생기기 전에 접속한 사람(방장 본인)도 번호를 받게 한다.
        foreach (ulong clientId in NetworkManager.ConnectedClientsIds) Assign(clientId);
    }

    public override void OnNetworkDespawn()
    {
        if (Instance == this) Instance = null;
        _entries.OnListChanged -= HandleListChanged;
        if (!IsServer) return;

        NetworkManager.OnClientConnectedCallback -= Assign;
        NetworkManager.OnClientDisconnectCallback -= Release;
    }

    /// <summary>접속 ID로 번호를 찾는다. 없으면 0이다.</summary>
    public int GetNumber(ulong clientId)
    {
        foreach (PlayerNumberEntry entry in _entries)
        {
            if (entry.ClientId == clientId) return entry.Number;
        }
        return None;
    }

    /// <summary>번호로 접속 ID를 찾는다. 그 번호를 쓰는 사람이 없으면 false다.</summary>
    public bool TryGetClientId(int number, out ulong clientId)
    {
        foreach (PlayerNumberEntry entry in _entries)
        {
            if (entry.Number != number) continue;
            clientId = entry.ClientId;
            return true;
        }
        clientId = default;
        return false;
    }

    private void Assign(ulong clientId)
    {
        // 방장은 시작할 때 두 경로로 불릴 수 있다.
        if (GetNumber(clientId) != None) return;

        for (int number = 1; number <= MaxPlayers; number++)
        {
            if (TryGetClientId(number, out _)) continue;
            _entries.Add(new PlayerNumberEntry { ClientId = clientId, Number = number });
            return;
        }

        // 자리가 없으면 번호 없이 남겨 두지 않고 내보낸다.
        NetworkManager.DisconnectClient(clientId);
    }

    private void Release(ulong clientId)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].ClientId != clientId) continue;
            _entries.RemoveAt(i);
            return;
        }
    }

    private void HandleListChanged(NetworkListEvent<PlayerNumberEntry> change)
    {
        PlayerNumberEntry entry = change.Value;
        if (change.Type == NetworkListEvent<PlayerNumberEntry>.EventType.Add)
        {
            OnNumberAssigned?.Invoke(entry.ClientId, entry.Number);
        }
        else if (change.Type == NetworkListEvent<PlayerNumberEntry>.EventType.RemoveAt)
        {
            OnNumberReleased?.Invoke(entry.ClientId, entry.Number);
        }
    }

    private struct PlayerNumberEntry : INetworkSerializable, IEquatable<PlayerNumberEntry>
    {
        public ulong ClientId;
        public int Number;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref Number);
        }

        public bool Equals(PlayerNumberEntry other) => ClientId == other.ClientId && Number == other.Number;
    }
}

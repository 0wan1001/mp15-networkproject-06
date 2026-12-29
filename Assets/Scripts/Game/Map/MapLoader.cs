using UnityEngine;

/// <summary>
/// 방에서 고른 맵을 각자 PC에 띄운다. 게임 씬에 놓는다.
/// 맵 번호는 방 정보로 모두가 똑같이 읽으므로 맵을 네트워크로 보내지 않는다.
/// </summary>
public class MapLoader : MonoBehaviour
{
    [Tooltip("맵 프리팹. 순서가 맵 번호 1~3과 같다 (놀이공원, 채굴장, 페인트공장)")]
    [SerializeField] private GameMap[] _mapPrefabs;

    [Tooltip("메인 카메라. 캐릭터가 생기기 전까지 내 시작 위치를 비춘다")]
    [SerializeField] private TopDownCamera _camera;

    /// <summary>지금 떠 있는 맵. 게임 씬만 따로 열었으면 null이다.</summary>
    public GameMap Current { get; private set; }

    // 캐릭터가 생기기 전에 바닥이 있어야 해서 Awake에서 바로 띄운다.
    private void Awake()
    {
        RoomService.OnRoomChanged += Load;
        Load();
    }

    private void OnDestroy() => RoomService.OnRoomChanged -= Load;

    // 참가자는 방 정보가 씬보다 늦게 올 수 있어서 OnRoomChanged에서도 부른다.
    private void Load()
    {
        if (Current != null || !RoomService.IsInRoom) return;
        Current = Instantiate(_mapPrefabs[RoomService.Settings.MapNumber - 1]);

        // 캐릭터가 생기면 PlayerMovement가 캐릭터를 따라가게 바꾼다.
        int number = PlayerNumbers.Instance.LocalNumber;
        if (number != PlayerNumbers.None) _camera.SetTarget(Current.GetSpawnPoint(number));
    }
}

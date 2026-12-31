using UnityEngine;

/// <summary>대기실 카드와 로비에 보일 3D 캐릭터를 세우는 무대. 화면 밖에 있고, 전용 카메라가 모든 자리를 한 장의 RenderTexture로 찍는다.</summary>
public class RoomCharacterStage : MonoBehaviour
{
    private static readonly int LobbyIdle = Animator.StringToHash("Lobby_Idle1");
    private static readonly int LobbyReady = Animator.StringToHash("Lobby_Ready");
    private const float BlendTime = 0.15f; // 초
    private const int MaxSpots = 9; // 자리. 가장 많이 세우는 로비 광장에 맞춘다

    [Tooltip("캐릭터 프리팹. 순서가 CharacterType과 같다 (블레이즈, 닥터 스플래시, 헥스, 글리치)")]
    [SerializeField] private GameObject[] _characterPrefabs;
    [Tooltip("캐릭터가 설 자리. 대기실은 순서가 플레이어 번호와 같다 (1~4)")]
    [SerializeField] private Transform[] _spots;

    private readonly CharacterType[] _shown = new CharacterType[MaxSpots];
    private readonly GameObject[] _models = new GameObject[MaxSpots];
    private readonly bool[] _isReady = new bool[MaxSpots];

    /// <summary>번호의 자리에 캐릭터를 세운다. None이면 비운다. 준비했으면 준비 동작을 하고 그 자세로 있는다.</summary>
    public void Show(int number, CharacterType character, bool isReady)
    {
        int index = number - 1;
        bool isReadyChanged = _isReady[index] != isReady;
        _isReady[index] = isReady;
        int motion = isReady ? LobbyReady : LobbyIdle;

        if (_shown[index] == character)
        {
            if (isReadyChanged && character != CharacterType.None)
                _models[index].GetComponentInChildren<Animator>().CrossFadeInFixedTime(motion, BlendTime);
            return;
        }

        _shown[index] = character;
        if (_models[index] != null) Destroy(_models[index]);
        if (character == CharacterType.None) return;

        _models[index] = Instantiate(_characterPrefabs[(int)character - 1], _spots[index]);
        _models[index].GetComponentInChildren<Animator>().Play(motion);
    }
}

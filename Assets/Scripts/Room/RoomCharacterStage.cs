using UnityEngine;

/// <summary>대기실 카드에 보일 3D 캐릭터를 세우는 무대. 화면 밖에 있고, 전용 카메라가 네 자리를 한 장의 RenderTexture로 찍는다.</summary>
public class RoomCharacterStage : MonoBehaviour
{
    private static readonly int LobbyIdle = Animator.StringToHash("Lobby_Idle1");

    [Tooltip("캐릭터 프리팹. 순서가 CharacterType과 같다 (블레이즈, 닥터 스플래시, 헥스, 글리치)")]
    [SerializeField] private GameObject[] _characterPrefabs;
    [Tooltip("캐릭터가 설 자리. 순서가 플레이어 번호와 같다 (1~4)")]
    [SerializeField] private Transform[] _spots;

    private readonly CharacterType[] _shown = new CharacterType[PlayerNumbers.MaxPlayers];
    private readonly GameObject[] _models = new GameObject[PlayerNumbers.MaxPlayers];

    /// <summary>번호의 자리에 캐릭터를 세운다. None이면 비운다. 이미 서 있는 캐릭터면 그대로 둔다.</summary>
    public void Show(int number, CharacterType character)
    {
        int index = number - 1;
        if (_shown[index] == character) return;

        _shown[index] = character;
        if (_models[index] != null) Destroy(_models[index]);
        if (character == CharacterType.None) return;

        _models[index] = Instantiate(_characterPrefabs[(int)character - 1], _spots[index]);
        _models[index].GetComponentInChildren<Animator>().Play(LobbyIdle);
    }
}

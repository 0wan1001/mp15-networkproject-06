using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 대기실에서 고른 캐릭터의 모습을 세우고 능력치를 알려 준다. 각 PC가 대기실 정보를 읽어 처리한다.
/// </summary>
public class PlayerCharacter : NetworkBehaviour
{
    [Tooltip("캐릭터 능력치. 순서가 CharacterType과 같다 (블레이즈, 닥터 스플래시, 헥스, 글리치)")]
    [SerializeField] private CharacterData[] _characters;

    [Tooltip("캐릭터 모델 프리팹. 순서는 위와 같다")]
    [SerializeField] private GameObject[] _modelPrefabs;

    [Tooltip("모델을 넣을 자리")]
    [SerializeField] private Transform _model;

    private CharacterData _data;

    /// <summary>고른 캐릭터의 능력치. 네트워크에 생긴 뒤에 읽는다. 이동과 공격이 쓴다.</summary>
    public CharacterData Data
    {
        get
        {
            // 다른 스크립트의 OnNetworkSpawn이 먼저 불릴 수 있어서, 처음 읽을 때 찾는다.
            if (_data == null) _data = _characters[GetIndex()];
            return _data;
        }
    }

    public override void OnNetworkSpawn() => Instantiate(_modelPrefabs[GetIndex()], _model);

    private int GetIndex()
    {
        // 테스트 씬이거나 캐릭터를 안 골랐으면 블레이즈로 한다.
        RoomSlots slots = RoomSlots.Instance;
        if (slots == null) return 0;

        int number = PlayerNumbers.Instance.GetNumber(OwnerClientId);
        return slots.TryGetSlot(number, out RoomSlot slot) && slot.Character != CharacterType.None
            ? (int)slot.Character - 1
            : 0;
    }
}

using UnityEngine;

/// <summary>
/// 캐릭터 한 명의 능력치를 담는 데이터 에셋. 플레이어 스크립트가 읽기만 한다.
/// 수치는 Docs/Design/06-캐릭터-구조.md를 따른다.
/// </summary>
[CreateAssetMenu(fileName = "Character_", menuName = "Game/Character Data")]
public class CharacterData : ScriptableObject
{
    [Tooltip("이동 속도 (m/s, 0~20)")]
    [Range(0f, 20f)]
    [SerializeField] private float _moveSpeed = 5.6f;

    /// <summary>이동 속도 (m/s)</summary>
    public float MoveSpeed => _moveSpeed;
}

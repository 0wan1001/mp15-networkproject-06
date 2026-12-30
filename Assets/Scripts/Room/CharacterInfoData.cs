using System;
using UnityEngine;

/// <summary>
/// 대기실에서 보여 줄 캐릭터 설명을 담는 데이터 에셋. 화면에만 쓰고 게임 판정에는 쓰지 않는다.
/// 내용은 Docs/Design/06-캐릭터-구조.md를 따른다.
/// </summary>
[CreateAssetMenu(fileName = "CharacterInfo", menuName = "Game/Character Info Data")]
public class CharacterInfoData : ScriptableObject
{
    [Tooltip("캐릭터 설명. 순서가 CharacterType과 같다 (블레이즈, 닥터 스플래시, 헥스, 글리치)")]
    [SerializeField] private CharacterInfo[] _infos;

    /// <summary>캐릭터의 설명. None은 넣지 않는다.</summary>
    public CharacterInfo Get(CharacterType character) => _infos[(int)character - 1];
}

/// <summary>캐릭터 한 명의 설명</summary>
[Serializable]
public class CharacterInfo
{
    [Tooltip("능력치 칸 수. 범위, 연사, 장전, 이동 순서 (칸, 1~5)")]
    [SerializeField] private int[] _stats;

    [Tooltip("스킬 그림")]
    [SerializeField] private Sprite _skillIcon;

    [Tooltip("스킬 이름")]
    [SerializeField] private string _skillName;

    [Tooltip("스킬 설명")]
    [TextArea]
    [SerializeField] private string _skillDescription;

    /// <summary>스킬 그림</summary>
    public Sprite SkillIcon => _skillIcon;

    /// <summary>스킬 이름</summary>
    public string SkillName => _skillName;

    /// <summary>스킬 설명</summary>
    public string SkillDescription => _skillDescription;

    /// <summary>능력치 칸 수 (칸). 0부터 범위, 연사, 장전, 이동이다.</summary>
    public int GetStat(int index) => _stats[index];
}

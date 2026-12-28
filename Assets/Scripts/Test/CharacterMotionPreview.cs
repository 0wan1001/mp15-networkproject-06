using UnityEngine;

/// <summary>
/// 테스트 씬에서 캐릭터들의 모션을 확인한다. UI 버튼의 OnClick이 Play를 부른다.
/// </summary>
public class CharacterMotionPreview : MonoBehaviour
{
    [Tooltip("모션을 함께 재생할 캐릭터들의 Animator")]
    [SerializeField] Animator[] animators;

    /// <summary>
    /// 모든 캐릭터가 같은 이름의 상태를 처음부터 재생한다.
    /// </summary>
    public void Play(string stateName)
    {
        // 시작 시간 0을 넘겨야 같은 버튼을 다시 눌러도 처음부터 재생된다.
        foreach (var animator in animators)
            animator.Play(stateName, 0, 0f);
    }
}

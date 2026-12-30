using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실에서 내가 고른 캐릭터의 능력치와 스킬을 보여 준다. 내 화면에만 보인다.</summary>
public class RoomCharacterInfoUI : MonoBehaviour
{
    private const int CellsPerStat = 5; // 칸. 능력치 한 줄의 칸 수

    [Tooltip("캐릭터 설명 데이터")]
    [SerializeField] private CharacterInfoData _infoData;

    [Tooltip("캐릭터를 골랐을 때만 켜는 부분")]
    [SerializeField] private GameObject _content;

    [Tooltip("캐릭터를 안 골랐을 때 켜는 안내")]
    [SerializeField] private GameObject _emptyHint;

    [Tooltip("캐릭터 이름 글자")]
    [SerializeField] private Text _nameText;

    [Tooltip("능력치 칸 20개. 범위 5칸, 연사 5칸, 장전 5칸, 이동 5칸 순서")]
    [SerializeField] private Image[] _statCells;

    [Tooltip("채운 칸 색")]
    [SerializeField] private Color _filledColor = Color.yellow;

    [Tooltip("빈 칸 색")]
    [SerializeField] private Color _emptyColor = Color.gray;

    [Tooltip("스킬 그림")]
    [SerializeField] private Image _skillIcon;

    [Tooltip("스킬 이름 글자")]
    [SerializeField] private Text _skillNameText;

    [Tooltip("스킬 설명 글자")]
    [SerializeField] private Text _skillDescriptionText;

    private void OnEnable()
    {
        RoomSlots.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => RoomSlots.OnChanged -= Refresh;

    private void Refresh()
    {
        // 참가자는 대기실이 열린 뒤에 슬롯이 올 수 있다. 오면 OnChanged로 다시 불린다.
        RoomSlots slots = RoomSlots.Instance;
        RoomSlot mySlot = default;
        if (slots != null) slots.TryGetSlot(PlayerNumbers.Instance.LocalNumber, out mySlot);

        bool hasCharacter = mySlot.Character != CharacterType.None;
        _content.SetActive(hasCharacter);
        _emptyHint.SetActive(!hasCharacter);
        if (!hasCharacter) return;

        CharacterInfo info = _infoData.Get(mySlot.Character);
        _nameText.text = RoomSlotUI.GetCharacterName(mySlot.Character);
        for (int i = 0; i < _statCells.Length; i++)
        {
            bool isFilled = i % CellsPerStat < info.GetStat(i / CellsPerStat);
            _statCells[i].color = isFilled ? _filledColor : _emptyColor;
        }
        _skillIcon.sprite = info.SkillIcon;
        _skillNameText.text = info.SkillName;
        _skillDescriptionText.text = info.SkillDescription;
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실의 페인트 색 목록. 색을 누르면 내 색(팀전이면 팀 색)을 바꿔 달라고 요청한다.</summary>
public class RoomColorUI : MonoBehaviour
{
    [Tooltip("페인트 색 목록")]
    [SerializeField] private PaintColorData _paintColors;

    [Tooltip("제목 글자. 개인전과 팀전이 다르다")]
    [SerializeField] private Text _titleText;

    [Tooltip("색 버튼. 순서가 색 번호와 같다")]
    [SerializeField] private Button[] _buttons;

    [Tooltip("지금 쓰는 색 표시. 순서가 색 번호와 같다")]
    [SerializeField] private GameObject[] _selectedMarks;

    [Tooltip("남이 쓰는 색 표시. 순서가 색 번호와 같다")]
    [SerializeField] private GameObject[] _takenMarks;

    private void Awake()
    {
        for (int i = 0; i < _buttons.Length; i++)
        {
            int colorIndex = i;
            _buttons[i].image.color = _paintColors.GetColor(i);
            _buttons[i].onClick.AddListener(() => RoomSlots.Instance.RequestColor(colorIndex));
        }
    }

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
        bool hasSlot = slots != null && slots.TryGetSlot(PlayerNumbers.Instance.LocalNumber, out mySlot);

        _titleText.text = mySlot.Team == 0 ? "내 페인트 색" : "우리 팀 색";
        for (int i = 0; i < _buttons.Length; i++)
        {
            bool isAvailable = hasSlot && slots.IsColorAvailable(mySlot, i);
            _buttons[i].interactable = isAvailable && !mySlot.IsReady;
            _selectedMarks[i].SetActive(hasSlot && mySlot.ColorIndex == i);
            _takenMarks[i].SetActive(hasSlot && !isAvailable);
        }
    }
}

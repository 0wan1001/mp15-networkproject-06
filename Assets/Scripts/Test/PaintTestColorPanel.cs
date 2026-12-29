using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 테스트 씬에서 페인트 색을 고르는 창. PaintTestShooter가 Tab으로 열고 닫는다. 색을 누르면 바뀌고 창이 닫힌다.
/// </summary>
public class PaintTestColorPanel : MonoBehaviour
{
    [Tooltip("고를 색이 들어 있는 페인트 설정")]
    [SerializeField] private PaintSettings _settings;

    [Tooltip("색 버튼 원본. 꺼 두면 색 수만큼 복사해서 쓴다")]
    [SerializeField] private Button _buttonTemplate;

    /// <summary>지금 고른 색</summary>
    public Color SelectedColor { get; private set; }

    /// <summary>창이 열려 있으면 true. 그동안 게임 조작을 막는다</summary>
    public bool IsOpen => gameObject.activeSelf;

    /// <summary>색 버튼을 만들고 첫 색을 고른 뒤 닫아 둔다. 시작할 때 한 번 부른다.</summary>
    public void Initialize()
    {
        foreach (Color color in _settings.Colors)
        {
            Button button = Instantiate(_buttonTemplate, _buttonTemplate.transform.parent);
            button.image.color = color;
            button.onClick.AddListener(() => Select(color));
            button.gameObject.SetActive(true);
        }
        Select(_settings.Colors[0]);
    }

    /// <summary>열려 있으면 닫고, 닫혀 있으면 연다.</summary>
    public void Toggle() => gameObject.SetActive(!IsOpen);

    private void Select(Color color)
    {
        SelectedColor = color;
        gameObject.SetActive(false);
    }
}

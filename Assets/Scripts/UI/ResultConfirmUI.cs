using UnityEngine;
using UnityEngine.UI;

/// <summary>결과창의 [확인]을 누르면 호스트에게 알리고, 모두 돌아갈 때까지 몇 명이 확인했는지 보여 준다.</summary>
public class ResultConfirmUI : MonoBehaviour
{
    [Tooltip("결과창")]
    [SerializeField] private ResultUI _resultUI;

    [Tooltip("확인한 사람을 세고 대기실로 돌아가는 오브젝트")]
    [SerializeField] private MatchReturn _matchReturn;

    [Tooltip("확인 버튼. 한 번 누르면 잠근다")]
    [SerializeField] private Button _confirmButton;

    [Tooltip("확인 버튼의 글자")]
    [SerializeField] private Text _confirmText;

    private bool _isConfirmed;
    private int _shownConfirmed = -1;
    private int _shownTotal = -1;

    private void OnEnable() => _resultUI.OnConfirmClicked += Confirm;

    private void OnDisable() => _resultUI.OnConfirmClicked -= Confirm;

    private void Confirm()
    {
        _isConfirmed = true;
        _confirmButton.interactable = false;
        // 잠긴 버튼은 어두워서 원래 글자색이 잘 안 보인다.
        _confirmText.color = Color.white;
        _matchReturn.Confirm();
    }

    private void Update()
    {
        // 접속이 끝나는 중이면 칸 정보가 먼저 사라진다.
        if (!_isConfirmed || RoomSlots.Instance == null) return;

        // 내 확인이 호스트에 닿기 전에도 나는 센다.
        int confirmed = Mathf.Max(1, _matchReturn.ConfirmedCount);
        int total = CountPlayers();
        if (confirmed == _shownConfirmed && total == _shownTotal) return;

        _shownConfirmed = confirmed;
        _shownTotal = total;
        _confirmText.text = $"대기 중 {confirmed}/{total}";
    }

    private static int CountPlayers()
    {
        int count = 0;
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            if (RoomSlots.Instance.TryGetSlot(number, out _)) count++;
        }
        return count;
    }
}

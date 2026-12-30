using Unity.Netcode;
using UnityEngine;

/// <summary>게임 화면 UI 전체. 내 캐릭터가 생기면 찾아서 각 UI에 알려 준다.</summary>
public class GameHudUI : MonoBehaviour
{
    [Tooltip("화면에 보이는 부분 전체. 내 캐릭터가 있을 때만 켠다")]
    [SerializeField] private GameObject _content;

    [Tooltip("총알 수와 장전 표시")]
    [SerializeField] private AmmoUI _ammoUI;

    [Tooltip("조준점")]
    [SerializeField] private CrosshairUI _crosshairUI;

    [Tooltip("피격 게이지와 기절 안내")]
    [SerializeField] private HitGaugeUI _hitGaugeUI;

    [Tooltip("플레이어 칸과 점수 막대")]
    [SerializeField] private MatchScoreUI _matchScoreUI;

    [Tooltip("결과를 보내 주는 오브젝트. 결과가 오면 게임 화면 UI를 끈다")]
    [SerializeField] private MatchResult _matchResult;

    private void OnEnable() => _matchResult.OnResultReceived += Hide;

    private void OnDisable() => _matchResult.OnResultReceived -= Hide;

    private async Awaitable Start()
    {
        _content.SetActive(false);

        // 캐릭터는 모두 로딩된 뒤에 생겨서, 생길 때까지 기다린다.
        NetworkObject player = FindLocalPlayer();
        while (player == null)
        {
            await Awaitable.NextFrameAsync(destroyCancellationToken);
            player = FindLocalPlayer();
        }

        PlayerAttack attack = player.GetComponent<PlayerAttack>();
        _ammoUI.SetPlayer(attack);
        _crosshairUI.SetPlayer(attack);
        _hitGaugeUI.SetPlayer(player.GetComponent<PlayerHitState>());
        _matchScoreUI.ShowPlayers();
        _content.SetActive(true);
    }

    private void Hide(ResultRow[] rows, bool isTeam) => _content.SetActive(false);

    private static NetworkObject FindLocalPlayer()
    {
        // 게임 씬만 따로 열었을 때는 NetworkManager가 없다.
        NetworkManager network = NetworkManager.Singleton;
        if (network == null || network.LocalClient == null) return null;
        return network.LocalClient.PlayerObject;
    }
}

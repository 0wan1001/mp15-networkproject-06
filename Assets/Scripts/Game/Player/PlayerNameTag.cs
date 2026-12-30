using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 캐릭터 머리 위에 닉네임과 피격 게이지를 보여 준다. 각 PC가 자기 화면에서 처리한다.
/// </summary>
public class PlayerNameTag : NetworkBehaviour
{
    [Tooltip("머리 위에 띄울 캔버스")]
    [SerializeField] private Transform _tag;

    [Tooltip("닉네임 글자")]
    [SerializeField] private Text _nickname;

    [Tooltip("머리 위 피격 게이지와 기절 글자")]
    [SerializeField] private HitGaugeUI _hitGauge;

    [Tooltip("내 닉네임 색")]
    [SerializeField] private Color _myColor = Color.yellow;

    private Transform _camera;

    public override void OnNetworkSpawn()
    {
        _camera = Camera.main.transform;
        _hitGauge.SetPlayer(GetComponent<PlayerHitState>());
        if (IsOwner) _nickname.color = _myColor;

        // 테스트 씬에는 대기실 정보가 없다. 그때는 이름을 비워 둔다.
        RoomSlots slots = RoomSlots.Instance;
        int number = slots != null ? PlayerNumbers.Instance.GetNumber(OwnerClientId) : PlayerNumbers.None;
        _nickname.text = slots != null && slots.TryGetSlot(number, out RoomSlot slot) ? slot.Nickname.ToString() : "";
    }

    // 캐릭터가 돌아도 글자는 늘 화면 쪽을 보게 한다.
    private void LateUpdate()
    {
        if (_camera != null) _tag.rotation = _camera.rotation;
    }
}

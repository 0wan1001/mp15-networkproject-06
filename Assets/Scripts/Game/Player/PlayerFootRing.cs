using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 캐릭터 발밑 네온 고리를 플레이어의 페인트 색으로 켠다. 각 PC가 자기 화면에서 처리한다.
/// </summary>
public class PlayerFootRing : NetworkBehaviour
{
    [Tooltip("페인트 색으로 빛날 파티클. 흰 선은 넣지 않는다. Play On Awake는 꺼 둔다")]
    [SerializeField] private ParticleSystem[] _colorEffects;

    public override void OnNetworkSpawn()
    {
        Color32 color = GetPaintColor();
        foreach (ParticleSystem effect in _colorEffects)
        {
            // 색은 새로 나오는 입자부터 바뀐다. 그래서 색을 정한 뒤에 켠다.
            ParticleSystem.MainModule main = effect.main;
            main.startColor = (Color)color;
            effect.Play();
        }
    }

    private Color32 GetPaintColor()
    {
        // 테스트 씬에는 대기실 정보가 없다. 그때는 흰색으로 둔다.
        RoomSlots slots = RoomSlots.Instance;
        if (slots == null) return Color.white;

        int number = PlayerNumbers.Instance.GetNumber(OwnerClientId);
        return slots.TryGetSlot(number, out RoomSlot slot) ? slots.GetColor(slot) : Color.white;
    }
}

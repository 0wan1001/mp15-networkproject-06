using System.Collections;
using UnityEngine;

/// <summary>
/// 고른 맵이 뜨면 그 바닥을 페인트와 점수에 연결한다. 게임 씬에 놓는다.
/// </summary>
public class MapPaint : MonoBehaviour
{
    [Tooltip("고른 맵을 띄우는 곳")]
    [SerializeField] private MapLoader _mapLoader;

    [Tooltip("페인트를 관리하는 오브젝트")]
    [SerializeField] private PaintManager _manager;

    [Tooltip("점수를 세는 오브젝트")]
    [SerializeField] private PaintScore _score;

    // 참가자는 방 정보가 늦게 와서 맵이 씬보다 늦게 뜰 수 있다.
    private IEnumerator Start()
    {
        while (_mapLoader.Current == null) yield return null;

        var floor = _mapLoader.Current.GetComponentInChildren<PaintSurface>();
        _manager.Register(floor);
        _score.Build(floor.GetComponent<Collider>());
    }
}

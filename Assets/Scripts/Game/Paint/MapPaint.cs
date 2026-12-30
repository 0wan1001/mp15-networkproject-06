using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 고른 맵이 뜨면 그 바닥과 벽을 페인트에 연결한다. 점수는 바닥만 센다. 게임 씬에 놓는다.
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
        RegisterWalls(floor);
    }

    // 벽과 장애물. 수풀은 트리거라서 빠진다.
    private void RegisterWalls(PaintSurface floor)
    {
        Collider[] colliders = _mapLoader.Current.GetComponentsInChildren<Collider>();
        var renderers = new List<MeshRenderer>();
        foreach (MeshRenderer renderer in _mapLoader.Current.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.gameObject != floor.gameObject && IsSolid(renderer) && !IsBush(renderer, colliders)) renderers.Add(renderer);
        }

        Bounds area = floor.GetComponent<Collider>().bounds;
        foreach (Collider collider in colliders)
        {
            if (collider.isTrigger || collider.gameObject == floor.gameObject) continue;
            PaintSurface wall = PaintWall.Create(collider, area, renderers);
            if (wall != null) _manager.Register(wall);
        }
    }

    // 수풀 영역(트리거) 안에 있는 모양인지. 벽 앞의 수풀에 벽의 칠이 비치지 않게 한다.
    private static bool IsBush(MeshRenderer renderer, Collider[] colliders)
    {
        foreach (Collider collider in colliders)
        {
            if (collider.isTrigger && collider.bounds.Contains(renderer.bounds.center)) return true;
        }
        return false;
    }

    // 빛 번짐처럼 비치는 것에는 칠을 비추지 않는다.
    private static bool IsSolid(MeshRenderer renderer) =>
        renderer.sharedMaterial != null && renderer.sharedMaterial.renderQueue < (int)RenderQueue.Transparent
        && renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null;
}

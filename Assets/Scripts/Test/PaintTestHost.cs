using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 테스트 씬에서 플레이하자마자 혼자 호스트가 된다. NetworkManager에 붙인다.
/// </summary>
[RequireComponent(typeof(NetworkManager))]
public class PaintTestHost : MonoBehaviour
{
    private void Start() => GetComponent<NetworkManager>().StartHost();
}

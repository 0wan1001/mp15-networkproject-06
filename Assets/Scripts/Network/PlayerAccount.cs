using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

/// <summary>
/// 로그인과 내 닉네임. 지금은 익명 로그인과 임시 닉네임을 쓴다.
/// 진짜 로그인이 생기면 이 파일만 고친다. RoomService가 방에 들어가기 전에 부른다.
/// </summary>
public static class PlayerAccount
{
    private const int NicknameNumberMin = 10; // 닉네임 뒤 숫자 (두 자리)
    private const int NicknameNumberMax = 99;

    /// <summary>내 닉네임. 로그인하기 전에는 null이다.</summary>
    public static string Nickname { get; private set; }

    /// <summary>로그인한다. 이미 했으면 바로 끝난다. 실패하면 예외가 난다.</summary>
    public static async Task SignInAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync(CreateOptions());
        }
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        Nickname ??= $"플레이어{Random.Range(NicknameNumberMin, NicknameNumberMax + 1)}";
    }

    private static InitializationOptions CreateOptions()
    {
        InitializationOptions options = new();
#if UNITY_EDITOR
        // 한 PC의 Play Mode 플레이어들이 같은 계정이 되면 같은 방에 들어갈 수 없다.
        // 가상 플레이어는 자기 폴더(Library/VP/<ID>)에서 실행되므로 그 ID로 계정을 나눈다.
        System.IO.DirectoryInfo projectFolder = System.IO.Directory.GetParent(Application.dataPath);
        if (projectFolder.Parent.Name == "VP") options.SetProfile(projectFolder.Name);
#endif
        return options;
    }
}

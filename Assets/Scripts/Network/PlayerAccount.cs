using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Networking;
using Random = UnityEngine.Random;

/// <summary>로그인과 회원가입의 결과. 화면에 보여 줄 문구는 PlayerAccount.GetMessage로 얻는다.</summary>
public enum AccountResult
{
    Success,
    EmptyField,
    InvalidEmail,
    InvalidPassword,
    PasswordMismatch,
    InvalidNickname,
    BannedNickname,
    WrongCredentials,
    EmailInUse,
    TooManyAttempts,
    ConnectionFailed,
    SessionExpired,
}

/// <summary>
/// 로그인, 회원가입, 내 닉네임. 계정은 Firebase에 있고 닉네임도 그 계정에 저장한다.
/// 방 접속에는 Unity 로그인이 따로 필요해서 익명으로 한다. RoomService가 방에 들어가기 전에 부른다.
/// </summary>
public static class PlayerAccount
{
    /// <summary>닉네임 최대 글자 수.</summary>
    public const int MaxNicknameLength = 8;

    private const int MinNicknameLength = 2;
    private const int NicknameNumberMin = 10; // 임시 닉네임 뒤 숫자 (두 자리)
    private const int NicknameNumberMax = 99;
    private const int RequestTimeout = 15000; // 서버의 답을 기다리는 시간 (밀리초)
    private const int LogOutTimeout = 5000; // 로그아웃하기 전에 남은 저장을 기다리는 시간 (밀리초)
    private const int ReachTimeout = 5; // 인터넷이 되는지 확인하는 시간 (초)
    private const string AutoLoginKey = "AutoLoginUserId"; // PlayerPrefs. 자동 로그인할 계정 ID. 이 PC에만 남는다
    private const string ServerUrl = "https://identitytoolkit.googleapis.com/"; // Firebase 로그인 서버

    // 8~30자, 영문 대문자·소문자·숫자·기호를 각각 1개 이상. Firebase 콘솔의 비밀번호 정책과 같아야 한다.
    private const string PasswordPattern = @"^(?=.*[A-Z])(?=.*[a-z])(?=.*[0-9])(?=.*[!-/:-@\[-`{-~]).{8,30}$";

    // Firebase 준비 확인. 요청들이 같이 쓴다.
    private static Task<DependencyStatus> _dependencyCheck;

    private static Task _loggingOut = Task.CompletedTask;

    /// <summary>내 닉네임. 로그인하기 전에는 null이다.</summary>
    public static string Nickname { get; private set; }

    /// <summary>로그인한 Firebase 계정의 ID. 전적을 이 계정에 저장한다. 테스트용 버튼으로 로그인을 건너뛰면 null이다.</summary>
    public static string UserId { get; private set; }

    /// <summary>자동 로그인을 켜 두었는지. TitleUI와 LoginPopup이 본다.</summary>
    public static bool IsAutoLoginOn => GetVirtualPlayerId() == null && PlayerPrefs.GetString(AutoLoginKey).Length > 0;

    /// <summary>이메일로 로그인하고 닉네임을 불러온다. LoginPopup이 부른다.</summary>
    public static Task<AccountResult> LogInAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || password.Length == 0) return Task.FromResult(AccountResult.EmptyField);

        return RunAsync(async auth =>
        {
            await _loggingOut;
            AuthResult result = await auth.SignInWithEmailAndPasswordAsync(email.Trim(), password);
            await LoadUserAsync(result.User);
        }, AccountResult.WrongCredentials);
    }

    /// <summary>
    /// Firebase가 이 PC에 남겨 둔 로그인으로 들어간다. 계정이 없어졌거나 비밀번호가 바뀌었으면 SessionExpired다.
    /// 자동 로그인을 켜 두었을 때 TitleUI가 부른다.
    /// </summary>
    public static Task<AccountResult> LogInAutomaticallyAsync() => RunAsync(async auth =>
    {
        FirebaseUser user = auth.CurrentUser;
        // 가상 플레이어가 다른 계정으로 로그인했으면 그 계정이 남아 있다. 켜 둔 계정일 때만 들어간다.
        string userId = PlayerPrefs.GetString(AutoLoginKey);
        if (user == null || user.UserId != userId) throw CreateSessionException();

        try
        {
            await user.ReloadAsync();
        }
        catch (FirebaseException exception) when (
            (AuthError)exception.ErrorCode is not (AuthError.NetworkRequestFailed or AuthError.TooManyRequests))
        {
            Debug.LogWarning($"자동 로그인 실패: {exception}");
            throw CreateSessionException();
        }
        // 늦게 끝났으면 그사이 다른 계정으로 로그인했을 수 있다.
        if (auth.CurrentUser?.UserId != userId) throw CreateSessionException();

        await LoadUserAsync(user);
    }, AccountResult.SessionExpired);

    /// <summary>지금 로그인한 계정으로 자동 로그인을 켜거나 끈다. 비밀번호는 저장하지 않는다. LoginPopup이 로그인한 뒤에 부른다.</summary>
    public static void SetAutoLogin(bool isOn)
    {
        // 가상 플레이어는 설정과 Firebase 로그인을 본체와 같이 쓴다. 본체의 설정을 바꾸지 않게 한다.
        if (GetVirtualPlayerId() != null) return;

        if (isOn) PlayerPrefs.SetString(AutoLoginKey, UserId);
        else PlayerPrefs.DeleteKey(AutoLoginKey);
        PlayerPrefs.Save();
    }

    /// <summary>계정을 만들고 닉네임을 저장한다. 성공하면 로그인된 상태가 된다. SignUpPopup이 부른다.</summary>
    public static Task<AccountResult> SignUpAsync(string email, string password, string passwordConfirm, string nickname)
    {
        AccountResult inputResult = CheckSignUpInput(email, password, passwordConfirm, nickname);
        if (inputResult != AccountResult.Success) return Task.FromResult(inputResult);

        return RunAsync(async auth =>
        {
            await _loggingOut;
            AuthResult result = await auth.CreateUserWithEmailAndPasswordAsync(email.Trim(), password);
            UserId = result.User.UserId;
            SetAutoLogin(false);
            await SaveNicknameAsync(result.User, nickname);
        });
    }

    /// <summary>
    /// 로그아웃하고 앞 계정의 정보를 비운다. 기다리지 않고 바로 타이틀로 가도 된다. 남은 저장은 뒤에서 끝내고, 다음 로그인이 그것을 기다린다.
    /// LobbyLogoutUI가 부른다.
    /// </summary>
    public static void LogOut()
    {
        bool isLoggedIn = UserId != null;
        UserId = null;
        Nickname = null;
        FriendService.Clear();
        SetAutoLogin(false);
        // 테스트용 버튼으로 로그인을 건너뛰었으면 Firebase를 쓴 적이 없다.
        if (isLoggedIn) _loggingOut = SignOutAsync();
    }

    /// <summary>닉네임 규칙에 맞으면 Success, 아니면 이유. 2~8자이고 띄어쓰기와 금지어가 없어야 한다.</summary>
    public static AccountResult CheckNickname(string nickname)
    {
        if (nickname.Length is < MinNicknameLength or > MaxNicknameLength || nickname.Any(char.IsWhiteSpace)) return AccountResult.InvalidNickname;

        return BannedWords.IsIn(nickname) ? AccountResult.BannedNickname : AccountResult.Success;
    }

    /// <summary>계정의 닉네임을 바꾼다. 실패하면 예외가 난다. 로그인한 뒤에 PlayerProfile이 부른다.</summary>
    public static async Task ChangeNicknameAsync(string nickname)
    {
        if (nickname == Nickname) return;

        await SendAsync(() => FirebaseAuth.DefaultInstance.CurrentUser.UpdateUserProfileAsync(
            new UserProfile { DisplayName = nickname }));
        Nickname = nickname;
    }

    /// <summary>실패 이유를 화면에 보여 줄 문구로 바꾼다.</summary>
    public static string GetMessage(AccountResult result) => result switch
    {
        AccountResult.EmptyField => "이메일과 비밀번호를 입력하세요",
        AccountResult.InvalidEmail => "이메일 형식이 맞지 않습니다",
        AccountResult.InvalidPassword => "비밀번호는 8~30자,\n영문 대문자·소문자·숫자·기호를\n각각 1개 이상 넣어 주세요",
        AccountResult.PasswordMismatch => "비밀번호가 서로 다릅니다",
        AccountResult.InvalidNickname => "닉네임은 2~8자, 띄어쓰기 없이 입력하세요",
        AccountResult.BannedNickname => "닉네임에 쓸 수 없는 말이\n들어 있어요",
        AccountResult.WrongCredentials => "이메일 또는 비밀번호가 틀렸습니다",
        AccountResult.EmailInUse => "이미 가입된 이메일입니다",
        AccountResult.TooManyAttempts => "잠시 후 다시 시도하세요",
        AccountResult.ConnectionFailed => "서버에 연결하지 못했습니다",
        AccountResult.SessionExpired => "다시 로그인해 주세요",
        _ => string.Empty,
    };

    /// <summary>방 접속용 Unity 익명 로그인. 이미 했으면 바로 끝난다. 실패하면 예외가 난다.</summary>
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
        // 테스트용 버튼으로 로그인을 건너뛰면 닉네임이 없다.
        Nickname ??= CreateTemporaryNickname();
    }

    /// <summary>
    /// Firebase에 요청을 보내고 끝날 때까지 기다린다. 인터넷이 안 되거나 15초 동안 답이 없으면 예외가 난다.
    /// Firebase를 쓰는 코드는 모두 이 함수를 거친다.
    /// </summary>
    public static async Task SendAsync(Func<Task> request)
    {
        Task requestTask = CheckAndSendAsync(request);
        if (await Task.WhenAny(requestTask, Task.Delay(RequestTimeout)) != requestTask)
        {
            throw new TimeoutException("Firebase가 시간 안에 답하지 않음");
        }

        await requestTask;
    }

    // 로그아웃한 뒤에는 앞 계정의 자리에 적을 수 없다. 남은 저장을 먼저 끝낸다.
    private static async Task SignOutAsync()
    {
        Task saving = Task.WhenAll(PlayerRecord.WaitForSaveAsync(), LobbyPresence.Disconnect());
        // 인터넷이 끊겼으면 끝나지 않는다. 그때 로비 표시는 서버가 지운다.
        await Task.WhenAny(saving, Task.Delay(LogOutTimeout));
        FirebaseAuth.DefaultInstance.SignOut();
    }

    private static async Task CheckAndSendAsync(Func<Task> request)
    {
        // PC용 Firebase는 연결에 한 번 실패하면 인터넷이 돌아와도 답을 주지 않는다. 먼저 확인하고 부른다.
        if (!await CanReachServerAsync()) throw new InvalidOperationException("Firebase 서버에 닿지 않음");

        DependencyStatus status = await CheckDependenciesAsync();
        if (status != DependencyStatus.Available) throw new InvalidOperationException($"Firebase 준비 실패: {status}");

        await request();
    }

    // 확인하는 동안 다른 요청이 Firebase를 부르면 그 요청이 실패한다. 한 번만 확인하고, 실패했을 때만 다시 한다.
    private static Task<DependencyStatus> CheckDependenciesAsync()
    {
        bool isFailed = _dependencyCheck is { IsCompleted: true }
            && (!_dependencyCheck.IsCompletedSuccessfully || _dependencyCheck.Result != DependencyStatus.Available);
        if (_dependencyCheck == null || isFailed) _dependencyCheck = FirebaseApp.CheckAndFixDependenciesAsync();
        return _dependencyCheck;
    }

    private static AccountResult CheckSignUpInput(string email, string password, string passwordConfirm, string nickname)
    {
        if (string.IsNullOrWhiteSpace(email) || password.Length == 0) return AccountResult.EmptyField;
        if (!Regex.IsMatch(password, PasswordPattern)) return AccountResult.InvalidPassword;
        if (password != passwordConfirm) return AccountResult.PasswordMismatch;

        return CheckNickname(nickname);
    }

    // failureResult: Firebase가 이유를 알려 주지 않고 실패했을 때(AuthError.Failure)의 결과
    private static async Task<AccountResult> RunAsync(
        Func<FirebaseAuth, Task> request, AccountResult failureResult = AccountResult.ConnectionFailed)
    {
        try
        {
            await SendAsync(() => request(FirebaseAuth.DefaultInstance));
            return AccountResult.Success;
        }
        catch (Exception exception)
        {
            AccountResult result = ToResult(exception, failureResult);
            if (result == AccountResult.ConnectionFailed) Debug.LogWarning($"계정 서버 연결 실패: {exception}");
            return result;
        }
    }

    private static async Task<bool> CanReachServerAsync()
    {
        using UnityWebRequest request = UnityWebRequest.Head(ServerUrl);
        request.timeout = ReachTimeout;
        await request.SendWebRequest();
        // 서버가 오류 번호로 답해도 인터넷은 되는 것이다.
        return request.result != UnityWebRequest.Result.ConnectionError;
    }

    private static AccountResult ToResult(Exception exception, AccountResult failureResult)
    {
        if (exception is not FirebaseException firebaseException) return AccountResult.ConnectionFailed;

        return (AuthError)firebaseException.ErrorCode switch
        {
            // 없는 이메일인지 틀린 비밀번호인지 나누어 알려 주지 않는다.
            AuthError.WrongPassword or AuthError.UserNotFound or AuthError.InvalidCredential => AccountResult.WrongCredentials,
            // PC용 Firebase는 틀린 비밀번호와 없는 이메일을 이 값으로 준다 (14.3.0에서 확인).
            AuthError.Failure => failureResult,
            AuthError.EmailAlreadyInUse => AccountResult.EmailInUse,
            AuthError.InvalidEmail => AccountResult.InvalidEmail,
            AuthError.WeakPassword => AccountResult.InvalidPassword,
            AuthError.TooManyRequests => AccountResult.TooManyAttempts,
            _ => AccountResult.ConnectionFailed,
        };
    }

    // RunAsync가 SessionExpired로 바꾼다.
    private static FirebaseException CreateSessionException() => new((int)AuthError.Failure, "남아 있는 로그인을 쓸 수 없음");

    private static async Task LoadUserAsync(FirebaseUser user)
    {
        UserId = user.UserId;
        Nickname = user.DisplayName;
        // 가입할 때 닉네임 저장만 실패한 계정이다. 임시 닉네임이라도 채워 둔다.
        if (string.IsNullOrEmpty(Nickname)) await SaveNicknameAsync(user, CreateTemporaryNickname());
    }

    // 계정은 이미 만들어졌으므로 저장에 실패해도 로그인은 계속한다. 다음 로그인 때 다시 채운다.
    private static async Task SaveNicknameAsync(FirebaseUser user, string nickname)
    {
        Nickname = nickname;
        try
        {
            await user.UpdateUserProfileAsync(new UserProfile { DisplayName = nickname });
        }
        catch (FirebaseException exception)
        {
            Debug.LogWarning($"닉네임 저장 실패: {exception}");
        }
    }

    private static string CreateTemporaryNickname() => $"플레이어{Random.Range(NicknameNumberMin, NicknameNumberMax + 1)}";

    private static InitializationOptions CreateOptions()
    {
        InitializationOptions options = new();
        // 한 PC의 Play Mode 플레이어들이 같은 계정이 되면 같은 방에 들어갈 수 없다. 가상 플레이어의 ID로 계정을 나눈다.
        string virtualPlayerId = GetVirtualPlayerId();
        if (virtualPlayerId != null) options.SetProfile(virtualPlayerId);
        return options;
    }

    // 에디터의 가상 플레이어(Multiplayer Play Mode)면 그 ID, 아니면 null.
    private static string GetVirtualPlayerId()
    {
#if UNITY_EDITOR
        // 가상 플레이어는 자기 폴더(Library/VP/<ID>)에서 실행된다.
        System.IO.DirectoryInfo projectFolder = System.IO.Directory.GetParent(Application.dataPath);
        if (projectFolder.Parent.Name == "VP") return projectFolder.Name;
#endif
        return null;
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

/// <summary>프로필 한 명분. 로비의 프로필 칸과 프로필 팝업이 보여 준다.</summary>
public readonly struct PlayerProfileData
{
    public PlayerProfileData(string nickname, CharacterType character, string intro)
    {
        Nickname = nickname;
        Character = character;
        Intro = intro;
    }

    /// <summary>닉네임</summary>
    public string Nickname { get; }

    /// <summary>대표 캐릭터. None은 없다. 게임에서 쓸 캐릭터는 대기실에서 따로 고른다.</summary>
    public CharacterType Character { get; }

    /// <summary>한 줄 소개. 안 썼으면 빈 글자다.</summary>
    public string Intro { get; }
}

/// <summary>
/// 프로필을 Firebase Realtime Database에 저장하고 읽는다. 저장 위치는 users/(계정 ID)/profile이다.
/// 닉네임은 계정에 있는 것이 기준이다. 남의 계정은 읽을 수 없어서 여기에도 똑같이 적어 둔다.
/// </summary>
public static class PlayerProfile
{
    /// <summary>한 줄 소개 최대 글자 수 (자)</summary>
    public const int MaxIntroLength = 20;

    private const CharacterType DefaultCharacter = CharacterType.Blaze;
    private const string NicknameKey = "nickname";
    private const string CharacterKey = "character";
    private const string IntroKey = "intro";

    /// <summary>한 번도 저장하지 않은 사람의 프로필.</summary>
    public static PlayerProfileData CreateDefault(string nickname) => new(nickname, DefaultCharacter, string.Empty);

    /// <summary>계정의 프로필을 읽는다. 실패하면 null이다. 예외는 나지 않는다.</summary>
    public static async Task<PlayerProfileData?> LoadAsync(string userId)
    {
        try
        {
            DataSnapshot snapshot = null;
            await PlayerAccount.SendAsync(async () => snapshot = await GetReference(userId).GetValueAsync());
            return Read(snapshot);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"프로필 읽기 실패: {exception}");
            return null;
        }
    }

    /// <summary>
    /// 계정의 프로필을 받기 시작한다. 처음 한 번과 바뀔 때마다 onChanged를 부른다. 돌려준 함수를 부르면 멈춘다.
    /// Firebase가 준비된 뒤에만 부른다.
    /// </summary>
    public static Action Listen(string userId, Action<PlayerProfileData> onChanged)
    {
        DatabaseReference reference = GetReference(userId);
        bool isStopped = false;
        reference.ValueChanged += HandleValueChanged;
        return () =>
        {
            isStopped = true;
            reference.ValueChanged -= HandleValueChanged;
        };

        void HandleValueChanged(object sender, ValueChangedEventArgs args)
        {
            // 멈춘 뒤에 늦게 온 값이다.
            if (isStopped) return;
            if (args.DatabaseError == null) onChanged(Read(args.Snapshot));
            else Debug.LogWarning($"프로필 받기 실패: {args.DatabaseError.Message}");
        }
    }

    /// <summary>내 프로필을 읽는다. 저장된 닉네임이 계정과 다르면 계정에 맞춰 고친다. 로그인한 뒤에만 부른다.</summary>
    public static async Task<PlayerProfileData?> LoadMineAsync()
    {
        string userId = PlayerAccount.UserId;
        PlayerProfileData? loaded = await LoadAsync(userId);
        // 읽는 동안 로그아웃했으면 고치지 않는다. 다른 계정에 앞 계정의 프로필을 적을 수 있다.
        if (PlayerAccount.UserId != userId) return loaded;
        if (loaded is not { } saved || saved.Nickname == PlayerAccount.Nickname) return loaded;

        // 프로필이 생기기 전에 가입했거나, 닉네임만 바뀌고 프로필 저장은 실패한 사람이다.
        PlayerProfileData profile = new(PlayerAccount.Nickname, saved.Character, saved.Intro);
        _ = TryWriteAsync(profile);
        return profile;
    }

    /// <summary>내 프로필을 저장하고 계정의 닉네임도 바꾼다. 실패하면 false다. 예외는 나지 않는다. 로그인한 뒤에만 부른다.</summary>
    public static async Task<bool> SaveAsync(PlayerProfileData profile)
    {
        try
        {
            // 닉네임을 먼저 바꾼다. 여기서 실패하면 아무것도 바뀌지 않는다.
            await PlayerAccount.ChangeNicknameAsync(profile.Nickname);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"닉네임 변경 실패: {exception}");
            return false;
        }
        return await TryWriteAsync(profile);
    }

    private static async Task<bool> TryWriteAsync(PlayerProfileData profile)
    {
        string userId = PlayerAccount.UserId;
        Dictionary<string, object> values = new()
        {
            [NicknameKey] = profile.Nickname,
            [CharacterKey] = (int)profile.Character,
            [IntroKey] = profile.Intro,
        };
        try
        {
            await PlayerAccount.SendAsync(() => GetReference(userId).UpdateChildrenAsync(values));
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"프로필 저장 실패: {exception}");
            return false;
        }
    }

    private static PlayerProfileData Read(DataSnapshot snapshot)
    {
        CharacterType character = (CharacterType)Convert.ToByte(snapshot.Child(CharacterKey).Value ?? (byte)DefaultCharacter);
        if (character is < CharacterType.Blaze or > CharacterType.Glitch) character = DefaultCharacter;
        string nickname = snapshot.Child(NicknameKey).Value as string ?? string.Empty;
        string intro = snapshot.Child(IntroKey).Value as string ?? string.Empty;
        return new PlayerProfileData(nickname, character, intro);
    }

    private static DatabaseReference GetReference(string userId) =>
        FirebaseDatabase.DefaultInstance.GetReference($"users/{userId}/profile");
}

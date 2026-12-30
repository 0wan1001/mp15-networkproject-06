using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>친구 목록의 한 줄이 어느 목록의 것인지. 보이는 버튼이 달라진다.</summary>
public enum FriendRowType
{
    Request,
    Friend,
    Block,
}

/// <summary>친구 목록 팝업의 한 줄. 친구, 받은 요청, 차단한 사람이 같이 쓴다. FriendsPopup이 만들고 채운다.</summary>
public class FriendRowUI : MonoBehaviour
{
    [Header("내용")]
    [Tooltip("얼굴과 닉네임 버튼. 누르면 프로필이 열린다")]
    [SerializeField] private Button _profileButton;
    [Tooltip("대표 캐릭터 얼굴. 불러오기 전에는 끈다")]
    [SerializeField] private Image _faceImage;
    [Tooltip("얼굴 그림. 순서가 CharacterType과 같다 (블레이즈, 닥터 스플래시, 헥스, 글리치)")]
    [SerializeField] private Sprite[] _faceSprites;
    [Tooltip("닉네임 글자")]
    [SerializeField] private Text _nicknameText;
    [Tooltip("#숫자 글자")]
    [SerializeField] private Text _numberText;

    [Header("받은 요청")]
    [Tooltip("수락 버튼")]
    [SerializeField] private Button _acceptButton;
    [Tooltip("거절 버튼")]
    [SerializeField] private Button _rejectButton;

    [Header("내 친구")]
    [Tooltip("삭제 버튼")]
    [SerializeField] private Button _removeButton;
    [Tooltip("차단 버튼")]
    [SerializeField] private Button _blockButton;

    [Header("차단 목록")]
    [Tooltip("차단 해제 버튼")]
    [SerializeField] private Button _unblockButton;

    /// <summary>이 줄의 사람 (계정 ID)</summary>
    public string UserId { get; private set; }

    /// <summary>불러온 닉네임. 못 불러왔으면 대신 쓸 말이다.</summary>
    public string Nickname => _nicknameText.text.Length > 0 ? _nicknameText.text : "알 수 없음";

    public event Action<FriendRowUI> OnProfileClicked;
    public event Action<FriendRowUI> OnAcceptClicked;
    public event Action<FriendRowUI> OnRejectClicked;
    public event Action<FriendRowUI> OnRemoveClicked;
    public event Action<FriendRowUI> OnBlockClicked;
    public event Action<FriendRowUI> OnUnblockClicked;

    private void Awake()
    {
        _profileButton.onClick.AddListener(() => OnProfileClicked?.Invoke(this));
        _acceptButton.onClick.AddListener(() => OnAcceptClicked?.Invoke(this));
        _rejectButton.onClick.AddListener(() => OnRejectClicked?.Invoke(this));
        _removeButton.onClick.AddListener(() => OnRemoveClicked?.Invoke(this));
        _blockButton.onClick.AddListener(() => OnBlockClicked?.Invoke(this));
        _unblockButton.onClick.AddListener(() => OnUnblockClicked?.Invoke(this));
    }

    /// <summary>누구의 줄인지 정하고 맞는 버튼만 켠다. 닉네임과 얼굴은 ShowProfile로 채운다.</summary>
    public void Show(string userId, FriendRowType type)
    {
        UserId = userId;
        _acceptButton.gameObject.SetActive(type == FriendRowType.Request);
        _rejectButton.gameObject.SetActive(type == FriendRowType.Request);
        _removeButton.gameObject.SetActive(type == FriendRowType.Friend);
        _blockButton.gameObject.SetActive(type == FriendRowType.Friend);
        _unblockButton.gameObject.SetActive(type == FriendRowType.Block);
        _faceImage.enabled = false;
        _nicknameText.text = string.Empty;
        _numberText.text = "불러오는 중...";
        // 닉네임을 모르는 채로 프로필이나 확인창을 열지 않게 한다.
        SetInteractable(false);
    }

    /// <summary>불러온 프로필과 숫자를 보여 준다. 못 불러온 것은 null이다.</summary>
    public void ShowProfile(PlayerProfileData? profile, string number)
    {
        SetInteractable(true);
        _faceImage.enabled = profile != null;
        if (profile is { } loaded) _faceImage.sprite = _faceSprites[(int)loaded.Character - 1];
        _nicknameText.text = profile?.Nickname ?? string.Empty;
        if (profile == null) _numberText.text = "불러오지 못했어요";
        else _numberText.text = number == null ? string.Empty : $"#{number}";
    }

    private void SetInteractable(bool isInteractable)
    {
        _profileButton.interactable = isInteractable;
        _removeButton.interactable = isInteractable;
        _blockButton.interactable = isInteractable;
    }
}

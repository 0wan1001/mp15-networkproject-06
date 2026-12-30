using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 로비 오른쪽에 열리는 친구 목록. 친구 찾기, 받은 요청, 내 친구, 차단 목록을 보여 준다.
/// 목록은 FriendService가 갖고 있고, 바뀌면 다시 그린다. LobbyUI가 연다.
/// </summary>
public class FriendsPopup : MonoBehaviour
{
    [Tooltip("팝업 전체. 처리 중에 버튼을 한꺼번에 잠근다")]
    [SerializeField] private CanvasGroup _group;
    [Tooltip("닫기 버튼 (X)")]
    [SerializeField] private Button _closeButton;

    [Header("탭")]
    [Tooltip("내 친구 탭 버튼")]
    [SerializeField] private Button _friendsTab;
    [Tooltip("차단 목록 탭 버튼")]
    [SerializeField] private Button _blocksTab;
    [Tooltip("고른 탭 그림")]
    [SerializeField] private Sprite _selectedTab;
    [Tooltip("고르지 않은 탭 그림")]
    [SerializeField] private Sprite _normalTab;
    [Tooltip("고른 탭 글자 색")]
    [SerializeField] private Color _selectedTabColor = Color.black;
    [Tooltip("고르지 않은 탭 글자 색")]
    [SerializeField] private Color _normalTabColor = Color.white;

    [Header("친구 찾기")]
    [Tooltip("찾기 칸 전체. 내 친구 탭에서만 켠다")]
    [SerializeField] private GameObject _search;
    [Tooltip("닉네임#숫자 입력칸")]
    [SerializeField] private InputField _tagInput;
    [Tooltip("친구 요청 버튼")]
    [SerializeField] private Button _requestButton;

    [Header("목록")]
    [Tooltip("처리 결과와 목록을 못 보여 주는 이유")]
    [SerializeField] private Text _messageText;
    [Tooltip("줄이 쌓이는 스크롤 영역")]
    [SerializeField] private ScrollRect _scroll;
    [Tooltip("받은 요청 5 같은 제목의 원본. 꺼 두고 복사해서 쓴다")]
    [SerializeField] private Text _headerPrefab;
    [Tooltip("한 줄 프리팹")]
    [SerializeField] private FriendRowUI _rowPrefab;
    [Tooltip("차단 목록 탭에서만 켜는 설명 글자")]
    [SerializeField] private GameObject _blocksHint;

    [Header("다른 팝업")]
    [Tooltip("유저 프로필 팝업")]
    [SerializeField] private UserProfilePopup _profilePopup;
    [Tooltip("삭제와 차단을 한 번 더 묻는 팝업")]
    [SerializeField] private ConfirmPopup _confirmPopup;
    [Tooltip("안내 팝업. 이 위에 뜰 수 있어서, 열려 있으면 ESC로 아무것도 닫지 않는다")]
    [SerializeField] private NoticePopup _noticePopup;

    // 이번에 열고 나서 불러온 사람들 (계정 ID, 프로필과 숫자). 목록이 바뀔 때마다 다시 읽지 않기 위해 둔다.
    private readonly Dictionary<string, Task<(PlayerProfileData? Profile, string Number)>> _loadings = new();

    private bool _isBlocksTab;

    private void Awake()
    {
        _closeButton.onClick.AddListener(Close);
        _friendsTab.onClick.AddListener(() => SelectTab(false));
        _blocksTab.onClick.AddListener(() => SelectTab(true));
        _requestButton.onClick.AddListener(SendRequest);
        _tagInput.onSubmit.AddListener(_ => SendRequest());
        // 닉네임, #, 숫자 네 자리
        _tagInput.characterLimit = PlayerAccount.MaxNicknameLength + 5;
    }

    private void OnEnable() => FriendService.OnChanged += Refresh;

    private void OnDisable() => FriendService.OnChanged -= Refresh;

    // 환경 설정(LobbySettingsUI)도 Update에서 ESC를 본다. 여기서 먼저 닫으면 같은 ESC로 설정이 열리므로 나중에 닫는다.
    private void LateUpdate()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
        if (_noticePopup.gameObject.activeSelf) return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (_confirmPopup.gameObject.activeSelf) _confirmPopup.Close();
        else if (_profilePopup.gameObject.activeSelf) _profilePopup.Close();
        else if (selected == _tagInput.gameObject) EventSystem.current.SetSelectedGameObject(null);
        else Close();
    }

    /// <summary>내 친구 탭으로 연다. 앞에서 연결하지 못했으면 다시 해 본다.</summary>
    public async void Open()
    {
        _loadings.Clear();
        _tagInput.text = string.Empty;
        gameObject.SetActive(true);
        // 친구 버튼이 골라진 채로 남으면 엔터키로 다시 눌린다.
        EventSystem.current.SetSelectedGameObject(null);

        Task connecting = FriendService.ConnectAsync();
        SelectTab(false);
        if (FriendService.IsConnected || PlayerAccount.UserId == null) return;

        _messageText.text = "불러오는 중...";
        await connecting;
        if (this != null) _messageText.text = FriendService.IsConnected ? string.Empty : "친구 목록을 불러오지 못했어요";
    }

    private void Close() => gameObject.SetActive(false);

    private void SelectTab(bool isBlocksTab)
    {
        _isBlocksTab = isBlocksTab;
        ShowTab(_friendsTab, !isBlocksTab);
        ShowTab(_blocksTab, isBlocksTab);
        _search.SetActive(!isBlocksTab);
        _blocksHint.SetActive(isBlocksTab);
        if (PlayerAccount.UserId == null) _messageText.text = "로그인해야 친구를 만들 수 있어요";
        // 연결하지 못했으면 이유를 그대로 둔다.
        else if (FriendService.IsConnected) _messageText.text = string.Empty;
        _scroll.verticalNormalizedPosition = 1f;
        Refresh();
    }

    private void ShowTab(Button tab, bool isSelected)
    {
        tab.image.sprite = isSelected ? _selectedTab : _normalTab;
        tab.GetComponentInChildren<Text>().color = isSelected ? _selectedTabColor : _normalTabColor;
    }

    private void Refresh()
    {
        bool isConnected = FriendService.IsConnected;
        _tagInput.interactable = isConnected;
        _requestButton.interactable = isConnected;
        foreach (Transform child in _scroll.content) Destroy(child.gameObject);
        if (!isConnected) return;

        if (_isBlocksTab)
        {
            AddRows("차단한 유저", FriendService.Blocks, FriendRowType.Block);
            return;
        }
        List<string> requests = FriendService.Requests.ToList();
        if (requests.Count > 0) AddRows("받은 요청", requests, FriendRowType.Request);
        AddRows("내 친구", FriendService.Friends, FriendRowType.Friend);
    }

    private void AddRows(string title, IReadOnlyCollection<string> userIds, FriendRowType type)
    {
        Text header = Instantiate(_headerPrefab, _scroll.content);
        header.text = $"{title} {userIds.Count}";
        header.gameObject.SetActive(true);
        foreach (string userId in userIds)
        {
            FriendRowUI row = Instantiate(_rowPrefab, _scroll.content);
            row.Show(userId, type);
            row.OnProfileClicked += OpenProfile;
            row.OnAcceptClicked += clicked => Run(FriendService.AcceptAsync(clicked.UserId), "친구가 됐어요");
            row.OnRejectClicked += clicked => Run(FriendService.RejectAsync(clicked.UserId), "요청을 거절했어요");
            row.OnRemoveClicked += AskRemove;
            row.OnBlockClicked += AskBlock;
            row.OnUnblockClicked += clicked => Run(FriendService.UnblockAsync(clicked.UserId), "차단을 풀었어요");
            LoadRow(row);
        }
    }

    private async void LoadRow(FriendRowUI row)
    {
        if (!_loadings.TryGetValue(row.UserId, out Task<(PlayerProfileData? Profile, string Number)> loading))
        {
            loading = LoadAsync(row.UserId);
            _loadings[row.UserId] = loading;
        }
        (PlayerProfileData? profile, string number) = await loading;
        // 기다리는 동안 목록을 다시 그렸을 수 있다.
        if (row != null) row.ShowProfile(profile, number);
    }

    private static async Task<(PlayerProfileData? Profile, string Number)> LoadAsync(string userId)
    {
        Task<PlayerProfileData?> profile = PlayerProfile.LoadAsync(userId);
        Task<string> number = FriendService.LoadNumberAsync(userId);
        return (await profile, await number);
    }

    // 실패는 FriendService가 결과 값으로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void SendRequest()
    {
        // 엔터키로 보냈으면 입력칸이 골라진 채로 남는다.
        EventSystem.current.SetSelectedGameObject(null);
        if (!_group.interactable || string.IsNullOrWhiteSpace(_tagInput.text)) return;

        _group.interactable = false;
        _messageText.text = "찾는 중...";
        FriendResult result = await FriendService.RequestByTagAsync(_tagInput.text);
        if (this == null) return;

        _group.interactable = true;
        _messageText.text = FriendService.GetMessage(result);
        if (result is FriendResult.Requested or FriendResult.Accepted) _tagInput.text = string.Empty;
    }

    private void OpenProfile(FriendRowUI row) => _profilePopup.Open(row.UserId, row.Nickname);

    private void AskRemove(FriendRowUI row)
    {
        string userId = row.UserId;
        _confirmPopup.Open("친구 삭제", UserProfilePopup.GetRemoveQuestion(row.Nickname), "삭제",
            () => Run(FriendService.RemoveAsync(userId), "친구를 삭제했어요"));
    }

    private void AskBlock(FriendRowUI row)
    {
        string userId = row.UserId;
        _confirmPopup.Open("유저 차단", UserProfilePopup.GetBlockQuestion(row.Nickname), "차단",
            () => Run(FriendService.BlockAsync(userId), "차단했어요"));
    }

    private async void Run(Task<bool> request, string doneMessage)
    {
        _group.interactable = false;
        _messageText.text = "처리 중...";
        bool isDone = await request;
        if (this == null) return;

        _group.interactable = true;
        _messageText.text = isDone ? doneMessage : FriendService.GetMessage(FriendResult.Failed);
    }
}

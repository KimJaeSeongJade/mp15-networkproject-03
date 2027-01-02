using System;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

// 서비스와 게임 흐름을 만들어 연결하고, 씬이 바뀌어도 게임이 끝날 때까지 유지한다.
// 씬의 루트 오브젝트에 붙인다.
public class GameBootstrap : MonoBehaviour
{
    private const string DevelopmentProfilePrefix = "dev-";
    private const string DefaultPlayerName = "Player1";

    [Tooltip("익명으로 로그인한다. Editor와 Development 빌드에서만 동작한다.")]
    [SerializeField] private bool _useDevelopmentLogin;

    [Tooltip("로그인, 로비로 이어지는 정식 게임 흐름을 시작한다. 개인 시험 씬에서는 끈다.")]
    [SerializeField] private bool _startGameFlow = true;

    [Tooltip("세션의 첫 판정 담당이 만드는 참가자 목록")]
    [SerializeField] private PlayerRegistry _playerRegistryPrefab;

    public static GameBootstrap Instance { get; private set; }

    // 개발용 플레이어 번호. 로그인 프로필과 같은 실행 이름의 끝 숫자이고, 숫자가 없으면 1이다.
    // 메인 Editor는 1, Multiplayer Play Mode의 "Player 2"는 2가 된다.
    public static int DevelopmentPlayerNumber
    {
        get
        {
            Match number = Regex.Match(GetDevelopmentPlayerName(), "[1-9][0-9]?$");
            return number.Success ? int.Parse(number.Value) : 1;
        }
    }

    public IAuthService AuthService { get; private set; }

    public SessionManager SessionManager { get; private set; }

    // 게임 흐름을 끄면 null이다.
    public GameFlowManager FlowManager { get; private set; }

    // UGS를 초기화한다. 로그인하기 전에 부른다. 이미 끝났으면 바로 돌아오고, 실패했으면 다시 불러 재시도한다.
    // 초기화는 취소할 수 없다. 이어서 부르는 SignInAsync에 요청 토큰을 넘기면, 그사이 취소된 로그인은 시작되지 않는다.
    public async UniTask InitializeAsync()
    {
        InitializationOptions options = new();
        options.SetProfile(DevelopmentProfilePrefix + GetDevelopmentPlayerName());
        await UnityServices.InitializeAsync(options);
    }

    private void Awake()
    {
        // 시작 씬으로 돌아오면 하나가 더 생긴다. 먼저 있던 쪽을 남긴다.
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (!_useDevelopmentLogin || !Debug.isDebugBuild)
        {
            Debug.LogError("사용할 수 있는 로그인 방식이 없습니다. 개발용 로그인은 Editor와 Development 빌드에서만 켤 수 있습니다.");
            return;
        }

        AuthService = new AnonymousAuthService();
        SessionManager = new SessionManager();
        SessionManager.StateChanged += OnSessionStateChanged;
        SessionManager.JudgeChanged += OnJudgeChanged;

        if (_startGameFlow)
        {
            FlowManager = new GameFlowManager(new LoginState(AuthService), new MainLobbyState(AuthService));
        }
    }

    private void Start()
    {
        FlowManager?.Start(GameFlow.Login);
    }

    private void Update()
    {
        FlowManager?.Tick(Time.deltaTime);
    }

    private void OnDestroy()
    {
        // 중복으로 생겨 바로 지워진 쪽은 정리할 것이 없다.
        if (Instance != this)
        {
            return;
        }

        FlowManager?.Dispose();
        // 세션에서 나가려면 로그인이 유지되어 있어야 하므로 인증보다 먼저 정리한다.
        SessionManager?.Dispose();
        AuthService?.Dispose();
        Instance = null;
    }

    // 참가자 목록은 세션에 들어온 순간에만 만든다. 늦게 들어온 사람은 접속이 끝나기 전에 기존 목록을 받는다.
    private void OnSessionStateChanged(SessionConnectionState state)
    {
        if (state == SessionConnectionState.Connected && SessionManager.IsJudge && PlayerRegistry.Instance == null)
        {
            Instantiate(_playerRegistryPrefab).NetworkObject.Spawn();
        }
    }

    // 이어받았는데 목록이 없으면 팀 정보를 잃은 것이다. 빈 목록으로 덮지 않고 알린다.
    private void OnJudgeChanged(bool isJudge)
    {
        if (isJudge && PlayerRegistry.Instance == null)
        {
            Debug.LogError("판정 담당을 이어받았지만 PlayerRegistry가 없습니다. 팀 정보가 이어지지 않았습니다.", this);
        }
    }

    // 한 PC에서 띄운 사람을 구분하는 이름. 사람마다 다른 계정이 되도록 프로필을 나누는 데 쓴다.
    // Multiplayer Play Mode는 실행 인자 -name에 "Player 2"처럼 넘긴다. 프로필 이름에는 공백을 쓸 수 없어 뺀다.
    private static string GetDevelopmentPlayerName()
    {
        string[] arguments = Environment.GetCommandLineArgs();
        int nameIndex = Array.IndexOf(arguments, "-name") + 1;
        bool hasName = nameIndex > 0 && nameIndex < arguments.Length;

        return hasName ? arguments[nameIndex].Replace(" ", string.Empty) : DefaultPlayerName;
    }
}

using Unity.Netcode;
using UnityEngine;

// 개발용 스폰. 세션에 접속하면 내 슬롯의 Player Prefab을 이 오브젝트 위치에 내 소유로 만든다.
// 정식 팀, 짝, 캐릭터 배정과는 관계없다. GameBootstrap과 같은 오브젝트에 붙인다.
public class DevPlayerSpawner : MonoBehaviour
{
    private const int MaxSlot = 8;
    private const float SlotSpacing = 2f;

    [Tooltip("위에서부터 1번 슬롯이다. 메인 Editor가 1번, MPPM의 Player 2가 2번을 쓴다. 최대 8개.")]
    [SerializeField] private NetworkObject[] _playerPrefabs;

    [Tooltip("여러 PC가 함께 접속할 때 슬롯이 겹치지 않게 더하는 수. 예: 둘째 PC는 4")]
    [Min(0)]
    [SerializeField] private int _slotOffset;

    private SessionManager _sessionManager;

    // 내가 쓰는 슬롯 번호. 1부터 시작한다.
    public int Slot => GameBootstrap.DevelopmentPlayerNumber + _slotOffset;

    private void Awake()
    {
        enabled = Debug.isDebugBuild;
    }

    private void Start()
    {
        // 중복으로 배치되어 곧 지워질 쪽은 스폰하지 않는다.
        if (GetComponent<GameBootstrap>() != GameBootstrap.Instance)
        {
            return;
        }

        _sessionManager = GameBootstrap.Instance.SessionManager;
        _sessionManager.StateChanged += OnSessionStateChanged;
        // 구독하기 전에 이미 접속되어 있을 수 있다.
        OnSessionStateChanged(_sessionManager.State);
    }

    private void OnDestroy()
    {
        if (_sessionManager != null)
        {
            _sessionManager.StateChanged -= OnSessionStateChanged;
        }
    }

    private void OnSessionStateChanged(SessionConnectionState state)
    {
        // 내 캐릭터가 이미 있으면 다시 만들지 않는다.
        if (state == SessionConnectionState.Connected && NetworkManager.Singleton.LocalClient.PlayerObject == null)
        {
            SpawnPlayer();
        }
    }

    private void SpawnPlayer()
    {
        int index = Slot - 1;

        if (Slot < 1 || Slot > MaxSlot)
        {
            Debug.LogError($"{Slot}번 슬롯은 쓸 수 없습니다. 슬롯은 1~{MaxSlot}번입니다.", this);
            return;
        }

        if (index >= _playerPrefabs.Length || _playerPrefabs[index] == null)
        {
            Debug.LogError($"{Slot}번 슬롯에 Player Prefab이 없습니다.", this);
            return;
        }

        Vector3 position = transform.position + transform.right * (index * SlotSpacing);
        NetworkObject player = Instantiate(_playerPrefabs[index], position, transform.rotation);
        player.SpawnAsPlayerObject(NetworkManager.Singleton.LocalClientId);
    }
}

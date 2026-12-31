using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

// 개인 Test Scene에서 이동을 확인하는 용도다. 정식 접속 코드가 나오면 지운다.
public class PlayerTestStarter : MonoBehaviour
{
    [SerializeField] private NetworkManager _networkManager;
    [SerializeField] private Button _hostButton;
    [SerializeField] private Button _clientButton;
    [SerializeField] private Vector3 _spawnPosition = new Vector3(0f, 1f, 0f);
    [Header("플레이어끼리 겹치지 않게 띄우는 간격(m)")]
    [SerializeField] private float _spawnSpacing = 2f;
    [Header("움직이지 않는 시험용 짝. 혼자일 때만 쓴다. 비우거나 오브젝트를 끄면 사슬 없이 시작한다")]
    [SerializeField] private Transform _chainTestPartner;

    private void OnEnable()
    {
        _hostButton.onClick.AddListener(StartHost);
        _clientButton.onClick.AddListener(StartClient);
        _networkManager.OnClientConnectedCallback += ConnectTestChain;
    }

    private void OnDisable()
    {
        _hostButton.onClick.RemoveListener(StartHost);
        _clientButton.onClick.RemoveListener(StartClient);

        // Play를 끝낼 때는 NetworkManager가 먼저 사라질 수 있다.
        if (_networkManager != null)
        {
            _networkManager.OnClientConnectedCallback -= ConnectTestChain;
        }
    }

    // 호스트에서는 누가 접속할 때마다, 클라이언트에서는 내가 접속했을 때 불린다.
    // 그래서 두 번째 사람이 들어오면 양쪽 창에서 한 번씩 실행되어 서로 연결된다.
    private void ConnectTestChain(ulong clientId)
    {
        NetworkObject myPlayer = _networkManager.LocalClient.PlayerObject;
        Transform partner = FindOtherPlayer(myPlayer);

        if (partner == null && _chainTestPartner != null && _chainTestPartner.gameObject.activeInHierarchy)
        {
            partner = _chainTestPartner;
        }

        myPlayer.GetComponent<ChainConstraint>().SetPartner(partner);
    }

    // 2명 시험용이라 나 말고 처음 찾은 사람을 짝으로 본다. 정식 짝 정보가 나오면 바꾼다.
    private Transform FindOtherPlayer(NetworkObject myPlayer)
    {
        foreach (NetworkObject player in _networkManager.SpawnManager.PlayerObjects)
        {
            if (player != myPlayer)
            {
                return player.transform;
            }
        }

        return null;
    }

    private void StartHost()
    {
        SetConnectionApproval();
        HideButtonsIfStarted(_networkManager.StartHost());
    }

    private void StartClient()
    {
        SetConnectionApproval();
        HideButtonsIfStarted(_networkManager.StartClient());
    }

    // 이 설정은 호스트와 클라이언트가 같아야 접속된다.
    private void SetConnectionApproval()
    {
        _networkManager.NetworkConfig.ConnectionApproval = true;
        _networkManager.ConnectionApprovalCallback = ApproveConnection;
    }

    private void HideButtonsIfStarted(bool isStarted)
    {
        _hostButton.gameObject.SetActive(!isStarted);
        _clientButton.gameObject.SetActive(!isStarted);
    }

    // 접속 요청마다 호스트에서 실행된다. 승인하면 NetworkManager가 Player Prefab을 스폰한다.
    private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
        NetworkManager.ConnectionApprovalResponse response)
    {
        int playerCount = _networkManager.ConnectedClientsIds.Count;

        response.Approved = true;
        response.CreatePlayerObject = true;
        response.Position = _spawnPosition + Vector3.right * (_spawnSpacing * playerCount);
    }
}

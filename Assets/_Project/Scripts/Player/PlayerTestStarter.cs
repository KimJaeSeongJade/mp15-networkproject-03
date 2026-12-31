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

    private void OnEnable()
    {
        _hostButton.onClick.AddListener(StartHost);
        _clientButton.onClick.AddListener(StartClient);
    }

    private void OnDisable()
    {
        _hostButton.onClick.RemoveListener(StartHost);
        _clientButton.onClick.RemoveListener(StartClient);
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

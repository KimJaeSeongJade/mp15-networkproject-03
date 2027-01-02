using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

// 룸에서 내 팀이 정해지면 내 캐릭터를 팀 자리에 만들고, 맵 밖으로 떨어지면 그 자리로 되돌린다.
// 판정 담당이면 룸의 레디 상태도 만든다.
// 각자 자기 캐릭터만 다루므로 네트워크 오브젝트가 아니다. 결과 위치는 NetworkTransform이 알린다.
public class RoomSpawner : MonoBehaviour
{
    private const int SeatsPerTeam = 2;

    [SerializeField] private NetworkObject _playerPrefab;
    [SerializeField] private ReadyState _readyStatePrefab;
    [Tooltip("1팀의 두 자리, 2팀의 두 자리 순서로 넣는다")]
    [SerializeField] private Transform[] _seats;
    [Tooltip("자리 바닥에서 캐릭터 기준점까지의 높이(m). 기준점이 발이면 0이다")]
    [Min(0f)]
    [SerializeField] private float _pivotHeight = 1f;
    [Tooltip("캐릭터가 이 높이(Y)보다 내려가면 맵 밖으로 떨어진 것으로 본다. 사슬로 매달린 짝보다 낮게 둔다")]
    [SerializeField] private float _fallHeight = -10f;

    private NetworkObject _player;
    private Transform _seat;

    private void OnEnable()
    {
        PlayerRegistry.PlayerChanged += OnPlayerChanged;
        // 경기를 마치고 돌아왔을 때처럼 팀이 이미 정해져 있으면 알림이 오지 않는다.
        TrySpawnReadyState();
        TryPlacePlayer();
    }

    private void OnDisable()
    {
        PlayerRegistry.PlayerChanged -= OnPlayerChanged;
    }

    private void FixedUpdate()
    {
        // 세션에서 나가면 캐릭터가 사라지므로 매번 확인한다.
        if (_player != null && _player.transform.position.y < _fallHeight)
        {
            MoveToSeat();
        }
    }

    private void OnPlayerChanged(PlayerEvent playerEvent, PlayerInfo player)
    {
        TrySpawnReadyState();
        TryPlacePlayer();
    }

    // 레디 상태는 판정 담당이 하나만 만든다. 늦게 들어온 사람은 접속할 때 기존 것을 받는다.
    private void TrySpawnReadyState()
    {
        if (ReadyState.Instance == null && PlayerRegistry.Instance != null && PlayerRegistry.Instance.HasAuthority)
        {
            Instantiate(_readyStatePrefab).NetworkObject.Spawn(destroyWithScene: true);
        }
    }

    // 내 팀이 정해졌으면 자리에 세운다. 캐릭터가 이미 있으면 자리로 옮기기만 한다.
    private void TryPlacePlayer()
    {
        if (_player != null || PlayerRegistry.Instance == null || !TryGetSeatIndex(PlayerRegistry.Instance, out int seatIndex))
        {
            return;
        }

        _seat = _seats[seatIndex];
        _player = NetworkManager.Singleton.LocalClient.PlayerObject;

        if (_player != null)
        {
            MoveToSeat();
            return;
        }

        _player = Instantiate(_playerPrefab, GetSeatPosition(), _seat.rotation);
        _player.SpawnAsPlayerObject(NetworkManager.Singleton.LocalClientId);
    }

    // 모두가 같은 목록을 보므로, 목록에서 짝보다 앞에 있으면 팀의 첫째 자리, 뒤에 있으면 둘째 자리를 쓴다.
    private static bool TryGetSeatIndex(PlayerRegistry registry, out int seatIndex)
    {
        seatIndex = 0;

        if (!registry.TryGetPlayerByClientId(NetworkManager.Singleton.LocalClientId, out PlayerInfo me) || me.TeamIndex == PlayerInfo.NoTeam)
        {
            return false;
        }

        seatIndex = me.TeamIndex * SeatsPerTeam;

        for (int i = 0; i < registry.Count; i++)
        {
            PlayerInfo player = registry.GetPlayer(i);

            if (player.PlayerId == me.PlayerId)
            {
                break;
            }

            if (player.TeamIndex == me.TeamIndex && player.State != PlayerConnectionState.Left)
            {
                seatIndex++;
            }
        }

        return true;
    }

    // 다른 화면에서 미끄러져 보이지 않도록 Teleport로 옮긴다. 떨어지던 속도가 남으면 자리에서 다시 튕기므로 지운다.
    private void MoveToSeat()
    {
        _player.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        _player.GetComponent<NetworkTransform>().Teleport(GetSeatPosition(), _seat.rotation, _player.transform.localScale);
    }

    private Vector3 GetSeatPosition()
    {
        return _seat.position + Vector3.up * _pivotHeight;
    }
}

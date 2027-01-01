using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

// 룸에서 내 캐릭터를 팀 자리에 만들고, 맵 밖으로 떨어지면 그 자리로 되돌린다.
// 각자 자기 캐릭터만 다루므로 네트워크 오브젝트가 아니다. 결과 위치는 NetworkTransform이 알린다.
public class RoomSpawner : MonoBehaviour
{
    private const int SeatsPerTeam = 2;

    [SerializeField] private NetworkObject _playerPrefab;
    [Tooltip("1팀의 두 자리, 2팀의 두 자리 순서로 넣는다")]
    [SerializeField] private Transform[] _seats;
    [Tooltip("자리 바닥에서 캐릭터 기준점까지의 높이(m). 기준점이 발이면 0이다")]
    [Min(0f)]
    [SerializeField] private float _pivotHeight = 1f;
    [Tooltip("캐릭터가 이 높이(Y)보다 내려가면 맵 밖으로 떨어진 것으로 본다. 사슬로 매달린 짝보다 낮게 둔다")]
    [SerializeField] private float _fallHeight = -10f;

    private NetworkObject _player;
    private Transform _seat;

    private void FixedUpdate()
    {
        // 세션에서 나가면 캐릭터가 사라지므로 매번 확인한다.
        if (_player != null && _player.transform.position.y < _fallHeight)
        {
            MoveToSeat();
        }
    }

    // 세션에 접속한 뒤 부른다. 팀과 팀 안의 자리 번호는 0부터 센다. 캐릭터가 이미 있으면 자리로 옮기기만 한다.
    public void SpawnPlayer(int teamIndex, int seatIndex)
    {
        if (GameBootstrap.Instance.SessionManager.State != SessionConnectionState.Connected)
        {
            Debug.LogError("세션에 접속하기 전에는 캐릭터를 만들 수 없습니다.", this);
            return;
        }

        int index = teamIndex * SeatsPerTeam + seatIndex;

        if (teamIndex < 0 || seatIndex < 0 || seatIndex >= SeatsPerTeam || index >= _seats.Length)
        {
            Debug.LogError($"팀 {teamIndex}, 자리 {seatIndex}에 해당하는 자리가 없습니다.", this);
            return;
        }

        _seat = _seats[index];
        _player = NetworkManager.Singleton.LocalClient.PlayerObject;

        if (_player != null)
        {
            MoveToSeat();
            return;
        }

        _player = Instantiate(_playerPrefab, GetSeatPosition(), _seat.rotation);
        _player.SpawnAsPlayerObject(NetworkManager.Singleton.LocalClientId);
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

using Unity.Cinemachine;
using Unity.Netcode;

public class PlayerCamera : NetworkBehaviour
{
    // 카메라는 창마다 하나이므로 내 캐릭터만 추적 대상으로 등록한다.
    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            return;
        }

        CinemachineCamera playerCamera = FindFirstObjectByType<CinemachineCamera>();
        playerCamera.Follow = transform;
    }
}

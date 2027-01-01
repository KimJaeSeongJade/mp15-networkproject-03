using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// 개인 Test Scene에서 NetworkBootstrap으로 룸을 시험한다. 익명 로그인과 접속을 한 뒤 내 캐릭터를 팀 자리에 만든다.
// Editor와 Development 빌드에서만 동작한다. 정식 팀 정보(#50)가 나오면 자리 번호를 정하는 부분을 바꾼다.
public class RoomTestStarter : MonoBehaviour
{
    private const string SessionKeyPrefix = "room-test-";
    private const int MaxPlayers = 8;
    private const int SeatsPerTeam = 2;

    // 거의 동시에 접속하면 한 명이 나갈 때 남은 사람도 끊길 수 있어 차례로 들어간다. DevConnection과 같은 우회책이다.
    private const float ConnectIntervalSeconds = 2f;

    [SerializeField] private RoomSpawner _roomSpawner;

    private void Start()
    {
        if (Debug.isDebugBuild)
        {
            StartTestAsync(destroyCancellationToken).Forget();
        }
    }

    private async UniTaskVoid StartTestAsync(CancellationToken cancellationToken)
    {
        // 1·2번은 1팀, 3·4번은 2팀이 된다.
        int playerIndex = GameBootstrap.DevelopmentPlayerNumber - 1;
        GameBootstrap bootstrap = GameBootstrap.Instance;

        await UniTask.Delay(TimeSpan.FromSeconds(playerIndex * ConnectIntervalSeconds),
            DelayType.UnscaledDeltaTime,
            cancellationToken: cancellationToken);
        await bootstrap.InitializeAsync();
        await bootstrap.AuthService.SignInAsync(cancellationToken);
        await bootstrap.SessionManager.CreateOrJoinAsync(GetSessionKey(), MaxPlayers, cancellationToken);

        _roomSpawner.SpawnPlayer(playerIndex / SeatsPerTeam, playerIndex % SeatsPerTeam);
    }

    // 이 PC에서 같은 씬을 실행한 사람끼리만 모이게 한다.
    private static string GetSessionKey()
    {
        return SessionKeyPrefix + Hash128.Compute(SystemInfo.deviceUniqueIdentifier + SceneManager.GetActiveScene().path);
    }
}

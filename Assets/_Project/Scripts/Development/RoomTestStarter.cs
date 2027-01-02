using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// 개인 Test Scene에서 NetworkBootstrap으로 룸을 시험한다. 익명 로그인과 접속만 한다.
// 팀은 NetworkBootstrap에 붙인 DevTeamAssigner가 정하고, 캐릭터는 RoomSpawner가 만든다.
// Editor와 Development 빌드에서만 동작한다.
public class RoomTestStarter : MonoBehaviour
{
    private const string SessionKeyPrefix = "room-test-";
    private const int MaxPlayers = 8;

    // 거의 동시에 접속하면 한 명이 나갈 때 남은 사람도 끊길 수 있어 차례로 들어간다. DevConnection과 같은 우회책이다.
    private const float ConnectIntervalSeconds = 2f;

    private void Start()
    {
        if (Debug.isDebugBuild)
        {
            StartTestAsync(destroyCancellationToken).Forget();
        }
    }

    private async UniTaskVoid StartTestAsync(CancellationToken cancellationToken)
    {
        int playerIndex = GameBootstrap.DevelopmentPlayerNumber - 1;
        GameBootstrap bootstrap = GameBootstrap.Instance;

        await UniTask.Delay(TimeSpan.FromSeconds(playerIndex * ConnectIntervalSeconds),
            DelayType.UnscaledDeltaTime,
            cancellationToken: cancellationToken);
        await bootstrap.InitializeAsync();
        await bootstrap.AuthService.SignInAsync(cancellationToken);
        await bootstrap.SessionManager.CreateOrJoinAsync(GetSessionKey(), MaxPlayers, cancellationToken);
    }

    // 이 PC에서 같은 씬을 실행한 사람끼리만 모이게 한다.
    private static string GetSessionKey()
    {
        return SessionKeyPrefix + Hash128.Compute(SystemInfo.deviceUniqueIdentifier + SceneManager.GetActiveScene().path);
    }
}

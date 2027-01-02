using UnityEngine;

// 개발용 팀 배정. 들어온 순서대로 빈자리가 있는 팀에 두 명씩 넣는다. 정식 게임은 파티와 매칭에서 정한 팀을 쓴다.
// Editor와 Development 빌드에서만 동작한다. GameBootstrap과 같은 오브젝트에 붙인다.
public class DevTeamAssigner : MonoBehaviour
{
    private const int PlayersPerTeam = 2;

    private SessionManager _sessionManager;
    private bool _needsAssign;

    private void Awake()
    {
        enabled = Debug.isDebugBuild;
    }

    private void Start()
    {
        // 중복으로 배치되어 곧 지워질 쪽은 배정하지 않는다.
        if (GetComponent<GameBootstrap>() != GameBootstrap.Instance)
        {
            return;
        }

        _sessionManager = GameBootstrap.Instance.SessionManager;
        _sessionManager.JudgeChanged += OnJudgeChanged;
        PlayerRegistry.PlayerChanged += OnPlayerChanged;
        _needsAssign = true;
    }

    // 알림을 받는 중에 팀을 정하면 다른 구독자에게 알림 순서가 뒤바뀌므로 다음 차례에 정한다.
    private void Update()
    {
        if (_needsAssign && _sessionManager != null)
        {
            _needsAssign = false;
            AssignTeams();
        }
    }

    private void OnDestroy()
    {
        if (_sessionManager != null)
        {
            _sessionManager.JudgeChanged -= OnJudgeChanged;
            PlayerRegistry.PlayerChanged -= OnPlayerChanged;
        }
    }

    private void OnJudgeChanged(bool isJudge)
    {
        _needsAssign = true;
    }

    private void OnPlayerChanged(PlayerEvent playerEvent, PlayerInfo player)
    {
        _needsAssign = true;
    }

    private void AssignTeams()
    {
        PlayerRegistry registry = PlayerRegistry.Instance;

        if (!_sessionManager.IsJudge || registry == null)
        {
            return;
        }

        for (int i = 0; i < registry.Count; i++)
        {
            PlayerInfo player = registry.GetPlayer(i);

            if (player.TeamIndex == PlayerInfo.NoTeam && player.State != PlayerConnectionState.Left)
            {
                registry.AssignTeam(player.PlayerId, FindOpenTeam(registry));
            }
        }
    }

    // 세션 정원이 8명이므로 빈자리가 항상 있다.
    private static int FindOpenTeam(PlayerRegistry registry)
    {
        int team = 0;

        while (CountMembers(registry, team) >= PlayersPerTeam)
        {
            team++;
        }

        return team;
    }

    private static int CountMembers(PlayerRegistry registry, int team)
    {
        int count = 0;

        for (int i = 0; i < registry.Count; i++)
        {
            PlayerInfo player = registry.GetPlayer(i);

            if (player.TeamIndex == team && player.State != PlayerConnectionState.Left)
            {
                count++;
            }
        }

        return count;
    }
}

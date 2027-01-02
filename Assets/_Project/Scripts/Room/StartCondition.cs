// 게임을 시작할 수 있는지 확인한다. 화면 표시와 판정 담당의 마지막 확인이 같은 계산을 쓴다.
public static class StartCondition
{
    // 이유가 여러 개면 팀 수, 팀 인원, 연결, 레디 순서로 하나만 돌려준다. 시작할 수 있으면 None이다.
    public static StartBlockReason GetBlockReason(PlayerRegistry registry, ReadyState readyState)
    {
        int firstTeam = PlayerInfo.NoTeam;
        bool hasTwoTeams = false;
        bool hasIncompleteTeam = false;
        bool hasDisconnected = false;
        bool hasNotReady = false;

        for (int i = 0; i < registry.Count; i++)
        {
            PlayerInfo player = registry.GetPlayer(i);

            if (player.State == PlayerConnectionState.Left)
            {
                continue;
            }

            if (player.TeamIndex != PlayerInfo.NoTeam)
            {
                if (firstTeam == PlayerInfo.NoTeam)
                {
                    firstTeam = player.TeamIndex;
                }
                else if (player.TeamIndex != firstTeam)
                {
                    hasTwoTeams = true;
                }
            }

            // 팀이 아직 정해지지 않은 사람도 짝이 없는 것으로 본다.
            if (registry.GetPartner(player.PlayerId) == null)
            {
                hasIncompleteTeam = true;
            }

            if (player.State == PlayerConnectionState.Disconnected)
            {
                hasDisconnected = true;
            }

            if (!readyState.IsReady(player))
            {
                hasNotReady = true;
            }
        }

        if (!hasTwoTeams)
        {
            return StartBlockReason.NotEnoughTeams;
        }

        if (hasIncompleteTeam)
        {
            return StartBlockReason.IncompleteTeam;
        }

        if (hasDisconnected)
        {
            return StartBlockReason.ConnectionLost;
        }

        return hasNotReady ? StartBlockReason.NotEveryoneReady : StartBlockReason.None;
    }
}

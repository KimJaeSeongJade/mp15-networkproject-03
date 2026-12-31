// 호스트가 게임을 시작할 수 없는 이유. 여러 개면 위에서부터 하나만 보여 준다 (docs/spec.md 3장).
public enum StartBlockReason
{
    None,
    NotEnoughTeams,
    IncompleteTeam,
    ConnectionLost,
    NotEveryoneReady
}
